namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>爪镜/双生爪镜定义选择的纯规则（升级版优先）。</summary>
public static class DazzleWhiteRules
{
    public const string BaseName = "Dazzle Bind";
    public const string UpgradedName = "Dazzle Bind Upgraded";

    public static string? SelectDefinitionName(bool upgradedEquipped, bool baseEquipped) =>
        upgradedEquipped ? UpgradedName : baseEquipped ? BaseName : null;
}
