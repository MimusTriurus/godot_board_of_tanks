// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: Does axis-locked deterministic combat + AI beam search fit the design?
// Date: 2026-06-01

using IronHex.Foundation;

namespace IronHex.VS.Core
{
    /// <summary>Terminal step in shot resolution (ADR-0007 §4-step pipeline).</summary>
    public enum TerminalStep
    {
        /// <summary>Shot was not on a valid axis — illegal action.</summary>
        NotOnAxis,
        /// <summary>LOS was blocked by terrain.</summary>
        BlockedByLos,
        /// <summary>A tank stands on the firing axis between attacker and target — the front tank is hit first (combat-system.md "first tank contacted").</summary>
        BlockedByUnit,
        /// <summary>Target is out of range.</summary>
        OutOfRange,
        /// <summary>Attacker pen &lt; armor at hit face — shot deflected. May reflect along a new axis (see <see cref="ShotResult.Bounced"/>).</summary>
        Ricocheted,
        /// <summary>Shot penetrated — damage applied. DamageDealt > 0.</summary>
        Penetrated,
    }

    /// <summary>Result of a single shot resolution.</summary>
    public readonly struct ShotResult
    {
        public TerminalStep Step       { get; init; }
        public int          DamageDealt{ get; init; }  // 0 if no penetration
        public int          ArmorFace  { get; init; }  // face that was struck
        public bool         TargetDestroyed { get; init; }
        public bool         TargetDisabled  { get; init; }
        /// <summary>True when this shot caused (ResolveShot) or would cause (PredictShot) an Ammo
        /// Detonation — i.e. it OVERKILLS the target (excess ≥ class threshold) AND the rack is non-empty
        /// (CD-COMBAT-NO-CRIT). Drives the splash/chain and the detonation warning in the shot preview.</summary>
        public bool         Detonated  { get; init; }

        // ── Ricochet reflection (CD-COMBAT-RICOCHET, GDD §3.4) ───────────────────
        /// <summary>True if this ricochet REFLECTED off the struck face along <see cref="ReflectAxis"/>
        /// (corner-bounce). False for a ricochet that does not reflect (the reflected round itself cannot
        /// bounce a second time — it is simply lost).</summary>
        public bool Bounced { get; init; }
        /// <summary>The axis (0–5) the deflected round travels along after reflecting. Meaningful only when
        /// <see cref="Bounced"/> is true. Used to draw the spark trail and to walk for a secondary target.</summary>
        public int  ReflectAxis { get; init; }
        /// <summary>Resolution of the reflected round against the first tank on the reflection axis, or
        /// <c>null</c> if the round reflected into empty space / a wall / off the board. Only set when
        /// <see cref="Bounced"/> is true.
        /// <para>Backed by a boxed <see cref="object"/>: a struct cannot directly contain a
        /// <c>Nullable&lt;itself&gt;</c> (CS0523 value-type cycle); boxing the single-level bounce into a
        /// reference breaks the cycle. A reflected round never bounces again, so nesting is one deep.</para></summary>
        public ShotResult? BounceHit
        {
            init => _bounceBox = value.HasValue ? (object)value.Value : null;
            get  => _bounceBox is ShotResult s ? s : (ShotResult?)null;
        }
        private readonly object? _bounceBox;
        /// <summary>Id of the tank the reflected round struck (−1 if none). Mirrors <see cref="BounceHit"/>.</summary>
        public int  BounceTargetId { get; init; }

        // ── Over-penetration (CD-COMBAT-OVERPEN, ruleset 2026-06-18) ─────────────
        /// <summary>True if this penetrating shot punched CLEAN THROUGH the target — it had enough gun
        /// rank to defeat both the entry and exit plates (<see cref="VsConfig.OverpenSlack"/>). The round then
        /// continues along the firing axis (a detonation on the target does NOT stop it — variant 1). May be
        /// true even when no second tank lies downrange (cosmetic exit into empty space — see
        /// <see cref="PassThroughTargetId"/>).</summary>
        public bool PassedThrough { get; init; }
        /// <summary>Id of the tank the through-round struck downrange (−1 if it exited into empty space /
        /// a wall / off the board, or did not pass through). Mirrors <see cref="PassThroughHit"/>.</summary>
        public int  PassThroughTargetId { get; init; }
        /// <summary>Resolution of the through-round against the next tank on the firing axis, at the
        /// reduced carried gun rank, or <c>null</c> if none. Boxed for the same CS0523 reason as
        /// <see cref="BounceHit"/>; a through-round never passes through or bounces again (one deep).</summary>
        public ShotResult? PassThroughHit
        {
            init => _passBox = value.HasValue ? (object)value.Value : null;
            get  => _passBox is ShotResult s ? s : (ShotResult?)null;
        }
        private readonly object? _passBox;
    }

    /// <summary>
    /// Executes the 4-step deterministic shot pipeline (ADR-0007).
    /// ONLY this class writes HP, status effects on the target.
    /// <para>
    /// Step 1: Axis validity + LOS + range check.
    /// Step 2: Ricochet check (pen &lt; armor → deflect). A deflected AP round REFLECTS along the
    ///         reflection axis and re-resolves against the first tank on the new axis at full gun rank
    ///         (CD-COMBAT-RICOCHET, GDD §3.4); a single bounce only.
    /// Step 3: Penetration (pen ≥ armor → apply damage).
    /// Step 4: Deterministic kill resolution — an Ammo Detonation fires only when the shot OVERKILLS
    ///         (excess ≥ class threshold) AND the target's rack is non-empty. No crit roll / no RNG
    ///         in the shot pipeline (CD-COMBAT-NO-CRIT).
    /// </para>
    /// </summary>
    public sealed class CombatResolver
    {
        /// <summary>
        /// True if a living tank (Active or Disabled) occupies a hex strictly between
        /// <paramref name="from"/> and <paramref name="to"/> on the firing axis — that
        /// front tank is contacted first, so the intended target behind it is shielded.
        /// The intended target (<paramref name="targetId"/>) is never treated as a blocker.
        /// </summary>
        private static bool IsLineOfFireBlockedByTank(HexCoord from, HexCoord to, int targetId, TankState[] units)
        {
            var line = HexGrid.Line(from, to);
            for (int i = 1; i < line.Count - 1; i++) // skip both endpoints
            {
                HexCoord cell = line[i];
                foreach (var u in units)
                    if (u.Id != targetId && u.IsAlive && u.Position == cell)
                        return true;
            }
            return false;
        }

        /// <summary>
        /// Validates and resolves a shot without mutating state (preview / AI scoring).
        /// Consumes NO Pcg32 draws. Predicts the reflected bounce too (no Rng), so the shot preview is honest.
        /// </summary>
        public ShotResult PredictShot(TankState attacker, TankState target, TerrainBoard terrain, TankState[] allUnits)
        {
            // Step 1 — axis + LOS + range
            int? axis = HexGrid.AxisBetween(attacker.Position, target.Position);
            if (axis == null)
                return new ShotResult { Step = TerminalStep.NotOnAxis };

            int dist = HexGrid.Distance(attacker.Position, target.Position);
            if (dist > attacker.MaxRange)
                return new ShotResult { Step = TerminalStep.OutOfRange };

            if (!terrain.HasLos(attacker.Position, target.Position))
                return new ShotResult { Step = TerminalStep.BlockedByLos };

            // GDD (combat-system.md): a shot resolves on the FIRST tank on the axis.
            if (IsLineOfFireBlockedByTank(attacker.Position, target.Position, target.Id, allUnits))
                return new ShotResult { Step = TerminalStep.BlockedByUnit };

            return PredictAimed(attacker, target, axis.Value, terrain, allUnits, allowSecondary: true);
        }

        /// <summary>
        /// Resolves a shot WITH full state mutation. Fully deterministic — no RNG draw (CD-COMBAT-NO-CRIT).
        /// Must only be called once per declared shot (side effects).
        /// </summary>
        public ShotResult ResolveShot(BattleState state, int attackerId, int targetId)
        {
            ref TankState attacker = ref state.Units[attackerId];
            ref TankState target   = ref state.Units[targetId];

            // Step 1
            int? axis = HexGrid.AxisBetween(attacker.Position, target.Position);
            if (axis == null) return new ShotResult { Step = TerminalStep.NotOnAxis };

            int dist = HexGrid.Distance(attacker.Position, target.Position);
            if (dist > attacker.MaxRange) return new ShotResult { Step = TerminalStep.OutOfRange };

            if (!state.Terrain.HasLos(attacker.Position, target.Position))
                return new ShotResult { Step = TerminalStep.BlockedByLos };

            // GDD: front tank on the axis is hit first — cannot shoot a tank behind another.
            if (IsLineOfFireBlockedByTank(attacker.Position, target.Position, target.Id, state.Units))
                return new ShotResult { Step = TerminalStep.BlockedByUnit };

            // The shell is committed past Step 1 (valid axis, LOS, range, no blocker): a round leaves
            // the barrel and is expended whether it penetrates, ricochets, or is stopped. CombatResolver
            // owns ammo (ADR-0007 single-writer). The orchestrator already refuses empty-rack shots.
            // The reflected bounce is the SAME round — it does not cost a second round.
            if (attacker.AmmoAp > 0) attacker.AmmoAp--;

            return ResolveAimed(state, attackerId, targetId, axis.Value, allowSecondary: true);
        }

        // ── Steps 2–4 (mutating), shared by the primary shot and the reflected bounce ──────────────

        /// <summary>
        /// Resolves Steps 2–4 for a shot from <paramref name="attackerId"/> at <paramref name="targetId"/>
        /// arriving along <paramref name="axis"/>. When <paramref name="allowBounce"/> is true and the gate
        /// deflects, the round reflects along the reflection axis and re-resolves against the first tank on
        /// that axis (at most ONE bounce — the reflected round is resolved with allowBounce = false).
        /// </summary>
        private ShotResult ResolveAimed(BattleState state, int attackerId, int targetId, int axis, bool allowSecondary, int gunRankOverride = -1)
        {
            int faceTier;
            int plate;
            int exitPlate; // the opposite (far) plate the round must also punch through to pass clean through
            int gateMargin;
            int gunRank;
            int aIn;   // effective armor rank of the ENTRY plate, as the round arrived (pre this-shot breach)
            int aOut;  // effective armor rank of the EXIT plate (opposite face) — must also be defeated to pass through
            {
                ref TankState atk = ref state.Units[attackerId];
                ref TankState tgt = ref state.Units[targetId];
                // A pass-through / reflected round arrives at a REDUCED gun rank (gunRankOverride ≥ 0);
                // the primary shot uses the attacker's own rank.
                gunRank    = gunRankOverride >= 0 ? gunRankOverride : atk.GunRank;
                // Step 2 — rank-based penetration gate (CD-COMBAT-PENETRATION). margin < 0 deflects.
                // faceTier (3-way fire sector) drives the gate; plate (4-way, L/R split) keys damage STATE.
                faceTier   = HexGrid.ArmorFace(axis, tgt.Facing);
                plate      = HexGrid.ArmorPlate(axis, tgt.Facing);
                exitPlate  = HexGrid.ArmorPlate((axis + 3) % 6, tgt.Facing);
                aIn        = EffectiveArmorRank(tgt, plate);
                aOut       = EffectiveArmorRank(tgt, exitPlate);
                gateMargin = gunRank + VsConfig.FaceTierBonus[faceTier] - aIn; // breach helps the GATE
            }

            if (gateMargin < 0)
            {
                // Deflection. Reflection (corner-bounce) is a SIDE-hit mechanic: an oblique strike skids
                // off the angled flank and can reach a tank off the firing axis (CD-COMBAT-RICOCHET /
                // GDD §3.4 glancing). A FRONTAL (perpendicular) non-penetration is a dead stop — the round
                // is absorbed, not deflected (no forward-skip, no backblast); same for the rare rear
                // ricochet. Only oblique/side hits reflect. A reflected/through round cannot bounce again.
                if (!allowSecondary || faceTier != VsConfig.FaceSide)
                    return new ShotResult { Step = TerminalStep.Ricocheted, ArmorFace = faceTier };

                int reflectAxis = HexGrid.ReflectAxis(axis, state.Units[targetId].Facing);
                // Remaining range: the round already flew attacker→target₁, so it can only travel the
                // leftover distance from the bounce hex (matches over-penetration's range model).
                int bounceRange = state.Units[attackerId].MaxRange
                                - HexGrid.Distance(state.Units[attackerId].Position, state.Units[targetId].Position);
                int bounceTargetId = FindReflectTarget(
                    state, state.Units[targetId].Position, reflectAxis, bounceRange, targetId);

                ShotResult? bounceHit = bounceTargetId >= 0
                    ? ResolveAimed(state, attackerId, bounceTargetId, reflectAxis, allowSecondary: false)
                    : (ShotResult?)null;

                return new ShotResult
                {
                    Step           = TerminalStep.Ricocheted,
                    ArmorFace      = faceTier,
                    Bounced        = true,
                    ReflectAxis    = reflectAxis,
                    BounceHit      = bounceHit,
                    BounceTargetId = bounceTargetId,
                };
            }

            // Step 3 — penetrate: damage band uses BASE (un-breached) armor so a breach never inflates
            // damage (CD-COMBAT-BREACH guard). ONLY CombatResolver writes HP per ADR-0007.
            int bandMargin = gunRank + VsConfig.FaceTierBonus[faceTier] - state.Units[targetId].ArmorRank;
            int dmg        = state.Units[attackerId].BaseDamage + VsConfig.OvermatchBonus(bandMargin);
            int faceBit    = 1 << plate; // damage STATE keyed by PLATE (L/R distinct), not the 3-way gate tier

            // variant A: penetrating a plate cracks THAT plate (−1 rank for future shots there); opposite flank stays intact
            state.Units[targetId].BreachedPlatesMask |= faceBit;

            // Step 4 — deterministic kill resolution (CD-COMBAT-NO-CRIT): no D6, no crit table.
            // Apply damage, then an Ammo Detonation fires ONLY when this shot OVERKILLS (excess ≥ the
            // target's class threshold → ApplyDamage routed it to Destroyed) AND the rack is non-empty.
            // A precise kill (HP→0 = Disabled) or a below-threshold lethal hit leaves the tank
            // capturable and never detonates. An overkill on an EMPTY rack is an ordinary cold-wreck
            // Destroyed — no splash, no chain (§3.10).
            ApplyDamage(ref state.Units[targetId], dmg);
            bool detonated = state.Units[targetId].IsDestroyed && !state.Units[targetId].RackEmpty;
            if (detonated)
                DetonateChain(state, targetId, new System.Collections.Generic.HashSet<int>());

            // Over-penetration (CD-COMBAT-OVERPEN): a round with enough gun rank to defeat BOTH the entry
            // and exit plates punches clean through and re-resolves against the next tank on the firing axis
            // at the carried (decayed) rank. A detonation behind the round does NOT stop it — the shell
            // exits and the rack cooks off behind it (CD ruling 2026-06-18, variant 1). A through / reflected
            // round cannot pass through again (single pass). The two-plate gate ignores face bonus (entry
            // angle is repaid at the exit), so it keys on the target's total armor + breaches.
            bool passedThrough = false;
            int  passId  = -1;
            ShotResult? passHit = null;
            if (allowSecondary && gunRank + VsConfig.OverpenSlack >= aIn + aOut)
            {
                passedThrough   = true;
                // The round punched out through the EXIT plate too — crack it for future shots (a clean
                // over-penetration defeats BOTH plates, not just the entry one).
                state.Units[targetId].BreachedPlatesMask |= 1 << exitPlate;
                int carriedRank = gunRank - (aIn + aOut);
                if (carriedRank < 0) carriedRank = 0;
                int remaining   = state.Units[attackerId].MaxRange
                                - HexGrid.Distance(state.Units[attackerId].Position, state.Units[targetId].Position);
                passId = FindPassThroughTarget(state, state.Units[targetId].Position, axis, remaining, targetId);
                if (passId >= 0)
                    passHit = ResolveAimed(state, attackerId, passId, axis, allowSecondary: false, gunRankOverride: carriedRank);
            }

            return new ShotResult
            {
                Step            = TerminalStep.Penetrated,
                DamageDealt     = dmg,
                ArmorFace       = faceTier,
                Detonated       = detonated,
                TargetDestroyed = state.Units[targetId].IsDestroyed,
                TargetDisabled  = state.Units[targetId].IsDisabled,
                PassedThrough       = passedThrough,
                PassThroughTargetId = passId,
                PassThroughHit      = passHit,
            };
        }

        /// <summary>
        /// Non-mutating mirror of <see cref="ResolveAimed"/> for preview / AI scoring (no Pcg32 draw).
        /// Predicts the reflected bounce when <paramref name="allowBounce"/> is true.
        /// </summary>
        private static ShotResult PredictAimed(TankState attacker, TankState target, int axis, TerrainBoard terrain, TankState[] allUnits, bool allowSecondary, int gunRankOverride = -1)
        {
            int gunRank    = gunRankOverride >= 0 ? gunRankOverride : attacker.GunRank;
            int faceTier   = HexGrid.ArmorFace(axis, target.Facing);
            int plate      = HexGrid.ArmorPlate(axis, target.Facing);
            int aIn        = EffectiveArmorRank(target, plate);
            int aOut       = EffectiveArmorRank(target, HexGrid.ArmorPlate((axis + 3) % 6, target.Facing));
            int gateMargin = gunRank + VsConfig.FaceTierBonus[faceTier] - aIn;

            if (gateMargin < 0)
            {
                // Side-hit-only reflection (see ResolveAimed): front/rear non-penetrations dead-stop.
                if (!allowSecondary || faceTier != VsConfig.FaceSide)
                    return new ShotResult { Step = TerminalStep.Ricocheted, ArmorFace = faceTier };

                int reflectAxis = HexGrid.ReflectAxis(axis, target.Facing);
                int bounceRange = attacker.MaxRange - HexGrid.Distance(attacker.Position, target.Position);
                int bounceTargetId = FindReflectTargetPreview(
                    terrain, target.Position, reflectAxis, bounceRange, target.Id, allUnits);

                ShotResult? bounceHit = null;
                if (bounceTargetId >= 0)
                {
                    TankState bt = default;
                    foreach (var u in allUnits) if (u.Id == bounceTargetId) { bt = u; break; }
                    bounceHit = PredictAimed(attacker, bt, reflectAxis, terrain, allUnits, allowSecondary: false);
                }

                return new ShotResult
                {
                    Step           = TerminalStep.Ricocheted,
                    ArmorFace      = faceTier,
                    Bounced        = true,
                    ReflectAxis    = reflectAxis,
                    BounceHit      = bounceHit,
                    BounceTargetId = bounceTargetId,
                };
            }

            int bandMargin = gunRank + VsConfig.FaceTierBonus[faceTier] - target.ArmorRank;
            int dmg        = attacker.BaseDamage + VsConfig.OvermatchBonus(bandMargin);
            // Predict the deterministic Ammo Detonation: would this shot OVERKILL (excess ≥ class
            // threshold → Destroyed) a non-empty-rack target? Mirrors ApplyDamage's overkill branch.
            int newHp = target.Hp - dmg;
            bool wouldDestroy = newHp < 0 &&
                !(target.Hp > 0 && System.Math.Abs(newHp) < VsConfig.OverkillThresh[(int)target.Class]);
            bool detonated = wouldDestroy && !target.RackEmpty;

            // Predict over-penetration (CD-COMBAT-OVERPEN): same two-plate gate as ResolveAimed
            // (a detonation does NOT stop the round — variant 1).
            bool passedThrough = false;
            int  passId = -1;
            ShotResult? passHit = null;
            if (allowSecondary && gunRank + VsConfig.OverpenSlack >= aIn + aOut)
            {
                passedThrough   = true;
                int carriedRank = gunRank - (aIn + aOut);
                if (carriedRank < 0) carriedRank = 0;
                int remaining   = attacker.MaxRange - HexGrid.Distance(attacker.Position, target.Position);
                passId = FindPassThroughTargetPreview(terrain, target.Position, axis, remaining, target.Id, allUnits);
                if (passId >= 0)
                {
                    TankState pt = default;
                    foreach (var u in allUnits) if (u.Id == passId) { pt = u; break; }
                    passHit = PredictAimed(attacker, pt, axis, terrain, allUnits, allowSecondary: false, gunRankOverride: carriedRank);
                }
            }

            return new ShotResult
            {
                Step        = TerminalStep.Penetrated,
                DamageDealt = dmg,
                ArmorFace   = faceTier,
                Detonated   = detonated,
                PassedThrough       = passedThrough,
                PassThroughTargetId = passId,
                PassThroughHit      = passHit,
            };
        }

        // ── Private helpers ───────────────────────────────────────────────────

        /// <summary>
        /// Walks the reflection axis from the bounce hex and returns the Id of the first living tank struck,
        /// or −1 if the round reflects off the board, into a wall, or into empty space within range.
        /// </summary>
        private static int FindReflectTarget(BattleState state, HexCoord bounceHex, int reflectAxis, int maxRange, int primaryTargetId)
        {
            HexCoord c = bounceHex;
            for (int step = 1; step <= maxRange; step++)
            {
                c = HexGrid.Neighbor(c, reflectAxis);
                if (!state.Terrain.IsValid(c))   return -1; // off the board
                if (state.Terrain.BlocksLos(c))  return -1; // a wall stops the reflected round
                for (int i = 0; i < state.Units.Length; i++)
                    if (state.Units[i].Id != primaryTargetId && state.Units[i].IsAlive && state.Units[i].Position == c)
                        return state.Units[i].Id; // first living tank on the reflected axis
            }
            return -1;
        }

        /// <summary>Non-mutating twin of <see cref="FindReflectTarget"/> over a unit snapshot (preview).</summary>
        private static int FindReflectTargetPreview(TerrainBoard terrain, HexCoord bounceHex, int reflectAxis, int maxRange, int primaryTargetId, TankState[] units)
        {
            HexCoord c = bounceHex;
            for (int step = 1; step <= maxRange; step++)
            {
                c = HexGrid.Neighbor(c, reflectAxis);
                if (!terrain.IsValid(c))   return -1;
                if (terrain.BlocksLos(c))  return -1;
                foreach (var u in units)
                    if (u.Id != primaryTargetId && u.IsAlive && u.Position == c)
                        return u.Id;
            }
            return -1;
        }

        /// <summary>
        /// Walks the firing axis FORWARD from the (passed-through) target's hex and returns the Id of the
        /// first living tank struck by the over-penetrating round, or −1 if it exits off the board, into a
        /// wall, or into empty space within the remaining range (CD-COMBAT-OVERPEN). The passed-through
        /// target itself is skipped.
        /// </summary>
        private static int FindPassThroughTarget(BattleState state, HexCoord fromHex, int axis, int maxSteps, int primaryTargetId)
        {
            HexCoord c = fromHex;
            for (int step = 1; step <= maxSteps; step++)
            {
                c = HexGrid.Neighbor(c, axis);
                if (!state.Terrain.IsValid(c))  return -1; // off the board
                if (state.Terrain.BlocksLos(c)) return -1; // a wall stops the through-round
                for (int i = 0; i < state.Units.Length; i++)
                    if (state.Units[i].Id != primaryTargetId && state.Units[i].IsAlive && state.Units[i].Position == c)
                        return state.Units[i].Id; // first living tank further down the firing axis
            }
            return -1;
        }

        /// <summary>Non-mutating twin of <see cref="FindPassThroughTarget"/> over a unit snapshot (preview).</summary>
        private static int FindPassThroughTargetPreview(TerrainBoard terrain, HexCoord fromHex, int axis, int maxSteps, int primaryTargetId, TankState[] units)
        {
            HexCoord c = fromHex;
            for (int step = 1; step <= maxSteps; step++)
            {
                c = HexGrid.Neighbor(c, axis);
                if (!terrain.IsValid(c))  return -1;
                if (terrain.BlocksLos(c)) return -1;
                foreach (var u in units)
                    if (u.Id != primaryTargetId && u.IsAlive && u.Position == c)
                        return u.Id;
            }
            return -1;
        }


        /// <summary>
        /// Ammo Detonation (CD-COMBAT-NO-CRIT: fired when a shot OVERKILLS a non-empty-rack target):
        /// instant-destroy <paramref name="originId"/>, then deal
        /// <see cref="VsConfig.AmmoDetonationSplash"/> to every LIVING adjacent tank (allies included).
        /// A neighbour driven to Destroyed by the splash chains its own detonation.
        /// <para>
        /// Deterministic: neighbours are processed in fixed ring order (axis 0→5), and
        /// <paramref name="detonated"/> guards each tank so it detonates at most once
        /// (terminates chains and prevents double-counting — combat-system.md §Edge Cases
        /// "Simultaneous Ammo Detonation splashes").
        /// </para>
        /// </summary>
        private static void DetonateChain(BattleState state, int originId, System.Collections.Generic.HashSet<int> detonated)
        {
            if (!detonated.Add(originId)) return; // already cooked off this resolution

            HexCoord center;
            {
                ref TankState origin = ref state.Units[originId];
                origin.Hp        = VsConfig.HpDestroyed; // hex Empty (no wreckage tracked in the VS); crew Killed
                origin.FireTurns = 0;
                center           = origin.Position;
            }

            // Splash radius 1. Ring order is deterministic, so the chain is reproducible.
            foreach (HexCoord cell in HexGrid.Ring(center, 1))
            {
                for (int i = 0; i < state.Units.Length; i++)
                {
                    // Re-read by index each pass: state.Units is mutated by recursive chains below.
                    if (state.Units[i].Id == originId) continue;
                    if (!state.Units[i].IsAlive || state.Units[i].Position != cell) continue;

                    ApplyDamage(ref state.Units[i], VsConfig.AmmoDetonationSplash);

                    // §3.10: a neighbour killed by splash continues the chain ONLY if its own rack is
                    // non-empty. An empty-rack neighbour is destroyed without cooking off — the chain
                    // stops at it (a plannable firebreak in dense formations).
                    if (state.Units[i].IsDestroyed && !state.Units[i].RackEmpty)
                        DetonateChain(state, state.Units[i].Id, detonated); // chain
                }
            }
        }

        /// <summary>
        /// Armor rank of the struck face, reduced by 1 if that PLATE has already been penetrated this
        /// battle ("breached armor", variant A). Per-plate: a cracked left flank does not weaken the
        /// right flank or the front (CD-COMBAT-BREACH-LOCALITY).
        /// </summary>
        private static int EffectiveArmorRank(in TankState target, int plate)
            => target.ArmorRank - (((target.BreachedPlatesMask & (1 << plate)) != 0) ? 1 : 0);

        /// <summary>Applies damage with HP sentinel convention (0=Disabled, -1=Destroyed).</summary>
        private static void ApplyDamage(ref TankState target, int damage)
        {
            if (target.IsDestroyed) return; // already gone
            int prevHp = target.Hp;
            int newHp  = prevHp - damage;
            if (newHp > 0)
            {
                target.Hp = newHp;
            }
            else if (newHp == 0 || (prevHp > 0 && newHp < 0 &&
                     System.Math.Abs(newHp) < VsConfig.OverkillThresh[(int)target.Class]))
            {
                // Disabled (overkill threshold not reached)
                target.Hp = VsConfig.HpDisabled;
            }
            else
            {
                // Destroyed (overkill threshold exceeded or exact)
                target.Hp = VsConfig.HpDestroyed;
            }
        }
    }
}
