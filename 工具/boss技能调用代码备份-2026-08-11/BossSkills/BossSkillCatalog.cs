namespace CrestsEvolve.GameInterop.BossSkills;

/// <summary>
/// 丝之歌 boss 技能调用 key 目录（E1：2026-08-10 bundle 离线解析）。
/// 只存字符串 key，不引用任何游戏类型，可独立于运行时使用。
/// 场景 bundle：Phantom = scenes_scenes_scenes/organ_01；Lost Lace = abyss_cocoon。
/// 完整机制见 工具/boss技能调用案例_Phantom_LostLace.md。
/// </summary>
public static class BossSkillCatalog
{
    /// <summary>boss 场景里 boss 主 GameObject 名（用于场景捕获动画库）。</summary>
    public static class Actors
    {
        public const string Phantom = "Phantom";
        public const string LostLace = "Lost Lace Boss";
        public const string LostLaceBody = "Lace Body";
    }

    /// <summary>Phantom（幽影）：organ_01 场景。</summary>
    public static class Phantom
    {
        public const string SceneBundle = "organ_01";

        /// <summary>主战斗 FSM（147 状态 / 40 事件，start=Pause）。</summary>
        public const string ControlFsm = "Control";
        public const string StunControlFsm = "Stun Control";
        public const string DeathControlFsm = "Death Control";
        public const string FogFollowFsm = "Control"; // Fog Follow Phantom / Fog Follow Hornet

        /// <summary>技能动画 clip key（tk2dSpriteAnimation.GetClipByName 入参）。</summary>
        public static class Clips
        {
            // Stab 刺击连段
            public const string StabAntic = "Stab Antic";
            public const string Stab1 = "Stab 1";
            public const string Stab2 = "Stab 2";
            public const string Stab3 = "Stab 3";
            public const string StabRecover = "Stab Recover";
            public const string StabToEvade = "StabToEvade";
            // Parry 格挡反击
            public const string ParryAntic = "Parry Antic";
            public const string ParryStance = "Parry Stance";
            public const string ParryHit = "Parry Hit";
            public const string ParryClash = "Parry Clash";
            public const string ParryStab = "Parry Stab";
            public const string ParryStabFollowThru = "Parry Stab FollowThru";
            public const string ParryStabMiss = "Parry StabMiss";
            public const string ParryEnd = "Parry End";
            public const string ParryAbsent = "Parry Absent";
            // Throw 投矛（地面 G / 空中 A）
            public const string ThrowAntic = "Throw Antic";
            public const string Throw = "Throw";
            public const string ThrowDash = "Throw Dash";
            public const string ThrowPull = "Throw Pull";
            public const string AirThrowAntic = "Air Throw Antic";
            public const string AirThrow = "Air Throw";
            public const string AirThrowDash = "Air Throw Dash";
            public const string AirThrowPull = "Air Throw Pull";
            public const string AThrowGrab = "A Throw Grab";
            public const string PinFly = "Pin Fly";
            public const string PinThunk = "Pin Thunk";
            // Dragoon 突刺冲锋
            public const string DragoonAntic = "Dragoon Antic";
            public const string DragoonAnticQ = "Dragoon Antic Q";
            public const string DragoonUp = "Dragoon Up";
            public const string DragoonDown = "Dragoon Down";
            public const string DragoonLand = "Dragoon Land";
            // 终段交叉斩（DC = Death Cross?）
            public const string DCHornetPrepare = "DC Hornet Prepare";
            public const string DCHornetDash = "DC Hornet Dash";
            public const string DCHornetLand = "DC Hornet Land";
            public const string DCHornetEnd = "DC Hornet End";
            public const string FinalParryDash = "Final Parry Dash";
            public const string FinalParryHit = "Final Parry Hit";
            // 移动/其他
            public const string Evade = "Evade";
            public const string EvadeAntic = "Evade Antic";
            public const string EvadeRecover = "Evade Recover";
            public const string JumpAntic = "Jump Antic";
            public const string Jump = "Jump";
            public const string JumpFall = "Jump Fall";
            public const string Land = "Land";
            public const string Idle = "Idle";
            public const string Run = "Run";
            public const string OrganPlaying = "Organ Playing";
            public const string TeleIn = "Tele In";
            public const string TeleOut = "Tele Out";
            public const string Dead = "Dead";
            public const string DeathStagger = "Death Stagger";
            public const string RageRoar = "Rage Roar";
        }

        /// <summary>攻击判定 / 特效对象 key（FSM ActivateGameObject 入参的 var: 值）。</summary>
        public static class Objects
        {
            public const string HitStab1 = "Hit Stab 1";
            public const string HitStab2 = "Hit Stab 2";
            public const string CatchHitStab = "Catch Hit Stab";
            public const string HitParryStab = "Hit ParryStab";
            public const string ParryClashEffect = "Parry Clash Effect";
            public const string ParrySlashLine = "Parry SlashLine";
            public const string ParrySwipe = "Parry Swipe";
            public const string CounterFlash = "Counter Flash";
            public const string PinProjectile = "Pin Projectile";
            public const string PinThunk = "Pin Thunk";
            public const string PinGrabEffect = "Pin Grab Effect";
            public const string ThrowEffect = "Throw Effect";
            public const string DragoonBlast = "Dragoon Blast";
            public const string DragoonDown = "Dragoon Down";
            public const string DragoonFocus = "Dragoon Focus";
            public const string DCPhantom = "DC Phantom";
            public const string DCHornet = "DC Hornet";
            public const string HeroClashEffect = "Hero Clash Effect";
            public const string FinalFog = "Final Fog";
            public const string BloodStream = "Blood Stream";
            public const string BloodStream2 = "Blood Stream 2";
            public const string DeathPin = "Death Pin";
            public const string DashEffect = "Dash Effect";
            public const string Wraiths = "Wraiths";
        }
    }

    /// <summary>Lost Lace（失落蕾丝）：abyss_cocoon 场景。</summary>
    public static class LostLace
    {
        public const string SceneBundle = "abyss_cocoon";

        /// <summary>主战斗 FSM（206 状态 / 50 事件，start=Pause）。</summary>
        public const string ControlFsm = "Control";
        public const string StunControlFsm = "Stun Control";
        public const string DeathControlFsm = "Death Control";
        public const string SummonBulletsFsm = "Summon Bullets";
        public const string CircleSlashCatchFsm = "Circle Slash Catch";
        public const string TendrilCooldownFsm = "Tendril Cooldown";

        /// <summary>主 FSM 事件（SendEvent 入参）。</summary>
        public static class Events
        {
            public const string Finished = "FINISHED";
            public const string CrossSlash = "CROSS SLASH";
            public const string Counter = "COUNTER";
            public const string JSlash = "J SLASH";
            public const string Tendril = "TENDRIL";
            public const string TendrilSummon = "TENDRIL SUMMON";
            public const string Vomit = "VOMIT";
            public const string BulletSummon = "BULLET SUMMON";
            public const string AbyssWave = "ABYSS WAVE";
            public const string ToP2 = "TO P2";
            public const string ToP3 = "TO P3";
            public const string ToP4 = "TO P4";
            public const string CatchHero = "CATCH HERO";
            public const string MultiCircleStart = "MULTICIRCLE START";
            public const string MultiCircleStop = "MULTICIRCLE STOP";
        }

        /// <summary>技能动画 clip key。</summary>
        public static class Clips
        {
            // Combo Slash 连斩
            public const string ComboSlashTriple = "Combo Slash Triple";
            public const string MultiHitSlash = "MultiHit Slash";
            public const string MultiHitSlashAir = "MultiHit Slash Air";
            public const string QuickSlash = "Quick Slash";
            public const string RisingSlashMulti = "Rising Slash Multi";
            // Charge 蓄力突进
            public const string ChargeAntic = "Charge Antic";
            public const string Charge = "Charge";
            public const string ChargeRecover = "Charge Recover";
            public const string ChargeCrossup = "Charge Crossup";
            public const string ChargeStrike = "Charge Strike";
            // Downstab 下刺
            public const string Downstab = "Downstab";
            public const string DownstabAnticQ = "Downstab Antic Q";
            public const string DownstabEnd = "Downstab End";
            public const string DownstabFollowup = "Downstab Followup";
            public const string DownstabStrike = "Downstab Strike";
            // Counter 格挡反击
            public const string CounterStance = "Counter Stance";
            public const string CounterHit = "Counter Hit";
            public const string CounterEnd = "Counter End";
            public const string CounterAnticFast = "Counter Antic Fast";
            // RapidSlash 快速斩
            public const string RapidSlashCharge = "RapidSlash Charge";
            public const string RapidSlashLoop = "RapidSlash Loop";
            public const string RapidSlashEnd = "RapidSlash End";
            public const string RapidSlashAir = "RapidSlashAir";
            public const string RapidSlashAirEnd = "RapidSlashAir End";
            public const string RapidSlashAirTeleIn = "RapidSlashAir TeleIn";
            // Tendril 触须
            public const string TendrilWhipA = "Tendril Whip A";
            public const string TendrilWhipEndA = "Tendril Whip End A";
            public const string TendrilWhipG = "Tendril Whip G";
            public const string TendrilWhipEndG = "Tendril Whip End G";
            public const string TendrilSummon = "Tendril Summon";
            // Vomit 吐丝
            public const string FireballCastA = "Fireball Cast A";
            public const string FireballCastG = "Fireball Cast G";
            // 其他
            public const string CrossSlashAntic = "CrossSlash Antic";
            public const string Stomp = "Stomp";
            public const string StompAntic = "Stomp Antic";
            public const string StompEnd = "Stomp End";
            public const string Sing = "Sing";
            public const string SingEnd = "Sing End";
            public const string TeleOut = "Tele Out";
            public const string TeleOutCs = "Tele Out CS";
            public const string TeleOutFast = "Tele Out Fast";
            public const string WallBounce = "Wall Bounce";
            public const string Idle = "Idle";
            public const string MidBattleRoar = "Mid Battle Roar";
            public const string RefightRoar = "Refight Roar";
            public const string Laugh = "Laugh";
            public const string StunDive = "Stun Dive";
            public const string StunRecover = "Stun Recover";
        }

        /// <summary>攻击判定 / 特效对象 key。</summary>
        public static class Objects
        {
            public const string ChargeHit = "Charge Hit";
            public const string ChargeMultiHit = "ChargeMulti Hit";
            public const string DownstabHit = "Downstab Hit";
            public const string MultiHit = "MultiHit";
            public const string MultiHitAir = "MultiHit Air";
            public const string ComboSlash1 = "Combo Slash 1";
            public const string ComboSlash2 = "Combo Slash 2";
            public const string ComboSlashBodyCatcher = "Combo Slash BodyCatcher";
            public const string CircleSlashMutli = "Circle Slash Mutli";
            public const string CounterFlash = "Counter Flash";
            public const string ParryClashEffect = "Parry Clash Effect";
            public const string RapidSlashEffect = "RapidSlash Effect";
            public const string WhipAttackA = "Whip Attack A";
            public const string WhipAttackG = "Whip Attack G";
            public const string VomitAnticEffect = "Vomit Antic Effect";
            public const string VomitSpitEffect = "Vomit Spit Effect";
            public const string AbyssWaveL1 = "Abyss Wave L1";
            public const string AbyssWaveR1 = "Abyss Wave R1";
            public const string WaveAnticL = "Wave Antic L";
            public const string WaveAnticR = "Wave Antic R";
            public const string LostLaceCrossSlash = "Lost_Lace_Cross_Slash";
            public const string LostLaceCrossSlashCatcher = "lost_lace_cross_slash_catcher";
            public const string CrossSlashSplash = "Cross Slash Splash";
            public const string SlamTendrils = "Slam Tendrils";
            public const string DashBurst = "Dash Burst";
            public const string AirDashBurst = "AirDash Burst";
        }
    }
}
