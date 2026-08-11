using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HutongGames.PlayMaker;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 记忆晶石冰像生成器（唯一所有者）。
/// prefab = “Revenge Crystal Hornet”（FSM dump E1：Init Wait→Appear→Idle→Burst→Recycle）。
/// 解析顺序：Addressables 反射加载（资产名 E1，地址 key 标 U）→ 运行时唯一同名对象 → 失败仅禁用本效果。
/// 生成优先 ObjectPoolExtensions.Spawn（E1：HeroController 反编译使用），保证 RecycleSelf 能回收。
/// </summary>
public sealed class RevengeCrystalSpawner
{
    public const string PrefabName = "Revenge Crystal Hornet";
    public const string PrefabPath = "Assets/Prefabs/Heroes/Tools/Revenge Crystal Hornet.prefab";
    public const string SpawnQueueGroupPath =
        "Assets/Data Assets/Spawn Queue Groups/Revenge Crystal Hornet.asset";
    private const int MaxSpawnPerCall = 3;
    private const int SpawnQueueGroupLimit = 3;
    private const float SecondsBetweenStatueSpawns = 0.1f;

    private readonly ManualLogSource _log;
    private GameObject? _prefab;
    private AssetBundle? _prefabBundle;
    private AssetBundle? _spawnQueueGroupBundle;
    private bool _groupLimitRaised;
    private bool _disabled;
    private bool _warnedResolve;
    private bool _warnedSpawn;
    private bool _warnedBundleSearch;
    private bool _prefabBundleLoadFailed;
    private bool _spawnQueueGroupLoadFailed;

    public RevengeCrystalSpawner(ManualLogSource log)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
    }

    /// <summary>场景切换后重试解析 prefab（引用可能随场景卸载失效）。</summary>
    public void OnSceneChanged()
    {
        // AssetBundle 兜底加载的 prefab/group 由我们持有 bundle，跨场景保持有效；
        // Addressables 路径的引用可能在场景卸载后失效，因此只清非 bundle 来源的缓存。
        if (_prefabBundle == null && _spawnQueueGroupBundle == null)
        {
            _prefab = null;
        }
        _groupLimitRaised = false;
        _disabled = false;
    }

    public void Spawn(int count)
    {
        if (count <= 0 || _disabled) return;
        EnsureGroupLimit();
        var hero = HeroController.instance;
        if (hero == null)
        {
            _log.LogDebug("[RevengeCrystalSpawner] spawn skipped: HeroController.instance is null.");
            return;
        }

        var prefab = ResolvePrefab();
        if (prefab == null)
        {
            if (!_warnedResolve)
            {
                _warnedResolve = true;
                _log.LogWarning(
                    $"[RevengeCrystalSpawner] {PrefabName} prefab not resolved; Revenge Crystal white/L2-L3 spawn disabled.");
            }
            return;
        }

        var position = hero.transform.position;
        var amount = Math.Min(count, MaxSpawnPerCall);
        _log.LogInfo($"[RevengeCrystalSpawner] spawning {amount} statue(s) from '{prefab.name}'.");
        for (var i = 0; i < amount; i++)
        {
            try
            {
                var spawned = prefab.Spawn(position, Quaternion.identity);
                if (spawned != null)
                {
                    // 池化实例可能停在 Recycle 且根节点未激活；强制激活并重置 FSM 到出现流程。
                    spawned.SetActive(true);
                    BindHero(spawned, hero.gameObject);
                    ResetStatueFsm(spawned);
                }
            }
            catch (Exception ex)
            {
                if (!_warnedSpawn)
                {
                    _warnedSpawn = true;
                    _log.LogWarning($"[RevengeCrystalSpawner] spawn failed: {ex.Message}");
                }
            }
        }
    }

    /// <summary>
    /// 受伤 L2/L3 额外冰雕入口：每帧生成一个（间隔几帧），并在出现结束后分散到不同偏移，
    /// 避免多个冰雕在同一帧、同一位置堆叠。白槽仍走 <see cref="Spawn"/> 即时生成 1 个。
    /// </summary>
    public void SpawnStaggered(int count)
    {
        if (count <= 0 || _disabled) return;
        EnsureGroupLimit();
        var hero = HeroController.instance;
        if (hero == null)
        {
            _log.LogDebug("[RevengeCrystalSpawner] staggered spawn skipped: HeroController.instance is null.");
            return;
        }

        var prefab = ResolvePrefab();
        if (prefab == null)
        {
            if (!_warnedResolve)
            {
                _warnedResolve = true;
                _log.LogWarning(
                    $"[RevengeCrystalSpawner] {PrefabName} prefab not resolved; staggered spawn disabled.");
            }
            return;
        }

        var amount = Math.Min(count, MaxSpawnPerCall);
        _log.LogInfo($"[RevengeCrystalSpawner] spawning {amount} staggered statue(s) from '{prefab.name}'.");
        hero.StartCoroutine(SpawnStaggeredRoutine(hero, prefab, amount));
    }

    private IEnumerator SpawnStaggeredRoutine(HeroController hero, GameObject prefab, int amount)
    {
        for (var i = 0; i < amount; i++)
        {
            if (i > 0)
            {
                yield return new WaitForSeconds(SecondsBetweenStatueSpawns);
            }

            try
            {
                var spawned = prefab.Spawn(hero.transform.position, Quaternion.identity);
                if (spawned != null)
                {
                    spawned.SetActive(true);
                    BindHero(spawned, hero.gameObject);
                    ResetStatueFsm(spawned);

                    var offset = new Vector3((i + 1) * 0.6f, i % 2 == 0 ? 0.5f : -0.5f, 0f);
                    var offsetter = spawned.AddComponent<RevengeCrystalStatueOffsetter>();
                    offsetter.Init(hero.transform, offset);
                }
            }
            catch (Exception ex)
            {
                if (!_warnedSpawn)
                {
                    _warnedSpawn = true;
                    _log.LogWarning($"[RevengeCrystalSpawner] staggered spawn failed: {ex.Message}");
                }
            }
        }
    }

    private GameObject? ResolvePrefab()
    {
        if (_prefab != null) return _prefab;
        if (_disabled) return null;

        _prefab = LoadViaAddressables();
        if (_prefab == null)
        {
            _prefab = FindUniqueRuntimeObject();
        }
        if (_prefab == null)
        {
            _prefab = LoadViaAssetBundle();
        }
        if (_prefab != null)
        {
            _log.LogInfo($"[RevengeCrystalSpawner] prefab resolved: {_prefab.name}");
        }
        return _prefab;
    }

    /// <summary>
    /// 通过 Addressables 加载 prefab（反射调用，避免引入额外程序集引用）。
    /// “Revenge Crystal Hornet” 这个名字同时是 Spawn Queue Group 资产，可能不是冰像 prefab，
    /// 因此先按 Assets 路径加载，并按 FSM 特征校验；旧名字只作为兼容候选。
    /// 仅初始化/场景切换时调用，不在每帧执行。
    /// </summary>
    private GameObject? LoadViaAddressables()
    {
        try
        {
            foreach (var key in new[] { PrefabPath, PrefabName })
            {
                var loaded = LoadAddressableObject(typeof(GameObject), key) as GameObject;
                if (loaded != null && LooksLikeStatuePrefab(loaded))
                {
                    return loaded;
                }
            }
            return null;
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[RevengeCrystalSpawner] Addressables load failed for '{PrefabName}': {ex.Message}");
            return null;
        }
    }

    private object? LoadAddressableObject(Type assetType, string key)
    {
        try
        {
            var addressablesType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("UnityEngine.AddressableAssets.Addressables", throwOnError: false))
                .FirstOrDefault(t => t != null);
            if (addressablesType == null) return null;

            var candidates = addressablesType
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.Name == "LoadAssetAsync"
                    && m.IsGenericMethodDefinition
                    && m.GetParameters().Length == 1
                    && m.GetParameters()[0].ParameterType == typeof(string))
                .Take(2)
                .ToArray();
            if (candidates.Length != 1) return null;

            var generic = candidates[0].MakeGenericMethod(assetType);
            var handle = generic.Invoke(null, new object[] { key });
            if (handle == null) return null;

            var wait = handle.GetType().GetMethod("WaitForCompletion", Type.EmptyTypes);
            if (wait == null) return null;
            return wait.Invoke(handle, null);
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[RevengeCrystalSpawner] Addressables load failed for '{key}': {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 原版 SpawnQueueGroup.groupLimit 很可能为 1：第二个冰像加入时会把第一个发 SPAWN DEQUEUED 挤爆。
    /// 为了让 L2/L3 的 2/3 个冰像共存，运行时把该组上限抬到 3。
    /// </summary>
    private void EnsureGroupLimit()
    {
        if (_groupLimitRaised) return;
        try
        {
            var groups = ResolveSpawnQueueGroups();
            if (groups.Count == 0) return;

            var field = typeof(SpawnQueueGroup).GetField(
                "groupLimit",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                _log.LogWarning("[RevengeCrystalSpawner] SpawnQueueGroup.groupLimit field not found.");
                return;
            }

            foreach (var group in groups)
            {
                field.SetValue(group, SpawnQueueGroupLimit);
            }
            _groupLimitRaised = true;
            _log.LogInfo(
                $"[RevengeCrystalSpawner] SpawnQueueGroup.groupLimit raised to {SpawnQueueGroupLimit} " +
                $"({groups.Count} instance(s)).");
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[RevengeCrystalSpawner] failed to raise SpawnQueueGroup.groupLimit: {ex.Message}");
        }
    }

    private List<SpawnQueueGroup> ResolveSpawnQueueGroups()
    {
        var groups = new List<SpawnQueueGroup>();
        try
        {
            foreach (var group in Resources.FindObjectsOfTypeAll<SpawnQueueGroup>())
            {
                if (group != null && group.name == PrefabName)
                {
                    groups.Add(group);
                }
            }
        }
        catch (Exception ex)
        {
            if (!_warnedBundleSearch)
            {
                _warnedBundleSearch = true;
                _log.LogWarning($"[RevengeCrystalSpawner] runtime SpawnQueueGroup search failed: {ex.Message}");
            }
        }
        if (groups.Count > 0) return groups;

        try
        {
            foreach (var bundle in AssetBundle.GetAllLoadedAssetBundles())
            {
                if (bundle == null) continue;
                var group = bundle.LoadAsset<SpawnQueueGroup>(SpawnQueueGroupPath);
                if (group == null)
                {
                    group = bundle.LoadAsset<SpawnQueueGroup>(PrefabName);
                }
                if (group != null)
                {
                    groups.Add(group);
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            if (!_warnedBundleSearch)
            {
                _warnedBundleSearch = true;
                _log.LogWarning($"[RevengeCrystalSpawner] loaded-bundle SpawnQueueGroup search failed: {ex.Message}");
            }
        }
        if (groups.Count > 0) return groups;

        if (LoadAddressableObject(typeof(SpawnQueueGroup), PrefabName) is SpawnQueueGroup addressable)
        {
            groups.Add(addressable);
            return groups;
        }

        if (_spawnQueueGroupLoadFailed) return groups;
        try
        {
            var bundlePath = Path.Combine(
                Application.streamingAssetsPath,
                "aa",
                "StandaloneWindows64",
                "dataassets_assets_assets",
                "dataassets",
                "spawnqueuegroups.bundle");
            if (!File.Exists(bundlePath)) return groups;

            var bundle = _spawnQueueGroupBundle;
            if (bundle == null)
            {
                bundle = FindLoadedBundle(Path.GetFileName(bundlePath));
                if (bundle == null) bundle = AssetBundle.LoadFromFile(bundlePath);
                _spawnQueueGroupBundle = bundle;
            }
            if (bundle == null)
            {
                _spawnQueueGroupLoadFailed = true;
                return groups;
            }
            var loaded = bundle.LoadAsset<SpawnQueueGroup>(SpawnQueueGroupPath);
            if (loaded != null)
            {
                groups.Add(loaded);
            }
        }
        catch (Exception ex)
        {
            _spawnQueueGroupLoadFailed = true;
            _log.LogWarning($"[RevengeCrystalSpawner] SpawnQueueGroup bundle load failed: {ex.Message}");
        }
        return groups;
    }

    /// <summary>
    /// 直接读取 localpoolprefabs bundle 中的确切 prefab 路径，作为 Addressables 失败后的确定性兜底。
    /// </summary>
    private GameObject? LoadViaAssetBundle()
    {
        if (_prefabBundleLoadFailed) return null;
        try
        {
            var bundlePath = Path.Combine(
                Application.streamingAssetsPath,
                "aa",
                "StandaloneWindows64",
                "localpoolprefabs_assets_shared.bundle");
            if (!File.Exists(bundlePath)) return null;

            var bundle = _prefabBundle;
            if (bundle == null)
            {
                bundle = FindLoadedBundle(Path.GetFileName(bundlePath));
                if (bundle == null) bundle = AssetBundle.LoadFromFile(bundlePath);
                _prefabBundle = bundle;
            }
            if (bundle == null)
            {
                _prefabBundleLoadFailed = true;
                return null;
            }
            var prefab = bundle.LoadAsset<GameObject>(PrefabPath);
            return prefab != null && LooksLikeStatuePrefab(prefab) ? prefab : null;
        }
        catch (Exception ex)
        {
            _prefabBundleLoadFailed = true;
            _log.LogWarning($"[RevengeCrystalSpawner] AssetBundle load failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 游戏/Addressables 通常已加载同名 bundle；直接 LoadFromFile 会触发
    /// “another AssetBundle with the same files is already loaded”错误。
    /// 先按文件名查找已加载 bundle 并复用，找不到才自行加载。
    /// </summary>
    private AssetBundle? FindLoadedBundle(string fileName)
    {
        try
        {
            foreach (var bundle in AssetBundle.GetAllLoadedAssetBundles())
            {
                if (bundle != null && string.Equals(bundle.name, fileName, StringComparison.OrdinalIgnoreCase))
                {
                    return bundle;
                }
            }

            var stem = Path.GetFileNameWithoutExtension(fileName);
            foreach (var bundle in AssetBundle.GetAllLoadedAssetBundles())
            {
                if (bundle != null && bundle.name.IndexOf(stem, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return bundle;
                }
            }
        }
        catch (Exception ex)
        {
            if (!_warnedBundleSearch)
            {
                _warnedBundleSearch = true;
                _log.LogWarning($"[RevengeCrystalSpawner] loaded-bundle search failed: {ex.Message}");
            }
        }
        return null;
    }

    /// <summary>校验是“冰像本体”而不是同名 Spawn Queue Group：FSM 名 FSM，且含冰像专属变量。</summary>
    private static bool LooksLikeStatuePrefab(GameObject candidate)
    {
        if (candidate == null) return false;
        var fsm = candidate.GetComponent<PlayMakerFSM>();
        if (fsm == null) return false;
        if (!string.Equals(fsm.FsmName, "FSM", StringComparison.Ordinal)) return false;
        return fsm.FsmVariables.FindFsmGameObject("Form Antic Pt") != null
            || fsm.FsmVariables.FindFsmGameObject("Enemy Damager") != null;
    }

    /// <summary>运行时按唯一名称定位池内对象；多匹配视为歧义并禁用，遵守“不取第一个反射结果”约束。</summary>
    private GameObject? FindUniqueRuntimeObject()
    {
        try
        {
            var matches = Resources.FindObjectsOfTypeAll<GameObject>()
                .Where(g => g != null && g.name == PrefabName)
                .Take(2)
                .ToArray();
            if (matches.Length == 1) return matches[0];
            if (matches.Length > 1)
            {
                _disabled = true;
                _log.LogWarning($"[RevengeCrystalSpawner] multiple '{PrefabName}' objects found; spawn disabled (ambiguous).");
            }
            return null;
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[RevengeCrystalSpawner] runtime object search failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>FSM dump 中冰像的 MatchScaleSign/SetPositionToObject2D 引用 Hero；若变量存在则绑定。</summary>
    private static void BindHero(GameObject spawned, GameObject hero)
    {
        if (spawned == null || hero == null) return;
        var fsm = spawned.GetComponent<PlayMakerFSM>();
        if (fsm == null) return;
        var variable = fsm.FsmVariables.FindFsmGameObject("Hero")
            ?? FsmVariables.GlobalVariables.FindFsmGameObject("Hero");
        if (variable != null) variable.Value = hero;
    }

    /// <summary>把冰像 FSM 重置到 Init Wait，确保从对象池复用后重新走“出现→待机→爆炸”流程。</summary>
    private static void ResetStatueFsm(GameObject statue)
    {
        if (statue == null) return;
        var fsm = statue.GetComponent<PlayMakerFSM>();
        if (fsm == null) return;
        try
        {
            var setState = fsm.GetType().GetMethod("SetState", new[] { typeof(string) });
            setState?.Invoke(fsm, new object[] { "Init Wait" });
        }
        catch (Exception ex)
        {
            // 重置失败只影响复用状态；首次生成仍按 prefab 默认流程运行。
            UnityEngine.Debug.LogWarning($"[RevengeCrystalSpawner] FSM reset failed: {ex.Message}");
        }
    }
}
