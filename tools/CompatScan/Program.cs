using Mono.Cecil;

// CompatScan <modDll> <gameDll> [moreSearchDirs...]
// 扫描 mod 程序集里所有 IL 引用（方法/字段/类型），逐个对**新版**游戏程序集解析，
// 把"解析不到"的引用按"所在方法 + 目标签名"列出来 —— 这就是老 mod 在新版上的完整断点清单。
// 与 CrossVersionCompat 的警告互补：它只报"它自己修不了"的，这里报"根本不存在"的。

var modPath = args[0];
var gamePath = args[1];
var searchDirs = new List<string> { Path.GetDirectoryName(Path.GetFullPath(modPath))!, Path.GetDirectoryName(Path.GetFullPath(gamePath))! };
for (var i = 2; i < args.Length; i++) searchDirs.Add(args[i]);

var resolver = new DefaultAssemblyResolver();
foreach (var d in searchDirs.Distinct()) if (Directory.Exists(d)) resolver.AddSearchDirectory(d);

var mod = AssemblyDefinition.ReadAssembly(modPath, new ReaderParameters { AssemblyResolver = resolver });
var md = new MetadataResolver(resolver);

int totalRefs = 0, missing = 0;
var rows = new List<string>();

string Name(MemberReference r) => r switch
{
    MethodReference m => $"{m.DeclaringType.FullName}::{m.Name}({string.Join(",", m.Parameters.Select(p => p.ParameterType.Name))}) -> {m.ReturnType.Name}",
    FieldReference f => $"{f.DeclaringType.FullName}::{f.Name} : {f.FieldType.Name}",
    TypeReference t => $"TYPE {t.FullName}",
    _ => r?.ToString() ?? "?"
};

foreach (var type in mod.MainModule.Types.SelectMany(Flatten))
{
    foreach (var method in type.Methods)
    {
        if (!method.HasBody) continue;
        foreach (var instr in method.Body.Instructions)
        {
            MemberReference? r = instr.Operand switch
            {
                MethodReference mr => mr,
                FieldReference fr => fr,
                TypeReference tr when instr.OpCode == Mono.Cecil.Cil.OpCodes.Isinst
                                     || instr.OpCode == Mono.Cecil.Cil.OpCodes.Castclass
                                     || instr.OpCode == Mono.Cecil.Cil.OpCodes.Newarr
                                     || instr.OpCode == Mono.Cecil.Cil.OpCodes.Box => tr,
                _ => null
            };
            if (r == null) continue;

            var scope = r.DeclaringType?.Scope?.ToString() ?? "";
            // 只看引用"游戏本体"及已知依赖的；mod 自己内部引用不参与
            var isGameish = scope.Contains("sts2") || scope.Contains("BaseLib") || scope.Contains("RitsuLib");
            if (!isGameish) continue;

            totalRefs++;
            bool ok;
            try
            {
                ok = instr.Operand switch
                {
                    MethodReference mr => mr.Resolve() != null,
                    FieldReference fr => fr.Resolve() != null,
                    TypeReference tr => tr.Resolve() != null,
                    _ => true
                };
            }
            catch { ok = false; }

            if (!ok)
            {
                missing++;
                rows.Add($"{type.FullName}::{method.Name}\t{Name(r)}");
            }
        }
    }
}

Console.WriteLine($"mod={Path.GetFileName(modPath)}  scannedGameRefs={totalRefs}  missing={missing}");
foreach (var g in rows.GroupBy(x => x.Split('\t')[1]).OrderByDescending(g => g.Count()))
{
    Console.WriteLine($"\n[{g.Count()}x] {g.Key}");
    foreach (var site in g.Select(x => x.Split('\t')[0]).Distinct().Take(12)) Console.WriteLine($"    at {site}");
}
return missing == 0 ? 0 : 2;

static IEnumerable<TypeDefinition> Flatten(TypeDefinition t)
{
    yield return t;
    foreach (var n in t.NestedTypes.SelectMany(Flatten)) yield return n;
}
