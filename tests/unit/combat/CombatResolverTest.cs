using System.Collections.Generic;
using GdUnit4;
using IronHex.Foundation;
using IronHex.VS.Core;
using static GdUnit4.Assertions;

namespace IronHex.Tests.Unit.Combat
{
    /// <summary>
    /// Verifies the D′ combat model (CD-COMBAT-PENETRATION + CD-COMBAT-OVERMATCH) by NUMBERS,
    /// not by eye. Pins the categorical rank-penetration gate, the banded overmatch damage
    /// (+0/+1/+2 cap), ricochet, the Disabled-vs-Destroyed overkill outcome, the rear crit
    /// trigger, and terrain LOS-blocking cover.
    /// <para>
    /// Setup convention: attacker at origin firing EAST (axis 0); target on the East ray.
    /// The struck face is controlled via the target's facing relative to attack axis 0
    /// (front = faces 3, rear = faces 0, side = faces 4). The VS does not gate firing on the
    /// attacker's own facing, so the attacker's Facing is irrelevant here.
    /// </para>
    /// NOTE: the only terrain property that affects VS combat resolution is LOS-blocking cover.
    /// Terrain armor bonuses / range penalties are full-game (GDD) features not present in the
    /// VS CombatResolver, so they are out of scope for these tests.
    /// </summary>
    [TestSuite]
    public class CombatResolverTest
    {
        private const int FaceFront = 0, FaceSide = 1, FaceRear = 2;

        /// <summary>Target facing that presents the requested face to a shot fired along axis 0 (East).</summary>
        private static int FacingForFace(int faceTier) => faceTier switch
        {
            FaceFront => 3, // faces back toward the attacker → front hit
            FaceRear  => 0, // faces away → rear hit
            _         => 4, // oblique → side hit
        };

        private static TankState Tank(int id, TankClass cls, Team team, HexCoord pos, int facing, int hp)
            => new()
            {
                Id = id, Class = cls, Team = team, Position = pos, Facing = facing,
                Hp = hp, ApRemaining = VsConfig.MaxAp[(int)cls], AmmoAp = VsConfig.AmmoCarryAp,
            };

        /// <summary>Builds a single shot (attacker East-of-origin onto target) and returns the prediction.</summary>
        private static ShotResult Predict(TankClass atk, TankClass tgt, int faceTier,
            int dist = 1, IEnumerable<HexCoord>? losBlockers = null)
        {
            var aPos = HexCoord.Zero;
            var tPos = new HexCoord(dist, 0, -dist); // East axis
            var attacker = Tank(0, atk, Team.Player, aPos, 0, VsConfig.MaxHp[(int)atk]);
            var target   = Tank(1, tgt, Team.AI, tPos, FacingForFace(faceTier), VsConfig.MaxHp[(int)tgt]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6), losBlockers);
            var units    = new[] { attacker, target };
            return new CombatResolver().PredictShot(attacker, target, terrain, units);
        }

        // ── 1. Penetration + damage matrix (the core design pin) ────────────────
        [TestCase]
        public void Test_RankPenetration_DamageMatrix_MatchesDesign()
        {
            // (attacker, target, faceTier, expected step, expected damage). dmg 0 = ricochet.
            // Derived from margin = gunRank + faceTier − armorRank (ranks L1/M2/H3),
            // damage = base(L2/M3/H5) + clamp(margin,0,2). Rear always penetrates → crit step.
            var cases = new (TankClass atk, TankClass tgt, int face, TerminalStep step, int dmg)[]
            {
                (TankClass.Light,  TankClass.Light,  FaceFront, TerminalStep.Penetrated,     2),
                (TankClass.Light,  TankClass.Light,  FaceSide,  TerminalStep.Penetrated,     3),
                (TankClass.Light,  TankClass.Light,  FaceRear,  TerminalStep.PenetratedCrit, 4),
                (TankClass.Light,  TankClass.Medium, FaceFront, TerminalStep.Ricocheted,     0),
                (TankClass.Light,  TankClass.Medium, FaceSide,  TerminalStep.Penetrated,     2),
                (TankClass.Light,  TankClass.Medium, FaceRear,  TerminalStep.PenetratedCrit, 3),
                (TankClass.Light,  TankClass.Heavy,  FaceFront, TerminalStep.Ricocheted,     0),
                (TankClass.Light,  TankClass.Heavy,  FaceSide,  TerminalStep.Ricocheted,     0),
                (TankClass.Light,  TankClass.Heavy,  FaceRear,  TerminalStep.PenetratedCrit, 2),

                (TankClass.Medium, TankClass.Light,  FaceFront, TerminalStep.Penetrated,     4),
                (TankClass.Medium, TankClass.Light,  FaceSide,  TerminalStep.Penetrated,     5),
                (TankClass.Medium, TankClass.Light,  FaceRear,  TerminalStep.PenetratedCrit, 5),
                (TankClass.Medium, TankClass.Medium, FaceFront, TerminalStep.Penetrated,     3),
                (TankClass.Medium, TankClass.Medium, FaceSide,  TerminalStep.Penetrated,     4),
                (TankClass.Medium, TankClass.Medium, FaceRear,  TerminalStep.PenetratedCrit, 5),
                (TankClass.Medium, TankClass.Heavy,  FaceFront, TerminalStep.Ricocheted,     0),
                (TankClass.Medium, TankClass.Heavy,  FaceSide,  TerminalStep.Penetrated,     3),
                (TankClass.Medium, TankClass.Heavy,  FaceRear,  TerminalStep.PenetratedCrit, 4),

                (TankClass.Heavy,  TankClass.Light,  FaceFront, TerminalStep.Penetrated,     7),
                (TankClass.Heavy,  TankClass.Light,  FaceSide,  TerminalStep.Penetrated,     7),
                (TankClass.Heavy,  TankClass.Light,  FaceRear,  TerminalStep.PenetratedCrit, 7),
                (TankClass.Heavy,  TankClass.Medium, FaceFront, TerminalStep.Penetrated,     6),
                (TankClass.Heavy,  TankClass.Medium, FaceSide,  TerminalStep.Penetrated,     7),
                (TankClass.Heavy,  TankClass.Medium, FaceRear,  TerminalStep.PenetratedCrit, 7),
                (TankClass.Heavy,  TankClass.Heavy,  FaceFront, TerminalStep.Penetrated,     5),
                (TankClass.Heavy,  TankClass.Heavy,  FaceSide,  TerminalStep.Penetrated,     6),
                (TankClass.Heavy,  TankClass.Heavy,  FaceRear,  TerminalStep.PenetratedCrit, 7),
            };

            foreach (var c in cases)
            {
                var r = Predict(c.atk, c.tgt, c.face);
                string ctx = $"{c.atk}->{c.tgt} face{c.face}";
                AssertThat(r.Step.ToString()).OverrideFailureMessage($"{ctx} step").IsEqual(c.step.ToString());
                AssertInt(r.DamageDealt).OverrideFailureMessage($"{ctx} dmg").IsEqual(c.dmg);
            }
        }

        // ── 2. Overmatch band is capped at +2 ───────────────────────────────────
        [TestCase]
        public void Test_OvermatchBonus_CapsAtPlusTwo()
        {
            // Heavy rear-shot on Light: margin = 3 + 2 − 1 = 4 → bonus clamps to +2, not +4.
            var r = Predict(TankClass.Heavy, TankClass.Light, FaceRear);
            AssertInt(r.DamageDealt).IsEqual(VsConfig.Damage[(int)TankClass.Heavy] + VsConfig.OvermatchBandCap); // 5 + 2 = 7
        }

        // ── 3. Crit trigger is rear-only (front/side never crit) ────────────────
        [TestCase]
        public void Test_RearHit_TriggersCrit_FrontAndSideDoNot()
        {
            AssertThat(Predict(TankClass.Heavy, TankClass.Heavy, FaceRear).Step.ToString())
                .IsEqual(TerminalStep.PenetratedCrit.ToString());
            AssertThat(Predict(TankClass.Heavy, TankClass.Heavy, FaceFront).Step.ToString())
                .IsEqual(TerminalStep.Penetrated.ToString());
            AssertThat(Predict(TankClass.Heavy, TankClass.Heavy, FaceSide).Step.ToString())
                .IsEqual(TerminalStep.Penetrated.ToString());
        }

        // ── 4. Ricochet deals no damage and mutates nothing ─────────────────────
        [TestCase]
        public void Test_Ricochet_DealsZeroDamage_AndDoesNotMutateTarget()
        {
            // Light front-shot on Heavy: margin = 1 + 0 − 3 = −2 → ricochet.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state    = new BattleState(new[] { attacker, target }, new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
            AssertInt(r.DamageDealt).IsEqual(0);
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]); // untouched
        }

        // ── 5. Overkill: excess ≥ threshold → Destroyed ─────────────────────────
        [TestCase]
        public void Test_Overkill_ExcessAboveThreshold_Destroys()
        {
            // Heavy front-shot (7 dmg, no crit) on a Light at 3 HP: excess 4 ≥ Light threshold 2 → Destroyed.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var target   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), 3);
            var state    = new BattleState(new[] { attacker, target }, new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDestroyed); // -1
            AssertThat(r.TargetDestroyed).IsTrue();
        }

        // ── 6. Below-threshold lethal hit → Disabled (capturable) ───────────────
        [TestCase]
        public void Test_BelowOverkillThreshold_Disables_Capturable()
        {
            // Light front-shot (2 dmg, no crit) on a Light at 2 HP: hp→0, excess 0 < threshold → Disabled.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), 2);
            var state    = new BattleState(new[] { attacker, target }, new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDisabled); // 0
            AssertThat(r.TargetDisabled).IsTrue();
        }

        // ── 7. Terrain: LOS-blocking cover between attacker and target blocks the shot ──
        [TestCase]
        public void Test_Terrain_LosBlockingCover_BlocksTheShot()
        {
            // Distance-2 East shot; a LOS blocker sits on the intermediate hex (1,0,-1).
            var blocked = Predict(TankClass.Heavy, TankClass.Light, FaceFront, dist: 2,
                losBlockers: new[] { new HexCoord(1, 0, -1) });
            AssertThat(blocked.Step.ToString()).IsEqual(TerminalStep.BlockedByLos.ToString());

            // Control: identical geometry, no cover → the shot lands.
            var clear = Predict(TankClass.Heavy, TankClass.Light, FaceFront, dist: 2);
            AssertThat(clear.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
        }

        // ── 8. Range / axis / unit-blocking rejection ───────────────────────────
        [TestCase]
        public void Test_OutOfRange_IsRejected()
        {
            // Light range 4; target at distance 5 on-axis.
            var r = Predict(TankClass.Light, TankClass.Light, FaceFront, dist: 5);
            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.OutOfRange.ToString());
        }

        [TestCase]
        public void Test_OffAxisTarget_IsRejected()
        {
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 1, -2), 3, VsConfig.MaxHp[(int)TankClass.Light]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var r = new CombatResolver().PredictShot(attacker, target, terrain, new[] { attacker, target });
            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.NotOnAxis.ToString());
        }

        [TestCase]
        public void Test_FriendlyTankOnAxis_BlocksLineOfFire()
        {
            // Attacker → blocker tank at (1,0,-1) → intended target at (2,0,-2): front tank shields the rear one.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var blocker  = Tank(1, TankClass.Light, Team.Player, new HexCoord(1, 0, -1), 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(2, TankClass.Light, Team.AI, new HexCoord(2, 0, -2), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));

            var r = new CombatResolver().PredictShot(attacker, target, terrain, new[] { attacker, blocker, target });

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.BlockedByUnit.ToString());
        }

        // ── 9. Repeated-face crit trigger (GDD §3.1) ────────────────────────────
        [TestCase]
        public void Test_RepeatedFace_TriggersCritInPreview()
        {
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var resolver = new CombatResolver();

            // Fresh target, first front hit → no crit (Heavy→Heavy front penetrates, not rear).
            var fresh = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var r1 = resolver.PredictShot(attacker, fresh, terrain, new[] { attacker, fresh });
            AssertThat(r1.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());

            // Same target already struck on its FRONT face → repeated-face crit.
            var marked = fresh;
            marked.PlatesHitMask = 1 << VsConfig.PlateFront;
            var r2 = resolver.PredictShot(attacker, marked, terrain, new[] { attacker, marked });
            AssertThat(r2.Step.ToString()).IsEqual(TerminalStep.PenetratedCrit.ToString());
        }

        [TestCase]
        public void Test_RepeatedFace_SecondHitOnSameFace_RollsCrit()
        {
            // Heavy→Heavy FRONT (margin 0 → penetrates, not rear → no BASE crit). 8 HP survives one 5-dmg hit.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var target   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state    = new BattleState(new[] { attacker, target }, new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));
            var resolver = new CombatResolver();

            var first  = resolver.ResolveShot(state, 0, 1); // records FRONT, no roll
            var second = resolver.ResolveShot(state, 0, 1); // FRONT again → repeated-face crit

            AssertInt(first.CritRoll).IsEqual(0);
            AssertThat(second.CritRoll >= 1).IsTrue();
            AssertThat(second.Step.ToString()).IsEqual(TerminalStep.PenetratedCrit.ToString());
        }

        // ── 10. Breached armor (variant A): a penetrated face drops 1 rank for later shots ──
        [TestCase]
        public void Test_BreachedFace_LetsWeakerGunPenetrate()
        {
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var resolver = new CombatResolver();

            // Light vs intact Heavy SIDE: margin = 1 + 1 − 3 = −1 → ricochet.
            var intact = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var r1 = resolver.PredictShot(attacker, intact, terrain, new[] { attacker, intact });
            AssertThat(r1.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());

            // Same Heavy with the STRUCK flank already breached: margin = 1 + 1 − 2 = 0 → penetrates.
            // FacingForFace(FaceSide)=4 presents the RIGHT plate to an East shot, so breach the right.
            var breached = intact;
            breached.BreachedPlatesMask = 1 << VsConfig.PlateRight;
            var r2 = resolver.PredictShot(attacker, breached, terrain, new[] { attacker, breached });
            AssertThat(r2.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertInt(r2.DamageDealt).IsEqual(VsConfig.Damage[(int)TankClass.Light]); // base 2, +0 band
        }

        [TestCase]
        public void Test_Penetration_RecordsBreach_OnlyOnTheStruckFace()
        {
            // Medium penetrates Heavy SIDE (margin 2+1−3 = 0) → that side is breached; front/rear are not.
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var target   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state    = new BattleState(new[] { attacker, target }, new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            new CombatResolver().ResolveShot(state, 0, 1);

            // FacingForFace(FaceSide)=4 presents the RIGHT plate to an East shot.
            int mask = state.Units[1].BreachedPlatesMask;
            AssertThat((mask & (1 << VsConfig.PlateRight)) != 0).IsTrue();   // struck (right) flank breached
            AssertThat((mask & (1 << VsConfig.PlateLeft))  != 0).IsFalse();  // OPPOSITE (left) flank intact — no bleed-across
            AssertThat((mask & (1 << VsConfig.PlateFront)) != 0).IsFalse();  // front intact
            AssertThat((mask & (1 << VsConfig.PlateRear))  != 0).IsFalse();  // rear intact
        }

        [TestCase]
        public void Test_Breach_DoesNotBleedAcrossFlanks_OppositeFlankStillRicochets()
        {
            // CD-COMBAT-BREACH-LOCALITY: a breach is a localized hole, not a symmetric rank. Breaching the
            // RIGHT flank must NOT open the intact LEFT flank's gate.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var resolver = new CombatResolver();

            // Right flank cracked. Facing 4 presents the RIGHT plate to an East shot → Light now penetrates.
            var rightExposed = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), 4, VsConfig.MaxHp[(int)TankClass.Heavy]);
            rightExposed.BreachedPlatesMask = 1 << VsConfig.PlateRight;
            var rRight = resolver.PredictShot(attacker, rightExposed, terrain, new[] { attacker, rightExposed });
            AssertThat(rRight.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());

            // Same breach mask (right cracked), but facing 2 presents the intact LEFT plate to an East shot.
            // Gate = 1 + 1 − 3 = −1 → still ricochets. The breach did NOT bleed across.
            var leftExposed = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), 2, VsConfig.MaxHp[(int)TankClass.Heavy]);
            leftExposed.BreachedPlatesMask = 1 << VsConfig.PlateRight;
            var rLeft = resolver.PredictShot(attacker, leftExposed, terrain, new[] { attacker, leftExposed });
            AssertThat(rLeft.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
        }

        [TestCase]
        public void Test_RepeatedFace_DoesNotCrossFlanks_OppositeFlankIsNotACrit()
        {
            // A prior hit on the RIGHT flank must not make the FIRST hit on the LEFT flank count as repeated.
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var resolver = new CombatResolver();

            // Right flank already struck; fire at the LEFT flank (facing 2). Medium side pen 2+1−3=0,
            // left plate never hit → NOT a repeated-face crit.
            var leftFresh = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), 2, VsConfig.MaxHp[(int)TankClass.Heavy]);
            leftFresh.PlatesHitMask = 1 << VsConfig.PlateRight;
            var rLeft = resolver.PredictShot(attacker, leftFresh, terrain, new[] { attacker, leftFresh });
            AssertThat(rLeft.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString()); // NOT PenetratedCrit

            // Contrast: fire at the already-struck RIGHT flank (facing 4) → repeated-face crit roll.
            var rightRepeat = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), 4, VsConfig.MaxHp[(int)TankClass.Heavy]);
            rightRepeat.PlatesHitMask = 1 << VsConfig.PlateRight;
            var rRight = resolver.PredictShot(attacker, rightRepeat, terrain, new[] { attacker, rightRepeat });
            AssertThat(rRight.Step.ToString()).IsEqual(TerminalStep.PenetratedCrit.ToString());
        }

        [TestCase]
        public void Test_BreachIsGateOnly_DoesNotInflateDamage_CaptureGuard()
        {
            // CD-COMBAT-BREACH guard: a breach opens the GATE but the damage band uses BASE armor.
            // Light into a Heavy whose REAR is already breached: gate 1+2−2=1 penetrates, but the band
            // uses base rear margin 1+2−3=0 → +0 → still base 2 damage (NOT inflated to 3/4).
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var target   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceRear), VsConfig.MaxHp[(int)TankClass.Heavy]);
            target.BreachedPlatesMask = 1 << VsConfig.PlateRear;

            var r = new CombatResolver().PredictShot(attacker, target, terrain, new[] { attacker, target });

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.PenetratedCrit.ToString()); // rear → crit step
            AssertInt(r.DamageDealt).IsEqual(VsConfig.Damage[(int)TankClass.Light]);        // 2, not inflated
        }

        // ── 11. Ammo Detonation (GDD §3.7 row 6+): instant-destroy + adjacent splash + chain ──

        /// <summary>
        /// Returns a fresh, unconsumed Pcg32 whose FIRST <see cref="Pcg32.RollD6"/> equals
        /// <paramref name="target"/>. In ResolveShot the crit roll is the only RNG draw, so this
        /// seed forces the crit table result. Deterministic: the scan is identical every run.
        /// </summary>
        private static Pcg32 SeedRollingD6(int target)
        {
            for (ulong s = 1; s < 1_000_000UL; s++)
                if (new Pcg32(s, 1UL).RollD6() == target)
                    return new Pcg32(s, 1UL);
            throw new System.InvalidOperationException($"no seed rolled {target}");
        }

        [TestCase]
        public void Test_AmmoDetonation_DestroysTarget_AndSplashesAdjacentAlliesAndEnemies()
        {
            // Arrange: Light fires EAST onto a Heavy at distance 2 (attacker NOT adjacent to target,
            // so the attacker cannot itself catch the splash). Rear hit → crit step; seed forces roll 6.
            var tPos     = new HexCoord(2, 0, -2);
            var allyHex  = HexGrid.Neighbor(tPos, 1); // a tank on the SAME team as the target
            var enemyHex = HexGrid.Neighbor(tPos, 4); // a tank on the attacker's team
            var farHex   = new HexCoord(5, 0, -5);    // distance 3 from target → out of splash radius

            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Heavy, Team.AI,     tPos,    FacingForFace(FaceRear), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var ally     = Tank(2, TankClass.Heavy, Team.AI,     allyHex,  0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var enemy    = Tank(3, TankClass.Heavy, Team.Player,  enemyHex, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var far      = Tank(4, TankClass.Heavy, Team.AI,      farHex,   0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state    = new BattleState(new[] { attacker, target, ally, enemy, far },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 8)), SeedRollingD6(6));

            // Act
            var r = new CombatResolver().ResolveShot(state, 0, 1);

            // Assert: row-6 detonation supersedes ordinary damage and annihilates the target.
            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.PenetratedCrit.ToString());
            AssertInt(r.CritRoll).IsEqual(6);
            AssertThat(r.CritName).IsEqual("Ammo Detonation");
            AssertThat(r.TargetDestroyed).IsTrue();
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDestroyed); // -1, hex Empty

            // Both adjacent tanks take splash — allies are NOT spared (GDD).
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy] - VsConfig.AmmoDetonationSplash); // 8 → 6
            AssertInt(state.Units[3].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy] - VsConfig.AmmoDetonationSplash); // 8 → 6

            // A tank outside the splash radius is untouched.
            AssertInt(state.Units[4].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]); // 8
        }

        [TestCase]
        public void Test_AmmoDetonation_ChainsThroughAdjacentTankDestroyedBySplash()
        {
            // Arrange: target T detonates. A is an already-Disabled (HP 0) tank adjacent to T — the
            // 2-splash drives it to Destroyed (|−2| ≥ Light overkill threshold 2), so A chains. B sits
            // adjacent to A but NOT to T, so any damage B takes can only come from A's chain detonation.
            var tPos = new HexCoord(2, 0, -2);
            var aHex = HexGrid.Neighbor(tPos, 1);
            var bHex = HexGrid.Neighbor(aHex, 1); // two steps out → distance 2 from T → not adjacent to T

            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Heavy, Team.AI,     tPos, FacingForFace(FaceRear), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var a        = Tank(2, TankClass.Light, Team.AI,     aHex, 0, VsConfig.HpDisabled); // HP 0, Disabled
            var b        = Tank(3, TankClass.Heavy, Team.Player, bHex, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state    = new BattleState(new[] { attacker, target, a, b },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 8)), SeedRollingD6(6));

            // Act
            new CombatResolver().ResolveShot(state, 0, 1);

            // Assert: T destroyed → A destroyed by splash → A chains → B takes splash.
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDestroyed);                                              // T
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.HpDestroyed);                                              // A chained
            AssertInt(state.Units[3].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy] - VsConfig.AmmoDetonationSplash); // B: 8 → 6
        }

        // ── 12. §3.10 Ammo-rack detonation precondition ─────────────────────────

        [TestCase]
        public void Test_AmmoDetonation_EmptyRack_DegradesToOrdinaryDestroy_NoSplash()
        {
            // Target's rack is EMPTY → a roll-6 has nothing to cook off. It still Destroys the tank
            // (catastrophic hit) but produces NO splash and NO chain (§3.10).
            var tPos     = new HexCoord(2, 0, -2);
            var nbrHex   = HexGrid.Neighbor(tPos, 1);
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Heavy, Team.AI, tPos, FacingForFace(FaceRear), VsConfig.MaxHp[(int)TankClass.Heavy]);
            target.AmmoAp = 0; // empty rack
            var neighbour = Tank(2, TankClass.Heavy, Team.AI, nbrHex, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state = new BattleState(new[] { attacker, target, neighbour },
                                        new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 8)), SeedRollingD6(6));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertInt(r.CritRoll).IsEqual(6);
            AssertThat(r.TargetDestroyed).IsTrue();
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDestroyed);                       // still Destroyed
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]);       // NO splash — untouched
        }

        [TestCase]
        public void Test_AmmoDetonation_ChainStopsAtEmptyRackNeighbour()
        {
            // T (has ammo) detonates and splashes A. A is Disabled AND empty-rack: the splash Destroys it
            // but it does NOT chain — so B (adjacent only to A) is untouched. Firebreak (§3.10).
            var tPos = new HexCoord(2, 0, -2);
            var aHex = HexGrid.Neighbor(tPos, 1);
            var bHex = HexGrid.Neighbor(aHex, 1);
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Heavy, Team.AI, tPos, FacingForFace(FaceRear), VsConfig.MaxHp[(int)TankClass.Heavy]); // has ammo → detonates
            var a        = Tank(2, TankClass.Light, Team.AI, aHex, 0, VsConfig.HpDisabled);
            a.AmmoAp = 0; // empty → killed by splash but no onward chain
            var b        = Tank(3, TankClass.Heavy, Team.Player, bHex, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state = new BattleState(new[] { attacker, target, a, b },
                                        new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 8)), SeedRollingD6(6));

            new CombatResolver().ResolveShot(state, 0, 1);

            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDestroyed);                  // T detonated
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.HpDestroyed);                  // A killed by splash
            AssertInt(state.Units[3].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]);  // B untouched — chain stopped at empty A
        }

        [TestCase]
        public void Test_Shot_ExpendsOneAmmoRound()
        {
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var target   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var state    = new BattleState(new[] { attacker, target }, new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            int before = state.Units[0].AmmoAp;
            new CombatResolver().ResolveShot(state, 0, 1);

            AssertInt(state.Units[0].AmmoAp).IsEqual(before - 1); // one round spent per fired shot
        }

        // ── 13. Ricochet reflection / corner-bounce (CD-COMBAT-RICOCHET, GDD §3.4) ──
        //
        // Geometry: attacker fires EAST (axis 0). A Heavy at (1,0,-1) facing 2 presents its SIDE to
        // the shot — Light vs Heavy side margin = 1 + 1 − 3 = −1 → ricochet. The bounce axis mirrors
        // the incoming direction across the target's facing line: ReflectAxis(0, 2) = (2*2 − 0) mod 6
        // = 4 (NW). The deflected round walks NW (axis 4 = (0,-1,1)) from the Heavy's hex and
        // re-resolves against the first tank it meets.

        private static TankState SideRicochetHeavy(int id, Team team)
            => Tank(id, TankClass.Heavy, team, new HexCoord(1, 0, -1), facing: 2, VsConfig.MaxHp[(int)TankClass.Heavy]);

        [TestCase]
        public void Test_Ricochet_FieldReport_WestShotOnSEHeavy_BouncesIntoTankNE()
        {
            // REGRESSION (field report 2026-06-14): a Light at (-1,-1,2) fires WEST (axis 3) at a Heavy
            // at (-2,-1,3) facing SE (1) — side ricochet. The deflected round must reflect NE (axis 5)
            // and strike the Medium one hex NE at (-1,-2,3); it previously flew the wrong way (SW) into
            // empty space because ReflectAxis had a sign error. The Medium presents its SIDE to the
            // NE-bound round (Light vs Medium side margin 1+1−2 = 0 → penetrates for base Light damage).
            var attacker = Tank(0, TankClass.Light,  Team.Player, new HexCoord(-1, -1, 2), facing: 3, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy    = Tank(1, TankClass.Heavy,  Team.AI,     new HexCoord(-2, -1, 3), facing: 1, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var medium   = Tank(2, TankClass.Medium, Team.AI,     new HexCoord(-1, -2, 3), facing: 1, VsConfig.MaxHp[(int)TankClass.Medium]);
            var state    = new BattleState(new[] { attacker, heavy, medium },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 3)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
            AssertThat(r.Bounced).IsTrue();
            AssertInt(r.ReflectAxis).IsEqual(5);   // NE
            AssertInt(r.BounceTargetId).IsEqual(2); // the Medium
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]); // Heavy untouched (ricochet)
            AssertThat(r.BounceHit.HasValue).IsTrue();
            AssertThat(r.BounceHit!.Value.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Medium] - VsConfig.Damage[(int)TankClass.Light]); // 5 → 3
        }

        [TestCase]
        public void Test_Ricochet_FrontalHit_DeadStops_NoReflection()
        {
            // DESIGN RULING (2026-06-14): reflection is a SIDE-hit mechanic only. A frontal (head-on)
            // non-penetration is a dead stop — the round is absorbed, NOT deflected forward or backward.
            // Light fires EAST into a Heavy's FRONT (margin 1+0−3 = −2 → ricochet). A tank lined up
            // directly behind the Heavy (where the old forward-skip would have struck) must be untouched.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy    = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var behind   = Tank(2, TankClass.Light, Team.AI, new HexCoord(2, 0, -2), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var state    = new BattleState(new[] { attacker, heavy, behind },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
            AssertThat(r.Bounced).IsFalse();              // frontal hit does NOT reflect
            AssertThat(r.BounceHit.HasValue).IsFalse();
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]);  // Heavy untouched
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light]);  // tank behind untouched (no forward-skip)
        }

        [TestCase]
        public void Test_Ricochet_ReflectsAndStrikesTankOnReflectionAxis()
        {
            // The bounce target sits one hex NW of the Heavy, facing 1 so the NW-travelling round hits
            // its FRONT (Light vs Light front margin 0 → penetrates, 2 dmg, no crit → no RNG draw).
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy    = SideRicochetHeavy(1, Team.AI);
            var bounceTgt = Tank(2, TankClass.Light, Team.AI, new HexCoord(1, -1, 0), facing: 1, VsConfig.MaxHp[(int)TankClass.Light]);
            var state    = new BattleState(new[] { attacker, heavy, bounceTgt },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            // Primary shot ricochets off the Heavy and reflects.
            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
            AssertThat(r.Bounced).IsTrue();
            AssertInt(r.ReflectAxis).IsEqual(4); // NW
            AssertInt(r.BounceTargetId).IsEqual(2);
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]); // Heavy untouched by the ricochet

            // The reflected round penetrates the second tank for base Light damage.
            AssertThat(r.BounceHit.HasValue).IsTrue();
            AssertThat(r.BounceHit!.Value.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertInt(r.BounceHit!.Value.DamageDealt).IsEqual(VsConfig.Damage[(int)TankClass.Light]); // 2
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light] - VsConfig.Damage[(int)TankClass.Light]); // 3 → 1
        }

        [TestCase]
        public void Test_Ricochet_ReflectedRound_CannotBounceASecondTime()
        {
            // Reflected round meets a Heavy front (margin 1+0−3 = −2 → would ricochet). With bounce
            // disabled on the reflected shot, the round is LOST — a tank further along is untouched.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy    = SideRicochetHeavy(1, Team.AI);
            var blockHeavy = Tank(2, TankClass.Heavy, Team.AI, new HexCoord(1, -1, 0), facing: 1, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var behind     = Tank(3, TankClass.Light, Team.AI, new HexCoord(1, -2, 1), facing: 1, VsConfig.MaxHp[(int)TankClass.Light]);
            var state    = new BattleState(new[] { attacker, heavy, blockHeavy, behind },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertThat(r.Bounced).IsTrue();
            AssertInt(r.BounceTargetId).IsEqual(2);
            AssertThat(r.BounceHit.HasValue).IsTrue();
            AssertThat(r.BounceHit!.Value.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
            AssertThat(r.BounceHit!.Value.Bounced).IsFalse(); // no second reflection
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]); // bounce-Heavy unharmed (ricochet)
            AssertInt(state.Units[3].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light]); // tank behind it untouched
        }

        [TestCase]
        public void Test_Ricochet_ReflectsIntoEmptySpace_RoundIsLost()
        {
            // Nothing on the reflection axis → the round reflects but strikes no one.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy    = SideRicochetHeavy(1, Team.AI);
            var state    = new BattleState(new[] { attacker, heavy },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertThat(r.Bounced).IsTrue();
            AssertInt(r.ReflectAxis).IsEqual(4); // NW
            AssertInt(r.BounceTargetId).IsEqual(-1);
            AssertThat(r.BounceHit.HasValue).IsFalse();
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]);
        }

        [TestCase]
        public void Test_Ricochet_WallStopsTheReflectedRound()
        {
            // A wall (LOS blocker) on the reflection path stops the round before it reaches a tank.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy    = SideRicochetHeavy(1, Team.AI);
            var behindWall = Tank(2, TankClass.Light, Team.AI, new HexCoord(1, -2, 1), facing: 1, VsConfig.MaxHp[(int)TankClass.Light]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6), new[] { new HexCoord(1, -1, 0) }); // wall on the NW path
            var state    = new BattleState(new[] { attacker, heavy, behindWall }, terrain, new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertThat(r.Bounced).IsTrue();
            AssertInt(r.BounceTargetId).IsEqual(-1);             // wall stops the reflected round
            AssertThat(r.BounceHit.HasValue).IsFalse();
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light]); // tank behind the wall is safe
        }

        [TestCase]
        public void Test_Ricochet_ReflectedRound_HitsAlly_GeometryIgnoresTeams()
        {
            // The reflected round is blind to teams: an ally on the reflection axis takes the hit
            // (consistent with Ammo Detonation splash). The bounce target is on the ATTACKER's team.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy    = SideRicochetHeavy(1, Team.AI);
            var ally     = Tank(2, TankClass.Light, Team.Player, new HexCoord(1, -1, 0), facing: 1, VsConfig.MaxHp[(int)TankClass.Light]);
            var state    = new BattleState(new[] { attacker, heavy, ally },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertInt(r.BounceTargetId).IsEqual(2);
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light] - VsConfig.Damage[(int)TankClass.Light]); // ally hit: 3 → 1
        }

        [TestCase]
        public void Test_Ricochet_PredictShot_ForeseesTheBounce_WithoutMutating()
        {
            // The preview must mirror the resolved bounce so the shot UI is honest — and consume no state.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy    = SideRicochetHeavy(1, Team.AI);
            var bounceTgt = Tank(2, TankClass.Light, Team.AI, new HexCoord(1, -1, 0), facing: 1, VsConfig.MaxHp[(int)TankClass.Light]);
            var units    = new[] { attacker, heavy, bounceTgt };
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));

            var r = new CombatResolver().PredictShot(attacker, heavy, terrain, units);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
            AssertThat(r.Bounced).IsTrue();
            AssertInt(r.BounceTargetId).IsEqual(2);
            AssertThat(r.BounceHit.HasValue).IsTrue();
            AssertThat(r.BounceHit!.Value.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertInt(r.BounceHit!.Value.DamageDealt).IsEqual(VsConfig.Damage[(int)TankClass.Light]);
            // No mutation: the inputs are value-type snapshots, but assert HP fields are still full.
            AssertInt(bounceTgt.Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light]);
        }
    }
}
