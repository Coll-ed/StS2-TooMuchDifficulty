using BaseLib.Config;

namespace TooMuchDifficulty.TooMuchDifficultyCode;

/// <summary>
///     Partial: 难度模型（第二轮改造）。
///
/// ## 难度公式（取代旧的「全局倍率 × 来源倍率 × 总倍率」三层链）
///
/// 全部倍率字段已删除，改为**按玩家实际爬塔进度**线性叠加：
/// <code>
///   血量额外强化% = **总层数** × 0.1 × HpScaleFactor(Y)
///   攻击额外强化% = **总层数** × 0.05 × DmgScaleFactor(X)
///
///   HpMult  = 1 + 总层数 × 0.1  × Y
///   DmgMult = 1 + 总层数 × 0.05 × X
/// </code>
///
/// 其中"总层数"= <c>RunState.TotalFloor</c>（**全局累计楼层**，跨幕连续）。
/// ⚠️ 2026-10-19 用户指定改口径：旧实现用 <c>ActFloor</c>（act 内层数，每幕重新起算）⇒
/// 本模组的 act4/act5（精英与 BOSS 试炼）开幕永远是"第 0~1 层"= 原版强度，每幕都要重新爬。
/// 现在跨幕连续、只增不减（代价：每幕约 17 层 ⇒ act4 开幕时总层数 ≈ 51 ⇒ Y=1 时血量 ×6.1）。
///
/// 公式**对所有幕统一计算**，是否真正生效由每层的 <see cref="Act1_ExtraScaling" /> 等开关决定：
/// 开关关闭的层，两个倍率都被强制返回 1.0（= 完全不影响该层）。
///
/// ## 为什么 X / Y 默认 1
///
/// 玩家改这两个数就能整体放大/缩小强化幅度，而不用逐个 act 调。
/// Y=X=1 时：总层数第 10 层 → 血量 +100%、攻击 +50%。
///
/// ## 多人同步
///
/// 这些字段都是 <c>public static</c> 且未标 <c>[ConfigSyncIgnore]</c>，会被 ConfigSync 纳入 lobby 同步。
/// 血量/伤害直接进战斗 checksum，两端必须一致，否则 desync——所以同步是硬要求。
/// </summary>
internal partial class TooMuchDifficultyConfig
{
    /// <summary>
    ///     每层血量强化系数（Y）。额外血量% = **总层数** × 0.1 × Y。
    ///     总层数第 10 层 = 10 × 0.1 × 1 = 1.0 → 额外 +100%（血量翻倍）。
    ///
    /// 默认值取自旧版「还不够难」实际在用的那一套（作者口径：目前最平衡的设置）：
    /// <c>Y=0.5 / X=0.25</c>，1~3 层不额外强化、第 4/5 幕强化，1~4 层双 BOSS 全开。
    /// </summary>
    [ConfigSection("Difficulty")]
    [ConfigSlider(0, 20, 0.05)]
    public static double HpScaleFactor { get; set; } = 0.5;

    /// <summary>
    ///     每层攻击强化系数（X）。额外攻击% = **总层数** × 0.05 × X。
    ///     总层数第 10 层、X=1 时 = 10 × 0.05 = 0.5 → 额外 +50%。
    /// </summary>
    [ConfigSlider(0, 20, 0.05)]
    public static double DmgScaleFactor { get; set; } = 0.25;

    /// <summary>
    ///     第 1 层是否启用「额外强化」。默认**关闭**——1~3 层默认与原版一致，
    ///     强化只作用于本 mod 的深层（act4/5）。
    /// </summary>
    [ConfigSection("ExtraScalingPerAct")]
    public static bool Act1_ExtraScaling { get; set; } = false;

    /// <summary>第 2 层是否启用「额外强化」。默认关闭。</summary>
    public static bool Act2_ExtraScaling { get; set; } = false;

    /// <summary>第 3 层是否启用「额外强化」。默认关闭。</summary>
    public static bool Act3_ExtraScaling { get; set; } = false;

    /// <summary>第 4 层是否启用「额外强化」。默认**开启**（本 mod 的深层，深考验）。</summary>
    public static bool Act4_ExtraScaling { get; set; } = true;

    /// <summary>第 5 层是否启用「额外强化」。默认**开启**。</summary>
    public static bool Act5_ExtraScaling { get; set; } = true;

    // ============================================================
    // 层构成（第二轮新增）
    // ============================================================

    /// <summary>
    ///     第 1 层是否启用双 boss。开启后该层的第二个 boss 会从本层 boss 池里另取一个不重复的。
    ///     默认<b>开启</b>（旧版「还不够难」实际口径：1~4 层全开双 boss）。
    ///     act5 不需要（它本身就是多 boss 直线，见 Act5Difficulty）。
    ///     注意与进阶 10 的 <c>AscensionLevel.DoubleBoss</c> 的关系：游戏原本只在最后一个 act 出双 boss，
    ///     本 mod 把 act4/5 追加到 act 列表后，那个判定会落到 act5 上；本开关让"哪一层出双 boss"重新由玩家决定。
    /// </summary>
    [ConfigSection("ActComposition")]
    public static bool Act1_DoubleBoss { get; set; } = true;

    /// <summary>第 2 层是否启用双 boss。默认<b>开启</b>。</summary>
    public static bool Act2_DoubleBoss { get; set; } = true;

    /// <summary>第 3 层是否启用双 boss。默认<b>开启</b>。</summary>
    public static bool Act3_DoubleBoss { get; set; } = true;

    /// <summary>
    ///     第 4 层是否启用双 boss（顶端 boss 之后再打一个）。默认<b>开启</b>。
    ///     与恐惧模式的关系：这一层开了双 boss ⇒ 该层所有战斗房**同时**吃两个 BOSS 的领域
    ///     （见 <see cref="DreadDominionRuntime" />）。
    /// </summary>
    public static bool Act4_DoubleBoss { get; set; } = true;

    /// <summary>
    ///     双 boss 之间是否插入<b>火堆</b>。默认开启。
    ///     实现走「合成节点法」：在地图外的虚拟坐标新建节点（见 SyntheticHearthPatch），
    ///     不动原版地图结构。
    ///
    /// 第 5 层同样受它控制：自定义地图只放一个一层 BOSS，第二个 BOSS 由双重 BOSS 机制追加
    /// （见 <see cref="Act5BossDisplay" />），两者之间的火堆就是靠这里注入的。
    /// </summary>
    public static bool InterBossHearth { get; set; } = true;

    /// <summary>
    ///     双 boss 之间是否插入<b>商店</b>。默认关闭。
    ///     与火堆同时开启时，顺序为 火堆 → 商店（先休息再购物）。
    /// </summary>
    public static bool InterBossShop { get; set; } = false;

    /// <summary>
    ///     第 5 层的难度档位（<b>枚举 → 设置界面里的下拉框</b>，不再是 0/1 滑块）。
    ///
    /// - <see cref="Act5Mode.Trial" /> = <b>考验</b>：先古之名 → 一层随机 BOSS → 二层随机 BOSS →
    ///   最终 BOSS（第 3 层没打过的优先）。共 3 场，中间不夹火堆。
    /// - <see cref="Act5Mode.Extreme" /> = <b>极限</b>：把本局**没打过的 BOSS 全部**排进来
    ///   （**不设场数上限**：地图行数随场数增长，蛇形布局自动加栏 / 缩放图标），
    ///   两场之间夹一个火堆（火堆数 = 场数 − 1），第 3 层的那个压轴当最终 BOSS。
    ///
    /// 选项文字见本地化 <c>TOOMUCHDIFFICULTY-ACT5_DIFFICULTY.Trial / .Extreme</c>
    /// （BaseLib 的下拉框按 `<PREFIX><属性名>.<枚举名>` 取文案）。
    /// 默认 <see cref="Act5Mode.Trial" />。
    /// </summary>
    [ConfigSection("ActComposition")]
    public static Act5Mode Act5Difficulty { get; set; } = Act5Mode.Trial;

    /// <summary>
}
