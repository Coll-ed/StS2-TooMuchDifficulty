# StS2-TooMuchDifficulty（这足够难了！）· Beta 移植分支

> **改名说明**：本仓库原名「还不够难！(Not Enough Difficulty)」，2026-11-30 起改名为「这足够难了！(Too Much Difficulty)」，
> 模组 id 同步改为 TooMuchDifficulty。**旧 id 的存档内该模组配置不会迁移**（新 id 是一份新配置）。
> 上游设计与原始实现仍归原作者，见下方分支身份。

[English](docs/README.en.md) | 中文

> ### 分支身份
> - **上游（原始设计与实现，著作权归原作者）**：<https://github.com/bwnotfound/StS2-NotEnoughDifficulty>
> - **工具与协作**

- **DeepSeek**（DeepSeek Harness / deepseek-flash）—— 本移植的 **AI 协作方**：代码通读与重构、
  把程序集 IL 的分析结论整理成可复用方法、实机问题排查（背景归属 / 名单漂移 / 火堆时序 / 自递归崩溃等），
  以及仓库文档（README、踩坑指南、待办与交接）的撰写与整理。
**本分支**：`beta-0.111-port` —— **受原作者委托**进行的移植 + 扩展分支
> - **适配环境**：StS2 **v0.113.1**（MegaDot / Godot 4.5.1）+ **BaseLib 3.4.8**（2026-11-21 起；v0.111.0 时期为 3.4.7）
> - **移植**：[@Coll-ed](https://github.com/Coll-ed)；沿用上游 `LICENSE`

给《Slay the Spire 2》把原版 3 层塔扩展为 **5 层**的深度 Mod（第 4 幕若被其它模组占用，
本模组的两个幕会自动顺延为**第 5、6 幕**）：单人 / 多人联机均可用，多人下 host 端配置会自动同步给所有玩家。

---

## 📊 项目规模与交付

| 项 | 数据 |
|---|---|
| 代码体量 | **71 个 `.cs` / 14,257 行 / 15 个子目录** |
| 改造深度 | **73 处 `[HarmonyPatch]` 声明 / 76 个 Prefix·Postfix**，覆盖 **62 个不同的游戏侧（类型+成员）目标**；约 **380 处日志调用**（Info/Warn/Error + DebugLog） |
| 本地化 | 完整中英双语（配置项 title + description 全覆盖） |
| 构建质量 | `dotnet build --no-incremental` **0 错误 0 警告** |
| 交付形态 | `.dll + .pdb + .pck + .json`；`.pck` 由自研打包器 `tools/MakePck` **程序化生成**，无需安装 Godot |
| 构建自包含 | 游戏 / BaseLib 程序集引用本地 `_refs\`，NuGet 指向本地离线 Feed ⇒ **零网络依赖构建** |

---

## 🔗 兼容性：为什么把它当成第一等需求（本分支的侧重点）

多模组环境下，一个"加幕"的 mod 最容易坏的不是玩法，而是**和别人的东西抢同一块地**。
本分支把兼容性当成硬指标，带来的直接影响：

| 如果按"顺手写法"做 | 后果 | 本分支的做法 | 玩家端的影响 |
|---|---|---|---|
| 按 act **类型**判层号（`is Hive => 2` 这种表） | 别人的 act 变体认不出来 ⇒ 该层双 boss / 难度强化**静默失效**（没报错、也没效果） | 层号按 `ModelDb.ActsByIndex` / `RunState.Acts` / `act.Index` **数据判定** | 整合包里装了整幕模组，本 mod 的功能照常生效 |
| 两个 mod 都想占**第 4 幕** | 谁加载晚谁覆盖，甚至黑屏 | 检测到第 4 幕被占 ⇒ 本模组两个幕**自动顺延为第 5、6 幕** | 可以和 ACT 4 心脏这类模组同时装 |
| 名单按"还剩谁没打"算 | **边打边变**：节点与房间对不上，严重时"打一个 BOSS 直接进结局" | 名单按"**进入本幕之前**"的战绩算；"算不算 BOSS 房/能不能收尾"一律用**坐标**判 | 一幕之内行为恒定，读档一致 |
| 自己 new 一份背景资产去顶 | 覆盖掉别人自绘的竞技场 | **改写 `parentAct`**，让对方自己的钩子照常跑 | 别的模组精心画的场景能正确显示 |
| 抢着改地图节点 / 连线 / 可通行性 | 与别的改地图模组互相打架 | 只替换自己的节点，连锁与可通行性交回原版 `RecalculateTravelability` | 与"也改地图"的模组共存 |
| patch 一处失败就整体崩 | 一个不兼容点废掉整个 mod | 每个 patch 类独立 try/catch，失败只打 `Patch class X failed (skipped)` | 极端组合下仍能进游戏 |
| 启动时不知道装了谁 | 出问题只能靠猜 | `ModCompat` 运行时检测 + 放权 + 启动**兼容性报告** | 排障时一眼看到"关键 patch 点上还有哪些 mod" |

**实际用来验证的"体量大"的模组**（本分支的兼容性不是纸上谈兵）：

| 模组 | 体量 / 性质 | 它对本 mod 的考验 |
|---|---|---|
| **ActsFromThePast**（+ 前置库 **RitsuLib**） | 把《杀戮尖塔 1》的三幕整体搬进来：自带精英 / BOSS / **自绘战斗背景**，资源包上百 MB | 它的 act / 精英 / BOSS 会进本 mod 第 4、5 幕的抽取；它的自绘背景逼出了"**改写 `parentAct`** 而非自己造背景"的做法 |
| **YUI Spire Expansion** / **YUI Card Expansion** | 大型内容扩展（新卡、遗物、事件、BOSS） | 大量新 BOSS 进第 5 幕编排、新精英进第 4 幕名单；与它的配置页/设置项共存 |
| **Act 4 Heart** | 直接**占用第 4 幕** | 触发"本模组自动顺延为第 5、6 幕"这条路径（`Act4HeartAutoShift`） |
| 皮肤 / 卡图 / 汉化类（如奥卡皮肤、战士卡图包） | 几十 MB 的资源替换包 | 验证本地化与官方设置界面注入不被资源类模组干扰 |

**实战案例：57 个模组的整合包里连续两天通关**

> 在下列模组（作者环境，本机日志可确认其中 **54 个**在本局完成初始化）+ **本模组**同时启用的情况下，
> **连续 2 天成功通关该整合，稳定不报错**。这不是"理论兼容"，是实打实跑出来的。

<details><summary>展开：实测同时启用的模组（54 个）</summary>

- [咲夜 Mod] Touhou Sakuya Mod [Sts2TouhouSakuya] (v0.3.5) workshopId=3792102938
- Act 4 Heart [Act4Heart] (1.1.7) workshopId=3747537811
- Acts from the Past [ActsFromThePast] (1.0.5) workshopId=3746969593
- AnimeWaifuSilent (v1.4.3) workshopId=3748864970
- BaseLib (v3.4.7) workshopId=3737335127
- BetterAnimation2 (0.6.1) workshopId=3777276296
- BetterSovereignBlade (0.1.0) workshopId=3747579880
- BossSkin (0.0.4) workshopId=3795439955
- Bullet Time: As Depicted [BulletTimeAnime] (0.3.3) workshopId=3772619739
- CharacterSkinManager (v0.0.3+sts2.0.108.0.2)
- Classic Mode [ClassicMode] (0.1.20) workshopId=3749025602
- CVC-跨版本兼容补丁 [CrossVersionCompat] (v0.9.29) workshopId=3783150604
- Gluton's Ascensions [GlutonsAscensions] (v1.4.6) workshopId=3747530530
- HeartShake (0.1.0) workshopId=3799286717
- Higher Resolution Cards [HighResolutionCards] (v0.1.1) workshopId=3749618558
- Infinite Defect Orb Slots [InfiniteDefectOrbSlots] (v0.2.5) workshopId=3753669351
- Merchant2CuteII (v1.5.3) workshopId=3748331824
- Minty Spire 2 [MintySpire2] (v1.2.0) workshopId=3737336234
- More Upgrades [MoreUpgrades] (v1.1.0) workshopId=3747695713
- MoreCharacterFX (v0.0.1) workshopId=3747579486
- MoreDollRelics (0.8-beta) workshopId=3747525077
- Multiplayer Potion View [STS2-MultiPlayerPotionView] (0.3.3) workshopId=3747606792
- NecrobinderFemPortraits (v0.1.3) workshopId=3747767062
- necrobinderSkin (0.9.1) workshopId=3747597614
- neowSkin (0.0.1) workshopId=3747611326
- RedMist (0.1.0) workshopId=3748217244
- RelicCombo (0.11.4) workshopId=3755470556
- RitsuLib [STS2-RitsuLib] (0.5.20) workshopId=3747602295
- Show Player Hand Cards [STS2-ShowPlayerHandCards] (0.6.4) workshopId=3747606660
- silentSkin (0.7.1) workshopId=3747591649
- SovereignBladeFullArt (v0.0.2) workshopId=3747611023
- StS2 Clone Optimizer [Sts2CloneOptimizer] (v0.1.0) workshopId=3747573917
- STS2 Skin Manager [Sts2SkinManager] (0.27.4) workshopId=3747513223
- VoiceMod [voicemod] (1.13.0) workshopId=3780124701
- Voltaic: As Depicted [VoltaicAnime] (0.1.2) workshopId=3773873081
- Watcher (0.9.28) workshopId=3747526116
- YUICardExpansion (1.0.1) workshopId=3747562908
- YUICore (1.0.1) workshopId=3747562679
- YUISpireExpansion (1.0.1) workshopId=3747563416
- 储君卡图娘化 [RegentFemPortraits] (v1.0) workshopId=3747751411
- 弹幕尖塔 DanmakuSpire [DanmakuSpire] (v1.2.1) workshopId=3779807977
- 更多的假遗物 [Fake Merchant Expansion] (1.2.6) workshopId=3750281026
- 更好的角色遗物 [BetterCharacterRelics] (1.1.4) workshopId=3747717457
- 还不够难！(Not Enough Difficulty) [NotEnoughDifficulty] (1.0.1)
- 尖塔：琐事 [STS2_Things] (1.9.5) workshopId=3747607944
- 奖励附魔 [RewardEnchants] (0.3.0) workshopId=3779541807
- 卡牌融合 [CardFusion] (1.4.6) workshopId=3747615796
- 可重复附魔 [RepeatableEnchantments] (0.2.0) workshopId=3749669062
- 门扉Mod [DoormakerMod] (1.0.0) workshopId=3747565151
- 模组配置 ModConfig [BonModConfig] (0.1.6) workshopId=3749062616
- 能指任何人 [TargetAnyone] (0.4.0) workshopId=3768183266
- 万象辉星[RegentFX] [RegentFX] (0.5.1) workshopId=3747497501
- 向建筑师投掷药水 [ThrowPotionsAtArchitect] (1.4.1) workshopId=3785664177
- 招架弹反 [ParryMod] (0.5.2) workshopId=3747666429

</details>

> 只列出用于**兼容性验证**的模组名，不包含也不分发它们的任何资源。
一句话：**本分支的目标不是"在我的存档里能跑"，而是"在别人的整合包里也不添乱"。**

---
## ✨ 核心功能体系

### 1. 第 4 幕 · 精英连战（重制层）

本层核心体验为"遍历游戏中所有基础精英"，与玩家历史战绩无关。

- **动态名单**：涵盖当前版本全部基础精英（取自 `GetAllBaseElites`，随游戏版本变化；移植时 Beta v0.111.0 为 **12 个**：密林 3 + 暗港 3 + 巢穴 3 + 荣耀 3）。
  全局去重、顺序固定（层 1→3，Act 内按池顺序）。**未硬编码任何数字或 Act 类型** —— 整幕类模组新增的
  Act 变体及其精英会**自动纳入名单**。
- **坐标落位机制**：地图生成后，将名单按"离起点由近到远"（BFS 深度 → 列）逐个绑定至战斗房
  （`Dictionary<MapCoord, Encounter>`）；进房时通过 `RunState.CurrentMapCoord` 查表取怪。
  ⇒ **确定性极高、不可能重复**；读档一致（以坐标为身份标识）。
- **深度自适应**：从最低深度**逐格加深**，直到"战斗房数 ≥ 名单长度"；富余战斗位转为火堆，
  不足则将问号房转为精英房。深度上限随名单长度动态伸缩，兼容大型内容模组。
- **视觉与兼容**：本层战斗房统一使用精英图标，数量精确等于名单长度；
  仅在"本层属于本模组 **且** 坐标有落位"时接管取怪逻辑，其余情况交还原版。

### 2. 第 5 幕 · 双档 BOSS 连战（考验＝传奇视觉 / 极限＝神话视觉）

通过配置项 `Act5Difficulty`（**下拉框**，选项文字自带规则备注）切换两种模式：

- **考验（Trial）**：先古之名 → 随机 BOSS ×2 → 最终 BOSS（当前分配），共 3 场，中间无火堆。
- **极限（Extreme）**：把本局"**进入本幕前没打过**"的 BOSS **全部**排进来，**场数不设上限** ——
  地图行数按场数加长，蛇形布局自动加栏、必要时缩小图标；两场之间夹一个火堆（火堆数 = 场数 − 1），
  第 3 层那个压轴作为最终 BOSS。

实现要点：

- **自研地图节点 `Act5BossNode`**：继承 `NMapPoint`，图标跟随 Encounter（优先 Spine 骨架，否则
  `*_icon.png` / `*_icon_outline.png`）；点击判定**仅识别原始状态机 `State == Travelable`**
  （避免被调试旅行短路），完整复刻原版聚焦 / 按下 / 抬起、投票容器及准星交互。
- **直线地图 `Act5LinearMap`**：起点（先古之名）→ 链位（伪装 BOSS / 火堆交替）→ `BossMapPoint`（最终 BOSS）；
  链位数量动态生成、行数自适应。
- **伪装 BOSS**：显示 BOSS 图标与 Encounter，但**按小怪房结算**（小怪级奖励、不结束本幕）。
- **收尾闸门**：仅当踩在最终 BOSS 节点（`IsAtFinalBossNode`）时才结束本幕 —— 与名单**解耦**，永不漂移。
- **布局策略**：链位 ≤3 直线 / 4–6 分叉（火堆居中）/ ≥7 蛇形分栏；整条链等比缩放居中，不溢出地图。
- **程序化特效**：BOSS 图标改色（考验档 = 黑金，极限档 = 血色）、地图纹路光效流动。

### 3. 双 Boss 与「合成节点」

- **独立开关**：1~4 层各自配置 `Act1_DoubleBoss` … `Act4_DoubleBoss`（**默认全开**，沿用旧版"最平衡那套"）。
- **稳定抽样**：第二个 Boss 从该层池中排除首个后选出，采用 **FNV-1a 稳定散列** ——
  不吃游戏随机流，Host / Client 各自计算一致，读档一致。
- **合成节点**：双 Boss 间可插入**合成火堆**（`InterBossHearth` 默认开）或**合成商店**
  （`InterBossShop` 默认关）。实现手法为"虚拟坐标 + 原版节点工厂 + 删直连 + 重串链 + 重画路径 + 重算可通行"
  （这套做法**参考了工坊模组 Boss Gauntlet**，说明见致谢；我们的分析笔记见下）。
- **N10 修正**：进阶 10 的双 Boss 强制**钉回第 3 层**，防止因 Act 列表延长而漂移至末尾。

### 4. 全程序化视觉主题（零外部素材）

- **战斗背景折返**：本模组幕中的精英战，背景切换为"敌人所属的那一幕"。通过**改写 `parentAct`** 实现，
  确保原版与**第三方模组的背景钩子照常生效**，不覆盖他人自定义竞技场。
- **地图纹路换色**：色相取自该 Act 地图美术的"**招牌色相**"（饱和度加权色相直方图峰值），
  而非 UI 近黑色；踩问号 / 商店 / 宝箱 / 火堆时恢复默认紫。底图着色集成于
  `ActModel.get_MapTopBg/MidBg/BotBg`（缓存键含色相），层变化时触发原版重挂。
- **第 5 幕专属底图**：考验档 = 羊皮纸 + **每局随机**金色纹路（Run Seed 派生噪声）；
  极限档 = 血染风格（外围血液色、内部暗红 + 脉络，浓度由低频噪声控制）。

### 5. 难度系统

- **新公式**（取代上游旧版"三层倍率链"）：血量倍率 `1 + 总层数 × 0.1 × Y`、
  伤害倍率 `1 + 总层数 × 0.05 × X`（**总层数 = `RunState.TotalFloor`，跨幕累计**；
  默认 Y=0.5 / X=0.25）。仅在启用对应层额外强化（`ActX_ExtraScaling`）时生效
  （第 4/5 幕默认开启，1~3 层默认关）。
- **运行时 HP 补丁**：除出生设值外，还拦截**战斗中最大生命变更**（如 TestSubject 复活、ToughEgg 孵化、
  千足虫复活类 `Heal`/`SetMaxHp`），防止倍率被绕过。
- **多模组聚合**：通过 `ModelDb.ActsByIndex` 聚合各层池子，整幕模组的 Act 变体同样计入。

### 6. 多人联机保障

- **Ack-Based 配置同步**：Host 广播配置 → Client Apply 后回 Ack → **Host 收齐（1.5 s 超时）再开局**。
  超时的成员按"**不参与同步**"放行（AI 队友 / 没装本模组 / 版本不同都属这类），照常开局、对方保留自己的配置，
  只打 Warn —— 旧版"超时即拒绝开局并弹窗"会把单人带 AI 队友直接卡死，已按实测反馈改掉。
- **确定性 Hash 兜底**：使 `ModelDb` Hash 计算确定化，消除 Mod 环境差异导致的握手失败（实验性）。
- **本地开关隔离**：如"额外加速倍率"标记 `[ConfigSyncIgnore]`，允许每位玩家独立设置。

### 7. 官方设置界面注入

将本 Mod 开关（如"启用额外加速 / 加速倍率"）注入**官方设置页**，紧贴 FastMode 行：
复制 Base Game Row 为模板、赋予唯一 Name、Patch 原版 Row 工厂 / 路由进行创建与刷新。
实现**官方界面 ↔ BaseLib 配置界面 ↔ 磁盘 Cfg** 三处双向实时同步。

### 8. 额外加速

引擎级 `TimeScale` 全局加速，与游戏自带"快速模式"**相乘叠加**；纯本地表现，不影响联机同步。
采用 static 控制器而非 Node 子类，避免随场景销毁而失效。

### 9. 兼容层设计（硬指标）

| 场景 | 处理策略 |
|---|---|
| 其他模组增加 Act 变体 | 层号按 `ModelDb.ActsByIndex` / `RunState.Acts` / `act.Index` **数据判定**，绝不按类型写死 |
| 其他模组占用第 4 幕 | 本模组两幕**自动顺延为第 5、6 幕**并排在列表末尾；`Act4HeartAutoShift` 可关；`Act4_*` / `Act5_*` 开关仍只作用于本模组自己的幕 |
| 其他模组新增精英 / BOSS | 自动进入第 4 幕名单 / 第 5 幕编排（走各 Act 自有池子） |
| 名单"边打边变" | 名单按"**进入本幕之前**"的战绩计算 ⇒ 整幕内恒定、读档一致 |
| 其他模组自定义背景 | 仅改写 `parentAct`，对方钩子自行执行，不抢占 |
| 其他模组修改地图 / 节点 | 仅替换自身节点；连锁与可通行性交回原版 `RecalculateTravelability` |
| 其他模组 Patch 同一方法 | `ModCompat` 运行时检测 + 放权 + 启动时输出**兼容性报告** |
| 旧存档兼容 | 保留类名 / 字段名；读档防御兜底（Mod Act 数据丢失时按池确定性重建） |

### 10. 工程与工具链

自研工具集（`tools/`）：

- **`MakePck`**：程序化生成 `.pck`，免装 Godot。
- **`DumpIl`**：基于 **Mono.Cecil** 的**只读程序集分析器** —— 读取已安装程序集的**类型/方法签名与 IL**，
  用来确认游戏内部行为（mod 开发里确认公开 API 与行为的标准做法），本项目所有"游戏内部机制"结论
  都来自它 + 实机日志，而不是靠猜。
- **`DumpApi` / `DumpStrings` / `FindRef` / `EnumProbe`**：类型清单 / 字符串表提取 / 调用点搜索 / 枚举探测
  —— 同样是只读分析，服务于"把行为搞清楚"，不产出也不包含任何游戏代码。
- **`check-patch-targets.ps1`**：校验所有 Harmony Patch 目标在目标 DLL 中**真实存在**，防止静默失效。

> **合规说明**：上述工具只做**只读分析**（读取本地已安装程序集的元数据/IL），用于确认行为与兼容性；
> 本仓库**不包含、不修改、也不重新分发**游戏本体或任何第三方模组的代码与资源。

工程纪律：

- **逐类隔离 Patch**：每个 Patch 类单独 Try/Catch，失败仅打印 `Patch class X failed (skipped)`，
  单点故障不拖垮整体。
- **诊断优先**：每个 Patch 入口**无条件先打一行日志**，用于区分"未被调用 / 提前 Return / 抛异常"。

### 11. 仓库文档索引

| 文档 | 内容 |
|---|---|
| `杀戮尖塔2-mod写作踩坑指南.md` | **15 章 / 78 个编号小节**（实测结论，含错过的版本） |
| `待办与交接-第三阶段.md` | 进度 / 待办 / 硬事实（交接入口） |
| `BossGauntlet-合成节点法-拆解笔记.md` | 地图插入自定义节点的完整手法 |
| `docs/DREAD-DESIGN.md` | **恐惧模式适配的设计与接缝**（原版领域机制 / 多领域派发 / 已知限制 / 验证清单） |
| `README-移植与构建.md` | 移植差异与离线构建步骤 |

### 12. 恐惧模式（Dread）适配

原版恐惧模式给每一幕挂一份 **BOSS 领域**（`DominionModel`）：整幕战斗都吃那个 BOSS 的负面被动，
进 BOSS 房时摘掉。本模组的两幕是额外加出来的考验层，按更狠的口径接管：

| 幕 | 这一场吃哪几份领域 |
|---|---|
| **第 4 幕 · 精英连战** | **所有战斗房**都吃本层 BOSS 的领域；这一层开了双 BOSS 则**同时吃 2 份**（连 BOSS 战本身也吃） |
| **第 5 幕 · 考验档（3BOSS 连战）** | **每个房间同时**吃这 3 个 BOSS 的领域 |
| **第 5 幕 · 极限档（挑战全 BOSS）** | 每个 BOSS 房**只**吃它自己那一份 |

实现要点（`Dread/DreadDominionRuntime.cs`）：

- **不造复合模型**，走游戏自带的模组扩展点
  `ModHelper.SubscribeForCombatStateHooks / SubscribeForRunStateHooks`：把每个 BOSS 的领域
  `MutableClone()` 一份、挂上 `RunState`，从订阅口子塞进钩子迭代 —— 完全是原版领域自己的逻辑。
- **接缝选在 `RunManager.CreateRoom`（同步）**：`CombatRoom` 构造时会把当时的 `runState.Dominion`
  交给 `CombatState`，所以"房间刚建好"是唯一能同时改到 run/combat 两侧的时机；点地图、奖励界面推进、
  `EnterRoomDebug` 自己发房、事件里的战斗都走这一个入口。
- **进 BOSS 房不摘**：前缀跳过原版 `DreadRunModel.RemoveDominionIfRoomIsBoss`（只在本模组的幕里跳过），
  基础三幕行为不变。
- **同一份领域只出现一次**：写进 `RunState.Dominion` 的那一份（HUD 显示用）不再进订阅列表，
  避免一次迭代里出现两次把负面叠两遍。
- 设置里单独一个开关 **「恐惧模式：本模组的幕叠加 BOSS 领域」**（`Dread_BossInfluence`，默认开）；
  关掉 = 完全交回原版。
- 日志：`[恐惧] act4（精英层） 这一场：领域 = X + Y（共 2 份，其中 1 份走订阅派发）`。

> 兼容性：只在本模组自己的第 4/5 幕（含被占用时顺延后的幕）生效；非恐惧模式、基础三幕、
> 别的模组的幕一律不碰。

---

## 🎨 每层的视觉与音乐：**整层全部取自"对应的那一层"**

不想做"贴图拼盘"，所以每一幕的**地图美术 / 篝火场景 / 战斗背景 / BGM / 环境音**都按"这一层是谁"整套取用，
并且**逐场**跟着敌人的来源走：

| 幕 | 地图美术 | 篝火 / 场景 | 战斗背景 | BGM / 环境音 |
|---|---|---|---|---|
| **第 1~3 幕** | 原版 | 原版 | 原版 | 原版（本模组完全不碰） |
| **第 4 幕（精英连战）** | 取**本局主导来源层**那张地图美术（哪一层的未打精英最多就用哪一层） | 同主导来源层的篝火场景 | **逐场**用**敌人自己所属那一幕**的资产（连顶端 BOSS 也一样） | 同主导来源层；`AmbientSfx` 也切到该层的环境音 |
| **第 5 幕（考验 / 极限）** | **程序化重绘**：考验档=密林底图→羊皮纸+每局随机金纹；极限档=巢穴底图→血染 | 取对应主题那一层的篝火场景 | 每个伪装 BOSS 按**自己的来源幕**；最终 BOSS 用本幕主题 | 环境音 = act3 那一套；每个 BOSS 播**它自己的 `CustomBgm`** |

**音乐上特意做的两件事**（否则抽到别层的 BOSS 会没声音）：

- **bank 全量加载**：第 4/5 幕的 `MusicBankPaths` 把**三个基础层的音乐 bank 全部加载**
  （不是只加载"主导层 + act3"）—— 因为 encounter 自带的 `BgmEvent`（如 `event:/music/act2_a2_v2`）
  属于哪个 bank 由那个 act 决定，漏加载就会 `cannot find music path` 且**静音**。
- **兜底**：万一某个 BOSS 的 `CustomBgm` 仍不在内存里，`CustomActMissingBgmFallbackPatch` 会把它兜到该幕的曲子，
  而不是让战斗静默无声。
- 反之，**本模组自己的视觉全部是程序化生成**（羊皮纸 / 血染 / 纹路换色 / 图标改色），
  不引入、也不分发任何第三方素材。
## 🔍 调试日志体系（核心亮点）

### 设计原则

1. **单一开关**：`General → 日志调试`（`DebugLogging`，默认关），开启后 Mod 所有决策均留下可读中文日志。
2. **入口即记录**：Patch 入口无条件先打一行，快速判断功能是否被调用。
3. **日志即证据链**：所有内部机制结论源自日志 + IL；排障流程为"按标签搜日志 → 看决策输入 → 定位具体判断"。
4. **洪泛预警**：正常一轮几十 KB；若涨至 MB 级即为循环刷屏
   （曾捕获 **9.3 MB / 68,000 行**日志，其中 **42,629 行**为同一组三行重复的自递归崩溃）。

### 日志标签总表

| 标签 | 回答什么问题 | 典型日志示例 |
|---|---|---|
| `[Act4] 精英落位` | 本局第 4 幕精英名单与顺序 | `[Act4] 精英落位: 12 个战斗房 ← 名单 12 个 \| 由下往上 = BYGONE_EFFIGY_ELITE → … → SOUL_NEXUS_ELITE` |
| `[Act4] 战斗房 (c,r) → 指定精英` | 特定格子对应的敌人 | `[Act4] 战斗房 (3,5) → 指定精英 'PHROG_PARASITE_ELITE'` |
| `[Act4] 本场来源` | 敌人归属幕 | `[Act4] 本场来源 = 'X' → act 层 1 / 'Underdocks'（旅行色 180F24 / 招牌色相 258°）` |
| `[Act4] 地图染色` | 地图纹路染色依据 | `[Act4] 地图染色 ← 'X' 属于 Underdocks（层 1）色相 258°` |
| `[Act4] 地图校正` | 深度 / 战斗房 / 火堆最终账目 | `[Act4] 地图校正: 目标精英(名单)=12 \| 地图战斗房=14 \| 富余战斗位→火堆=2 \| 最终：战斗房=12` |
| `[ActDepth]` | 深度求解与收敛 | `[ActDepth] 收敛: 深度 8 rooms → 战斗房 15 ≥ 目标 12（逐格 0 轮）` |
| `[Act4Probe]` | 种子预测器状态 | `[Act4Probe] 房间数覆盖 patch 已装载（只装一次）` |
| `[Act5] BOSS 编排` | 第 5 幕 BOSS 序列与档位 | `[Act5] BOSS 编排（极限）: 伪装=A → B → … → J \| 火堆间隔=True \| 最终BOSS='AEONGLASS_BOSS'` |
| `[Act5LinearMap] 建图` | 地图骨架参数 | `[Act5LinearMap] 建图: 网格 7x21 \| 链位 19（伪装BOSS 10 + 火堆 9） \| BOSS(3,20) = BossMapPoint` |
| `[Act5Mid] 布局形态 / 定位参照` | 链位摆放与缩放 | `[Act5Mid] 布局形态=蛇形（4 栏/行 × 3 行）… \| 行距=567px 缩放=1.00 顶部留白=383px` |
| `[Act5Mid] 巡检` | 节点可通行性与状态机 | `[Act5Mid] 巡检 (3,5) Monster: 前一个已走=True … State=Travelable→Travelable 可点=False` |
| `[Act5Mid] 注入完成` | 格子内容与图标 | `[Act5Mid] 注入完成: 链位 19 \| (3,1) X [贴图] \| (3,3) Y [spine]` |
| `[Act5BossNode]` | 自研节点生命周期 | `(3,1) 美术子树已搬入 \| size=(374,306) …` / `鼠标按下 \| enabled=True State=Travelable` |
| `[Act5] 伪装BOSS` | 房间类型改写 | `[Act5] 'X' 不在最终BOSS节点 ⇒ 房间类型 Boss → Monster（按小怪结算）` |
| `[Act5] …不结束本幕` | 收尾闸门拦截 | `[Act5] 伪装BOSS 奖励界面「继续」→ 不结束本幕：按原版双BOSS中间那步关界面回地图` |
| `[背景折返]` | 战斗背景归属 | `[背景折返] 'X'：parentAct Act4Model → 'TheBeyondAct'（自带背景=False）` |
| `[Theme]` | 程序化贴图与色相 | `[Theme] 'Underdocks' 招牌色相 = 258°` / `BOSS 图标改色（传奇=黑金）` |
| `[Stripe]` | 地图纹路换色 | `[Stripe] 地图纹路 → 层 1，色相 258°（重挂 3 张底图）` |
| `[DoubleBoss]` | Act 分层判定 | `[DoubleBoss] 本局 act 分层判定：1=Overgrowth(Index=0) \| 2=某模组Act2(Index=1)` |
| `[ActLayout]` | 幕顺延检测 | `[ActLayout] 检测到第 4 幕已被 'X（HeartAct）' 占用 ⇒ 本模组自动顺延为第 5/6 幕` |
| `[N10DoubleBoss]` | N10 双 Boss 修正 | `[N10DoubleBoss] …：清掉 N 个被误加的第二个 boss（act5 的保留不动）` |
| `[Gauntlet]` | 合成节点接手 | `[Gauntlet] 建图前检查: act=… HasSecondBoss=…` / `注入结果 = True` |
| `[SynthHearth]` | 合成火堆注入 | `[SynthHearth] act3：N10 已接管双 boss，本 mod 不注入火堆` |
| `[Blueprint]` | 构筑窗口检查 | `[Blueprint] 第 N 层已构筑过，跳过` |
| `[MapGuard]` | 卡死点击拦截 | `[MapGuard] 忽略对「当前所在坐标」的点击 (3,1) —— 不投票` |
| `[MapPathsFix]` | 重复键修复 | `[MapPathsFix] 已清空 NMapScreen._paths（避免 DrawPaths 重复键崩溃）` |
| `[RunProgress]` | 敌人归属判定 | `[RunProgress] 'X' 有 3 个候选 act：Glory(默认) / … ⇒ 取 '…'` |
| `[ModCompat]` | 兼容性报告 | `[ModCompat] 关键 patch 点上的其它 mod：…` |
| `[BossInventory]` | BOSS 清点 | `[BossInventory] 当前层=… BossEncounter=… SecondBoss=…` |
| `[Settings]` / `[Slider]` | 设置页注入 | `Settings injection: slider row 'MO_ExtraSpeedMultiplierRow' inserted at index 6` |
| `[ConfigSync]` | 联机同步状态 | 广播 / ack / 超时 / 拒绝开局的每一步 |
| `[PatchScope]` | Patch 隔离 | `Patch class X failed (skipped)` |
| `[恐惧]` | 恐惧模式领域叠加 | `[恐惧] act4（精英层） 这一场：领域 = X + Y（共 2 份，其中 1 份走订阅派发）` |

### 完整证据链示例

同一场战斗可通过日志完整复现决策过程：

```text
[ActDepth]      收敛: 深度 8 rooms → 战斗房 15 ≥ 目标 12（逐格 0 轮）
[Act4] 地图校正: 目标精英(名单)=12 | 地图战斗房=14 | 富余战斗位→火堆=2 | 最终：战斗房=12
[Act4] 精英落位: 12 个战斗房 ← 名单 12 个 | 由下往上 = BYGONE_EFFIGY_ELITE → … → SOUL_NEXUS_ELITE
[Act4] 战斗房 (3,5) → 指定精英 'PHROG_PARASITE_ELITE'
[背景折返] 'PHROG_PARASITE_ELITE'：parentAct Act4Model → 'Overgrowth'（自带背景=False…）
[Act4] 本场来源 = 'PHROG_PARASITE_ELITE' → act 层 1 / 'Overgrowth'（旅行色 28231D / 招牌色相 38°）
[Act4] 地图染色 ← 'PHROG_PARASITE_ELITE' 属于 Overgrowth（层 1）色相 38°
[Stripe] 地图纹路 → 层 1，色相 38°（重挂 3 张底图）
```

⇒ 仅凭日志即可回答："这一场是谁决定的、为什么是他、背景 / 配色为什么是这个、地图是否按预期染色"。

### 日志实战救场案例

1. **"背景慢一场"**：日志显示"取资产"早于"写入本场来源" ⇒ 定位到"背景资产有**两个调用点**，
   预载比房间建立更早"，而非算法问题。
2. **自递归崩溃**：日志 9.3 MB、42,629 行重复 ⇒ 30 秒定位为"**聚合 Act 把自己选成了来源幕**"，
   无需读崩溃堆栈。
3. **"打完 BOSS 直接进建筑师"**：全库扫描 `SetLocalPlayerReady` **唯一调用点** + 日志数字差
   （房间类型改写 96 次 vs 收尾拦截 3 次）⇒ 定位"名单漂移"。
4. **"神话火堆消失"**：`[Act5LinearMap]` 与 `[Act5]` 两处数字不符 ⇒ 直接怀疑时序（建图早于名单定稿）。
5. **模组 Act 变体无双 Boss**：`[DoubleBoss]` 打出每个 Act 层号 ⇒ 一眼看出"模组 Act 未判出"，
   定位"按类型写死的映射表"。

---

## 🛠️ 工程卖点总结

- **稳健 Patch**：73 处 `[HarmonyPatch]` 声明（76 个 Prefix/Postfix），全部逐类隔离 + 目标存在性校验脚本。
- **确定性优先**：双 Boss 抽样用稳定散列，名单仅依赖同步数据（Seed + 战绩），多人两端计算一致，
  不引入新随机源。
- **兼容优先**：层号 / 归属全按数据判定，遇占用自动顺延；与第三方背景钩子**合作而非覆盖**。
- **可验证优先**：每个功能均有对应日志标签，用户可自行验证。
- **零素材依赖**：所有视觉效果均为程序化生成。
- **工具链自研**：连 `.pck` 打包器均为自研，摆脱 Godot 编辑器依赖。

---

## ⚠️ 与上游的差异：本分支移除 / 替换的功能

> 这些是移植过程中**经与原作者沟通后**一并精简/替换的部分（避免维护两份重复实现）；
> 代码里已删除，仅剩 Godot `.uid` 残留。**不是**现有功能，请勿据此判断缺失。

| 项 | 处理 |
|---|---|
| 地图长度 / 房间密度调节 | 移除（`MapLengthPatch`、`MapDensityScalingPatch`、`SkipPruningForLongMapsPatch`） |
| 敌人移除列表 | 移除（`RemovalListPopup`） |
| 难度预设（一键档位） | 移除，仅保留 X/Y 系数 + 各层开关 |
| Desync 诊断 Patch | 移除（`DesyncDiagnosticPatch`） |
| 第 5 幕的早期实现 | 由本分支的 `Act5/*`（自研节点 + 直线地图 + 双档连战）**替换** |
| 早期"地图边缘雾气"叠加层 | 删除（按需求停用后整文件清理：`Act5/ActMapOverlay.cs`） |
| `AvoidAdjacentEncounterDuplicate` / `EncounterDeduplicator` | 删除（新"确定名单 + 坐标落位"机制已不可能重复） |

---

## 📦 安装

### 依赖

- Slay the Spire 2 **v0.114.0**（本模组的 patch 面按 0.114 重写过；更早版本不再受支持）
- [BaseLib](https://github.com/Alchyr/BaseLib-StS2) **3.4.8**（必须，且需与游戏版本匹配）

### 步骤

1. 下载 `TooMuchDifficulty.dll` / `.pdb` / `.pck` / `.json`；
2. 一起放入 `<游戏目录>\mods\TooMuchDifficulty\`；
3. 启动游戏并在 Mod 列表启用。

日志位于 `%APPDATA%\SlayTheSpire2\logs\godot.log`。

---

## 🔧 构建（离线 · 自包含）

```powershell
# 1) 依赖（本仓库不含，需自备）
#    <仓库根>\_refs\game\      ← 游戏 data_sts2_windows_x86_64 下的 sts2.dll / 0Harmony.dll /
#                                 GodotSharp.dll / MonoMod.*.dll / sts2.*.json
#    <仓库根>\_refs\baselib\   ← BaseLib.dll
#    <仓库根>\_refs\nuget-feed\ ← Godot 4.5.1 的 4 个 nupkg
# 2) 编译
dotnet build --no-incremental          # 产物 → .\dist\（TooMuchDifficulty.dll / .pdb）
# 3) 打包 .pck（本地化等资源；免装 Godot）
dotnet run --project tools\MakePck -- .\dist\TooMuchDifficulty.pck TooMuchDifficulty .\TooMuchDifficulty (Get-ChildItem .\TooMuchDifficulty\localization -Recurse -Filter *.json | % FullName)
```

> 与上游构建的差异见 [`README-移植与构建.md`](README-移植与构建.md)。

---

## ⚙️ 配置项一览

| 分区 | 内容 |
|---|---|
| General | 总开关、日志调试（排障时打开） |
| Difficulty | 全局 HP / 伤害倍率系数 X/Y |
| ExtraScalingPerAct | 各层额外强化开关（第 4/5 幕默认开） |
| ActComposition | 各层双 boss、双 boss 间是否插火堆 / 商店、第 5 幕档位 |
| Act4_EncWeights / EventWeights / BossWeights | 第 4 幕池子权重混合 |
| Act5Map | 第 5 幕是否使用自定义直线地图 |
| Dread | 恐惧模式：本模组的幕是否叠加 BOSS 领域（默认开） |
| Compat | 第 4 幕被占用时自动顺延；自带背景的敌人是否强制按来源幕覆盖 |
| BehaviorToggles / Speed | 行为开关、额外加速 |

> **默认值口径**：2026-11-30 起，代码默认值对齐旧版「还不够难」实际在用的那一套
> （`Y=0.5 / X=0.25`、1~4 层双 BOSS 全开、加速 1.2×、精英池 0.3/0.3/0.3），
> 也就是作者总结的"目前最平衡的设置"。旧 id 的 `NotEnoughDifficulty.cfg` 会在首次启动时
> **自动迁移**成新 id 的配置（`DebugLogging` 除外，统一关掉）。

---

## ⚠️ 已知限制

- 本分支使用 `_refs\` 本地引用 + 离线 NuGet Feed 构建，合入上游前可能需切换引用方式。
- 部分修复**仅对新建地图生效**（旧存档已生成的幕不会补全，如第 5 幕火堆数量）。
- 英文 README（`docs/README.en.md`）是本分支中文 README 的译文；**上游**的英文 README 内容更旧。
- 多人模式**无协议层向后兼容**，升级需所有玩家同步。
- 极端多 Mod 组合下，其他模组仍可能在读档链丢数据（本 Mod 已加防御兜底避免硬崩）。
- 早期"地图边缘雾气"叠加层已**整文件删除**（`Act5/ActMapOverlay.cs`）：当前不会有雾气；
  想要"脉络流动"特效的话需要重新实现。
- **恐惧模式的顶栏图标只显示一份领域**：原版 `NTopBarBossIcon` 只读 `RunState.Dominion`，
  所以第 4 幕显示顶端 BOSS、第 5 幕考验档显示最终 BOSS；同时生效的另外几份只在日志里能看到。
- **第 5 幕极限档场数很多时地图会变长**（行数 = 链位数 + 2，蛇形布局按栏位/缩放消化）。
  布局缩放下限 0.4；到下限仍挤时会略微重叠并在日志里说明。
- 恐惧模式适配**未跑过多人双端**（领域由种子 + BOSS 名单决定，理论上两端一致）；
  设置里 `Act5Difficulty` 的**中文选项文字**来自 BaseLib 的本地化 key 规则，若显示成 `Trial / Extreme`
  说明 key 没命中，属可见性问题、不影响功能。

---

## 📝 版本历史

| 版本 / 提交 | 主要变化 |
|---|---|
| `2026-11-30 恐惧模式适配 + 默认值对齐旧版` | **恐惧模式（Dread）适配**：第 4 幕所有战斗房吃本层 BOSS 领域（开双 BOSS 则两份同时生效）；第 5 幕考验档每个房间同时吃 3 个 BOSS 的领域；极限档每个 BOSS 房只吃自己那份。实现走 `ModHelper.SubscribeFor*StateHooks` 多领域派发 + `CreateRoom` 接缝 + 跳过 `RemoveDominionIfRoomIsBoss`，并新增设置开关 `Dread_BossInfluence`。**默认值对齐旧版**「还不够难」实际配置（Y=0.5 / X=0.25、1~4 层双 BOSS 开、加速 1.2×、精英池 0.3/0.3/0.3、来源幕背景覆盖开），并把旧 id 的 cfg 做**一次性自动迁移**。同时修好 `.sln`、设置页标题（英文 `mod_title` 仍写着 Not Enough Difficulty）与本地化里过期的默认值说明。**同日追加**：`Act5Difficulty` 从 0/1 滑块改成**下拉框**（「考验（3BOSS 连战）」/「极限（挑战全 BOSS·无上限）」+ 规则说明）；**极限档取消场数上限**（没打过的 BOSS 全部排入，地图行数随场数加长、蛇形自动加栏）；恐惧模式开关补上逐条规则说明 |
| `beta-0.111-port` | 移植到 beta v0.111.0 + BaseLib 3.4.7；**第 4 幕重制**为"确定名单 + 坐标落位"；**第 5 幕重制**（自研节点类 / 直线地图 / 传奇·神话双档 / 火堆 = 场数 − 1 / 仅最终 BOSS 收尾）；**战斗背景按来源幕**（改写 `parentAct`，兼容第三方）；**地图纹路按来源幕换色**（美术统计招牌色相）；**多模组共存**（层号数据判定、第 4 幕被占自动顺延 5/6、双 boss 支持模组 Act 变体）；并修掉移植过程中的 11 类实机问题 |
| `d914963` | **修复：双 boss 之间的合成火堆"点不动"** —— 合成节点建在**网格外**（虚拟行 = boss 行 + 50），原版 `RecalculateTravelability` 只沿网格推导，永远算不到它们，于是节点停在 `Untravelable`、点击被 `NMapPoint.OnRelease` 的 `IsTravelable` 挡掉。改为在"玩家正站在第一个 BOSS 节点、且合成序列还没走完"时**自行把节点置为 `Travelable`**，其余情况明确置回 `Untravelable` |
| `183f3d0` | **修复：合成火堆 / 第二个 BOSS 的进房转场动画（画圈 + 渐黑）** —— 之前把 `NMapScreen.TravelToMapCoord` **整个接管**（`return false` + 自己调 `EnterMapPointInternal`），而原版转场演出**全长在那个方法里**（`MapSplitVoteAnimation` 画圈 → 选中特效 + `wipe_map` 音效 → `RunManager.FadeOut` 渐黑 → 沿 `_paths` 逐点点亮 → 进房 → `FadeIn`），于是转场被一起删掉。改为**放行原版**，把接管点下移到确实必须改写的 `RunManager.EnterMapCoord`（原版那里是 `State.Map.GetPoint(coord).PointType`，网格外坐标解析为 `null`） |
| `de8d11a` | **工程文档**：踩坑指南新增 §3.22（"接管一个方法之前，先看它里面还包着多少**演出**"）与 **第 13 章 皮肤 Mod**（资源覆盖 / 运行时换装 / 改原版三条路线对比、pck 结构、`skin.json` 完整 schema、动画名契约与四份骨架实测对照、三个真实故障、取证工具链、修复范式与检查清单） |
| `7d37378` | **修复：装了 Ascension100 之后"双BOSS中间火堆没有了"** —— 那个模组为"进阶 11 地图火焰特效"挂了 `NMapScreen.SetMap` 的**纯视觉** patch（延迟一帧给地图点挂火焰），却触发了本模组 ModCompat 里"有人也改这个方法 ⇒ 整套放权"：`SetMap` postfix 首行 `return` ⇒ **合成火堆的视觉/连通注入整块被跳过**（双 boss 仍在，因为 `RunManager.GenerateMap` 前缀那条补救路径没有放权判定）。改为**按接缝区分「共存 / 放权」**：只做加法的接缝列 owner 后**继续执行**，放权日志升级为 `Warn`（每目标只报一次）且关键功能成功路径补 `Info`。同一轮**叫醒三处静默失效**：① 按层双 boss 开关与 N10 钉回第 3 层（`GenerateRooms` 放权改共存，并把"无差别清空别人的第二 boss"收窄为只清基础游戏误加在**最后一幕**的那个）；② `CombatManager.AfterCreatureAdded` 的 `Ambiguous match`（重载未给参数类型 ⇒ 整个 patch 类**每次启动都被跳过**）；③ act5 纹路金光/血光流动 + 每次爬楼换卷云样式、act4 图标黄→淡紫这三处**零调用点的孤儿方法**（着色器另加编译自检，不通过就不挂材质）。指南同步新增 §8.6（放权 vs 共存）/ §3.23（重载陷阱）/ §0.5（学会拆分） |
| `ca96d86` | **兜底拦截：没进火堆也能进第二个 BOSS**（打完双 BOSS 不会被卡住）—— 原版 `NMapScreen.RecalculateTravelability` 的双 BOSS 特判**只认"当前坐标 == 第一个 BOSS"**（命中就 `_secondBossPointNode.State = Travelable` 然后 **`return`**），于是有两个洞：① 跳过火堆直连时，一旦地图/连线/顺序有偏差（别的 mod 改地图、注入失败、读档重建）第二个 BOSS 就停在 `Untravelable` ⇒ 进不去；② **进了火堆再出来**时"最后一个已访问坐标"是火堆的**网格外虚拟坐标**，特判不成立，只能落到为网格内节点设计的 `MapTravel.GetTravelablePointsFrom(火堆点)`，不保证有结果 ⇒ 同样点不到。改为**三层兜底（只加不删）**：`IsBetweenBosses` 判定"序列进行中"（当前坐标 = 第一个 BOSS 或任一合成节点）→ 每次可通行性重算后 / 每次地图 `Open` 后把第二个 BOSS 显式置为 `Travelable` → 再在 `NMapPoint.OnRelease` 前缀里做**点击瞬间的硬拦截**（该方法 IL 第一行就是 `if (!IsTravelable) return;`） |
| `f8bce3f` | **修复：第四层双 BOSS 的火堆"进入即卡死"** + **难度强化被 /100 吃掉（血量几乎没涨）** —— ① `RunManager.EnterMapPointInternal` 会**把 actFloor 写进 run state**（IL 实证：`IL_006F ldfld actFloor → IL_0074 callvirt RunState::set_ActFloor`），而合成房间拿到的是**网格外虚拟行** `coord.row + 1`（实测 64~68）⇒ 进一次火堆 `ActFloor` 就被污染（它同时是难度公式与其它按层逻辑的输入），改为与原版同口径的"第二 BOSS 节点行号 + 1"；② `SpeedMultiplierController` 旧实现**每帧无条件**抢 `Engine.TimeScale`，与做 hit-stop 的 mod（实测 HitStop，日志里成片 `[HitStop] 检测到 TimeScale 被修改为 1.4，强制恢复为 0`）拉锯 —— 一旦 0 留在引擎里，`Tween`/`SceneTreeTimer`/`AnimationPlayer`（进房演出全靠它们）全部停摆 ⇒ 画面停住 = "卡死"，改为"**别人定帧时一律不抢** + 定帧持续超 3 秒才兜底拉回"；③ 难度公式与配置文案**差 100 倍**（文案：第 10 层 → 10×0.1×Y = **+100%**；代码 `1 + ActFloor×0.1×Y/100` ⇒ 只有 **+1%**，Y=1 时肉眼无感），去掉 /100 并 clamp 到 100 倍防呆 |
| `e3ce085` | **修复：第五幕（本模组最终幕）重新出现已经打过的 BOSS** —— 取证（同一局，跨日志）：该局 `Final act list (6): EXORDIUM#1 → HIVE#2 → **GLORY#3** → THE_ENDING#4 → 本模组ACT4#5 → 本模组ACT5#6`；第 3 幕 GLORY 的 BOSS = `DOORMAKER_BOSS`（已击败），而第 6 幕的最终 BOSS **又是 DOORMAKER_BOSS**。根因："考验"档的 `_finale = Act3FinalBoss(state)` = **第 3 层当前分配的那个 boss**（玩家在第 3 幕已亲手打过）⇒ 必然重复；极限档早就是"从没打过的第 3 层池里抽"，考验档漏了这条判据。修法：① 考验档最终 BOSS 改为**优先从"第 3 层没打过"的池里抽**，全部打过才退回 `Act3FinalBoss`；② `Unvisited` 的兜底不再"回退成该层全池随机"（那等于把打过的 boss 再抽一遍），改为**跨层"全局没打过"**兜底；③ 新增"本幕已选"集合（整幕模组会把同一个 boss 注册进多层池，只按层去重不够）；④ 极限档编排循环加**硬步数上限**（旧写法靠 `anyLeft` 的 break 收工，一旦内部出现"跳过已选过的" continue 分支就可能永远转下去 ⇒ 卡死主线程） |
| `5c6e283` | **修复：第二个 BOSS 打的其实是第一个 BOSS**（双 BOSS 第二场重复）—— 日志实证（同一局、同一会话、无读档）：act4 先打赢 `KNOWLEDGE_DEMON_BOSS` → 进合成火堆（坐标 (53,63)）→ 点第二个 BOSS 节点 (3,13) → `Creating NCombatRoom … encounter=KNOWLEDGE_DEMON_BOSS` **还是同一个**。根因：原版 `CreateRoom` 的取怪是 `model as EncounterModel ?? Act.PullNextEncounter(roomType)`，而 `PullNextEncounter(Boss)` 返回 `RoomSet.NextBossEncounter`（**整幕固定那一个** = 第一个 BOSS）；原版自己的双 BOSS 之所以正确，是因为它走"打完第一个 BOSS → 奖励界面继续"那条路，**把 `SecondBossEncounter` 显式当 model 传进 CreateRoom**，而本模组在两个 BOSS 之间插了火堆 ⇒ 玩家是**点地图节点**过去的。修法：① 新增 `SecondBossEncounterPatch`（`ActModel.PullNextEncounter` 前缀：正要进入的坐标 == 本层第二 BOSS 坐标 ⇒ 直接返回该层的 `SecondBossEncounter`，**只改内容、不碰流程**）；② `RunManager.EnterMapCoord` 前缀登记"正在进入的坐标"；③ 建图前加**不变量兜底**：发现"第二 boss == 首个 boss"就自动从该层池换一个（并 Warn） |
| `1336e73` | **修复：第四层「问号里藏的小怪」用错背景（默认荣耀）** + **强化生效情况改为可见日志** —— ① 背景折返的判据原本是"**只对精英**生效"（早前为救"本幕 BOSS 场景被顶掉"而收窄），副作用是把**普通小怪**全放过去，`parentAct` 仍是本幕 ⇒ 用本幕默认资产（荣耀背景）。用户实测：*"四层遭遇问号，问号藏小怪的背景不是属于其所属楼层的背景，而是默认的荣耀背景"*（存档实证该场是 `EVENT.…DOODLE_CASTLE` → `…DOODLE_WARRIORS_NORMAL/monster`）。改为 `IsSourceActFight()`：**除 BOSS 房以外的战斗都按来源幕**（小怪/精英一视同仁；BOSS 房保留本幕场景这条红线不变；act5 的"伪装 BOSS"是 Monster 房，本来就该用它自己那一幕的场景/BGM）。② 难度链路原本是静默的（玩家只能靠看怪的血量猜），现在新 run 打一行 `[难度] 本局强化开关: act1=… act4(本模组第1幕)=… 血量系数Y=…`；每场战斗按 (act, ActFloor) 去重打 `[难度] 血量强化已应用：… ⇒ 血量 ×1.60` 或 `[难度] 本场**不缩放**血量：…（强化开关=**关**）` ⇒ 一眼区分"开关没开（含设置界面没保存）"与"开关开了却没生效" |
| `ab73743` | **修复：双 BOSS 火堆「又消失」**（用户原话：*"双BOSS的火堆又消失了"* —— 实测发生在**第 1 层**）—— 日志三处同款异常：`InvalidOperationException: Map point child with coord MapCoord (53, 67) is not in the map point dictionary!`，栈是 `NMapScreen.DrawPaths_Patch1` ← `NMapScreen.SetMap_Patch5` ← **`STS2_Things.Map.NCrossroadLayer.<OnChanged>`**；而同局 `[SynthHearth]` 两次报"已在第 1 层注入 1 个合成节点（RestSite，坐标 (53,67)）"⇒ **注入成功，是第二次 `SetMap` 把它废掉的**。根因：新装的整幕模组 `STS2_Things` 的"十字路口层"会在同一幕里再调一次 `SetMap` 重建地图；原版重建时把 `_mapPointDictionary` 换成新地图的点，而 `_points` 容器里**还留着**我们上一轮挂的合成节点 ⇒ 原版 `DrawPaths` 遍历子节点查字典失败抛异常 ⇒ **整次 `SetMap` 中断** ⇒ 火堆与"第一个 BOSS → 火堆 → 第二个 BOSS"的连线都画不出来。修法（只碰火堆自己的记账）：① 新增 `ConditionalWeakTable<NMapScreen, List<InjectedNode>>` 记账 + `CleanupInjected`，在 `SetMap` **前缀**（`Priority.First`）里先摘掉上一轮的视觉节点、只删属于自己的字典项、清掉相关 `_paths`，postfix 再重新注入（清 → 原版重建 → 重新注入，成对）；② 串链改为"同一张 `ActMap` 实例只串一次"，消除"幽灵合成点"。验证：build **0 错 0 警**（离线 `_refs` 重建：游戏本体引用 + 工坊 BaseLib + 本机缓存 4 个 Godot 4.5.1 包）；干净 worktree 复现 HEAD 产物与装机 dll **尺寸逐字节一致**（259,072 B）；装机 dll 262,144 B 与 `dist` 哈希一致；旧版三件套备份在 `杀戮尖塔2mod开发\_backup\NED-before-hearth-cleanup-20261012-2234\`。⚠️ **实机未验证**（需重启游戏：第 1 层地图两个 BOSS 之间应有火堆，且日志不再出现 `is not in the map point dictionary`） |
| `576b557` | **修复（第二版）：双 BOSS 火堆「又消失」** —— 第一版 `ab73743` **没修好**（10-14 日志实证：同一异常依旧，且装机 dll 与我的构建哈希一致 ⇒ 跑的确实是新版）。关键认识：原版 `DrawPaths` 是"遍历某个点的**数据子节点** → 用子节点坐标去 `_mapPointDictionary` 查视觉节点"，而我们留下的东西有**两份**（`_points` 容器里的视觉节点 + `ActMap` 数据链上的合成 `MapPoint`），第一版只撤第一份 ⇒ 数据子节点还在、字典项却被删掉 ⇒ **异常反而必现**。第二版让 `CleanupInjected` 整批撤：① 视觉节点 ② 只属于我们的字典项 ③ 相关 `_paths` ④ **数据链**（`MapPoint.RemoveChildPoint` 逐条摘掉我们加过的 父→子，撤完才从 `ChainedMaps` 移除，注入侧据此决定是否重新串链）；真的撤掉东西时打 **Info** 级日志 `[SynthHearth] SetMap 前撤销上一轮合成内容：视觉 N / 字典 N / 连线 N / 数据链 N` 便于实机核对。验证：build **0 错 0 警**；API 事实取自游戏程序集自身（`tools/DumpApi` 转储：`MapPoint : System.Object`，`AddChildPoint` / `RemoveChildPoint` / `Children` 均公开）；**仓库外真行为探针用游戏真实 `MapPoint` 跑 12/12 PASS**，并实测确认 `Children` 是**引用相等**（同坐标不同实例不匹配）⇒ 撤链必须用注入时记账的**同一批实例**（实现正是如此）。⚠️ **实机仍未验证**（重启后第 1 层地图应有火堆，日志应出现那条 Info 撤销行） |
| `d0273bf` | **诊断加固：火堆"跳过原因"默认可见 + "地图缺第二 BOSS 点"哨兵**（用户新反馈：*同进程**连开第二把**时第 1 层火堆**完全看不到**，退出重进即恢复，且地图上没有上一局的残留*）—— 10-14 20:30 的同进程 4 局日志显示：每局第 1 层都打了"已在第 1 层注入 1 个合成节点"，且 **0 次查表异常** ⇒ **不是"没注入"**；最可能是"注入之后地图又被换掉/重建，而重建后的地图没有第二个 BOSS 点"导致那一轮被跳过（跳过原因以前是 DebugLog，默认看不见 ⇒ 定位不到）。因此本轮**只加可观测性、不改行为**：① `InjectVisuals` 的 4 条跳过原因（层号认不出 / act3 被 N10 接管 / act5 连战幕 / **地图没有第二个 BOSS 点**）从 DebugLog 抬到 **Info**，最后一条附带 `act.HasSecondBoss` 与 `secondEncounter` 做对照；② 注入成功后追加一条 Info 核对行（容器子节点数 / 节点在树里是否可见 / 屏幕是否可见 / 屏幕实例 id）⇒ 用于区分"没挂上容器"与"挂到了不可见的界面实例"；③ `NMapScreenSetMapPostfix` 新增哨兵：act 上**有**第二个 BOSS 但传入的地图**没有**第二个 BOSS 点时打 **Warn**（= 地图被别的 mod 重建并丢了第二 BOSS 的直接证据）。验证：build **0 错 0 警**；装机 dll 264,704 B 与 `dist` 哈希一致；旧版备份 `杀戮尖塔2mod开发\_backup\NED-before-hearth-diag-20261015-0009\` |
| `ff28d61` | **修复：强化对「所有幕」生效（新增总开关，默认开）+ 幕音乐 bank 缺失不再弄哑整局音乐** —— 用户两次反馈"层数增加没有提升血量与攻击""第4第5层我基本全是原版血量与攻击"。日志（10-14 20:30，同进程 4 局）实证：① 本模组的幕**其实一直在强化**（`[难度] 血量强化已应用：act=5（配置槽位 4）ActFloor=2 ⇒ ×1.20` → ×1.30 → ×1.50 → ×2.10 → ×2.40 → ×2.50；act=6 槽位 5 同样到 ×2.30）；② **第 4 幕整层被跳过**：`[难度] 本场**不缩放**血量：act=4（配置槽位 -1，强化开关=**关**）` —— 玩家的第 4 幕是**别的模组的幕**（THE_ENDING / Act4Heart），`ActLayout.ConfigLayerOf` 认不出它返回 -1，旧逻辑"认不出 ⇒ 不强化"⇒ 前四幕毫无压力；③ 逐层开关默认"1~3 层关、4~5 层开"与"层数越高越难"的期待冲突。修法：新增总开关 `ExtraScaling_All`（默认 **true**，`[ConfigSection("Difficulty")]`）—— 打开时**任何一幕都强化**（不要求认得这个 act），关掉才回落到逐层开关；判定收敛到唯一入口 `RunProgress.IsScalingActiveFor(configLayer)`；攻击侧补可见日志 `[难度] 攻击强化已应用：… ⇒ 攻击 ×1.xx`（此前只有血量有日志，玩家无法判断攻击是否生效）。**用新增项而不是改旧默认值**：旧默认值已写进玩家现有 cfg，改默认值对老配置无效（新增项会在读取时补默认 true）。音乐侧：日志原文 `music bank not found: res://banks/desktop/Act4Heart/Act4Heart.bank` ×3 → `[ERROR] Act music bank failed to load after 3 attempts; music will not follow combat state.` ⇒ **Act4Heart 的 bank 不在它包里**，原版放弃后把"音乐跟随"整局关掉 ⇒ 第 4、5 幕一起没音乐（一个根因、两个现象）。修法：新增 `ActBankMissingFallbackPatch`（前缀 patch private `NRunMusicController.LoadActBank(bankPath, verifyEvent)`）：`Godot.FileAccess.FileExists` 判定，缺失就换成一对**确定存在**的基础幕 (bank ↔ 配套 event)（来源 `RunProgress.GetRepresentativeAct(1..3)` 的 `MusicBankPaths`/`BgMusicOptions` 下标配对，与原版 `ResolveMusic` 口径一致；**不写死任何路径**）⇒ 音乐继续跟随（音色变成基础幕那首；Act4Heart 的真曲子仍需那个模组自己把 bank 打进包）。验证：build **0 错 0 警**；`LoadActBank(String bankPath, String verifyEvent)` 的名字与签名取自游戏程序集转储；装机 dll 266,752 B 与 `dist` 哈希一致；备份 `_backup\NED-before-scaling-music-20261016-1717\`。⚠️ 实机未验证（需重启） |
| `1bd9a89` + `f71d86b` | **纠正（回退我上一版的自作聪明）：删掉「全部启用（所有层）」总开关 + 逐层开关回到"玩家自己设的口径"** —— ① 我上一版新增的总开关默认 `true`，**盖掉了玩家早已设好的逐层配置**（用户原话：*"我之前做过设置的，可以单独每层配置，你加一个全部启用是什么意思?"*）⇒ 第 1 幕也按层数强化（*"一层就非常难打了"*）；② 我随后又改成"认不出的幕按真实层号取开关"，结果把玩家的 `Act4_ExtraScaling` 套到了**别的模组占用的第 4 幕**（`THE_ENDING`）上（用户原话：*"模组的第4幕不给强化，4幕5幕单独特指我们的模组"*）。**最终口径**（已写进代码注释防回退）：`act1/2/3` = 基础三幕；**`act4/act5` = 特指本模组自己的两幕**（被别的模组挤到第 5/6 幕也算 —— 用 `ActLayout.ConfigLayerOf` 的配置槽位，而不是绝对层号）；**认不出的幕（别的模组的整幕）一律不强化**。同时清掉了玩家 cfg 里那行 `ExtraScaling_All` 残留（cfg 已随备份存档）。验证：build **0 错 0 警**；`grep ExtraScaling_All` 结果为 0；装机 266,240 B 与 `dist` 哈希一致；备份 `_backup\NED-before-remove-allswitch-20261016-1744\`（含玩家 cfg 副本）与 `_backup\NED-before-slot-only-20261016-1745\` |
| `333402a` | **三个现场问题：越玩越卡 / 精英试炼重复已打精英 / 本模组幕没音乐** —— ① **越玩越卡**：日志实证 `[Act4] 主导来源层 = act2（未打精英分布 …）` 一次刷几百行 ⇒ `RunProgress.GetDominantEliteSourceAct` 被 `Act4Model` 的 act 属性（地图底图/篝火背景/BGM/环境音）**每帧**读到，而它每次都要 `GetUnvisitedElites` 扫**全量历史** ⇒ 越玩越慢。修：按 (act, TotalFloor) 缓存、换幕/走新房间才重算，新局清缓存（`InvalidateDominantCache`）。② **精英试炼重复**：`Act4ElitePlan.Roster()` 原本写死"全部基础精英（12），与打没打过无关" ⇒ 第 1~3 幕打过的精英在 act4 再来一遍。修：只取**本局没打过**的精英（未打集合 ∩ `GetAllBaseElites` 固定顺序，确定性），全打过才退回全名单 + Warn；目标房数（`TargetCount`）跟着名单变短，避免"多余房间退回原版随机抽取"。③ **音乐**：上一版 `ff28d61` 的"换 bank 兜底"实测无效（只换 bank 没换曲子；换上去的基础幕 bank 又被引擎拒 3 次）⇒ **删除换 bank**，改为"不让失败状态活到下一幕"：原版加载失败会置私有字段 `_failedTrack` 并**整局**停止跟随战斗状态，改为每次建图（换幕）时清掉它（`ActMusicRecovery.ClearFailedTrack` 挂在 `NMapScreen.SetMap` 后缀），下一幕重新尝试自己的 bank ⇒ 本模组 act4/act5 音乐恢复（那一幕 bank 真缺时仍无声）。验证：build **0 错 0 警**；`NRunMusicController.Instance` / `_failedTrack` 的名字取自游戏程序集转储；装机 266,752 B 与 `dist` 哈希一致；备份 `_backup\NED-before-lag-elite-music-20261019-2012\`。⚠️ 实机未验证 |
| `6c0019c` | **修复（用户指定口径）：难度倍率改用「全局累计层数」TotalFloor** —— 用户发现：*"ACT 精英与 BOSS 试炼是从已经启用的难度增加楼层那里开始计数……我在 ACT 精英开幕的时候是原版 boss，这个时候的难度计数是我爬了 0 层，是自己计数而不是直接读全局爬层数"*。根因：`GetHpMultiplier` / `GetDmgMultiplier` 读的是 `RunState.ActFloor`（**本幕内**楼层，每幕从 1 重数）⇒ 本模组 act4/act5 的试炼开幕永远是"第 0~1 层"= 原版强度。修法（用户从三个选项里选"直读全局总层数"）：改用 `RunState.TotalFloor`（`Int32` public，API 转储确认）⇒ 强度跨幕连续、只增不减；日志同时打印 `总层数=…（幕内 …）`，启动行与配置文档同步新公式。**数值后果**（Y=X=1、每幕约 17 层）：act1 第 10 层 ≈ ×2.0/×1.5；act2 开幕（总 18）≈ ×2.8/×1.9；act3 开幕（总 35）≈ ×4.5/×2.75；**act4 开幕（总 51）≈ ×6.1/×3.6**；act6 开幕（总 ~68）≈ ×7.8/×4.4 —— 太硬就把 `HpScaleFactor`/`DmgScaleFactor` 调到 0.2~0.3（act4 开幕 ≈ ×2.0~2.5）或关掉对应层开关。验证：build **0 错 0 警**；装机 266,752 B 与 `dist` 哈希一致；备份 `_backup\NED-before-globalfloor-20261019-2029\`。⚠️ 实机未验证（重启后看日志 `总层数=51（幕内 2）` 即符合预期） |
| `v1.0.2` | **适配游戏 v0.113.1 改版**（用户报：*"双BOSS中间的火堆/商店不见了"*、*"第5层前2个图标全部变成了小怪房间，自注入失效"*）—— 两个现象同一个根因：v0.113.1 把 `NMerchantRoom.HideScreen(NButton)` **删掉并入 `OnProceedButtonReleased`**，而 Harmony 是**按类**处理 patch 的 ⇒ 这一个失效目标让整个 `BossGauntletStylePatches`（14 个 hook：新 run 初始化 / 建图前赋第二 boss / `SetMap` 清理与注入 / 可通行性 / 点击闸 / 进房 / 读档 / 多人投票 / 火堆与商店收尾）**全部被跳过**：act4 双 BOSS 之间不注入火堆与商店；act5 的伪装 BOSS 节点不替换，原版照着 `PointType.Monster` 就画成了普通小怪房。修法：① 商店收尾改挂 `OnProceedButtonReleased`，并用 `MerchantFtueCheck()` 区分"教程弹窗拦下、人还没离开商店"（否则会白推进一间合成房）；② **把 14 个 hook 按职责拆成 4 个 `[HarmonyPatch]` 类**（`BossGauntletRunPatches` / `BossGauntletMapScreenPatches` / `BossGauntletTravelPatches` / `SyntheticRoomExitPatches`），今后单点失效只废掉一个类、日志直接点名；③ `MultiplayerScalingModel` 从 `...Models.Singleton` 迁到 `...Models`（单机不触发，但联机进 act4/5 会 `ArgumentOutOfRangeException`）；④ `RunManager.ProceedFromTerminalRewardsScreen` 拆成 `void` + `Async` 两个（act5 伪装 BOSS 打完回地图走的正是 void 版）。构建侧：离线 `_refs` 升到 v0.113.1 / BaseLib 3.4.8；`tools/check-patch-targets.ps1` 改为可传参并修好"全名类型误判"，输出 `docs/patch-target-check.csv`。验证：build **0 错 0 警**；**62 个 patch 目标 0 缺失**；反射用到的私有成员（`_points` / `_mapPointDictionary` / `_paths` / `_bossPointNode` / `_secondBossPointNode` / `_startingPointNode` / `MapPoint.coord` / `NRunMusicController._failedTrack` …）逐个核对在新 dll 里仍在。另：速度控制器现在会**报出定帧的真实时长**（>500 ms 打 Warn），并把"定帧方不恢复"的兜底从 3 s 收紧到 1.5 s —— 用来量化玩家反馈的「死亡动画卡半天」；取证结论是 v0.113.1 里**只有第三方 mod** 会写 `Engine.TimeScale`（MeleeAttack 的 `HitStop`/`MurderEffect`/`AttackZoomEffect`、Watcher 的演出停帧），原版除调试命令外从不写它，本模组只在"别人把速度压到 ~0"时暂停接管。⚠️ **实机未验证**（需重启：act4 两个 BOSS 之间应有火堆/商店；act5 前两个节点应是伪装 BOSS 图标而不是小怪房） |
| `v1.0.3` | **修复：单人带 AI 队友（或任何非本模组玩家）时"无法开始游戏"** —— 用户截图报 `Mod 版本不兼容 / 主机版本：1.0.2`。日志实证：host 广播配置后等 ack 超时（`timeout waiting for ack from clients [2712313857]`，那个 id 是 `AiTeammate` 的 AI 玩家），而旧代码在超时时**直接 block 开局**并弹"对方版本太旧"。问题有两层：① 没回 ack 只代表"不参与同步"（AI 队友 / 没装本模组 / 版本不同都长这样），不代表版本旧；② 为了一个不会回话的成员让整局开不了，代价远大于收益。改为：超时只打 Warn、**照常开局**（对方保留自己的配置，不套用主机配置），等 ack 时间 3 s → 1.5 s；删掉那个会卡住 lobby 的模态弹窗（`ShowIncompatibilityPopup` 一并删除，避免死代码）。验证：build **0 错 0 警**；上一版已实机确认 `Loading NotEnoughDifficulty 1.0.2` 且 `Patch class ... failed` 为 **0**。 |
| `v1.0.6` | **修复：持有「黄金罗盘」的那一层没有双 BOSS / 火堆**（用户反馈"别人改的 ACT2 地图没有正确注入双 BOSS 与火堆商店"）—— 日志实证**不是别的模组**，而是原版遗物 `GoldenCompass`：`ModifyGeneratedMap` 在该层把地图换成 `GoldenPathActMap`（`newobj GoldenPathActMap::.ctor(IRunState)`，ctor 只有 runState 一个参数），而这个原版地图类型**没有 `hasSecondBoss`、也没覆写 `SecondBossMapPoint`**（继承 `ActMap` 默认值 ⇒ 永远 null）⇒ 双 BOSS 在数据结构上就不存在，我们的注入只能按设计跳过。修法：新增 `GoldenPathDoubleBossPatch`（postfix）——本层**确实要双 BOSS** 时把返回值换回原地图（`StandardActMap`，带第二 BOSS 点），双 BOSS 与合成火堆/商店恢复；不需要双 BOSS 的层完全不碰罗盘。代价写进 Warn 不静默：那一层失去"黄金之路"固定路线。验证：build **0 错 0 警**；**64 个 patch 目标 0 缺失 0 二义**；装机 253,440 B 与 `dist` 同哈希。⚠️ 实机未验证（重启后持罗盘进有双 BOSS 的层，应看到两个 BOSS 图标）。 |
| `v1.0.7` | **修复（换思路）：任何地图都能有第二个 BOSS 点，不再牺牲黄金罗盘** —— 1.0.6 的做法是"这一层要双 BOSS 就把罗盘的图换回标准地图"，代价是失去黄金之路，而且**对读档恢复的 `SavedActMap` 完全无效**（用户实测：进游戏后 `SetMap: map=SavedActMap secondBoss=无`，罗盘钩子这局根本没跑）。现改为**补点**：`ActMap.SecondBossMapPoint` 的 getter（基类 + `StandardActMap` + `SavedActMap` 三处，因为它是虚属性、虚调用不回基类）在该层 `act.HasSecondBoss` 且自家返回 null 时，按**原版公式**补一个虚拟点 `(列数/2, 行数+1)` 并挂到 `BossMapPoint.Children` 上。可行性由原版 IL 支撑：① 原版第二 BOSS 点本来就在网格外；② `ActMap.GetPoint(col,row)` **先比对 BossMapPoint / SecondBossMapPoint** 再查网格 ⇒ 虚拟坐标能解析、原版进房不断；③ `SerializableActMap.SecondBossPoint` 存在 ⇒ 下次存档自动带上（自愈）。**1.0.6 的 `GoldenPathDoubleBossPatch` 已删除**——罗盘效果保留，双 BOSS 照旧。验证：build 0 错 0 警；装机 253,952 B 与 `dist` 同哈希。⚠️ 实机未验证（重启后读档进去，日志应出现"这张地图（SavedActMap）没有第二个 BOSS 点…补一个虚拟点"，且第 2 层出现两个 BOSS 图标 + 中间火堆）。 |
| `v1.0.8` | **修复：双 BOSS 火堆"重启后顺序错乱 / 第二个 BOSS 能再打一遍"** —— 用户描述：首次进 act4 在火堆崩溃，重启后"直接跳到第二个 BOSS 战 → 火堆 → 再打一次第二个 BOSS → 才进 act5"。核对日志：崩溃发生在 **02:37 那份（12,927 行、结尾没有正常退出）**，即 1.0.5 之前的构建、死在 `Preloading 'RestSite Room'` 之后；1.0.5 之后各份日志都没有崩溃收尾，且最新一局出现 `RestSiteCharacter: _Ready 结束` 取证行 ⇒ 崩溃点已过去。顺序错乱的机制：合成房间序列进度是**纯内存**的（`_pendingRoomCount/_pendingStep`，重启即丢），而放行判据只看"当前站在哪"——玩家打完第二个 BOSS 从奖励界面回到地图时当前坐标仍停在合成节点/第二个 BOSS 上 ⇒ 又被提成 `Travelable` ⇒ 可再打一遍。修法：放行前查 `state.VisitedMapCoords.Contains(第二个BOSS坐标)`（原版进房前先 `AddVisitedMapCoord`，IL 实证）⇒ 打过就不再放行；并新增读档取证 Info 行（当前坐标 / 已访问数 / 是否已访问 / 内存步进），下次出现异常顺序可直接定位。验证：build 0 错 0 警；装机 254,976 B 与 `dist` 同哈希。⚠️ 实机未验证。 |
| `v1.0.11` | **修复：恐惧模式（Dread）起手进图就弹「内部错误」** —— 报错原文 `InvalidOperationException: Map point child with coord (53, 67) is not in the map point dictionary!`，栈：`NMapScreen.DrawPaths_Patch1` ← `SetMap` ← `OnMapChanged` ← `RunManager.GenerateMap` ← `EnterAct` ← `NGame.StartRun` ← `NDreadScreen.StartNewSingleplayerRun`。根因是我们自己的顺序问题：1.0.9 为了让 `ActMap.GetPoint(coord)` 能解析合成房间，把"补点"和"串进数据链"写在同一个 `EnsureDataPoints` 里，而这个方法会被 `GetPoint` 的兜底 postfix 调用 —— 也就是**地图生成阶段**就跑了，那时地图界面还一个视觉节点都没有。数据链里有了子节点、`_mapPointDictionary` 里没有对应视觉节点 ⇒ `SetMap` 内部 `DrawPaths` 遍历子节点必抛。修法：职责拆开 —— `EnsureDataPoints` **只建点表、绝不串链**；新增 `LinkChain`，只在视觉节点已登记进 `_mapPointDictionary` 之后调用，并且串之前逐个核对字典项（缺一个就整批不串，打 Warn），串上的每一条都登记进 `InjectedBatch.Links` 供下次 `SetMap` 前撤销。验证：build 0 警告 0 错误；69 个 patch 目标 0 缺失 0 二义；装机 274,944 B 与 `dist` 同哈希。⚠️ 实机未验证；极速模式按你的要求**不适配**。 |
| `v1.0.10` | **修复：进火堆后选「敲牌」确认升级时崩溃（同一个 Native 调用，第二个入口）** —— 1.0.9 让**进**火堆不崩了（实机验证：日志里 `[音乐守卫] Act4Model 篝火 · UpdateTrack(进火堆)` 打出来、房间正常进去、选项可点），但选完选项确认升级时又炸。第二份栈拿到了：`NRunMusicController.TriggerCampfireGoingOut_Patch2` ← `NRestSiteRoom.ExtinguishFireIfAble()` ← `AfterSelectingOptionAsync` ← `SmithRestSiteOption.OnSelect` ← `NDeckUpgradeSelectScreen.ConfirmSelection`，**同一个 `godot_icall_2_875`、同一种死法（0xc0000005）**。取证方式是把 `NRunMusicController` 整个类的方法-回调对应表全 dump 出来：整个类里只有**两处**调用 `_updateCampfireAmbienceCallback` —— `UpdateTrack(RoomType)`（0=开）和 `TriggerCampfireGoingOut()`（1=熄火淡出），其余七个回调（`_updateGlobalParameterCallback` / `_updateMusicCallback` / `_updateAmbienceCallback` / `_stopMusic` / `_stopAmbience` / `_updateCustomTrack` / `_updateMusicParameterCallback`）都不走这条路，而 act4 的战斗房/环境音/离开房间都正常 ⇒ 只有这一个回调是坏的。修法：把护栏拆成两个 patch 类（`ActRestSiteMusicTrackGuardPatch` / `ActRestSiteMusicGoingOutGuardPatch`，一个类失效不连带另一个），条件统一为「本模组 act4/act5 **且** 当前房间是篝火」，命中就跳过原版那一句，并打一行带 `_proxy` 状态的取证。代价：这一幕篝火没有环境音淡入/淡出（act4 缺 bank，本来也没音乐）。验证：build 0 警告 0 错误；**69 个 patch 目标 0 缺失 0 二义**；装机 274,432 B 与 `dist` 同哈希。⚠️ 实机未验证。 |
| `v1.0.9` | **修复：act4/act5 火堆进房崩溃（拿到真实崩溃栈之后定位的）** —— 之前只有"日志断掉"，没有栈，所以猜了两轮都错。这次从 **Windows 事件日志**拿到了：`.NET Runtime` 1026「进程因未处理异常终止」＋ `Application Error` 1000 异常代码 **0xc0000005（访问越界，coreclr.dll）**，栈原文：`NRunMusicController.UpdateTrack_Patch1(NRunMusicController, RoomType)` → `GodotObject.Call_Patch1` → `godot_icall_2_875` → 死。也就是说火堆房间**已经起来了**（我们的 `_Ready 结束` 取证行、`YUIEXTRA` 休息点钩子都跑完了），死的是进房最后一步 `RunManager.EnterRoomInternal` 里的音乐/环境音切换。定位依据：`UpdateTrack(RoomType)` 里只有两处 `GodotObject.Call`（IL 实证）—— 一是 `UpdateTrack("Progress", …)`（**每个房间都走**，act4 的 BOSS/精英/小怪房全正常 ⇒ 好的），二是 `if (CurrentRoom is RestSiteRoom) _proxy.Call(campfireAmbience)`（**只有火堆走**，而实测正是"只有火堆崩"）。旁证：本机 `res://banks/desktop/Act4Heart/Act4Heart.bank` 加载失败（原版日志 `Act music bank failed to load after 3 attempts`），代理拿到的篝火事件是空的。修法（最小面）：新增 `ActRestSiteMusicGuardPatch`，只在「当前幕是本模组 act4/act5 **且** 当前房间是篝火」时跳过原版这一整段，并打一行 `_proxy` 状态取证；其它幕、其它房间类型原版照跑。**不能**用 try/catch 兜 —— AV 直接杀进程，托管 try 抓不到，只能提前不调用。取舍：这一间篝火没有"篝火环境音切换"（act4 缺 bank，本来也没音乐）。同一版还顺手做了地图数据一致性：`SyntheticHearth.EnsureDataPoints` 给合成房间补**真实 `MapPoint`** 并串进 `Boss → 合成 → 第二BOSS` 链，`SyntheticPointResolvePatch` 让 `ActMap.GetPoint` 解析得到它（读档时"当前坐标"不再退回 BOSS 房）。验证：build 0 错 0 警；**68 个 patch 目标 0 缺失 0 二义**；装机 273,408 B 与 `dist` 同哈希。⚠️ 实机未验证；"为什么第一次进崩、重开后再进就正常"这条现象本版仍未解释（护栏让两种情况都不再调用那句 Call）。 |

---

## 🙏 致谢

**本体**

- **[bwnotfound](https://github.com/bwnotfound)** —— 本 Mod 的**设计与全部原始实现**；本分支是**受他委托**
  做的 beta 移植，**著作权归他**，发布 / 分发请以原仓库为准。

**扩展层与工具**

- [Alchyr](https://github.com/Alchyr) 的 [BaseLib](https://github.com/Alchyr/BaseLib-StS2) 与 [ModTemplate-StS2](https://github.com/Alchyr/ModTemplate-StS2)
- [Harmony](https://github.com/pardeike/Harmony)
- [GlitchedReme](https://github.com/GlitchedReme) 的 [中文 STS2 modding 教程](https://github.com/GlitchedReme/SlayTheSpire2ModdingTutorials)
- 创意工坊模组 **Boss Gauntlet**（v0.1.3）的作者 —— 本模组"双 BOSS 之间的合成火堆 / 商店"这一功能，早期因技术尚不成熟，**参考了他的实现思路与做法**（双 BOSS 的实现与火堆添加均受益于此）。如果原作者认为不妥，请随时联系 [@Coll-ed](https://github.com/Coll-ed)：我会**立即移除相关实现**，并改用自行重新设计的节点注入方案来补齐功能。

**兼容性互操作（本分支新增的致谢）**

- **ritzukage** 的 **ActsFromThePast** 与 **RitsuLib** —— 它的 Act / 精英 / BOSS 会被本 Mod 抽取；
  它的自绘战斗背景促使本移植改为"改写 `parentAct`、让**它自己的钩子照常生效**"
- **YUI 系列扩展**、**Act 4 Heart** 等模组 —— 用于验证"与整幕模组共存"（第 4 幕被占用时自动顺延 5/6）
- **皮肤 / 卡图 / 汉化类模组** —— 用于验证本地化与设置界面注入不打架

**工具与协作**

- **DeepSeek**（DeepSeek Harness / deepseek-flash）—— 本移植的 **AI 协作方**：代码通读与重构、
  把程序集 IL 的分析结论整理成可复用方法、实机问题排查（背景归属 / 名单漂移 / 火堆时序 / 自递归崩溃等），
  以及仓库文档（README、踩坑指南、待办与交接）的撰写与整理。
**本分支**

- [@Coll-ed](https://github.com/Coll-ed) —— beta v0.111.0 移植、第 4/5 幕重制、多模组共存改造、排查与文档。
  本分支**不新增任何第三方素材**，视觉均为程序化生成。
