using System.Collections.Generic;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace TooMuchDifficulty.TooMuchDifficultyCode;

/// <summary>
///     恐惧模式（Dread）的「BOSS 领域」叠加器 —— 本模组第 4/5 幕专属。
///
/// ## 原版怎么运作（IL + 反编译实证）
/// <list type="number">
///   <item>进幕：<c>DreadRunModel.BeforeActEntered</c> → <c>ApplyCurrentDominion()</c>，
///     取 <c>act.SecondBossEncounter ?? act.BossEncounter</c> 的 <c>GetDominion()</c>，
///     <c>RunState.SetDominion()</c>（**只此一份**）。</item>
///   <item>进房：<c>DreadRunModel.BeforeRoomEntered</c> —— 若这一场就是 BOSS 本尊
///     （<c>Encounter.Id == Act.BossEncounter.Id</c> 或 == <c>SecondBossEncounter.Id</c>）
///     就把领域摘掉；否则整幕沿用上面那一份。</item>
///   <item>打架：<c>CombatRoom</c> 构造时把 <c>runState.Dominion</c> 交给 <c>CombatState</c>；
///     钩子迭代（<c>CombatState.IterateHookListeners</c> / <c>RunState.IterateHookListeners</c>）
///     把这份模型当普通 <c>AbstractModel</c> 派发 —— 它的 <c>AfterRoomEntered</c> /
///     <c>AfterCreatureAddedToCombat</c> / <c>BeforeCombatStart</c> / <c>BeforeHandDraw</c>
///     就是"负面被动"的实际落点。</item>
/// </list>
///
/// ## 我们要的语义（用户口径）
/// <list type="bullet">
///   <item><b>第 4 幕（精英层）</b>：所有战斗房都吃 —— 1 份；开了该层双 BOSS ⇒ 同时吃 2 份。</item>
///   <item><b>第 5 幕·考验（3BOSS 连战）</b>：每个房间同时吃这 3 个 BOSS 的领域。</item>
///   <item><b>第 5 幕·极限（挑战全 BOSS）</b>：每个 BOSS 房只吃它自己那一份。</item>
/// </list>
///
/// ## 为什么不自己造一个「复合 DominionModel」
/// 造自定义模型要过 <c>AbstractModel</c> 的构造函数（同 ID 二次构造会抛
/// <c>DuplicateModelException</c>）、还要解决 Description / ExtraHoverTips 的合成，
/// 一旦哪个领域改了签名就把整条链带崩。
///
/// 更稳的做法是游戏自带的**模组扩展点**：
/// <code>
/// ModHelper.SubscribeForCombatStateHooks(id, cs =&gt; IEnumerable&lt;AbstractModel&gt;)
/// ModHelper.SubscribeForRunStateHooks(id,  rs =&gt; IEnumerable&lt;AbstractModel&gt;)
/// </code>
/// 它被 <c>CombatState.IterateHookListeners</c> / <c>RunState.IterateHookListeners</c> 的
/// **末尾**消费，返回的模型会被当普通钩子监听者派发（**不过 <c>Contains</c> 过滤**）。
/// 于是：把每个 BOSS 的领域 <c>MutableClone()</c> 一份、<c>RunState</c> 挂上、
/// 从这个口子塞进去，就得到"多份领域同时生效"，且完全是原版领域自己的逻辑。
///
/// ## 两处必须小心的地方
/// <list type="number">
///   <item><b>同一实例只能出现一次</b>：<c>RunState.IterateHookListeners(combatState)</c> 会
///     先遍历 run 层监听者、再遍历 <c>combatState</c> 的监听者。所以"塞进订阅的那几份"要
///     **排除**已经写进 <c>RunState.Dominion</c> / <c>CombatState.Dominion</c> 的那一份
///     （否则同一份在一次迭代里出现两次，<c>AfterRoomEntered</c> 会给玩家叠两遍负面）。</item>
///   <item><b>进 BOSS 房不摘</b>：原版 <c>RemoveDominionIfRoomIsBoss</c> 会把领域清掉，
///     而用户口径要求 BOSS 房也吃 —— 由 <see cref="DreadKeepDominionInOurActsPatch" />
///     在本模组的幕里跳过它（只跳过，不改原版对基础三幕的行为）。</item>
/// </list>
///
/// 关掉配置 <c>Dread_BossInfluence</c> 后本类完全不介入，原版行为照旧。
/// </summary>
internal static class DreadDominionRuntime
{
    /// <summary>一个战斗房要叠哪几份领域（按层/按房间算好一次，缓存到房间对象上）。</summary>
    private sealed class RoomPlan
    {
        /// <summary>这个房间涉及的全部领域（规范实例，来自 <see cref="EncounterModel.GetDominion" />）。</summary>
        public List<DominionModel> Canonicals { get; } = new();

        /// <summary>额外的那几份（可变克隆），交给钩子订阅派发；不含 <see cref="Primary" />。</summary>
        public List<DominionModel> Extras { get; } = new();

        /// <summary>写进 <c>RunState.Dominion</c> / <c>CombatState.Dominion</c> 的那一份（HUD 用）。</summary>
        public DominionModel? Primary { get; set; }

        /// <summary>日志用：来源 BOSS 列表。</summary>
        public string Sources { get; set; } = "（无）";
    }

    /// <summary>按房间缓存（房间对象被丢弃时一起回收，不会跨局串味）。</summary>
    private static readonly ConditionalWeakTable<AbstractRoom, RoomPlan> _plans = new();

    /// <summary>订阅只注册一次（同一 id 重复订阅会被 ModHelper 拒绝并报错）。</summary>
    private static bool _subscribed;

    /// <summary>日志去重：同一种房间组合只打一行，避免刷屏。</summary>
    private static string? _lastLogged;

    // ============================================================
    // 入口
    // ============================================================

    /// <summary>在 <see cref="MainFile.Initialize" /> 里调用一次：注册钩子订阅。</summary>
    public static void Initialize()
    {
        if (_subscribed) return;
        _subscribed = true;

        try
        {
            ModHelper.SubscribeForCombatStateHooks(MainFile.ModId, CombatListeners);
            ModHelper.SubscribeForRunStateHooks(MainFile.ModId, RunListeners);
            MainFile.Logger.Info("[恐惧] 已注册 BOSS 领域钩子订阅（多领域可同时生效）");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"[恐惧] 注册钩子订阅失败（本功能停用）: {ex}");
        }
    }

    /// <summary>
    ///     房间建好时调用（<c>RunManager.CreateRoom</c> postfix）：
    ///     算好这一场要叠哪几份领域，并把第一份写进 run/combat state（HUD 与原生派发通道）。
    /// </summary>
    public static void OnRoomCreated(RunState? state, AbstractRoom? room)
    {
        PatchScope.Run(nameof(DreadDominionRuntime), () =>
        {
            if (state == null || room == null) return;
            if (!ShouldManage(state)) return;
            if (room is not CombatRoom combat) return;   // 火堆/商店/事件没有战斗，不挂领域

            var plan = BuildPlan(state, combat);
            _plans.Remove(combat);
            _plans.Add(combat, plan);
            ApplyPrimary(state, combat, plan);

            var label = $"{PlanLabel(state, combat)}|{plan.Sources}|{plan.Canonicals.Count}";
            if (!string.Equals(label, _lastLogged, StringComparison.Ordinal))
            {
                _lastLogged = label;
                MainFile.Logger.Info(
                    $"[恐惧] {DescribeAct(state)} 这一场：领域 = {plan.Sources} " +
                    $"（共 {plan.Canonicals.Count} 份，其中 {plan.Extras.Count} 份走订阅派发）");
            }
        });
    }

    // ============================================================
    // 钩子订阅（ModHelper 扩展点）
    // ============================================================

    private static IEnumerable<AbstractModel> CombatListeners(CombatState combatState)
    {
        try
        {
            var runState = combatState?.RunState as RunState;
            var room = runState?.CurrentRoom as CombatRoom;
            return PlanFor(runState, room)?.Extras ?? (IEnumerable<AbstractModel>)Array.Empty<AbstractModel>();
        }
        catch (Exception ex)
        {
            LogOnce("combat", ex);
            return Array.Empty<AbstractModel>();
        }
    }

    private static IEnumerable<AbstractModel> RunListeners(RunState runState)
    {
        try
        {
            var room = runState?.CurrentRoom as CombatRoom;
            return PlanFor(runState, room)?.Extras ?? (IEnumerable<AbstractModel>)Array.Empty<AbstractModel>();
        }
        catch (Exception ex)
        {
            LogOnce("run", ex);
            return Array.Empty<AbstractModel>();
        }
    }

    /// <summary>取（必要时补建）某个战斗房的领域计划。读档重建的房间也走这条兜底路径。</summary>
    private static RoomPlan? PlanFor(RunState? state, CombatRoom? room)
    {
        if (state == null || room == null) return null;
        if (!ShouldManage(state)) return null;

        if (_plans.TryGetValue(room, out var cached)) return cached;

        var plan = BuildPlan(state, room);
        _plans.Remove(room);
        _plans.Add(room, plan);
        ApplyPrimary(state, room, plan);
        MainFile.Logger.Info($"[恐惧] {DescribeAct(state)} 补建领域计划：{plan.Sources}（{plan.Canonicals.Count} 份）");
        return plan;
    }

    // ============================================================
    // 规划：这一场吃哪几份
    // ============================================================

    private static RoomPlan BuildPlan(RunState state, CombatRoom room)
    {
        var plan = new RoomPlan();
        var sources = BossSources(state, room);

        plan.Sources = sources.Count == 0
            ? "（无）"
            : string.Join(" + ", sources.Select(e => e.Id.Entry));

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var encounter in sources)
        {
            var canonical = encounter?.GetDominion();
            if (canonical == null) continue;
            if (!seen.Add(canonical.Id.Entry)) continue;      // 同一份领域只叠一次
            plan.Canonicals.Add(canonical);
        }

        // 第一份走原生通道（RunState.Dominion → CombatState.Dominion），其余靠订阅补。
        for (var i = 1; i < plan.Canonicals.Count; i++)
        {
            try
            {
                var clone = (DominionModel)plan.Canonicals[i].MutableClone();
                clone.RunState = state;                        // 领域读玩家数/多人缩放要用
                plan.Extras.Add(clone);
            }
            catch (Exception ex)
            {
                MainFile.Logger.Error(
                    $"[恐惧] 克隆领域 '{plan.Canonicals[i].Id.Entry}' 失败（跳过这一份）: {ex}");
            }
        }

        return plan;
    }

    /// <summary>按幕/房间类型列出「本场涉及的 BOSS」。</summary>
    private static List<EncounterModel> BossSources(RunState state, CombatRoom room)
    {
        var list = new List<EncounterModel>(3);

        if (state.Act is Act4Model act4)
        {
            // 第 4 幕 = 精英层：整幕吃本层 BOSS 的领域；开了双 BOSS 就两份一起（用户附注）。
            AddIfPresent(list, act4.BossEncounter);
            if (act4.HasSecondBoss) AddIfPresent(list, act4.SecondBossEncounter);
            return list;
        }

        if (state.Act is Act5Model)
        {
            if (ExtraActsConfig.GetAct5Mode() == Act5Mode.Trial)
            {
                // 考验档 = 3BOSS 连战：**每个房间同时**吃这 3 个 BOSS 的领域。
                // 最终 BOSS 排第一份（HUD 显示本幕主角），两个伪装 BOSS 随后。
                AddIfPresent(list, Act5BossDisplay.Finale);
                for (var i = 0; i < Act5BossDisplay.DisguisedCount; i++)
                    AddIfPresent(list, Act5BossDisplay.GetDisguised(i));

                // 名单没建好（极旧存档/异常）时的兜底：至少吃本幕 BOSS 那一份。
                if (list.Count == 0) AddIfPresent(list, state.Act.BossEncounter);
                return list;
            }

            // 极限档 = 挑战全 BOSS：**这一场是谁就只吃谁**。
            var encounter = room.Encounter;
            if (encounter != null && encounter.GetDominion() != null) list.Add(encounter);
            return list;
        }

        return list;
    }

    private static void AddIfPresent(List<EncounterModel> list, EncounterModel? encounter)
    {
        if (encounter == null) return;
        if (list.Any(e => string.Equals(e.Id.Entry, encounter.Id.Entry, StringComparison.OrdinalIgnoreCase)))
            return;
        list.Add(encounter);
    }

    // ============================================================
    // 写入 RunState / CombatState
    // ============================================================

    private static void ApplyPrimary(RunState state, CombatRoom room, RoomPlan plan)
    {
        try
        {
            if (plan.Canonicals.Count == 0)
            {
                // 本场没有领域（例如模组 BOSS 没实现 GetDominion）——显式清空，
                // 免得上一房的领域残留到这一房。
                state.SetDominion(null);
                room.CombatState.SetDominion(null);
                plan.Primary = null;
                return;
            }

            // SetDominion 内部会 MutableClone + 挂 RunState（原版唯一入口，照用）。
            state.SetDominion(plan.Canonicals[0]);
            var primary = state.Dominion;
            room.CombatState.SetDominion(primary);      // CombatRoom 构造时拿到的是旧值，这里覆盖
            plan.Primary = primary;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"[恐惧] 写入主领域失败: {ex}");
        }
    }

    // ============================================================
    // 判定 / 日志
    // ============================================================

    /// <summary>本模组是否接管这一场的领域（只在恐惧模式的第 4/5 幕）。</summary>
    public static bool ShouldManage(RunState? state)
    {
        try
        {
            if (state == null) return false;
            if (!TooMuchDifficultyConfig.Enabled) return false;
            if (!TooMuchDifficultyConfig.Dread_BossInfluence) return false;
            if (state.GameMode != GameMode.Dread) return false;
            return state.Act is Act4Model || state.Act is Act5Model;
        }
        catch
        {
            return false;
        }
    }

    private static string DescribeAct(RunState state)
    {
        var slot = state.Act is Act5Model ? "act5" : "act4";
        var mode = state.Act is Act5Model
            ? (ExtraActsConfig.GetAct5Mode() == Act5Mode.Trial ? "考验/3BOSS" : "极限/全BOSS")
            : "精英层";
        return $"{slot}（{mode}）";
    }

    private static string PlanLabel(RunState state, CombatRoom room)
    {
        try
        {
            return $"{state.Act.GetType().Name}|{room.Encounter?.Id.Entry}|{room.Encounter?.RoomType}";
        }
        catch
        {
            return "?";
        }
    }

    private static readonly HashSet<string> _loggedErrors = new(StringComparer.Ordinal);

    private static void LogOnce(string where, Exception ex)
    {
        if (!_loggedErrors.Add(where)) return;
        try
        {
            MainFile.Logger.Error($"[恐惧] {where} 钩子订阅抛异常（已吞掉，不影响原版）: {ex}");
        }
        catch
        {
            // ignore
        }
    }
}
