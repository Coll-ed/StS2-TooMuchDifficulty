using Mono.Cecil;
using Mono.Cecil.Cil;

// ModFixer <modDll> <gameDll> <outDll> <rule...>
//
// 给"作者没跟上版本"的第三方 mod 做**最小 IL 后补**（curated backport）：只改目标调用点。
//
// 规则：
//   --upgrade-internal-silent   CardModel.UpgradeInternal()  → UpgradeInternal(bool silent=false)
//                                （0.113 的实现无条件触发 Upgraded，等价 silent=false，忠实还原）
//   --localparty                LocalParty 0.7.6 的 5 处 0.114 断点：
//                                1) ActChangeSynchronizer.OnPlayerReady(Player) → (Player, actIndex=runState.CurrentActIndex)
//                                   （原版 SetLocalPlayerReady 传的就是 CurrentActIndex，见其 IL）
//                                2) MerchantInventory.get_AllEntries() 返回值 IEnumerable → List（重定向到新 getter）
//                                3) RunManager.OnEnded(bool) 返回值 SerializableRun → PostRunProgressUpdateResult
//                                   （调用点后面紧跟 pop，返回值没人用，安全）
//                                4) MerchantRoom.get_Inventories()（属性已删除）两处：
//                                   a. `slotIndex < room.Inventories.Count` → 上界换成 int.MaxValue（只保留 >=0 检查）
//                                   b. `room.Inventories[slotIndex]` → MerchantSynchronizer.GetInventoryFor(player)
//   --report                    只报告不改

var modPath = args[0];
var gamePath = args[1];
var outPath = args[2];
var rules = args.Skip(3).ToHashSet();

var resolver = new DefaultAssemblyResolver();
foreach (var d in new[] { Path.GetDirectoryName(Path.GetFullPath(modPath))!, Path.GetDirectoryName(Path.GetFullPath(gamePath))! }.Distinct())
    if (Directory.Exists(d)) resolver.AddSearchDirectory(d);

var game = AssemblyDefinition.ReadAssembly(gamePath, new ReaderParameters { AssemblyResolver = resolver });
var mod = AssemblyDefinition.ReadAssembly(modPath, new ReaderParameters { AssemblyResolver = resolver });
var G = game.MainModule;

MethodDefinition Need(string type, string name, params string[] paramTypes)
{
    var t = G.GetType(type) ?? throw new InvalidOperationException($"找不到类型 {type}");
    var m = t.Methods.FirstOrDefault(x => x.Name == name && x.Parameters.Count == paramTypes.Length
        && x.Parameters.Select(p => p.ParameterType.Name).SequenceEqual(paramTypes))
        ?? throw new InvalidOperationException($"找不到 {type}::{name}({string.Join(",", paramTypes)})");
    return m;
}

int patched = 0;
var log = new List<string>();

// ---------- 1) CardModel.UpgradeInternal() → (bool silent=false) ----------
if (rules.Contains("--upgrade-internal-silent"))
{
    var target = Need("MegaCrit.Sts2.Core.Models.CardModel", "UpgradeInternal", "Boolean");
    var imported = mod.MainModule.ImportReference(target);
    foreach (var (type, method, body, il) in Bodies())
    {
        for (var i = 0; i < body.Instructions.Count; i++)
        {
            if (body.Instructions[i].Operand is not MethodReference mr) continue;
            if (mr.Name != "UpgradeInternal" || mr.DeclaringType.FullName != "MegaCrit.Sts2.Core.Models.CardModel" || mr.Parameters.Count != 0) continue;
            body.Instructions[i].Operand = imported;
            il.InsertBefore(body.Instructions[i], il.Create(OpCodes.Ldc_I4_0));
            patched++; log.Add($"UpgradeInternal → (false) @ {type.FullName}::{method.Name}");
            i++;
        }
    }
}

// ---------- 2) LocalParty 的五处断点 ----------
if (rules.Contains("--localparty"))
{
    var onPlayerReady = mod.MainModule.ImportReference(Need("MegaCrit.Sts2.Core.Multiplayer.Game.ActChangeSynchronizer", "OnPlayerReady", "Player", "Int32"));
    var currentActIndex = mod.MainModule.ImportReference(Need("MegaCrit.Sts2.Core.Runs.RunState", "get_CurrentActIndex"));
    var allEntries = mod.MainModule.ImportReference(Need("MegaCrit.Sts2.Core.Entities.Merchant.MerchantInventory", "get_AllEntries"));
    var onEnded = mod.MainModule.ImportReference(Need("MegaCrit.Sts2.Core.Runs.RunManager", "OnEnded", "Boolean"));
    var getMerchantSync = mod.MainModule.ImportReference(Need("MegaCrit.Sts2.Core.Runs.RunManager", "get_MerchantSynchronizer"));
    var runManagerInstance = mod.MainModule.ImportReference(Need("MegaCrit.Sts2.Core.Runs.RunManager", "get_Instance"));
    var getInventoryFor = mod.MainModule.ImportReference(Need("MegaCrit.Sts2.Core.Multiplayer.Game.MerchantSynchronizer", "GetInventoryFor", "Player"));

    foreach (var (type, method, body, il) in Bodies())
    {
        for (var i = 0; i < body.Instructions.Count; i++)
        {
            var instr = body.Instructions[i];
            if (instr.Operand is not MethodReference mr) continue;

            // 1) OnPlayerReady(Player) → (Player, CurrentActIndex)
            if (mr.Name == "OnPlayerReady" && mr.Parameters.Count == 1
                && mr.DeclaringType.FullName == "MegaCrit.Sts2.Core.Multiplayer.Game.ActChangeSynchronizer")
            {
                instr.Operand = onPlayerReady;
                il.InsertBefore(instr, il.Create(OpCodes.Ldloc_0));      // RunState 在 local 0（见其 IL）
                il.InsertBefore(instr, il.Create(OpCodes.Callvirt, currentActIndex));
                patched++; log.Add($"OnPlayerReady(+actIndex) @ {type.FullName}::{method.Name}");
                i += 2;
                continue;
            }

            // 2) get_AllEntries() 返回类型变了：直接重定向到新 getter
            if (mr.Name == "get_AllEntries" && mr.DeclaringType.FullName == "MegaCrit.Sts2.Core.Entities.Merchant.MerchantInventory")
            {
                instr.Operand = allEntries;
                patched++; log.Add($"get_AllEntries → List @ {type.FullName}::{method.Name}");
                continue;
            }

            // 3) OnEnded(bool) 返回类型变了（调用点后面是 pop，安全）
            if (mr.Name == "OnEnded" && mr.Parameters.Count == 1 && mr.DeclaringType.FullName == "MegaCrit.Sts2.Core.Runs.RunManager")
            {
                instr.Operand = onEnded;
                patched++; log.Add($"OnEnded → PostRunProgressUpdateResult @ {type.FullName}::{method.Name}");
                continue;
            }

            // 4) MerchantRoom.get_Inventories()：属性被删，按上下文分两种
            if (mr.Name == "get_Inventories" && mr.DeclaringType.FullName == "MegaCrit.Sts2.Core.Rooms.MerchantRoom")
            {
                var next = i + 2 < body.Instructions.Count ? body.Instructions[i + 2] : null;  // 中间是 ldloc.1 / get_Item 之类
                var next1 = i + 1 < body.Instructions.Count ? body.Instructions[i + 1] : null;

                // a) 后面接 get_Count：把上界换成 int.MaxValue（只保留 slotIndex >= 0 检查）
                if (next1?.Operand is MethodReference n1 && n1.Name == "get_Count" && n1.DeclaringType.Name.StartsWith("List"))
                {
                    instr.OpCode = OpCodes.Ldc_I4;
                    instr.Operand = int.MaxValue;
                    next1.OpCode = OpCodes.Nop; next1.Operand = null;
                    patched++; log.Add($"Inventories.Count → int.MaxValue @ {type.FullName}::{method.Name}");
                    continue;
                }

                // b) 后面接 List::get_Item(索引)：换成 MerchantSynchronizer.GetInventoryFor(player)
                var listItem = body.Instructions.Skip(i + 1).Take(3).Select(x => x.Operand as MethodReference)
                    .FirstOrDefault(x => x != null && x.Name == "get_Item");
                if (listItem != null)
                {
                    // 原序列：ldloc.0(room) | get_Inventories | ldloc.1(slot) | List::get_Item   —— 4 条
                    // 新序列：RunManager.get_Instance | get_MerchantSynchronizer | ldarg.0(player) | GetInventoryFor
                    int idx = body.Instructions.IndexOf(instr);
                    var seq = body.Instructions.Skip(idx - 1).Take(4).ToList();   // 含前面的 ldloc.0
                    if (seq.Count == 4)
                    {
                        seq[0].OpCode = OpCodes.Call; seq[0].Operand = runManagerInstance;
                        seq[1].OpCode = OpCodes.Callvirt; seq[1].Operand = getMerchantSync;
                        seq[2].OpCode = OpCodes.Ldarg_0; seq[2].Operand = null;
                        seq[3].OpCode = OpCodes.Callvirt; seq[3].Operand = getInventoryFor;
                        patched++; log.Add($"Inventories[i] → GetInventoryFor(player) @ {type.FullName}::{method.Name}");
                        i += 3;
                        continue;
                    }
                }
                log.Add($"!! 未识别的 Inventories 用法 @ {type.FullName}::{method.Name}");
            }
        }
    }
}

// ---------- 3) 泛用：丢掉对"游戏已删除类型"的 isinst / castclass ----------
// 用法：--drop-type:MegaCrit.Sts2.Core.Models.Cards.RapidShot
// 语义：类型在 0.114 里没了 → `x is T` 永远不成立，等价于把结果换成 null；
//       但 isinst 会消耗栈上的对象引用，所以必须 "pop + ldnull" 两条，不能只换成 ldnull。
foreach (var rule in rules.Where(r => r.StartsWith("--drop-type:", StringComparison.Ordinal)))
{
    var target = rule["--drop-type:".Length..];
    foreach (var (type, method, body, il) in Bodies())
    {
        for (var i = 0; i < body.Instructions.Count; i++)
        {
            var instr = body.Instructions[i];
            if (instr.Operand is not TypeReference tr) continue;
            if (tr.FullName != target && tr.GetElementType().FullName != target) continue;

            if (instr.OpCode == OpCodes.Isinst)
            {
                instr.OpCode = OpCodes.Pop; instr.Operand = null;
                il.InsertAfter(instr, il.Create(OpCodes.Ldnull));
                patched++; log.Add($"isinst {target} → pop+ldnull @ {type.FullName}::{method.Name}");
            }
            else if (instr.OpCode == OpCodes.Castclass)
            {
                instr.OpCode = OpCodes.Nop; instr.Operand = null;
                patched++; log.Add($"castclass {target} → nop @ {type.FullName}::{method.Name}");
            }
            else
            {
                patched++; log.Add($"!! 未处理的引用 {instr.OpCode} {target} @ {type.FullName}::{method.Name}");
            }
        }
    }
}

mod.Write(outPath);
Console.WriteLine($"patched={patched}  out={outPath}");
foreach (var l in log) Console.WriteLine($"  {l}");
return patched == 0 ? 3 : 0;

IEnumerable<(TypeDefinition type, MethodDefinition method, MethodBody body, ILProcessor il)> Bodies()
{
    foreach (var type in mod.MainModule.Types.SelectMany(Flatten))
    foreach (var method in type.Methods)
    {
        if (!method.HasBody) continue;
        yield return (type, method, method.Body, method.Body.GetILProcessor());
    }
}

static IEnumerable<TypeDefinition> Flatten(TypeDefinition t)
{
    yield return t;
    foreach (var n in t.NestedTypes.SelectMany(Flatten)) yield return n;
}
