# 恐惧模式（Dread）适配 · 设计说明

> 这份文档记录"为什么这样接"和"哪里可能有坑"，实现见
> `TooMuchDifficultyCode/Dread/DreadDominionRuntime.cs` 与 `DreadDominionPatches.cs`。
> 文档里的原版行为全部来自反编译（`LocalPartyPlus\_decompile\sts2full`，游戏 sts2 0.114.0）与实机日志，
> 不是猜的；**没验证过的会明说**。

---

## 1. 原版恐惧模式怎么给"领域"

| 环节 | 原版行为（IL / 反编译） |
|---|---|
| 进幕 | `DreadRunModel.BeforeActEntered` → `ApplyCurrentDominion()`：取 `act.SecondBossEncounter ?? act.BossEncounter` 的 `GetDominion()`，`RunState.SetDominion(...)`（**整幕只有一份**） |
| 读档 | `DreadRunModel.AfterRunLoaded` → 同一个 `ApplyCurrentDominion()` |
| 进房 | `DreadRunModel.BeforeRoomEntered` → `RemoveDominionIfRoomIsBoss(room)`：若这一场就是本幕 `BossEncounter` / `SecondBossEncounter`，`RunState.SetDominion(null)` + `CombatState.SetDominion(null)`；否则沿用整幕那一份 |
| 建立战斗 | `CombatRoom` 构造：`new CombatState(..., runState?.Dominion)` —— **房间建好的那一刻**决定战斗侧监听者 |
| 派发 | `CombatState.IterateHookListeners()` / `RunState.IterateHookListeners(combatState)` 把领域当普通 `AbstractModel` 派发；领域实际重写的是 `AfterRoomEntered` / `AfterCreatureAddedToCombat` / `BeforeCombatStart`（→ 玩家侧 power）/ `BeforeHandDraw`（知识恶魔）/ `AfterEnemiesEnteredCombat`（敌人侧 power） |

原版 12 个领域各自的效果可以看 `MegaCrit.Sts2.Core.Models.Dread.Dominions\*`：
女王给「你是我的」、狂徒给力量、水瀑巨像给爆裂、万神殿给滑溜、金甲蟹给镀层、
知识恶魔给第一回合二选一、灵魂异鱼往抽牌堆塞「引诱」……都挂在上面那几个钩子上。

---

## 2. 本模组要的语义

| 幕 | 这一场吃哪几份 |
|---|---|
| 第 4 幕（精英连战） | 本层 BOSS 的领域；开了该层双 BOSS ⇒ **两份同时**（BOSS 战本身也吃） |
| 第 5 幕 · 考验档（3BOSS 连战） | 本幕 3 个 BOSS 的领域**同时**（每个房间都一样） |
| 第 5 幕 · 极限档（挑战全 BOSS） | 每个 BOSS 房**只**吃它自己那一份 |

开关：设置 → 恐惧模式 → 「本模组的幕叠加 BOSS 领域」（`Dread_BossInfluence`，默认开）。

---

## 3. 为什么不用「复合 DominionModel」

- 自定义模型要过 `AbstractModel` 构造函数：同 ID 二次构造直接抛 `DuplicateModelException`；
- 还要自己解决 `Description` / `ExtraHoverTips` 的合成（HUD 与悬停都读它）；
- 12 个领域任何一个改签名，复合层就得跟着改。

## 4. 实际做法：用游戏自带的模组扩展点塞"多份领域"

```csharp
ModHelper.SubscribeForCombatStateHooks(id, cs => IEnumerable<AbstractModel>);
ModHelper.SubscribeForRunStateHooks(id,  rs => IEnumerable<AbstractModel>);
```

`CombatState.IterateHookListeners` / `RunState.IterateHookListeners` 的**末尾**会遍历这些订阅者
（**不过 `Contains` 过滤**，见 `CombatState.cs` 的 `IterateAllCombatStateSubscribers` 分支）。
于是每个 BOSS 的领域 `MutableClone()` 一份、`RunState` 挂上，从订阅口子还回去 ——
派发的是**原版领域自己的逻辑**，一份不多一份不少。

### 四个关键细节

1. **接缝是 `RunManager.CreateRoom`（同步方法）**
   它同时覆盖：点地图、奖励界面推进、`RunManager.EnterRoomDebug`（第 5 幕自己发房）、事件里的战斗。
   `CombatRoom` 构造时 `CombatState` 已经拿到"当时的 `runState.Dominion`"，所以必须在**房间刚建好**时
   把 run/combat 两侧一起写掉。
2. **进 BOSS 房不摘**
   前缀跳过 `DreadRunModel.RemoveDominionIfRoomIsBoss`，只在本模组的幕里跳过；基础三幕原样。
3. **同一份领域只出现一次**
   `RunState.IterateHookListeners(combatState)` 会先遍历 run 层监听者、再遍历 `combatState` 的监听者。
   写进 `RunState.Dominion` 的那一份（HUD 用）**不再进订阅列表**，否则 `AfterRoomEntered` 会把负面叠两遍。
4. **每房一份计划，缓存在房间对象上**
   `ConditionalWeakTable<AbstractRoom, RoomPlan>`：换房即失效，读档重建的房间走"懒补建"兜底。

---

## 5. 验证清单（实机跑一遍看日志）

```
[恐惧] 已注册 BOSS 领域钩子订阅（多领域可同时生效）
[恐惧] act4（精英层） 这一场：领域 = X + Y（共 2 份，其中 1 份走订阅派发）
[恐惧] act5（考验/3BOSS） 这一场：领域 = FINAL + A + B（共 3 份，其中 2 份走订阅派发）
[恐惧] act5（极限/全BOSS） 这一场：领域 = A（共 1 份，其中 0 份走订阅派发）
```

对照点：

- 第 4 幕某场精英：战斗开始时玩家身上应能同时看到**两个** BOSS 的领域 power / 负面（双 BOSS 开启时）。
- 第 5 幕考验档：随便进一个伪装 BOSS 房，三个领域的负面应**同时**出现。
- 第 5 幕极限档：每场只出现该场 BOSS 自己那一份；换一场就换一份。
- 关掉开关再进：回到原版（整幕一份、进 BOSS 房摘掉）。

---

## 6. 已知限制 / 没验证的部分

| 项 | 状态 |
|---|---|
| HUD（顶栏 BOSS 图标） | 原版只读 `RunState.Dominion` 一份，所以**只显示第一份**（第 4 幕 = 顶端 BOSS；第 5 幕考验档 = 最终 BOSS）。多份的完整列表只在日志里 |
| 实机验证 | **未实机跑过**（写这份时只有编译与 patch 目标校验：71 条目标全命中） |
| 读档进第 4/5 幕 | 房间重建不走 `CreateRoom` 时，首次钩子迭代会**懒补建**计划；HUD 那一份可能来不及显示（效果本身在） |
| 模组 BOSS 没实现 `GetDominion()` | 这一场就没有领域（日志 `领域 = （无）`），不报错 |
| 多人 | 领域完全由种子/幕与 BOSS 名单决定（名单本身两端一致），理论上不 desync；**未跑过双端** |
| 与别的改 Dread 的模组 | 如果对方也 `SetDominion` 或改 `RemoveDominionIfRoomIsBoss`，可能互相覆盖；日志里看 `[恐惧]` 行判断谁最后生效 |
