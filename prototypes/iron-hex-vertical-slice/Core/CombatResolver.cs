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
        /// <summary>Shot penetrated and triggered a crit roll.</summary>
        PenetratedCrit,
    }

    /// <summary>Result of a single shot resolution.</summary>
    public readonly struct ShotResult
    {
        public TerminalStep Step       { get; init; }
        public int          DamageDealt{ get; init; }  // 0 if no penetration
        public int          ArmorFace  { get; init; }  // face that was struck
        public int          CritRoll   { get; init; }  // 0 if no crit; 1–6 if crit
        public string       CritName   { get; init; }  // from VsConfig.CritNames
        public bool         TargetDestroyed { get; init; }
        public bool         TargetDisabled  { get; init; }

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
    /// Step 4: Conditional crit roll (triggered by rear shot or burning target).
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

            return PredictAimed(attacker, target, axis.Value, terrain, allUnits, allowBounce: true);
        }

        /// <summary>
        /// Resolves a shot WITH full state mutation. Draws from <see cref="BattleState.Rng"/> for crit.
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

            return ResolveAimed(state, attackerId, targetId, axis.Value, allowBounce: true);
        }

        // ── Steps 2–4 (mutating), shared by the primary shot and the reflected bounce ──────────────

        /// <summary>
        /// Resolves Steps 2–4 for a shot from <paramref name="attackerId"/> at <paramref name="targetId"/>
        /// arriving along <paramref name="axis"/>. When <paramref name="allowBounce"/> is true and the gate
        /// deflects, the round reflects along the reflection axis and re-resolves against the first tank on
        /// that axis (at most ONE bounce — the reflected round is resolved with allowBounce = false).
        /// </summary>
        private ShotResult ResolveAimed(BattleState state, int attackerId, int targetId, int axis, bool allowBounce)
        {
            int faceTier;
            int plate;
            int gateMargin;
            {
                ref TankState atk = ref state.Units[attackerId];
                ref TankState tgt = ref state.Units[targetId];
                // Step 2 — rank-based penetration gate (CD-COMBAT-PENETRATION). margin < 0 deflects.
                // faceTier (3-way fire sector) drives the gate; plate (4-way, L/R split) keys damage STATE.
                faceTier   = HexGrid.ArmorFace(axis, tgt.Facing);
                plate      = HexGrid.ArmorPlate(axis, tgt.Facing);
                gateMargin = atk.GunRank + faceTier - EffectiveArmorRank(tgt, plate); // breach helps the GATE
            }

            if (gateMargin < 0)
            {
                // Deflection. Reflection (corner-bounce) is a SIDE-hit mechanic: an oblique strike skids
                // off the angled flank and can reach a tank off the firing axis (CD-COMBAT-RICOCHET /
                // GDD §3.4 glancing). A FRONTAL (perpendicular) non-penetration is a dead stop — the round
                // is absorbed, not deflected (no forward-skip, no backblast); same for the rare rear
                // ricochet. Only oblique/side hits reflect. A reflected round also cannot bounce again.
                if (!allowBounce || faceTier != VsConfig.FaceSide)
                    return new ShotResult { Step = TerminalStep.Ricocheted, ArmorFace = faceTier };

                int reflectAxis = HexGrid.ReflectAxis(axis, state.Units[targetId].Facing);
                int bounceTargetId = FindReflectTarget(
                    state, state.Units[targetId].Position, reflectAxis,
                    state.Units[attackerId].MaxRange, targetId);

                ShotResult? bounceHit = bounceTargetId >= 0
                    ? ResolveAimed(state, attackerId, bounceTargetId, reflectAxis, allowBounce: false)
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
            int bandMargin    = state.Units[attackerId].GunRank + faceTier - state.Units[targetId].ArmorRank;
            int dmg           = state.Units[attackerId].BaseDamage + VsConfig.OvermatchBonus(bandMargin);
            int faceBit       = 1 << plate; // damage STATE keyed by PLATE (L/R distinct), not the 3-way gate tier
            bool repeatedFace = (state.Units[targetId].PlatesHitMask & faceBit) != 0;
            bool critTrig     = IsCritTriggered(faceTier, state.Units[targetId]) || repeatedFace;

            {
                ref TankState tgt = ref state.Units[targetId];
                tgt.PlatesHitMask     |= faceBit; // record AFTER reading repeatedFace
                tgt.BreachedPlatesMask |= faceBit; // variant A: penetrating a plate cracks THAT plate (−1 rank for future shots there); opposite flank stays intact
            }

            int    critRoll  = 0;
            int    critBonus = 0;
            string critName  = string.Empty;

            // Step 4 — crit roll (ONLY D6 draw in shot pipeline, per ADR-0007)
            if (critTrig)
            {
                int effective = state.Rng.RollD6() + (repeatedFace ? VsConfig.RepeatedFaceCritModifier : 0);
                // VS crit table has 6 rows; per GDD any roll ≥ 6 resolves as Ammo Detonation (row 6+).
                critRoll  = System.Math.Min(effective, 6);
                critBonus = VsConfig.CritDamageBonus[critRoll - 1];
                critName  = VsConfig.CritNames[critRoll - 1];
            }

            int totalDmg;
            if (critRoll == 6)
            {
                int preHp = state.Units[targetId].Hp;
                if (state.Units[targetId].RackEmpty)
                {
                    // §3.10: an empty rack has nothing to cook off. The roll-6 degrades to an ORDINARY
                    // Destroyed — HP=−1, NO splash, NO chain (crew would take the standard path in the
                    // full game; the VS does not model crew). It still destroys: a roll-6 is catastrophic.
                    state.Units[targetId].Hp = VsConfig.HpDestroyed;
                }
                else
                {
                    // Ammo Detonation (GDD §3.7 row 6+). Instant-destroy + adjacent splash + chain.
                    // This SUPERSEDES the Step-3 damage / Disabled outcome (GDD §3.1 write-order note):
                    // even if the shot's own damage would have left the tank Disabled, detonation Destroys it.
                    DetonateChain(state, targetId, new System.Collections.Generic.HashSet<int>());
                }
                totalDmg = preHp > 0 ? preHp : dmg; // report: target annihilated
            }
            else
            {
                totalDmg = dmg + critBonus;
                ApplyDamage(ref state.Units[targetId], totalDmg);
            }

            return new ShotResult
            {
                Step            = critTrig ? TerminalStep.PenetratedCrit : TerminalStep.Penetrated,
                DamageDealt     = totalDmg,
                ArmorFace       = faceTier,
                CritRoll        = critRoll,
                CritName        = critName,
                TargetDestroyed = state.Units[targetId].IsDestroyed,
                TargetDisabled  = state.Units[targetId].IsDisabled,
            };
        }

        /// <summary>
        /// Non-mutating mirror of <see cref="ResolveAimed"/> for preview / AI scoring (no Pcg32 draw).
        /// Predicts the reflected bounce when <paramref name="allowBounce"/> is true.
        /// </summary>
        private static ShotResult PredictAimed(TankState attacker, TankState target, int axis, TerrainBoard terrain, TankState[] allUnits, bool allowBounce)
        {
            int faceTier   = HexGrid.ArmorFace(axis, target.Facing);
            int plate      = HexGrid.ArmorPlate(axis, target.Facing);
            int gateMargin = attacker.GunRank + faceTier - EffectiveArmorRank(target, plate);

            if (gateMargin < 0)
            {
                // Side-hit-only reflection (see ResolveAimed): front/rear non-penetrations dead-stop.
                if (!allowBounce || faceTier != VsConfig.FaceSide)
                    return new ShotResult { Step = TerminalStep.Ricocheted, ArmorFace = faceTier };

                int reflectAxis = HexGrid.ReflectAxis(axis, target.Facing);
                int bounceTargetId = FindReflectTargetPreview(
                    terrain, target.Position, reflectAxis, attacker.MaxRange, target.Id, allUnits);

                ShotResult? bounceHit = null;
                if (bounceTargetId >= 0)
                {
                    TankState bt = default;
                    foreach (var u in allUnits) if (u.Id == bounceTargetId) { bt = u; break; }
                    bounceHit = PredictAimed(attacker, bt, reflectAxis, terrain, allUnits, allowBounce: false);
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

            int bandMargin    = attacker.GunRank + faceTier - target.ArmorRank;
            int dmg           = attacker.BaseDamage + VsConfig.OvermatchBonus(bandMargin);
            bool repeatedFace = (target.PlatesHitMask & (1 << plate)) != 0;
            bool critTriggered = IsCritTriggered(faceTier, target) || repeatedFace;
            return new ShotResult
            {
                Step        = critTriggered ? TerminalStep.PenetratedCrit : TerminalStep.Penetrated,
                DamageDealt = dmg,
                ArmorFace   = faceTier,
                // CritRoll = 0 in preview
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

        private static bool IsCritTriggered(int face, in TankState target)
            => face == VsConfig.FaceRear || target.FireTurns > 0;

        /// <summary>
        /// Ammo Detonation (GDD §3.7 row 6+): instant-destroy <paramref name="originId"/>, then deal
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
