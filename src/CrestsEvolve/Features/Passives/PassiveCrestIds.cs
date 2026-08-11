using System.Collections.Generic;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 被动 → 门控纹章的单一来源。功能不再按纹章实现，
/// 纹章 ID 只在这里决定哪个被动在何时生效。
/// </summary>
public static class PassiveCrestIds
{
    public static readonly IReadOnlyList<string> Hunter = new[] { "hunter", "hunter_v2", "hunter_v3" };
    public static readonly IReadOnlyList<string> Wanderer = new[] { "wanderer" };
    public static readonly IReadOnlyList<string> Reaper = new[] { "reaper" };
    public static readonly IReadOnlyList<string> Beast = new[] { "warrior" };
    public static readonly IReadOnlyList<string> Witch = new[] { "witch" };
    public static readonly IReadOnlyList<string> Architect = new[] { "toolmaster" };
    public static readonly IReadOnlyList<string> Shaman = new[] { "spell" };
    public static readonly IReadOnlyList<string> SilkMother = new[] { "silk-mother" };
}
