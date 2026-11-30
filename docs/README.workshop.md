# 这足够难了！ / Too Much Difficulty

---

## 中文

把原版 3 层塔扩展为 **5 层塔**：第 4 层是"把所有基础精英各打一遍"的精英连战，第 5 层是传奇/神话双档的 BOSS 连战（考验＝3 场、极限＝把没打过的 BOSS 全取走）。难度按玩家实际爬塔进度线性叠加，并可按层开关；1~4 层都能开双 BOSS（中间可插火堆/商店）。自带额外游戏加速，单人、多人联机均可用，host 配置会自动同步给所有玩家。恐惧模式（Dread）也有专门适配：本模组的两幕会叠加对应 BOSS 的"领域"负面效果。

作者：[@Coll-ed](https://github.com/Coll-ed)（上游设计与实现：[蓝白bw](https://space.bilibili.com/107433411)）｜ 依赖：BaseLib · 适配游戏 0.114.0

**主要功能**：
- 第 4 幕 · 精英连战：基础精英全局去重、按坐标落位（同一局不会重复），深度自适应
- 第 5 幕 · 传奇/神话双档 BOSS 连战：自研地图节点 + 直线地图，伪装 BOSS 按小怪结算、只有最终 BOSS 收尾
- 难度公式：血量 `1 + 总层数×0.1×Y`、攻击 `1 + 总层数×0.05×X`，逐层开关（默认只强化第 4/5 幕）
- 双 BOSS：1~4 层独立开关，两个 BOSS 之间可插合成火堆 / 商店（默认 1~4 层全开）
- **恐惧模式适配**：第 4 幕吃本层 BOSS 领域（开了双 BOSS 就两份同时生效）；第 5 幕考验档每个房间同时吃 3 个 BOSS 的领域，极限档每场只吃自己那份（可在设置里一键关闭）
- 第 4 幕池子权重：精英 / 事件 / BOSS 分别按第 1~3 层混合
- 额外加速模式（默认 1.2×，与游戏自带加速相乘）
- 兼容：第 4 幕被别的模组占用时自动顺延为第 5/6 幕；层号按数据判定，不写死 act 类型
- 多人配置自动同步（host → client，收齐全员确认才开局）

源码随发布包提供（`README.md` 里有构建步骤与目录说明）。

这是创意工坊前做出来和朋友一起玩用的，现在发出来让大家一起来吃苦doge。如果有BUG，请不要骂我喵。

---

## English

Expands the base 3-act tower into a **5-act tower**: Act 4 is an elite gauntlet (every base elite, exactly once), Act 5 is a two-tier boss rush (Trial = 3 fights, Extreme = every undefeated boss). Difficulty scales linearly with your total floor and can be toggled per act; Acts 1-4 can each run a double boss with an optional campfire/shop in between. Comes with an extra game-speed boost. Works in single-player and multiplayer (the host's settings sync to everyone). Dread mode is supported too: this mod's two acts stack the matching bosses' "dominion" passives.

Author: [bwnotfound](https://space.bilibili.com/107433411) ｜ Port & Acts 4/5 rework: [@Coll-ed](https://github.com/Coll-ed) ｜ Dependency: BaseLib · Game 0.114.0

**Key features**:
- Act 4 - elite gauntlet: base elites deduplicated globally and pinned to coordinates (no repeats), depth auto-fits the roster
- Act 5 - Legend/Myth boss rush: custom map nodes + straight-line map; disguised bosses resolve as monster rooms, only the final boss ends the act
- Difficulty: HP `1 + total floor x 0.1 x Y`, damage `1 + total floor x 0.05 x X`, per-act toggles (Acts 4/5 only by default)
- Double boss for Acts 1-4 with an optional synthetic campfire/shop in between (all four on by default)
- **Dread mode**: Act 4 carries the act boss's dominion (both when its double boss is on); Act 5 Trial carries all three bosses' dominions in every room, Extreme carries only each boss's own; one toggle in settings turns it all off
- Act 4 pool weights: separate elite / event / boss mixes from Acts 1-3
- Extra speed mode (1.2x by default, multiplies with the game's fast mode)
- Compatibility: auto-shifts to Acts 5/6 when another mod occupies Act 4; act indices resolved from data, never hardcoded types
- Automatic multiplayer config sync (host -> client, run starts only after every client acks)

Source ships with the release package (build steps and layout are in `README.md`).

I originally made this before the workshop release just to play with friends, and now I'm putting it out so everyone can suffer together (doge). If you run into a bug, please don't yell at me, meow.