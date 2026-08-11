namespace CrestsEvolve.UI;

public sealed record UiProjection(
    string CrestId,
    int EnhancementStacks,
    double RemainingSeconds,
    double NormalAttackDamage,
    int RedMarkedHealth,
    int GreenMarkedHealth,
    int PurpleMarkedHealth,
    int BlueMarkedHealth,
    int RedOverflow,
    int GreenOverflow,
    bool Rage,
    bool SuperRage,
    bool SpecialMode,
    int CharmLevelOffset,
    int SilkShieldRemaining,
    double RageRemainingSeconds,
    long Revision);

public interface IUiPresenter
{
    void Present(UiProjection projection);
    void Hide();
}
