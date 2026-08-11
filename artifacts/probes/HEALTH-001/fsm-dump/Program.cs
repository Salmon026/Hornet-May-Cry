using AssetsTools.NET;
using AssetsTools.NET.Extra;
using AddressablesTools;
using AddressablesTools.Catalog;
using FSMExpress.Common.Assets;
using FSMExpress.Common.Document;
using FSMExpress.Common.Logic.Util;
using FSMExpress.PlayMaker;

string gameData = args.Length > 0
    ? args[0]
    : @"C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data";
string classData = args.Length > 1
    ? args[1]
    : Path.Combine(AppContext.BaseDirectory, "classdata.tpk");
string outDir = args.Length > 2 ? args[2] : Path.Combine(Directory.GetCurrentDirectory(), "out");
Directory.CreateDirectory(outDir);

string aa = Path.Combine(gameData, "StreamingAssets", "aa", "StandaloneWindows64");
string aaRoot = Path.Combine(gameData, "StreamingAssets", "aa");
string monoBundlePath = Directory.GetFiles(aa, "*_monoscripts.bundle").FirstOrDefault()
    ?? throw new Exception("monoscripts bundle not found");
string hudBundlePath = Path.Combine(aa, "hud_assets_all.bundle");

var manager = new AssetsManager();
manager.UseMonoTemplateFieldCache = true;
manager.UseTemplateFieldCache = true;
manager.UseQuickLookup = true;
manager.LoadClassPackage(classData);

// FSMExpress requirement: load monoscripts bundle before scene bundles.
var monoBun = manager.LoadBundleFile(monoBundlePath);
manager.LoadBundleMainFile(monoBun);

var catalog = TryLoadCatalog(aaRoot);
Console.WriteLine($"catalog: {(catalog is null ? "null" : catalog.Resources.Count.ToString())} resource keys");
if (catalog is not null)
{
    Console.WriteLine("  sample keys: " + string.Join(", ", catalog.Resources.Keys.Take(80)));
    foreach (var key in catalog.Resources.Keys)
    {
        string ks = key?.ToString() ?? string.Empty;
        if (!ks.Contains("Camera", StringComparison.OrdinalIgnoreCase)
            && !ks.Contains("Hud", StringComparison.OrdinalIgnoreCase)
            && !ks.Contains("Health", StringComparison.OrdinalIgnoreCase)
            && !ks.Contains("Mask", StringComparison.OrdinalIgnoreCase))
            continue;
        foreach (var rloc in catalog.Resources[key])
        {
            string ids = string.Join(", ", (rloc.Dependencies ?? []).Select(d => d.InternalId));
            Console.WriteLine($"  resource '{key}' -> provider={rloc.ProviderId} internal={rloc.InternalId} deps=[{ids}]");
        }
    }
}
var catalogDeps = catalog is null ? null : BuildCatalogDepLookup(catalog, aaRoot);
LoadCatalogDeps(manager, catalogDeps, hudBundlePath, aaRoot);
Console.WriteLine($"after catalog deps: bundles={manager.BundleLookup.Count} files={manager.FileLookup.Count}");

var targetBundles = new List<string>();
foreach (var extra in args.Skip(3))
{
    if (Directory.Exists(extra))
        targetBundles.AddRange(Directory.GetFiles(extra, "*.bundle"));
    else
        targetBundles.Add(Path.GetFullPath(extra));
}
if (targetBundles.Count == 0)
    targetBundles.Add(hudBundlePath);

var indexLines = new List<string>();
var allLines = new List<string>();
var healthLines = new List<string>();
var totalFsms = 0;
foreach (var bundlePath in targetBundles)
{
    LoadCatalogDeps(manager, catalogDeps, bundlePath, aaRoot);
    Console.WriteLine($"===== bundle: {Path.GetFileName(bundlePath)} =====");
    var bun = manager.LoadBundleFile(bundlePath);
    foreach (var dirInf in bun.file.BlockAndDirInfo.DirectoryInfos)
        Console.WriteLine($"  {dirInf.Name} flags={dirInf.Flags}");

    var fsmEntries = new List<(string GoName, string FsmName, AssetsFileInstance File, AssetFileInfo Info)>();
    foreach (var dirInf in bun.file.BlockAndDirInfo.DirectoryInfos)
    {
        if ((dirInf.Flags & 4) == 0 || dirInf.Name.EndsWith(".sharedAssets"))
            continue;
        var subInst = manager.LoadAssetsFileFromBundle(bun, dirInf.Name);
        if (subInst is null)
            continue;
        manager.LoadClassDatabase(subInst);
        manager.LoadMonoBehaviours(subInst);
        LoadDependencies(manager, subInst, aa);

        var namer = new AfAssetNamer(manager, subInst);
        Console.WriteLine($"file {dirInf.Name}: assets={subInst.file.AssetInfos.Count} scriptTypes={subInst.file.Metadata.ScriptTypes.Count}");
        foreach (var info in subInst.file.AssetInfos)
        {
            if (info.TypeId != (int)AssetClassID.MonoBehaviour)
                continue;
            var (asm, ns, cls) = GetMonoClass(manager, subInst, info);
            if (asm == "PlayMaker.dll" && ns == "" && cls == "PlayMakerFSM")
            {
                string fsmName = GetFsmNameFast(manager, subInst, info, namer);
                string goName = namer.GetName(0, GetGoPathId(manager, subInst, info)) ?? "<Unknown GO>";
                fsmEntries.Add((goName, fsmName, subInst, info));
            }
        }
    }

    fsmEntries.Sort((a, b) => string.Compare($"{a.GoName}|{a.FsmName}", $"{b.GoName}|{b.FsmName}", StringComparison.Ordinal));
    Console.WriteLine($"FSMs in bundle: {fsmEntries.Count}");
    totalFsms += fsmEntries.Count;
    if (fsmEntries.Count == 0)
        continue;

    indexLines.Add($"===== {Path.GetFileName(bundlePath)} =====");
    allLines.Add($"===== {Path.GetFileName(bundlePath)} =====");
    healthLines.Add($"===== {Path.GetFileName(bundlePath)} =====");
    foreach (var entry in fsmEntries)
    {
        indexLines.Add($"{entry.GoName} | {entry.FsmName}");
        var fsm = LoadFsm(manager, entry.File, entry.Info);
        var text = DumpFsm(fsm);
        allLines.Add(text);
        if (IsHealthRelated(entry.GoName, entry.FsmName, fsm))
            healthLines.Add(text);
    }
}

File.WriteAllLines(Path.Combine(outDir, "fsm-index.txt"), indexLines);
File.WriteAllText(Path.Combine(outDir, "hud-fsms-all.txt"), string.Join("\n\n", allLines));
File.WriteAllText(Path.Combine(outDir, "hud-fsms-health.txt"), string.Join("\n\n", healthLines));
Console.WriteLine($"FSMs total: {totalFsms}; index={Path.Combine(outDir, "fsm-index.txt")}");
Console.WriteLine($"all={Path.Combine(outDir, "hud-fsms-all.txt")}");
Console.WriteLine($"health={Path.Combine(outDir, "hud-fsms-health.txt")}");

static string GetFsmNameFast(AssetsManager manager, AssetsFileInstance fileInst, AssetFileInfo info, AfAssetNamer namer)
{
    var fsmTemp = manager.GetTemplateBaseField(fileInst, info);
    int nameIndex = fsmTemp.Children.FindIndex(c => c.Name == "name");
    if (nameIndex != -1)
        fsmTemp.Children.RemoveRange(nameIndex + 1, fsmTemp.Children.Count - (nameIndex + 1));

    AssetTypeValueField monoBf;
    lock (fileInst.LockReader)
    {
        monoBf = fsmTemp.MakeValue(fileInst.file.Reader, info.GetAbsoluteByteOffset(fileInst.file));
    }
    return monoBf["fsm"]["name"].AsString;
}

static long GetGoPathId(AssetsManager manager, AssetsFileInstance fileInst, AssetFileInfo info)
{
    var fsmTemp = manager.GetTemplateBaseField(fileInst, info);
    int nameIndex = fsmTemp.Children.FindIndex(c => c.Name == "name");
    if (nameIndex != -1)
        fsmTemp.Children.RemoveRange(nameIndex + 1, fsmTemp.Children.Count - (nameIndex + 1));

    AssetTypeValueField monoBf;
    lock (fileInst.LockReader)
    {
        monoBf = fsmTemp.MakeValue(fileInst.file.Reader, info.GetAbsoluteByteOffset(fileInst.file));
    }
    return monoBf["m_GameObject"]["m_PathID"].AsLong;
}

static (string Asm, string Ns, string Cls) GetMonoClass(AssetsManager manager, AssetsFileInstance fileInst, AssetFileInfo info)
{
    try
    {
        var temp = manager.GetTemplateBaseField(fileInst, info);
        AssetTypeValueField monoBf;
        lock (fileInst.LockReader)
        {
            monoBf = temp.MakeValue(fileInst.file.Reader, info.GetAbsoluteByteOffset(fileInst.file));
        }
        var scriptPtr = monoBf["m_Script"];
        var ext = manager.GetExtAsset(fileInst, scriptPtr["m_FileID"].AsInt, scriptPtr["m_PathID"].AsLong);
        var scriptBf = ext.baseField;
        if (scriptBf is null)
            return ("", "", "");
        return (scriptBf["m_AssemblyName"].AsString, scriptBf["m_Namespace"].AsString, scriptBf["m_ClassName"].AsString);
    }
    catch
    {
        return ("", "", "");
    }
}

static void LoadDependencies(AssetsManager manager, AssetsFileInstance fileInst, string aaPath)
{
    foreach (var ext in fileInst.file.Metadata.Externals)
    {
        string depName = Path.GetFileName(ext.PathName);
        if (string.IsNullOrEmpty(depName))
            continue;
        string lookup = AssetsManager.GetFileLookupKey(depName);
        if (manager.BundleLookup.ContainsKey(lookup) || manager.FileLookup.ContainsKey(lookup))
            continue;
        string full = FindFileRecursive(aaPath, depName);
        if (full is null)
        {
            Console.WriteLine($"  dependency missing: {depName}");
            continue;
        }
        var depBun = manager.LoadBundleFile(full);
        manager.LoadBundleMainFile(depBun);
    }
}

static ContentCatalogData? TryLoadCatalog(string aaRoot)
{
    string catalogPath = Path.Combine(aaRoot, "catalog.bin");
    if (!File.Exists(catalogPath))
        catalogPath = Path.Combine(aaRoot, "catalog.json");
    if (!File.Exists(catalogPath))
        return null;

    CatalogFileType type;
    using (var fs = File.OpenRead(catalogPath))
        type = AddressablesCatalogFileParser.GetCatalogFileType(fs);
    return type switch
    {
        CatalogFileType.Json => AddressablesCatalogFileParser.FromJsonString(File.ReadAllText(catalogPath)),
        CatalogFileType.Binary => AddressablesCatalogFileParser.FromBinaryData(File.ReadAllBytes(catalogPath)),
        _ => null,
    };
}

static Dictionary<string, List<string>> BuildCatalogDepLookup(ContentCatalogData catalog, string aaRoot)
{
    var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
    foreach (var kv in catalog.Resources)
    {
        foreach (var rsrcLoc in kv.Value)
        {
            if (rsrcLoc.ProviderId != "UnityEngine.ResourceManagement.ResourceProviders.BundledAssetProvider")
                continue;

            List<ResourceLocation>? locDeps = rsrcLoc.Dependencies;
            if (locDeps is null && rsrcLoc.DependencyKey is not null)
                locDeps = catalog.Resources.TryGetValue(rsrcLoc.DependencyKey, out var v) ? v : null;
            if (locDeps is null || locDeps.Count < 1)
                continue;

            string baseBundlePath = CatalogPathToAbsolutePath(locDeps[0].InternalId, aaRoot);
            if (!map.TryGetValue(baseBundlePath, out var depPaths))
            {
                depPaths = new List<string>();
                map[baseBundlePath] = depPaths;
            }
            for (int i = 1; i < locDeps.Count; i++)
            {
                string depPath = CatalogPathToAbsolutePath(locDeps[i].InternalId, aaRoot);
                if (!depPaths.Contains(depPath, StringComparer.OrdinalIgnoreCase))
                    depPaths.Add(depPath);
            }
        }
    }
    return map;
}

static string CatalogPathToAbsolutePath(string catalogPath, string aaRoot)
{
    return Path.GetFullPath(catalogPath
        .Replace("{UnityEngine.AddressableAssets.Addressables.RuntimePath}", aaRoot)
        .Replace('\\', '/'));
}

static void LoadCatalogDeps(AssetsManager manager, Dictionary<string, List<string>>? deps, string bundlePath, string aaRoot)
{
    if (deps is null)
        return;
    string keyPath = CatalogPathToAbsolutePath(bundlePath, aaRoot);
    if (!deps.TryGetValue(keyPath, out var depPaths))
        return;
    foreach (var depPath in depPaths)
    {
        string key = AssetsManager.GetFileLookupKey(depPath);
        if (!manager.BundleLookup.ContainsKey(key))
        {
            var depBun = manager.LoadBundleFile(depPath);
            manager.LoadBundleMainFile(depBun);
        }
    }
}

static string? FindFileRecursive(string root, string name)
{
    foreach (var f in Directory.EnumerateFiles(root, name, SearchOption.AllDirectories))
        return f;
    return null;
}

static FsmPlaymaker LoadFsm(AssetsManager manager, AssetsFileInstance fileInst, AssetFileInfo info)
{
    var ext = manager.GetExtAsset(fileInst, 0, info.PathId);
    var fsmBaseField = ext.baseField!;
    var fsmFileInst = ext.file;
    var namer = new AfAssetNamer(manager, fsmFileInst);
    var fsmAssetField = new AfAssetField(fsmBaseField["fsm"], namer);

    AfAssetField? tmplFsmAssetField = null;
    if (!fsmBaseField["fsmTemplate"].IsDummy)
    {
        var fsmTmplPtrField = AssetPPtr.FromField(fsmBaseField["fsmTemplate"]);
        if (!fsmTmplPtrField.IsNull())
        {
            var fsmTmplExt = manager.GetExtAsset(fsmFileInst, fsmTmplPtrField.FileId, fsmTmplPtrField.PathId);
            if (fsmTmplExt.baseField is not null)
            {
                var tmplFsmBaseField = fsmTmplExt.baseField;
                var tmplNamer = new AfAssetNamer(manager, fsmTmplExt.file);
                tmplFsmAssetField = new AfAssetField(tmplFsmBaseField["fsm"], tmplNamer);
            }
        }
    }

    var fsm = new FsmPlaymaker(fsmAssetField, tmplFsmAssetField);
    var goPtr = fsmBaseField["m_GameObject"];
    fsm.GoName = namer.GetName(goPtr["m_FileID"].AsInt, goPtr["m_PathID"].AsLong) ?? "<Unknown GO>";
    return fsm;
}

static bool IsHealthRelated(string goName, string fsmName, FsmPlaymaker fsm)
{
    string hay = goName + "|" + fsmName;
    foreach (string kw in new[] { "health", "blue", "mask", "heal", "hud", "white", "poison" })
    {
        if (hay.Contains(kw, StringComparison.OrdinalIgnoreCase))
            return true;
    }
    foreach (var st in fsm.States)
    {
        if (st.Name.Contains("blue", StringComparison.OrdinalIgnoreCase)
            || st.Name.Contains("health", StringComparison.OrdinalIgnoreCase)
            || st.Name.Contains("heal", StringComparison.OrdinalIgnoreCase)
            || st.Name.Contains("mask", StringComparison.OrdinalIgnoreCase))
            return true;
    }
    return false;
}

static string DumpFsm(FsmPlaymaker fsm)
{
    var sb = new System.Text.StringBuilder();
    sb.AppendLine($"FSM: {fsm.Name}  GO: {fsm.GoName}  version={fsm.Version}  startState={fsm.StartState?.Name}");
    sb.AppendLine("EVENTS:");
    foreach (var ev in fsm.Events)
        sb.AppendLine($"  {ev.Name} (system={ev.IsSystemEvent}, global={ev.IsGlobal})");
    sb.AppendLine("GLOBAL TRANSITIONS:");
    foreach (var gt in fsm.GlobalTransitions)
        sb.AppendLine($"  [{gt.Event.Name}] -> {gt.ToState}");
    sb.AppendLine("VARIABLES:");
    DumpVars(sb, "float", fsm.Variables.FloatVariables);
    DumpVars(sb, "int", fsm.Variables.IntVariables);
    DumpVars(sb, "bool", fsm.Variables.BoolVariables);
    DumpVars(sb, "string", fsm.Variables.StringVariables);
    DumpVars(sb, "vector2", fsm.Variables.Vector2Variables);
    DumpVars(sb, "vector3", fsm.Variables.Vector3Variables);
    DumpVars(sb, "color", fsm.Variables.ColorVariables);
    DumpVars(sb, "rect", fsm.Variables.RectVariables);
    DumpVars(sb, "quaternion", fsm.Variables.QuaternionVariables);
    DumpVars(sb, "gameObject", fsm.Variables.GameObjectVariables);
    DumpVars(sb, "object", fsm.Variables.ObjectVariables);
    DumpVars(sb, "material", fsm.Variables.MaterialVariables);
    DumpVars(sb, "texture", fsm.Variables.TextureVariables);
    foreach (var v in fsm.Variables.EnumVariables)
        sb.AppendLine($"  enum {v.Name} = {v}");
    foreach (var v in fsm.Variables.ArrayVariables)
        sb.AppendLine($"  array {v.Name} = {v}");

    var doc = fsm.MakeDocument();
    for (int i = 0; i < fsm.States.Count; i++)
    {
        var st = fsm.States[i];
        var node = i < doc.Nodes.Count ? doc.Nodes[i] : null;
        sb.AppendLine($"STATE: {st.Name}{(st == fsm.StartState ? " [START]" : "")}");
        foreach (var tr in st.Transitions)
            sb.AppendLine($"  -> [{tr.Event.Name}] -> {tr.ToState}");
        if (node is null)
            continue;
        foreach (var field in node.Fields)
        {
            if (field is FsmDocumentNodeClassField cf)
                sb.AppendLine($"  ACTION: {cf.TypeRef.ClassName} enabled={cf.IsEnabled}");
            else if (field is FsmDocumentNodeDataField df)
                sb.AppendLine($"    {df.Key}: {df.Value.DisplayType} = {df.Value.DisplayString}");
        }
    }
    return sb.ToString().TrimEnd();
}

static void DumpVars(System.Text.StringBuilder sb, string type, System.Collections.IEnumerable vars)
{
    foreach (dynamic v in vars)
        sb.AppendLine($"  {type} {v.Name} = {v}");
}
