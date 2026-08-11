namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Musician Charm (yellow) level definitions, from xlsx row 35.
/// Level 1 = vanilla; levels 2/3 are wired via Gameplay getter patches.
/// White slot (no silk while playing) is registered but not wired (Needolin play chain not statically located).
/// </summary>
public static class MusicianCharmTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Musician Charm",
        IsBlue: false,
        Level1Effect: "Needolin（蛛琴）影响范围+25%，敌人/NPC唱歌时间+1.25~2.5秒；并为琴声添加独立音轨层。",
        Level2Effect: "影响范围+50%，敌人/NPC唱歌时间+2.5~5秒。",
        Level3Effect: "影响范围+100%，敌人/NPC唱歌时间+5~10秒。",
        Level2Effects: new ToolEffectSpec(
            MusicianRangeMultiplier: 1.5,
            MusicianSongTimeMultiplier: 2.0),
        Level3Effects: new ToolEffectSpec(
            MusicianRangeMultiplier: 2.0,
            MusicianSongTimeMultiplier: 4.0),
        WhiteSlotEffects: new ToolEffectSpec(MusicianWhiteNoSilkCost: true));
}
