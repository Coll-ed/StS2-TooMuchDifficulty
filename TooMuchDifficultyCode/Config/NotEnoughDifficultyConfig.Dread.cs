using BaseLib.Config;

namespace TooMuchDifficulty.TooMuchDifficultyCode;

/// <summary>
///     Partial: 恐惧模式（Dread）适配开关。
///
/// ## 为什么要单独一个开关
/// 原版恐惧模式给每一幕挂一份「BOSS 领域」（<c>DominionModel</c>）：整幕的普通/精英战斗都吃
/// 那个 BOSS 的负面被动，**进 BOSS 房时摘掉**（那一场的 BOSS 自己就是来源）。
///
/// 本模组的两幕是「加出来的」，语义要更狠一档（用户口径）：
/// <list type="bullet">
///   <item><b>第 4 幕（精英连战）</b>：所有战斗房都吃 —— 单 BOSS 1 份；
///         开了该层双 BOSS 则<b>同时</b>吃 2 份（用户附注）。</item>
///   <item><b>第 5 幕·考验档（3BOSS 连战）</b>：每个房间<b>同时</b>吃这 3 个 BOSS 的领域。</item>
///   <item><b>第 5 幕·极限档（挑战全 BOSS）</b>：每个 BOSS 房<b>只</b>吃它自己那一份。</item>
/// </list>
/// 这些是"额外加难度"，所以给一个总开关：关掉 = 完全交回原版（原版仍会按它自己的口径
/// 给本模组的幕挂一份领域，我们不干预）。
///
/// 实现见 <see cref="DreadDominionRuntime" />（用 <c>ModHelper.SubscribeFor*StateHooks</c>
/// 把多份领域塞进钩子迭代，不改原版的单领域字段语义）。
/// </summary>
internal partial class TooMuchDifficultyConfig
{
    /// <summary>
    ///     恐惧模式：本模组的幕是否享受「BOSS 领域叠加」（默认<b>开启</b>）。
    ///
    /// 只在 <c>GameMode.Dread</c> 下、且当前幕是本模组的第 4/5 幕时生效；
    /// 关闭后本模组完全不碰领域，原版行为照旧。
    /// </summary>
    [ConfigSection("Dread")]
    public static bool Dread_BossInfluence { get; set; } = true;
}
