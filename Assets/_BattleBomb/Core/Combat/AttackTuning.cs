namespace BattleBomb.Core.Combat
{
    /// <summary>
    /// One attack's frame data and consequences, in simulation steps and world units. Authored per
    /// character (§5); <see cref="Damage"/> is flat, and the weapon scales it.
    /// </summary>
    public readonly struct AttackTuning
    {
        public readonly int StartupSteps;
        public readonly int ActiveSteps;
        public readonly int RecoverySteps;
        public readonly float Damage;
        public readonly float ReachX;
        public readonly float DepthTolerance;
        public readonly float LungeDistance;
        public readonly int MaxTargets;
        public readonly float KnockbackSpeed;
        public readonly float LaunchSpeed;
        public readonly int HitstopSteps;

        /// <summary>
        /// Movement speed while this attack whiffs — swings out of lunge range never root
        /// the attacker: 1 leaves movement untouched, Heavies dip
        /// below it. Irrelevant once a lunge target is picked; the snap owns motion then.
        /// </summary>
        public readonly float MoveSpeedScale;

        /// <summary>
        /// The slam pattern (D19): startup persists until the attacker touches ground, the actor
        /// descends instead of air-stalling, and the hit resolves radially around the landing
        /// point — <see cref="ReachX"/> is the radius and the grounded shadow is the reticle (D14).
        /// </summary>
        public readonly bool ResolvesOnLanding;

        /// <summary>
        /// Steps of stun this hit inflicts (D46 — Earth's wall). Rides the same hold machinery
        /// reactions use; 0 for every attack that merely hits.
        /// </summary>
        public readonly int StunSteps;

        /// <summary>How far above the attacker's feet the hit reaches. A jump clears one that stays low (D17).</summary>
        public readonly float ReachUp;

        private readonly bool _radial;

        /// <summary>
        /// Resolves in a circle around the attacker rather than in front of it. The slam is radial
        /// because it lands (D19); a cast can be radial without waiting for ground, which is what
        /// makes the circle magic's answer to depth.
        /// </summary>
        public bool IsRadial => _radial || ResolvesOnLanding;

        /// <summary>The authored radial flag alone — <see cref="IsRadial"/> also counts
        /// <see cref="ResolvesOnLanding"/>. The wire needs this one to rebuild an equal tuning,
        /// because equality is what tells a chain Light from any other attack.</summary>
        public bool IsRadialAuthored => _radial;

        public AttackTuning(
            int startupSteps,
            int activeSteps,
            int recoverySteps,
            float damage,
            float reachX,
            float depthTolerance,
            float lungeDistance,
            int maxTargets,
            float knockbackSpeed,
            float launchSpeed,
            int hitstopSteps,
            float moveSpeedScale,
            bool resolvesOnLanding = false,
            bool isRadial = false,
            int stunSteps = 0,
            float reachUp = HitResolver.VerticalTolerance)
        {
            _radial = isRadial;
            ReachUp = reachUp;
            StunSteps = stunSteps > 0 ? stunSteps : 0;
            StartupSteps = startupSteps;
            ActiveSteps = activeSteps;
            RecoverySteps = recoverySteps;
            Damage = damage;
            ReachX = reachX;
            DepthTolerance = depthTolerance;
            LungeDistance = lungeDistance;
            MaxTargets = maxTargets;
            KnockbackSpeed = knockbackSpeed;
            LaunchSpeed = launchSpeed;
            HitstopSteps = hitstopSteps;
            MoveSpeedScale = moveSpeedScale;
            ResolvesOnLanding = resolvesOnLanding;
        }

        private AttackTuning(
            in AttackTuning source, int startupSteps, int activeSteps, int recoverySteps, float damage, float reachX)
        {
            this = source;
            StartupSteps = startupSteps;
            ActiveSteps = activeSteps;
            RecoverySteps = recoverySteps;
            Damage = damage;
            ReachX = reachX;
        }

        /// <summary>This attack at another strength; everything else carries over.</summary>
        public AttackTuning WithPower(float damage, float reachX) =>
            new AttackTuning(this, StartupSteps, ActiveSteps, RecoverySteps, damage, reachX);

        /// <summary>This attack at another pace; everything else carries over.</summary>
        public AttackTuning WithPhases(int startupSteps, int activeSteps, int recoverySteps) =>
            new AttackTuning(this, startupSteps, activeSteps, recoverySteps, Damage, ReachX);

        public int TotalSteps => StartupSteps + ActiveSteps + RecoverySteps;
    }
}
