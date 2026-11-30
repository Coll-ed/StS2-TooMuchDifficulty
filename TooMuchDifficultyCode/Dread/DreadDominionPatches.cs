using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace TooMuchDifficulty.TooMuchDifficultyCode;

/// <summary>
///     房间建好时接管「这一场吃哪几份 BOSS 领域」（业务在 <see cref="DreadDominionRuntime" />）。
///
/// ## 为什么挂在 <c>RunManager.CreateRoom</c>
/// 进一个地图点的真实顺序是：
/// <code>
///   EnterMapCoord → EnterMapPointInternal → CreateRoom(...)      ← 这里才 new 出 CombatRoom/CombatState
///                                          → EnterRoomInternal  → Hook.BeforeRoomEntered  → room.Enter
/// </code>
/// 而 <c>CombatRoom</c> 的构造函数会把**当时**的 <c>runState.Dominion</c> 塞给 <c>CombatState</c>；
/// 原版自己的领域修正（摘/挂）发生在更晚的 <c>Hook.BeforeRoomEntered</c>。
/// 所以正确的位置是**房间刚建好**：算好这一场的领域、写进 run/combat 两个 state，
/// 之后的钩子派发就都按我们的口径走。
///
/// <c>CreateRoom</c> 是**同步**方法（无 async），postfix 里改状态是安全的；
/// 它同时也是所有取房方式的唯一入口（点地图 / 奖励界面推进 / <c>EnterRoomDebug</c> 自己发房 /
/// 事件里的战斗），所以不需要再挂第二个接缝。
/// </summary>
[HarmonyPatch(typeof(RunManager), "CreateRoom")]
internal static class DreadRoomDominionPatch
{
    [HarmonyPostfix]
    public static void Postfix(AbstractRoom? __result, RunManager __instance)
    {
        if (!PatchScope.IsEnabled) return;

        PatchScope.Run(nameof(DreadRoomDominionPatch), () =>
        {
            var state = RunStateAccessor.GetState(__instance);
            DreadDominionRuntime.OnRoomCreated(state, __result);
        });
    }
}

/// <summary>
///     在本模组的幕里**不要**因为"进 BOSS 房"就摘掉领域（用户口径：BOSS 房也吃）。
///
/// ## 原版语义
/// <c>DreadRunModel.RemoveDominionIfRoomIsBoss(room)</c>：这一场是 BOSS（本幕 <c>BossEncounter</c>
/// 或 <c>SecondBossEncounter</c>）⇒ <c>RunState.SetDominion(null)</c> + <c>CombatState.SetDominion(null)</c>。
/// 原版的理由是"这个 BOSS 自己就是领域来源"，但本模组的第 4/5 幕是额外加出来的考验层，
/// 用户要求 BOSS 战也照样吃（第 4 幕双 BOSS 时吃两份；第 5 幕考验档吃三份）。
///
/// ## 做法
/// 只在该方法跑完之前把返回值改成 <c>false</c>（"这不是 BOSS 房"），**不改原方法本身**，
/// 也不碰基础三幕 —— 别的幕进来时前缀直接放行。
/// </summary>
[HarmonyPatch(typeof(DreadRunModel), "RemoveDominionIfRoomIsBoss")]
internal static class DreadKeepDominionInOurActsPatch
{
    [HarmonyPrefix]
    public static bool Prefix(AbstractRoom room, ref bool __result)
    {
        // 判断放在本地函数里（不能直接在 lambda 里写 ref 参数），异常一律"放行原版"。
        var skip = PatchScope.Run(nameof(DreadKeepDominionInOurActsPatch), () =>
        {
            if (!TooMuchDifficultyConfig.Enabled) return false;
            if (!TooMuchDifficultyConfig.Dread_BossInfluence) return false;

            var state = RunStateAccessor.GetCurrentState();
            if (state == null) return false;
            if (state.GameMode != GameMode.Dread) return false;

            return state.Act is Act4Model || state.Act is Act5Model;
        }, false);

        if (!skip) return true;

        __result = false;
        return false;                       // 跳过原方法：不摘领域
    }
}
