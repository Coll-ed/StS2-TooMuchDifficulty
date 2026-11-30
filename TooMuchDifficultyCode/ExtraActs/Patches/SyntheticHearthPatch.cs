using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

/// ## 参考实现声明
/// 本模组"双 BOSS 之间的合成火堆 / 商店"这一功能，早期因技术尚不成熟，**参考了创意工坊模组
/// Boss Gauntlet（v0.1.3）的实现思路与做法**（双 BOSS 的实现与火堆添加均受益于此）。
///
/// 如果原作者认为不妥，请联系 @Coll-ed（https://github.com/Coll-ed）：
/// 我会立即移除相关实现，并改用自行重新设计的节点注入方案来补齐功能。

namespace TooMuchDifficulty.TooMuchDifficultyCode;

/// <summary>
///     双 boss 之间的「合成火堆」——灵感来自工坊模组 <c>Boss Gauntlet</c>（我们按它的公开行为自行实现，分析见拆解笔记）。
///
/// ## 为什么不能改原版节点
/// 我最初的做法是"找到第二个 boss 的父节点，把 PointType 改成 RestSite"。
/// 实测必然失败：<c>map.GetAllMapPoints()</c> 枚举的是 <c>Grid</c>，而
/// <c>SecondBossMapPoint</c> 不在 <c>Grid</c> 里，所以**找不到它的父节点**
/// （日志原话：<c>act3 找不到第二个 boss 的父节点，火堆未插入</c>）。
/// 更深层的原因：原版地图压根没为"两个 boss 中间多一站"设计过连通关系。
///
/// ## 正确做法（拆自 BossGauntlet v0.1.3）
/// **保留原版地图一个字节不动**，在「地图外的虚拟坐标」新建合成节点：
/// <code>
///   col = map.BossMapPoint.coord.col      + 50 + index
///   row = map.SecondBossMapPoint.coord.row + 50 + index
/// </code>
/// 然后用 <c>NNormalMapPoint.Create(...)</c> 造视觉节点挂到 <c>NMapScreen._points</c>，
/// 写进 <c>_mapPointDictionary</c>，删掉两 boss 之间的直连，重新串链并逐条画。
///
/// ## 关键私有字段（Traverse 取，名字来自 BossGauntlet 的 IL）
/// <c>_bossPointNode</c> / <c>_secondBossPointNode</c> / <c>_points</c> /
/// <c>_mapPointDictionary</c> / <c>_paths</c>
/// </summary>
internal static class SyntheticHearth
{
    /// <summary>虚拟坐标偏移（BossGauntlet 用 50，越出正常地图范围）。</summary>
    private const int CoordOffset = 50;

    /// <summary>
    ///     我们注入到各地图界面上的**一整批**合成内容 —— <c>SetMap</c> 之前必须整批撤掉。
    ///
    /// ## 为什么必须记账（2026-10-12 / 10-14 两次实测事故，用户："双 BOSS 的火堆又消失了"）
    /// 新装的创意工坊模组 <c>STS2_Things</c> 有个"十字路口层"（<c>NCrossroadLayer.OnChanged</c>），
    /// 它会在同一幕里**再调一次** <c>NMapScreen.SetMap</c> 重建地图。原版重建会换掉
    /// <c>_mapPointDictionary</c>（视觉节点表），而我们留下的东西有两份：
    /// <list type="number">
    ///   <item><c>_points</c> 容器里的**视觉节点**；</item>
    ///   <item><c>ActMap</c> 数据链上的**合成 <c>MapPoint</c>**（<c>Boss → 火堆 → 第二 BOSS</c>）。</item>
    /// </list>
    /// 原版 <c>DrawPaths</c> 是"遍历某个点的数据子节点 → 用子节点坐标去 <c>_mapPointDictionary</c> 查视觉节点"，
    /// 于是抛：
    /// <code>
    /// InvalidOperationException: Map point child with coord MapCoord (53, 67) is not in the map point dictionary!
    ///   at NMapScreen.DrawPaths_Patch1(NMapScreen this, NMapPoint mapPointNode, MapPoint mapPoint)
    ///   at NMapScreen.SetMap_Patch5(NMapScreen this, ActMap map, UInt64 seed, Boolean clearDrawings)
    ///   at STS2_Things.Map.NCrossroadLayer.&lt;OnChanged&gt;b__20_0()
    /// </code>
    /// ⇒ 整次 SetMap 中断 ⇒ 火堆与两条连线都画不出来（= 玩家看到的"消失"）。
    ///
    /// ⚠️ 第一版只摘了视觉节点（<c>_points</c> / 字典），**数据链没摘** —— 那反而把这条异常
    /// 变成必现（数据子节点还在、字典项却被我删了）。所以现在两份一起摘，顺序无关：
    /// 数据链用公开 API <c>MapPoint.RemoveChildPoint</c> 还原成我们注入前的样子。
    ///
    /// 记账用 <see cref="ConditionalWeakTable{TKey,TValue}" />，随地图界面一起被回收，不泄漏。
    /// </summary>
    private static readonly ConditionalWeakTable<NMapScreen, InjectedBatch> InjectedNodes = new();

    /// <summary>
    ///     当前**已经串进数据链**的 <see cref="ActMap" /> 实例 ⇒ 它对应那一批的"链"部分。
    ///     同一个地图实例被 <c>SetMap</c> 走两次时（别的 mod 重建视觉、地图数据仍是同一张），
    ///     要么"先摘再串"，要么"只补视觉不重复串链" —— 两边都靠这张表判定，避免幽灵合成点。
    /// </summary>
    private static readonly ConditionalWeakTable<ActMap, object> ChainedMaps = new();

    /// <summary>我们注入的一批合成内容（视觉节点 + 数据点 + 我们加过的链）。</summary>
    private sealed class InjectedBatch
    {
        /// <summary>这批内容属于哪张地图（撤链时要用它）。</summary>
        public ActMap? Map { get; set; }

        /// <summary>我们挂上去的视觉节点与坐标。</summary>
        public List<InjectedNode> Nodes { get; } = new();

        /// <summary>我们往数据链里加过的 (父, 子) —— 撤销时逐条 <c>RemoveChildPoint</c>。</summary>
        public List<(MapPoint Parent, MapPoint Child)> Links { get; } = new();
    }

    /// <summary>我们注入的一个合成节点（坐标 / 数据点 / 视觉节点）。</summary>
    private sealed class InjectedNode
    {
        public InjectedNode(MapCoord coord, MapPoint point, NNormalMapPoint node)
        {
            Coord = coord;
            Point = point;
            Node = node;
        }

        public MapCoord Coord { get; }
        public MapPoint Point { get; }
        public NNormalMapPoint Node { get; }
    }

    /// <summary>
    ///     本层要插的合成房间类型序列（**从配置读，不写死**）。
    ///     顺序：火堆 → 商店（先休息再购物），与 Boss Gauntlet 的口径一致。
    ///     两个开关都关时不插任何东西（玩家可以选择"双 boss 但中间不休息"）。
    /// </summary>
    public static IReadOnlyList<MapPointType> RoomTypes
    {
        get
        {
            var list = new List<MapPointType>();
            if (TooMuchDifficultyConfig.InterBossHearth) list.Add(MapPointType.RestSite);
            if (TooMuchDifficultyConfig.InterBossShop) list.Add(MapPointType.Shop);
            return list;
        }
    }

    /// <summary>合成坐标：第 index 个。</summary>
    public static MapCoord GetCoord(ActMap map, int index)
    {
        var boss = map.BossMapPoint?.coord ?? default;
        var second = map.SecondBossMapPoint?.coord ?? default;
        return new MapCoord(boss.col + CoordOffset + index, second.row + CoordOffset + index);
    }

    /// <summary>由坐标反查合成房间序号；不是合成坐标则返回 -1。</summary>
    public static int GetRoomIndex(ActMap map, int roomCount, MapCoord coord)
    {
        for (var i = 0; i < roomCount; i++)
            if (GetCoord(map, i) == coord) return i;
        return -1;
    }

    /// <summary>这个坐标是不是我们插的合成房间（供"放行原版旅行流程"之类的判定用）。</summary>
    public static bool IsSyntheticCoord(RunState? state, MapCoord coord)
    {
        var map = state?.Map;
        if (map?.SecondBossMapPoint == null) return false;
        if (_pendingRoomCount <= 0) return false;
        return GetRoomIndex(map, _pendingRoomCount, coord) >= 0;
    }

    // ============================================================
    // 合成房间的**真实地图点**（2026-11-22）
    // 职责已拆分：本区只负责"坐标能解析成点"，串链在 LinkChain（视觉节点登记之后）。
    // ============================================================

    /// <summary>每张地图各自的合成点表（地图实例为键 ⇒ 换图自动失效）。</summary>
    private static readonly ConditionalWeakTable<ActMap, Dictionary<MapCoord, MapPoint>> SynthDataPoints = new();

    /// <summary>
    ///     给合成房间建一份**点表**：<c>ActMap.GetPoint(coord)</c> 从此能解析到它们。
    ///
    /// ## 为什么要有（实测依据，不是推测）
    /// 合成房间只存在于"视觉节点 + 我们的坐标公式"里时，`GetPoint(coord)` 对它返回 **null**，
    /// 任何"按坐标取点"的代码（存读档、已访问坐标校验、其它 mod 的休息点钩子）都拿不到东西。
    /// 补点表 + <see cref="SyntheticPointResolvePatch" />（GetPoint 兜底）之后这一类 null 消失。
    ///
    /// ## ⚠️ 本方法**不串链**（2026-11-22 恐惧模式实机崩溃教训）
    /// 它会被 `GetPoint` 的兜底 postfix 调用 ⇒ **地图生成阶段**就会跑，那时地图界面还没有任何视觉节点。
    /// 若在这里把合成点挂进数据链，`SetMap` 内部 `DrawPaths` 遍历子节点必抛
    /// `InvalidOperationException: Map point child with coord … is not in the map point dictionary!`
    /// （恐惧模式起手即崩：`NDreadScreen → NGame.StartRun → EnterAct → GenerateMap`）。
    /// 串链只允许在视觉节点登记进 `_mapPointDictionary` 之后 —— 见 <see cref="LinkChain" />。
    /// </summary>
    public static void EnsureDataPoints(ActMap map)
    {
        try
        {
            var types = RoomTypes;
            if (types.Count == 0) return;

            if (!SynthDataPoints.TryGetValue(map, out var dict) || dict.Count != types.Count)
            {
                dict = new Dictionary<MapCoord, MapPoint>();
                for (var i = 0; i < types.Count; i++)
                {
                    var coord = GetCoord(map, i);
                    dict[coord] = new MapPoint(coord.col, coord.row)
                    {
                        PointType = types[i],
                        CanBeModified = false
                    };
                }

                SynthDataPoints.Remove(map);
                SynthDataPoints.Add(map, dict);
                MainFile.Logger.Info(
                    $"[SynthHearth] 已给 {dict.Count} 个合成房间补上真实地图点（GetPoint 现在能解析它们）");
            }

            // ⚠️ 这里**只建点表，绝不串链**（2026-11-22 恐惧模式实机崩溃教训）：
            //    本方法会被 `ActMap.GetPoint` 的兜底 postfix 调用，即**地图生成阶段**就会被调用，
            //    那时 NMapScreen 还没有任何视觉节点。一旦此时把合成点挂进数据链，
            //    SetMap 内部 DrawPaths 遍历子节点就会抛：
            //      InvalidOperationException: Map point child with coord MapCoord (53, 67)
            //      is not in the map point dictionary!
            //    （恐惧模式起手即崩：NDreadScreen → NGame.StartRun → EnterAct → GenerateMap）
            //    串链只允许在**视觉节点已登记进 _mapPointDictionary 之后**进行 —— 见 LinkChain。
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[SynthHearth] 补合成房间地图点失败: {ex.Message}");
        }
    }

    /// <summary><c>ActMap.GetPoint</c> 的兜底：解析不到就查我们的合成点表。</summary>
    public static bool TryGetDataPoint(ActMap? map, MapCoord coord, out MapPoint point)
    {
        point = null!;
        if (map == null) return false;

        try
        {
            EnsureDataPoints(map);
            if (SynthDataPoints.TryGetValue(map, out var dict) && dict.TryGetValue(coord, out var p))
            {
                point = p;
                return true;
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[SynthHearth] TryGetDataPoint 失败: {ex.Message}");
        }

        return false;
    }

    /// <summary>
    ///     把合成点串进数据链：<c>Boss → 合成0 → … → 第二 BOSS</c>。
    ///
    /// **硬性前置条件**：每个合成点都已经在 <c>_mapPointDictionary</c> 里有视觉节点。
    /// 否则 <c>NMapScreen.SetMap</c> → <c>DrawPaths</c> 遍历子节点时会抛
    /// <code>
    /// InvalidOperationException: Map point child with coord MapCoord (53, 67)
    ///   is not in the map point dictionary!
    /// </code>
    /// 这正是 2026-11-22「恐惧模式（Dread）起手进图就弹内部错误」的成因：当时是
    /// <see cref="EnsureDataPoints" /> 在**地图生成阶段**（GetPoint 兜底被调用时）就把链串上了，
    /// 而那时地图界面还一个视觉节点都没有。现在串链只在这里做，且先逐个核对字典项。
    /// </summary>
    private static void LinkChain(
        ActMap map,
        IReadOnlyList<MapPoint> points,
        Dictionary<MapCoord, NMapPoint> pointDict,
        InjectedBatch batch)
    {
        try
        {
            if (points.Count == 0) return;

            var boss = map.BossMapPoint;
            var second = map.SecondBossMapPoint;
            if (boss == null || second == null)
            {
                MainFile.Logger.Warn(
                    "[SynthHearth] 地图缺 Boss 或第二 Boss 点 ⇒ 不串链（点表仍可被 GetPoint 解析，只是走不到）");
                return;
            }

            foreach (var pt in points)
            {
                if (pointDict.ContainsKey(pt.coord)) continue;

                MainFile.Logger.Warn(
                    $"[SynthHearth] 合成点 ({pt.coord.col},{pt.coord.row}) 没有视觉节点 ⇒ 整批不串链" +
                    "（否则 SetMap 的 DrawPaths 会抛 not in the map point dictionary）");
                return;
            }

            if (ChainedMaps.TryGetValue(map, out _))
            {
                MainFile.DebugLog(
                    "[SynthHearth] 这张地图实例的链还在（上次撤销未生效），本次只补视觉节点、不重复串链");
                return;
            }

            ChainedMaps.Add(map, ChainedMaps);

            MapPoint prev = boss;
            foreach (var pt in points)
            {
                prev.AddChildPoint(pt);
                pt.parents.Add(prev);
                batch.Links.Add((prev, pt));
                prev = pt;
            }

            prev.AddChildPoint(second);
            second.parents.Add(prev);
            batch.Links.Add((prev, second));
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn(
                $"[SynthHearth] 串链失败（合成点仍可由 GetPoint 解析，只是点不动）: {ex.Message}");
        }
    }

    /// <summary>
    ///     <c>NMapScreen.SetMap</c> **前缀**里调：把上一轮注入的合成内容整批撤掉 ——
    ///     视觉节点 / <c>_mapPointDictionary</c> / <c>_paths</c> / **<c>ActMap</c> 数据链**。
    ///
    /// ⚠️ 数据链那一条是第一版漏掉的：只摘视觉不摘链，会让原版 <c>DrawPaths</c>
    /// "数据子节点还在、字典里查不到" ⇒ 异常变成必现。所以两份必须一起摘（见 <see cref="InjectedNodes" />）。
    ///
    /// 撤不掉也不影响游戏（最多是本轮地图没有火堆），所以这里**只记日志不抛** —— 但绝不静默：
    /// 真的撤掉了什么就走 Info（默认可见，便于实机核对），什么都没撤就走 DebugLog。
    /// </summary>
    public static void CleanupInjected(NMapScreen screen)
    {
        try
        {
            if (!InjectedNodes.TryGetValue(screen, out var batch) || batch.Nodes.Count == 0) return;
            InjectedNodes.Remove(screen);

            var container = Traverse.Create(screen).Field("_points").GetValue<Control>();
            var pointDict = Traverse.Create(screen)
                .Field("_mapPointDictionary").GetValue<Dictionary<MapCoord, NMapPoint>>();
            var paths = Traverse.Create(screen)
                .Field("_paths")
                .GetValue<Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>>>();

            var removedNodes = 0;
            var removedDict = 0;
            var removedPaths = 0;

            foreach (var item in batch.Nodes)
            {
                if (container != null && item.Node != null && GodotObject.IsInstanceValid(item.Node)
                    && item.Node.GetParent() == container)
                {
                    container.RemoveChild(item.Node);
                    item.Node.QueueFree();
                    removedNodes++;
                }

                // 只删"确实是我们那个节点"的字典项：别的 mod 可能已经在这个坐标上放了东西
                if (pointDict != null && pointDict.TryGetValue(item.Coord, out var existing)
                    && ReferenceEquals(existing, item.Node))
                {
                    pointDict.Remove(item.Coord);
                    removedDict++;
                }

                if (paths != null)
                {
                    var stale = paths.Keys
                        .Where(k => k.Item1 == item.Coord || k.Item2 == item.Coord)
                        .ToList();
                    foreach (var key in stale)
                    {
                        paths.Remove(key);
                        removedPaths++;
                    }
                }
            }

            // ★ 数据链：把我们加过的 (父 → 子) 逐条摘掉，让地图数据回到"我们注入前"的样子。
            //   用公开 API MapPoint.RemoveChildPoint（已从 sts2.dll 导出确认存在）。
            var removedLinks = 0;
            if (batch.Map != null && ChainedMaps.TryGetValue(batch.Map, out _))
            {
                foreach (var (parent, child) in batch.Links)
                {
                    try
                    {
                        if (parent.Children.Contains(child))
                        {
                            parent.RemoveChildPoint(child);
                            removedLinks++;
                        }
                    }
                    catch (Exception ex)
                    {
                        MainFile.Logger.Warn($"[SynthHearth] 撤数据链失败（{parent} → {child}）: {ex.Message}");
                    }
                }

                ChainedMaps.Remove(batch.Map);
            }

            // 真的撤掉了东西 ⇒ 说明这一幕里 SETMAP 被调了第二次（别的 mod 重建地图）。
            // 这条走 Info：它是"我们的清理是否在实机生效"的唯一可见证据。
            if (removedNodes + removedDict + removedPaths + removedLinks > 0)
            {
                MainFile.Logger.Info(
                    $"[SynthHearth] SetMap 前撤销上一轮合成内容：视觉 {removedNodes} / 字典 {removedDict} / " +
                    $"连线 {removedPaths} / 数据链 {removedLinks}" +
                    "（不撤干净会让原版 DrawPaths 查表崩溃 ⇒ 火堆消失）");
            }
            else
            {
                MainFile.DebugLog("[SynthHearth] SetMap 前撤销：上一轮没有留下可撤的内容");
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[SynthHearth] 撤销上一轮合成内容失败（本轮地图可能没有火堆）: {ex.Message}");
        }
    }

    /// <summary>
    ///     往地图上注入合成火堆的**视觉与连通**（在 <c>NMapScreen.SetMap</c> 之后调）。
    ///     返回 false 表示条件不满足或失败（调用方无需处理，原版地图照常可用）。
    /// </summary>
    public static bool InjectVisuals(NMapScreen screen, ActMap map)
    {
        try
        {
            var state = RunStateAccessor.GetCurrentState();
            if (state == null)
            {
                MainFile.Logger.Warn("[SynthHearth] 取不到 RunState（地图界面已建好但 run state 读不到），跳过火堆注入");
                return false;
            }

            var actIdx = RunProgress.GetActIndex(state);
            if (actIdx < 1)
            {
                MainFile.Logger.Info(
                    $"[SynthHearth] 跳过火堆注入：认不出层号（act={state.Act?.Id?.Entry}）");
                return false;
            }

            // 只对"启用了双 boss 且真的有第二个 boss"的层动手。
            //
            // ★ act3 在 N10 生效时**完全跳过**（用户方案）：
            //   第 3 层的双 boss 归 N10 安排，本 mod 的按层开关（Act3_DoubleBoss）不参与，
            //   合成火堆也不注入 —— 否则就变成"两套机制同时给 act3 放第二 boss + 多插一个火堆"。
            //   用户反馈原话："ACT 3 为什么会出现火堆!? …… 我的理念是 ACT3 的双重BOSS
            //   在检测到处于 N10 时，跳过自己的放置，因此让拦截正常运行！"
            if (actIdx == 3 && N10DoubleBossAtAct3Patch.IsN10Active())
            {
                MainFile.Logger.Info("[SynthHearth] 跳过火堆注入：act3 由 N10 接管双 boss");
                return false;
            }

            // ★ act5（本模组的传奇/神话幕）显式排除：那一幕的连战由 Act5BossSequence 自己发房推进，
            //   既没有 SecondBossMapPoint，也不该在两个 BOSS 之间夹火堆。
            //   判据用**类型**而不是层号 —— 第 4 幕被别的模组占用而顺延时，它排在第 6 幕，层号会变。
            if (state?.Act is Act5Model)
            {
                MainFile.Logger.Info("[SynthHearth] 跳过火堆注入：act5（连战幕）的布局自己控制");
                return false;
            }

            if (map.SecondBossMapPoint == null)
            {
                // ★ Info 级（默认可见）：这是"地图上根本没有第二个 BOSS 点"的唯一证据。
                //   跨局复现（用户："输一把后立刻再开一把，火堆消失"）时最可能命中的就是这条 ——
                //   别的 mod 重建地图后若没带上第二个 BOSS 点，我们既没有"中间"可插，也插不出火堆。
                MainFile.Logger.Info(
                    $"[SynthHearth] 跳过火堆注入：第 {actIdx} 层地图**没有第二个 BOSS 点**" +
                    $"（act={state?.Act?.Id?.Entry}，act.HasSecondBoss={state?.Act?.HasSecondBoss}，" +
                    $"secondEncounter={state?.Act?.SecondBossEncounter?.Id?.Entry ?? "null"}，" +
                    $"switch={DoubleBossConfigPatch.IsDoubleBossEnabled(ActLayout.ConfigLayerOf(state?.Act, state))}）");
                return false;
            }

            var cfgLayer = ActLayout.ConfigLayerOf(state?.Act, state);
            if (!DoubleBossConfigPatch.IsDoubleBossEnabled(cfgLayer))
            {
                MainFile.Logger.Info(
                    $"[SynthHearth] 跳过火堆注入：第 {actIdx} 层（配置槽位 {cfgLayer}）的双 boss 开关是关的");
                return false;
            }

            // ★ 先把合成房间补成真实地图点（EnsureDataPoints 注释：坐标解析不到点 = "进火堆必崩"的根因）
            EnsureDataPoints(map);

            var bossNode = Traverse.Create(screen).Field("_bossPointNode").GetValue<NBossMapPoint>();            var secondNode = Traverse.Create(screen).Field("_secondBossPointNode").GetValue<NBossMapPoint>();
            var container = Traverse.Create(screen).Field("_points").GetValue<Control>();
            var pointDict = Traverse.Create(screen)
                .Field("_mapPointDictionary").GetValue<Dictionary<MapCoord, NMapPoint>>();
            var paths = Traverse.Create(screen)
                .Field("_paths")
                .GetValue<Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>>>();

            if (bossNode == null || secondNode == null || container == null
                || pointDict == null || paths == null)
            {
                MainFile.Logger.Error(
                    "[SynthHearth] 取不到 NMapScreen 的地图节点字段（版本可能变了），跳过火堆注入");
                return false;
            }

            // 1) 删掉两个 boss 之间的直连，否则视觉上会有一条穿过去的线
            paths.Remove((map.BossMapPoint!.coord, map.SecondBossMapPoint.coord));

            // 2) 两端位置
            var start = bossNode.Position + bossNode.Size * 0.5f;
            var end = secondNode.Position + secondNode.Size * 0.5f;

            var types = RoomTypes;
            if (types.Count == 0)
            {
                MainFile.DebugLog("[SynthHearth] 火堆与商店两个开关都关着 ⇒ 双 boss 中间什么都不插");
                return false;
            }

            var points = new List<MapPoint>();
            var nodes = new List<NNormalMapPoint>();
            var batch = InjectedNodes.GetOrCreateValue(screen);
            batch.Nodes.Clear();     // 上一批已由前缀 CleanupInjected 撤掉；这里只保留本轮这一批
            batch.Links.Clear();
            batch.Map = map;

            for (var i = 0; i < types.Count; i++)
            {
                var coord = GetCoord(map, i);
                var pt = new MapPoint(coord.col, coord.row) { PointType = types[i], CanBeModified = false };
                CoordField?.SetValue(pt, coord);

                var node = NNormalMapPoint.Create(pt, screen, state!);
                if (node == null) continue;

                container.AddChild(node);
                node.Position = start.Lerp(end, (i + 1f) / (types.Count + 1f)) - node.PivotOffset;
                node.Scale = Vector2.One * 0.85f;

                pointDict[coord] = node;   // 索引器赋值（Add 遇重复键会抛）
                points.Add(pt);
                nodes.Add(node);
                batch.Nodes.Add(new InjectedNode(coord, pt, node));
            }

            if (points.Count == 0)
            {
                MainFile.Logger.Warn("[SynthHearth] 合成节点创建失败，未注入火堆");
                return false;
            }

            // 3) 串链：Boss -> 合成点 -> ... -> 第二个 Boss（逐条登记，供下一次 SetMap 前撤销）
            //    ⚠️ 只有**每个合成点都已经在 _mapPointDictionary 里有视觉节点**才允许串 ——
            //       否则 SetMap 的 DrawPaths 会抛 "not in the map point dictionary"。
            //       ⚠️ 同一张 ActMap 实例只串一次：别的 mod 再调 SetMap 时地图数据往往还是同一张，
            //       重复 AddChildPoint 会在链上留第二个合成点（幽灵节点 ⇒ 可能走出不存在的房间）。
            //       （正常路径下 CleanupInjected 会先把链撤掉并把它从 ChainedMaps 移除，
            //        所以这里的 "已串过" 只会在"撤链失败"时命中 —— 那时宁可少串也不重复串。）
            LinkChain(map, points, pointDict, batch);

            // 4) 画连线
            try
            {
                var drawPaths = AccessTools.Method(typeof(NMapScreen), "DrawPaths");
                if (drawPaths != null)
                {
                    drawPaths.Invoke(screen, new object[] { bossNode, map.BossMapPoint });
                    for (var i = 0; i + 1 < nodes.Count; i++)
                        drawPaths.Invoke(screen, new object[] { nodes[i], points[i] });
                    drawPaths.Invoke(screen, new object[] { nodes[^1], points[^1] });
                }
            }
            catch (Exception ex)
            {
                MainFile.Logger.Error($"[SynthHearth] 画连线失败（火堆已注入，可能只是没线）: {ex}");
            }

            // ★ 这条用 Info（默认就能在日志里看到，不必开 DebugLogging）——
            //   它是"合成火堆到底插进去了没有"的唯一权威证据。上一轮事故里正因为
            //   成功/跳过**都只走 DebugLog**，日志里一个字都没有，才需要从头反推根因。
            MainFile.Logger.Info(
                $"[SynthHearth] 已在第 {actIdx} 层注入 {points.Count} 个合成节点" +
                $"（{string.Join(" → ", points.Select(p => p.PointType.ToString()))}，" +
                $"坐标 {string.Join(", ", points.Select(p => $"({p.coord.col},{p.coord.row})"))}）");

            // ★ 追加"真的挂上去了吗"的可见证据（Info，默认可见）：
            //   容器子节点数 / 节点在树里是否可见 / 屏幕本身是否可见 / 屏幕实例 id。
            //   跨局复现（用户："输一把后立刻再开一把，第 1 层火堆消失"）时，这行能区分
            //   「没挂上容器」与「挂到了不可见的界面实例」——这是两种完全不同的修法。
            var attachVisible = GodotObject.IsInstanceValid(nodes[0]) && nodes[0].IsVisibleInTree();
            MainFile.Logger.Info(
                $"[SynthHearth] 注入核对：容器子节点={container.GetChildCount()} " +
                $"节点可见={attachVisible} 屏幕可见={screen.IsVisibleInTree()} 屏幕实例={screen.GetInstanceId()}");

            // 5) 重算可通行性（**关键**）
            // 原版的重算发生在 SetMap 内部、**早于**本 postfix，所以刚接上的连通关系
            // 没被算进去 → 节点画出来了但点不动。这里显式再算一次。
            //
            // ⚠️ RecalculateTravelability / RefreshState / IsTravelable 在元数据里
            // **看不到访问修饰符**，我一开始当公开成员直接调，编译报 CS1061/CS0122
            // —— 说明它们是 protected/private，必须反射调。
            InvokeInstanceNoArg(screen, "RecalculateTravelability", "NMapScreen");

            // 6) 逐个刷新节点状态（双保险）
            foreach (var n in nodes)
                InvokeInstanceNoArg(n, "RefreshState", "NMapPoint");

            // 7) 诊断：把每个合成节点最终的可通行状态打出来（属性也是 protected，走反射）
            var states = new List<string>();
            for (var i = 0; i < nodes.Count; i++)
                states.Add($"#{i} travelable={GetProp(nodes[i], "IsTravelable")} state={GetProp(nodes[i], "State")}");
            MainFile.DebugLog($"[SynthHearth] 节点状态: {string.Join(", ", states)}");

            return true;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"[SynthHearth] InjectVisuals 失败: {ex}");
            return false;
        }
    }

    /// <summary>调用一个无参实例方法（成员可能是 protected/private，只能反射）。</summary>
    private static void InvokeInstanceNoArg(object target, string methodName, string typeName)
    {
        try
        {
            var mi = AccessTools.Method(target.GetType(), methodName)
                     ?? AccessTools.Method(target.GetType().BaseType, methodName);
            if (mi == null)
            {
                MainFile.Logger.Warn($"[SynthHearth] {typeName}.{methodName} 不存在（版本可能变了）");
                return;
            }

            mi.Invoke(target, null);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[SynthHearth] {typeName}.{methodName} 调用失败: {ex.Message}");
        }
    }

    // ============================================================
    // 运行期状态（记录本层插了几个房间 / 当前进行到第几间）
    // ============================================================

    private static int _pendingActIndex = -1;
    private static int _pendingRoomCount;
    private static int _pendingStep = -1;

    /// <summary>新 run 时清状态。</summary>
    public static void ResetForNewRun()
    {
        _pendingActIndex = -1;
        _pendingRoomCount = 0;
        _pendingStep = -1;
    }

    /// <summary>建图前记录本层会插几个合成房间。</summary>
    public static void PrepareForAct(int actIdx, int roomCount)
    {
        _pendingActIndex = actIdx;
        _pendingRoomCount = roomCount;
        _pendingStep = -1;
        MainFile.DebugLog($"[Gauntlet] 第 {actIdx} 层准备合成房间: {roomCount} 个");
    }

    /// <summary>可通行性重算后，把合成节点补成可点（原版不知道它们存在）。</summary>
    public static void RefreshSyntheticTravelability(NMapScreen screen)
    {
        try
        {
            var state = RunStateAccessor.GetCurrentState();
            var map = state?.Map;
            if (map?.SecondBossMapPoint == null || _pendingRoomCount <= 0) return;

            var dict = Traverse.Create(screen)
                .Field("_mapPointDictionary").GetValue<Dictionary<MapCoord, NMapPoint>>();
            if (dict == null) return;

            // ★ 合成节点是**网格外**的点（虚拟行 = boss 行 + 50）⇒ 原版 <c>RecalculateTravelability</c>
            //   永远算不到它们（它只沿地图网格推导可通行点），于是节点一直是 Untravelable、
            //   点击被原版 <c>NMapPoint.OnRelease</c> 的 IsTravelable 判定挡掉 —— 表现就是
            //   **"双 boss 之间的火堆点不动、过不去"**（用户实测，新开一局也复现）。
            //   所以这里不再指望原版：**满足"站在第一个 boss 节点上、且序列还没走完"时，我们自己把
            //   状态提成 Travelable**；其余情况明确置为 Untravelable（防止残留在可点状态）。
            var boss = map.BossMapPoint!.coord;
            var cur = state!.CurrentMapCoord;
            var atFirstBoss = cur != null && cur.Value.col == boss.col && cur.Value.row == boss.row;

            var refreshed = 0;
            for (var i = 0; i < _pendingRoomCount; i++)
            {
                if (!dict.TryGetValue(GetCoord(map, i), out var node) || node == null) continue;

                node.State = atFirstBoss ? MapPointState.Travelable : MapPointState.Untravelable;
                InvokeInstanceNoArg(node, "RefreshState", "NMapPoint");
                refreshed++;
            }

            if (refreshed > 0)
            {
                MainFile.DebugLog(
                    $"[Gauntlet] 已刷新 {refreshed} 个合成节点的状态" +
                    $"（站在第一个BOSS={atFirstBoss} ⇒ 置为 {(atFirstBoss ? "Travelable" : "Untravelable")}）");

                var states = new List<string>();
                for (var i = 0; i < _pendingRoomCount; i++)
                    if (dict.TryGetValue(GetCoord(map, i), out var n) && n != null)
                        states.Add($"#{i} state={n.State}");
                if (states.Count > 0) MainFile.DebugLog($"[SynthHearth] 节点状态: {string.Join(", ", states)}");
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[Gauntlet] RefreshSyntheticTravelability 失败: {ex.Message}");
        }
    }

    /// <summary>
    ///     兜底拦截：**没进火堆也能进第二个 BOSS**（2026-09-22 用户要求）。
    ///
    /// ## 为什么必须有这道闸（原版 IL 实证）
    /// <c>NMapScreen.RecalculateTravelability</c> 的双 BOSS 特判只认一种情况：
    /// <code>
    ///   V_0 = VisitedMapCoords[^1];                       // 最后一个已访问坐标
    ///   if (_secondBossPointNode != null &amp;&amp; V_0 == _bossPointNode.Point.coord) {
    ///       _secondBossPointNode.State = Travelable;      // ← 只有"当前正好站在第一个 BOSS 上"
    ///       return;                                       //   才放行，且**直接 return**
    ///   }
    /// </code>
    /// 也就是说：
    /// <list type="number">
    ///   <item><b>跳过火堆</b>（从第一个 BOSS 直接点第二个 BOSS）时靠这条特判 —— 一旦地图/连线/顺序
    ///         有任何一处不对（别的 mod 改地图、注入失败、读档重建），第二个 BOSS 就停在
    ///         <c>Untravelable</c> ⇒ 进不去 ⇒ **卡死在两个 BOSS 之间**；</item>
    ///   <item><b>进了火堆再出来</b>时，"最后一个已访问坐标"是火堆的**网格外虚拟坐标**，
    ///         特判不成立，只能落到 <c>MapTravel.GetTravelablePointsFrom(火堆点)</c>，
    ///         而这个函数是给网格内节点设计的，**不保证**对网格外点给出结果 ⇒ 同样可能点不到第二个 BOSS。</item>
    /// </list>
    /// 所以这里不再指望原版：**只要双 BOSS 序列"进行中"（当前坐标 = 第一个 BOSS，或 = 我们插的任一
    /// 合成节点），就把第二个 BOSS 显式置为 <c>Travelable</c>**。只加不删，原版本来放行的情况重复置一次，无副作用。
    ///
    /// 调用点：① 每次 <c>RecalculateTravelability</c> 之后；② 地图每次打开；
    /// ③ <c>NMapPoint.OnRelease</c> 前缀（点击那一刻的硬拦截，见 <see cref="TryAllowSecondBossClick" />）。
    /// </summary>
    public static bool EnsureSecondBossReachable(NMapScreen screen)
    {
        try
        {
            var state = RunStateAccessor.GetCurrentState();
            if (!IsBetweenBosses(state)) return false;

            var node = Traverse.Create(screen).Field("_secondBossPointNode").GetValue<NBossMapPoint>();
            if (node == null) return false;

            return ForceTravelable(node, "序列进行中");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[Gauntlet] 第二个 BOSS 兜底失败: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    ///     点击那一刻的硬拦截（挂 <c>NMapPoint.OnRelease</c> 前缀）。
    ///
    /// <c>OnRelease</c> 的 IL 第一行就是 <c>if (!IsTravelable) return;</c> —— 只要在它执行之前把
    /// "第二个 BOSS 节点"的状态提成 <c>Travelable</c>，这一击就不会被吞掉
    /// （即便别的 mod / 别的时序把它翻回 <c>Untravelable</c>）。
    /// </summary>
    public static bool TryAllowSecondBossClick(NMapPoint? node)
    {
        try
        {
            if (node?.Point == null) return false;

            var state = RunStateAccessor.GetCurrentState();
            var second = state?.Map?.SecondBossMapPoint?.coord;
            if (second == null) return false;
            if (!IsBetweenBosses(state)) return false;
            if (node.Point.coord != second.Value) return false;      // 只有"第二个 BOSS 节点"走这条

            return ForceTravelable(node, "点击瞬间");
        }
        catch
        {
            return false;   // 兜底失败就当没发生，绝不影响原版点击流程
        }
    }

    /// <summary>
    ///     双 BOSS 序列是否"进行中"：当前坐标 = 第一个 BOSS，或 = 我们插的任一合成节点。
    ///     只有在这个窗口里才做"没进火堆也放行"的兜底（其它时候一律不碰原版状态）。
    /// </summary>
    public static bool IsBetweenBosses(RunState? state)
    {
        try
        {
            var map = state?.Map;
            if (map?.SecondBossMapPoint == null || map.BossMapPoint == null) return false;

            var cur = state!.CurrentMapCoord;
            if (cur == null) return false;
            var c = cur.Value;

            var boss = map.BossMapPoint.coord;
            if (c.col == boss.col && c.row == boss.row) return true;      // 站在第一个 BOSS 上（常规路线）

            // ★ 2026-11-22 修「打完第二个 BOSS 还能再点它一遍」：
            //   原版进入房间前会先 AddVisitedMapCoord（IL：append → CreateRoom）⇒ "已访问"= 已经打过。
            //   之前只看"当前站在第一个 BOSS 或合成节点上"，于是玩家从第二个 BOSS 的奖励界面回到地图后，
            //   当前坐标仍停在合成节点/第二个 BOSS 上 ⇒ 又被提成 Travelable ⇒ 可以再打一遍。
            var second = map.SecondBossMapPoint.coord;
            if (state.VisitedMapCoords.Contains(second)) return false;

            // 站在合成节点（火堆/商店）上 —— 此时原版算不出第二个 BOSS 可通行，正是要兜底的场景
            var count = Math.Max(_pendingRoomCount, RoomTypes.Count);
            return count > 0 && GetRoomIndex(map, count, c) >= 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>把节点状态提成可点（已经可点就什么都不做）。</summary>
    private static bool ForceTravelable(NMapPoint node, string why)
    {
        if (node.State == MapPointState.Travelable) return false;

        var was = node.State;
        node.State = MapPointState.Travelable;
        InvokeInstanceNoArg(node, "RefreshState", "NMapPoint");

        MainFile.Logger.Info(
            $"[Gauntlet] 兜底放行：第二个 BOSS 节点由 {was} 提为 Travelable（{why}）—— 没进火堆也能进 BOSS");
        return true;
    }

    /// <summary>第一个 boss 奖励界面点"继续"时调用（BossGauntlet 在这里推进到合成房间）。</summary>
    public static void OnFirstBossRewardProceeded(RunState state)
    {
        try
        {
            if (state.Map?.SecondBossMapPoint == null) return;
            if (_pendingRoomCount <= 0) return;

            _pendingStep = 0;
            MainFile.DebugLog("[Gauntlet] 第一个 boss 奖励已继续 → 进入合成房间序列");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[Gauntlet] OnFirstBossRewardProceeded 失败: {ex.Message}");
        }
    }

    /// <summary>
    ///     玩家点到合成坐标 → 造对应房间。
    ///     用游戏公开的 <c>EnterMapPointInternal(actFloor, MapPointType, ...)</c>，
    ///     走原版房间流程（火堆就是真火堆），比复制 async 接管更稳。
    /// </summary>
    public static bool TryEnterSyntheticRoom(RunManager rm, RunState state, MapCoord coord, out Task? result)
    {
        result = null;
        var map = state.Map;
        if (map?.SecondBossMapPoint == null) return false;

        var types = RoomTypes;
        var index = GetRoomIndex(map, types.Count, coord);
        if (index < 0) return false;

        var actFloor = EntryFloor(map);
        MainFile.DebugLog(
            $"[Gauntlet] 进入合成房间 index={index} coord=({coord.col},{coord.row}) " +
            $"type={types[index]} actFloor={actFloor}（虚拟行 {coord.row} 不可直接当层数）");

        result = rm.EnterMapPointInternal(actFloor, types[index], null, true);
        return result != null;
    }

    /// <summary>
    ///     合成房间该用哪个"层数"（actFloor）。
    ///
    /// ## 为什么不能直接用 <c>coord.row + 1</c>（2026-09-23 修：act4 火堆进入即卡死）
    /// 合成坐标是**网格外虚拟坐标**：<c>row = SecondBossMapPoint.row + 50</c>（见 <see cref="GetCoord" />），
    /// 典型值 63~68。而 <c>RunManager.EnterMapPointInternal(actFloor, …)</c> 的内部实现
    /// （IL 实证）第一件事就是：
    /// <code>
    ///   IL_006F: ldfld  &lt;EnterMapPointInternal&gt;d__192::actFloor
    ///   IL_0074: callvirt RunState::set_ActFloor(Int32)      // ← 直接写进 run state
    /// </code>
    /// 于是进一次火堆，<c>RunState.ActFloor</c> 就被写成 64~68 —— 而 ActFloor 是**难度公式的输入**
    /// （<see cref="RunProgress.GetHpMultiplier" />）以及原版其它按层逻辑的输入：
    /// <list type="bullet">
    ///   <item>修正前的公式（<c>1+floor*0.1*Y/100</c>）会把后面所有战斗的倍率抬到 1.06+；</item>
    ///   <item>修正后的公式（<c>1+floor*0.1*Y</c>）会直接变成 <b>7 倍以上</b> —— 第二个 BOSS 瞬间不可打；</item>
    ///   <item>act4/act5 还会被别的按层判定的 mod（进阶类）读到这个假层数。</item>
    /// </list>
    /// ⇒ 必须给一个**与原版同口径**的层数：用第二个 BOSS 节点的行号（它就是"火堆所在的那一层"），
    /// 取不到时退回第一个 BOSS 的行号；<c>+1</c> 与原版 <c>point.coord.row + 1</c> 的算法一致。
    /// </summary>
    private static int EntryFloor(ActMap map)
    {
        var row = map.SecondBossMapPoint?.coord.row
                  ?? map.BossMapPoint?.coord.row
                  ?? 0;
        return row + 1;
    }

    /// <summary>读档若停在合成节点上 → 恢复（返回 false 表示无需接管）。</summary>
    public static bool TryRestorePendingRoom(RunManager rm, RunState state, out Task? result)
    {
        result = null;
        var coordOpt = state.CurrentMapCoord;
        var map = state.Map;
        if (coordOpt == null || map?.SecondBossMapPoint == null) return false;

        var coord = coordOpt.Value;          // MapCoord 是 struct，先取出再传参
        var types = RoomTypes;
        var index = GetRoomIndex(map, types.Count, coord);
        if (index < 0) return false;

        MainFile.DebugLog($"[Gauntlet] 读档落在合成房间 index={index}，按原版流程恢复");
        MainFile.Logger.Info(
            $"[Gauntlet] 读档取证: 当前坐标=({coord.col},{coord.row}) | 合成房间 index={index} | " +
            $"已访问 {state.VisitedMapCoords.Count} 个点（最后一个={FmtCoord(state.VisitedMapCoords.Count > 0 ? state.VisitedMapCoords[^1] : (MapCoord?)null)}） | " +
            $"该坐标是否已访问={state.VisitedMapCoords.Contains(coord)} | 内存步进={_pendingStep}/{_pendingRoomCount}");
        result = rm.EnterMapPointInternal(EntryFloor(map), types[index], null, false);
        return result != null;
    }

    private static string FmtCoord(MapCoord? c) => c is { } v ? $"({v.col},{v.row})" : "无";

    /// <summary>多人投票：合成坐标不参与原版投票逻辑，直接清掉。</summary>
    public static void RemapVoteSource(ref MapLocation source)
    {
        try
        {
            var state = RunStateAccessor.GetCurrentState();
            var map = state?.Map;
            if (map?.SecondBossMapPoint == null) return;

            var types = RoomTypes;
            var coord = source.coord;          // MapLocation.coord 是 MapCoord?，先解包
            var c = coord ?? default;
            if (GetRoomIndex(map, types.Count, c) < 0) return;

            _pendingStep = -1;
            MainFile.DebugLog($"[Gauntlet] 合成房间坐标 ({c.col},{c.row}) 不参与投票，已忽略");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[Gauntlet] RemapVoteSource 失败: {ex.Message}");
        }
    }

    /// <summary>离开合成房间时收尾。</summary>
    public static void CompleteSyntheticRoom(MapPointType type)
    {
        try
        {
            if (_pendingRoomCount <= 0) return;
            var state = RunStateAccessor.GetCurrentState();
            if (state?.Map?.SecondBossMapPoint == null) return;

            // 还有下一间 → 继续；否则整段结束
            var next = _pendingStep + 1;
            if (next < _pendingRoomCount)
            {
                _pendingStep = next;
                MainFile.DebugLog($"[Gauntlet] 合成房间 {type} 完成 → 下一间 index={next}");
            }
            else
            {
                _pendingStep = -1;
                MainFile.DebugLog($"[Gauntlet] 合成房间 {type} 完成 → 序列结束，可前往第二个 boss");
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[Gauntlet] CompleteSyntheticRoom 失败: {ex.Message}");
        }
    }
    /// <summary>读一个属性（可能是 protected/private，只能反射）。</summary>
    private static object? GetProp(object target, string propName)
    {
        try
        {
            var pi = AccessTools.Property(target.GetType(), propName)
                     ?? AccessTools.Property(target.GetType().BaseType, propName);
            return pi?.GetValue(target);
        }
        catch
        {
            return null;
        }
    }
    /// <summary>MapPoint.coord 是私有字段且无 setter，只能反射写。</summary>
    private static readonly FieldInfo? CoordField = AccessTools.Field(typeof(MapPoint), "coord");
}

// ============================================================
// 注意：本文件只保留 SyntheticHearth 工具类。
// 所有 Harmony patch 入口都搬到了 BossGauntletStylePatches.cs（现按职责拆成四个类：
// BossGauntletRunPatches / BossGauntletMapScreenPatches / BossGauntletTravelPatches /
// SyntheticRoomExitPatches —— 一个类里某个目标失效只废掉那个类，不再连带全部地图注入）。
// （1:1 对齐工坊模组 Boss Gauntlet 的 10 个 patch 面）。
// ============================================================

// ============================================================
// GetPoint 兜底解析：让合成房间的坐标**查得到点**
//
// 2026-11-22 用户实测：普通火堆正常，只有双 BOSS 之间那个合成火堆必崩，
// 而崩溃点根本不在角色动画（我们的取证行 _Ready 结束 已经打出来了），是在房间起来之后。
// 根因就是合成坐标在地图数据里**不存在**：ActMap.GetPoint(coord) 返回 null，
// 任何"按当前坐标取点"的原版/其它 mod 代码都会拿到 null。
// 这里补一个 postfix 兜底 —— 原版优先，只有原版解析不到时才返回我们的点。
// ============================================================
[HarmonyPatch(typeof(ActMap), "GetPoint", typeof(int), typeof(int))]
internal static class SyntheticPointResolvePatch
{
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Low)]
    private static void Postfix(ActMap __instance, int col, int row, ref MapPoint __result)
    {
        if (__result != null) return;
        if (!PatchScope.IsEnabled) return;

        if (SyntheticHearth.TryGetDataPoint(__instance, new MapCoord(col, row), out var point))
            __result = point;
    }
}
