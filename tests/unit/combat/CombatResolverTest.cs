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
            // Derived from margin = gunRank + FaceTierBonus[face] − armorRank (face bonus −1/0/+1, ranks L1/M2/H3),
            // damage = base(L2/M3/H5) + clamp(margin,0,2). FRONT pens only a strictly-HIGHER rank (same class
            // ricochets head-on); SIDE pens equal-or-higher; REAR pens a gun at most one rank below. A penetrating
            // shot is always TerminalStep.Penetrated — there is no crit step (CD-COMBAT-NO-CRIT).
            var cases = new (TankClass atk, TankClass tgt, int face, TerminalStep step, int dmg)[]
            {
                (TankClass.Light,  TankClass.Light,  FaceFront, TerminalStep.Ricocheted,     0), // 1−1−1=−1
                (TankClass.Light,  TankClass.Light,  FaceSide,  TerminalStep.Penetrated,     2), // 1+0−1=0
                (TankClass.Light,  TankClass.Light,  FaceRear,  TerminalStep.Penetrated, 3), // 1+1−1=1
                (TankClass.Light,  TankClass.Medium, FaceFront, TerminalStep.Ricocheted,     0), // 1−1−2=−2
                (TankClass.Light,  TankClass.Medium, FaceSide,  TerminalStep.Ricocheted,     0), // 1+0−2=−1
                (TankClass.Light,  TankClass.Medium, FaceRear,  TerminalStep.Penetrated, 2), // 1+1−2=0
                (TankClass.Light,  TankClass.Heavy,  FaceFront, TerminalStep.Ricocheted,     0), // 1−1−3=−3
                (TankClass.Light,  TankClass.Heavy,  FaceSide,  TerminalStep.Ricocheted,     0), // 1+0−3=−2
                (TankClass.Light,  TankClass.Heavy,  FaceRear,  TerminalStep.Ricocheted,     0), // 1+1−3=−1  ← Light CANNOT rear-pen Heavy (intact)

                (TankClass.Medium, TankClass.Light,  FaceFront, TerminalStep.Penetrated,     3), // 2−1−1=0
                (TankClass.Medium, TankClass.Light,  FaceSide,  TerminalStep.Penetrated,     4), // 2+0−1=1
                (TankClass.Medium, TankClass.Light,  FaceRear,  TerminalStep.Penetrated, 5), // 2+1−1=2
                (TankClass.Medium, TankClass.Medium, FaceFront, TerminalStep.Ricocheted,     0), // 2−1−2=−1
                (TankClass.Medium, TankClass.Medium, FaceSide,  TerminalStep.Penetrated,     3), // 2+0−2=0
                (TankClass.Medium, TankClass.Medium, FaceRear,  TerminalStep.Penetrated, 4), // 2+1−2=1
                (TankClass.Medium, TankClass.Heavy,  FaceFront, TerminalStep.Ricocheted,     0), // 2−1−3=−2
                (TankClass.Medium, TankClass.Heavy,  FaceSide,  TerminalStep.Ricocheted,     0), // 2+0−3=−1
                (TankClass.Medium, TankClass.Heavy,  FaceRear,  TerminalStep.Penetrated, 3), // 2+1−3=0

                (TankClass.Heavy,  TankClass.Light,  FaceFront, TerminalStep.Penetrated,     6), // 3−1−1=1
                (TankClass.Heavy,  TankClass.Light,  FaceSide,  TerminalStep.Penetrated,     7), // 3+0−1=2
                (TankClass.Heavy,  TankClass.Light,  FaceRear,  TerminalStep.Penetrated, 7), // 3+1−1=3→cap2
                (TankClass.Heavy,  TankClass.Medium, FaceFront, TerminalStep.Penetrated,     5), // 3−1−2=0
                (TankClass.Heavy,  TankClass.Medium, FaceSide,  TerminalStep.Penetrated,     6), // 3+0−2=1
                (TankClass.Heavy,  TankClass.Medium, FaceRear,  TerminalStep.Penetrated, 7), // 3+1−2=2→cap2
                (TankClass.Heavy,  TankClass.Heavy,  FaceFront, TerminalStep.Ricocheted,     0), // 3−1−3=−1
                (TankClass.Heavy,  TankClass.Heavy,  FaceSide,  TerminalStep.Penetrated,     5), // 3+0−3=0
                (TankClass.Heavy,  TankClass.Heavy,  FaceRear,  TerminalStep.Penetrated, 6), // 3+1−3=1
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
            // Heavy rear-shot on Light: margin = 3 + 1 − 1 = 3 → bonus clamps to +2, not +3.
            var r = Predict(TankClass.Heavy, TankClass.Light, FaceRear);
            AssertInt(r.DamageDealt).IsEqual(VsConfig.Damage[(int)TankClass.Heavy] + VsConfig.OvermatchBandCap); // 5 + 2 = 7
        }

        // ── 3. No crit step — every penetration is an ordinary Penetrated (CD-COMBAT-NO-CRIT) ────
        [TestCase]
        public void Test_NoCritStep_EveryPenetrationIsOrdinary()
        {
            // The D6 crit was removed: a rear hit (the old crit trigger) is now just Penetrated, same as
            // a front/side hit. The only special outcome is a deterministic Ammo Detonation (see §11).
            AssertThat(Predict(TankClass.Heavy, TankClass.Heavy, FaceRear).Step.ToString())
                .IsEqual(TerminalStep.Penetrated.ToString());
            AssertThat(Predict(TankClass.Heavy, TankClass.Light, FaceFront).Step.ToString())
                .IsEqual(TerminalStep.Penetrated.ToString());
            AssertThat(Predict(TankClass.Heavy, TankClass.Light, FaceSide).Step.ToString())
                .IsEqual(TerminalStep.Penetrated.ToString());
        }

        // ── 4. Ricochet deals no damage and mutates nothing ─────────────────────
        [TestCase]
        public void Test_Ricochet_DealsZeroDamage_AndDoesNotMutateTarget()
        {
            // Light front-shot on Heavy: margin = 1 + (−1) − 3 = −3 → ricochet.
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
            // Heavy front-shot (6 dmg) on a Light at 3 HP: excess 3 ≥ Light threshold 2 → Destroyed.
            // Under CD-COMBAT-NO-CRIT this overkill on a non-empty rack ALSO fires a deterministic detonation.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var target   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), 3);
            var state    = new BattleState(new[] { attacker, target }, new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDestroyed); // -1
            AssertThat(r.TargetDestroyed).IsTrue();
            AssertThat(r.Detonated).IsTrue(); // overkill + live rack → Ammo Detonation
        }

        // ── 6. Below-threshold lethal hit → Disabled (capturable) ───────────────
        [TestCase]
        public void Test_BelowOverkillThreshold_Disables_Capturable()
        {
            // Light SIDE-shot (2 dmg, no crit) on a Light at 2 HP: hp→0, excess 0 < threshold → Disabled.
            // (Light→Light front now ricochets, so the below-threshold lethal hit is taken on the side.)
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceSide), 2);
            var state    = new BattleState(new[] { attacker, target }, new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDisabled); // 0
            AssertThat(r.TargetDisabled).IsTrue();
            AssertThat(r.Detonated).IsFalse(); // a capturable Disable never detonates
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
            // Range is 6; target at distance 7 on-axis is out of range.
            var r = Predict(TankClass.Light, TankClass.Light, FaceFront, dist: 7);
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

        // (Repeated-face crit tests removed — CD-COMBAT-NO-CRIT eliminated the crit roll and the
        //  repeated-face trigger; PlatesHitMask is gone. Breach locality is still pinned below.)

        // ── 10. Breached armor (variant A): a penetrated face drops 1 rank for later shots ──
        [TestCase]
        public void Test_BreachedFace_LetsWeakerGunPenetrate()
        {
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var resolver = new CombatResolver();

            // Light vs intact Medium SIDE: margin = 1 + 0 − 2 = −1 → ricochet.
            // (Side bonus is now 0, so a single breach tips the −1 boundary on a MEDIUM, not a Heavy:
            //  Light vs Heavy side is −2 and a −1 breach still ricochets.)
            var intact = Tank(1, TankClass.Medium, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Medium]);
            var r1 = resolver.PredictShot(attacker, intact, terrain, new[] { attacker, intact });
            AssertThat(r1.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());

            // Same Medium with the STRUCK flank already breached: margin = 1 + 0 − (2−1) = 0 → penetrates.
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
            // Medium penetrates Medium SIDE (margin 2+0−2 = 0) → that side is breached; front/rear are not.
            // (Medium vs Heavy side now ricochets, so use an equal-class side pen to record the breach.)
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var target   = Tank(1, TankClass.Medium, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Medium]);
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

            // Right flank cracked. Facing 4 presents the RIGHT plate to an East shot → Light now penetrates
            // (Medium target: gate 1 + 0 − (2−1) = 0). Heavy can't be opened by one breach on the side now.
            var rightExposed = Tank(1, TankClass.Medium, Team.AI, new HexCoord(1, 0, -1), 4, VsConfig.MaxHp[(int)TankClass.Medium]);
            rightExposed.BreachedPlatesMask = 1 << VsConfig.PlateRight;
            var rRight = resolver.PredictShot(attacker, rightExposed, terrain, new[] { attacker, rightExposed });
            AssertThat(rRight.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());

            // Same breach mask (right cracked), but facing 2 presents the intact LEFT plate to an East shot.
            // Gate = 1 + 0 − 2 = −1 → still ricochets. The breach did NOT bleed across.
            var leftExposed = Tank(1, TankClass.Medium, Team.AI, new HexCoord(1, 0, -1), 2, VsConfig.MaxHp[(int)TankClass.Medium]);
            leftExposed.BreachedPlatesMask = 1 << VsConfig.PlateRight;
            var rLeft = resolver.PredictShot(attacker, leftExposed, terrain, new[] { attacker, leftExposed });
            AssertThat(rLeft.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
        }

        [TestCase]
        public void Test_BreachIsGateOnly_DoesNotInflateDamage_CaptureGuard()
        {
            // CD-COMBAT-BREACH guard: a breach opens the GATE but the damage band uses BASE armor.
            // Light into a Heavy whose REAR is already breached: gate 1+1−(3−1)=0 penetrates (this is the ONLY
            // way Light cracks a Heavy — a pre-breached rear), but the band uses base rear margin 1+1−3=−1
            // → +0 → still base 2 damage (NOT inflated).
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var target   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceRear), VsConfig.MaxHp[(int)TankClass.Heavy]);
            target.BreachedPlatesMask = 1 << VsConfig.PlateRear;

            var r = new CombatResolver().PredictShot(attacker, target, terrain, new[] { attacker, target });

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString()); // penetrates (no crit step)
            AssertInt(r.DamageDealt).IsEqual(VsConfig.Damage[(int)TankClass.Light]);    // 2, not inflated
        }

        // ── 11. Ammo Detonation (CD-COMBAT-NO-CRIT): a deterministic OVERKILL (excess ≥ class threshold)
        //        on a non-empty rack instant-destroys the target + splashes adjacent tanks + chains.
        //        No D6, no seed — the detonation is a pure function of the overkill margin. ──

        [TestCase]
        public void Test_AmmoDetonation_DestroysTarget_AndSplashesAdjacentAlliesAndEnemies()
        {
            // Arrange: a Heavy fires EAST onto a low-HP Heavy at distance 2 (attacker NOT adjacent, so it
            // cannot catch its own splash). Heavy→Heavy rear dmg = 3+1−3 → 5+1 = 6; target at 1 HP → excess
            // 5 ≥ Heavy threshold 4 → OVERKILL → deterministic Ammo Detonation (rack non-empty). No seed.
            var tPos     = new HexCoord(2, 0, -2);
            var allyHex  = HexGrid.Neighbor(tPos, 1); // a tank on the SAME team as the target
            var enemyHex = HexGrid.Neighbor(tPos, 4); // a tank on the attacker's team
            var farHex   = new HexCoord(5, 0, -5);    // distance 3 from target → out of splash radius

            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var target   = Tank(1, TankClass.Heavy, Team.AI,     tPos,    FacingForFace(FaceRear), 1); // low HP → overkilled
            var ally     = Tank(2, TankClass.Heavy, Team.AI,     allyHex,  0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var enemy    = Tank(3, TankClass.Heavy, Team.Player,  enemyHex, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var far      = Tank(4, TankClass.Heavy, Team.AI,      farHex,   0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state    = new BattleState(new[] { attacker, target, ally, enemy, far },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 8)), new Pcg32(1UL, 1UL));

            // Act
            var r = new CombatResolver().ResolveShot(state, 0, 1);

            // Assert: the overkill detonation annihilates the target.
            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertThat(r.Detonated).IsTrue();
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
            // Arrange: target T is overkilled and detonates. A is an already-Disabled (HP 0) tank adjacent
            // to T — the 2-splash drives it to Destroyed (|−2| ≥ Light overkill threshold 2), so A chains. B
            // sits adjacent to A but NOT to T, so any damage B takes can only come from A's chain detonation.
            var tPos = new HexCoord(2, 0, -2);
            var aHex = HexGrid.Neighbor(tPos, 1);
            var bHex = HexGrid.Neighbor(aHex, 1); // two steps out → distance 2 from T → not adjacent to T

            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]); // Heavy rear dmg 6 overkills the low-HP target
            var target   = Tank(1, TankClass.Heavy, Team.AI,     tPos, FacingForFace(FaceRear), 1); // low HP → overkilled
            var a        = Tank(2, TankClass.Light, Team.AI,     aHex, 0, VsConfig.HpDisabled); // HP 0, Disabled
            var b        = Tank(3, TankClass.Heavy, Team.Player, bHex, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state    = new BattleState(new[] { attacker, target, a, b },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 8)), new Pcg32(1UL, 1UL));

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
            // Target's rack is EMPTY → an overkill has nothing to cook off. It still Destroys the tank
            // (catastrophic hit) but produces NO splash and NO chain — Detonated is false (§3.10).
            var tPos     = new HexCoord(2, 0, -2);
            var nbrHex   = HexGrid.Neighbor(tPos, 1);
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]); // Heavy rear dmg 6 overkills the low-HP target
            var target   = Tank(1, TankClass.Heavy, Team.AI, tPos, FacingForFace(FaceRear), 1); // low HP → overkilled
            target.AmmoAp = 0; // empty rack
            var neighbour = Tank(2, TankClass.Heavy, Team.AI, nbrHex, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state = new BattleState(new[] { attacker, target, neighbour },
                                        new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 8)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertThat(r.Detonated).IsFalse();                                               // empty rack → no detonation
            AssertThat(r.TargetDestroyed).IsTrue();
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDestroyed);                       // still Destroyed (cold wreck)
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
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]); // Heavy rear dmg 6 overkills the low-HP target
            var target   = Tank(1, TankClass.Heavy, Team.AI, tPos, FacingForFace(FaceRear), 1); // low HP, has ammo → detonates
            var a        = Tank(2, TankClass.Light, Team.AI, aHex, 0, VsConfig.HpDisabled);
            a.AmmoAp = 0; // empty → killed by splash but no onward chain
            var b        = Tank(3, TankClass.Heavy, Team.Player, bHex, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state = new BattleState(new[] { attacker, target, a, b },
                                        new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 8)), new Pcg32(1UL, 1UL));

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
        // the shot — Light vs Heavy side margin = 1 + 0 − 3 = −2 → ricochet. The bounce axis mirrors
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
            // and strike the bounce tank one hex NE at (-1,-2,3); it previously flew the wrong way (SW) into
            // empty space because ReflectAxis had a sign error. The bounce Light presents its SIDE to the
            // NE-bound round (Light vs Light side margin 1+0−1 = 0 → penetrates for base Light damage).
            // (Bounce target is a LIGHT: Light vs Medium side now ricochets under the −1 face shift.)
            var attacker = Tank(0, TankClass.Light,  Team.Player, new HexCoord(-1, -1, 2), facing: 3, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy    = Tank(1, TankClass.Heavy,  Team.AI,     new HexCoord(-2, -1, 3), facing: 1, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var bounceTgt = Tank(2, TankClass.Light, Team.AI,     new HexCoord(-1, -2, 3), facing: 1, VsConfig.MaxHp[(int)TankClass.Light]);
            var state    = new BattleState(new[] { attacker, heavy, bounceTgt },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 3)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
            AssertThat(r.Bounced).IsTrue();
            AssertInt(r.ReflectAxis).IsEqual(5);   // NE
            AssertInt(r.BounceTargetId).IsEqual(2); // the bounce Light
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]); // Heavy untouched (ricochet)
            AssertThat(r.BounceHit.HasValue).IsTrue();
            AssertThat(r.BounceHit!.Value.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light] - VsConfig.Damage[(int)TankClass.Light]); // 3 → 1
        }

        [TestCase]
        public void Test_Ricochet_FrontalHit_DeadStops_NoReflection()
        {
            // DESIGN RULING (2026-06-14): reflection is a SIDE-hit mechanic only. A frontal (head-on)
            // non-penetration is a dead stop — the round is absorbed, NOT deflected forward or backward.
            // Light fires EAST into a Heavy's FRONT (margin 1−1−3 = −3 → ricochet). A tank lined up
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
            // The bounce target sits one hex NW of the Heavy, facing 2 so the NW-travelling round hits
            // its SIDE (Light vs Light side margin 1+0−1 = 0 → penetrates, 2 dmg, no crit → no RNG draw).
            // (Facing 1 would now be a FRONT hit, which ricochets under the −1 face shift.)
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy    = SideRicochetHeavy(1, Team.AI);
            var bounceTgt = Tank(2, TankClass.Light, Team.AI, new HexCoord(1, -1, 0), facing: 2, VsConfig.MaxHp[(int)TankClass.Light]);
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
            // Reflected round meets a Heavy front (margin 1−1−3 = −3 → would ricochet). With bounce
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
            var ally     = Tank(2, TankClass.Light, Team.Player, new HexCoord(1, -1, 0), facing: 2, VsConfig.MaxHp[(int)TankClass.Light]); // facing 2 → side hit (front now ricochets)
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
            var bounceTgt = Tank(2, TankClass.Light, Team.AI, new HexCoord(1, -1, 0), facing: 2, VsConfig.MaxHp[(int)TankClass.Light]); // facing 2 → side hit (front now ricochets)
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

        // ── 14. APFSDS pass-through / "сквозное пробитие" (CD-COMBAT-APFSDS 2026-07-10; formerly HEAT) ──
        //
        // Over-penetration is now APFSDS-ONLY (AP keeps ricochet but never passes through; HEAT lost
        // pass-through in the 2026-07-10 rework). An APFSDS round is resolved like AP but with +1 gun rank,
        // never ricochets, and its power does NOT decay: having penetrated the entry plate it defeats the
        // exit plate too and skewers the ONE tank directly behind at UNCHANGED power. A detonation on the
        // pierced tank does NOT stop the round (variant 1).
        //
        // Geometry: attacker at origin fires EAST (axis 0); the through-round continues East to the next hex.
        // Convention helper FacingForFace gives the face the FIRST target presents to the East shot.

        [TestCase]
        public void Test_Apfsds_SkewersThroughLight_StrikesSecondTankAtFullPower()
        {
            // Heavy APFSDS fires EAST through a Light (id1) into a second Light (id2) directly behind it.
            // The first Light's rack is EMPTY (keeps detonation out of the assertion). Entry gate:
            // 3 + 1(APFSDS) − 1(front) − 1(armor) = 2 ✓. Pen level is unchanged through the pass, so id2 is
            // penetrated too; damage carries the overmatch for id2's OWN struck face (side): band =
            // 3 + 0 − 1 = 2 → +2 → Heavy base 5 + 2 = 7.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var light1   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            light1.AmmoAp = 0; // empty rack (other types default 0) → overkill is a cold wreck, no detonation
            var light2   = Tank(2, TankClass.Light, Team.AI, new HexCoord(2, 0, -2), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Light]);
            var state    = new BattleState(new[] { attacker, light1, light2 },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1, AmmoType.Apfsds);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertThat(r.Detonated).IsFalse();                 // empty rack → cold wreck, no detonation
            AssertThat(r.PassedThrough).IsTrue();              // APFSDS punches clean through
            AssertInt(r.PassThroughTargetId).IsEqual(2);
            AssertThat(r.PassThroughHit.HasValue).IsTrue();
            AssertThat(r.PassThroughHit!.Value.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertInt(r.PassThroughHit!.Value.DamageDealt).IsEqual(VsConfig.Damage[(int)TankClass.Heavy] + 2); // base 5 + overmatch(+2) on id2's side
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.HpDestroyed); // the downrange Light is destroyed
        }

        [TestCase]
        public void Test_Heat_DamageUsesApMargin_PenBonusDoesNotInflateDamage()
        {
            // The HEAT +1 lifts the GATE, not the damage. Heavy HEAT vs a Light FRONT: the overmatch band
            // uses the AP-margin 3 − 1(front) − 1 = 1 → +1 → base 5 + 1 = 6 (NOT the +2 the HEAT-margin 2
            // would give). Empty rack keeps a detonation out of the assertion.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var light1   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            light1.AmmoAp = 0; light1.AmmoHeat = 0;
            var state    = new BattleState(new[] { attacker, light1 },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1, AmmoType.Heat);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertInt(r.DamageDealt).IsEqual(VsConfig.Damage[(int)TankClass.Heavy] + 1); // base 5 + AP-margin overmatch(1); the +1 pen bonus adds no damage
        }

        [TestCase]
        public void Test_Apfsds_DetonationDoesNotStopRound_DetonatesAndPassesThrough()
        {
            // Variant 1: a Heavy APFSDS through a HEALTHY, live-rack Light. It overkills → deterministic Ammo
            // Detonation, AND the round still exits and skewers the tank behind. The second Light sits at
            // distance 2 (outside the radius-1 splash) so its kill can ONLY be the through-round.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var light1   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]); // LIVE rack
            var light2   = Tank(2, TankClass.Light, Team.AI, new HexCoord(3, 0, -3), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Light]); // dist 2 → out of splash
            var state    = new BattleState(new[] { attacker, light1, light2 },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1, AmmoType.Apfsds);

            AssertThat(r.Detonated).IsTrue();                  // live-rack overkill → detonation on the first tank
            AssertThat(r.PassedThrough).IsTrue();              // …but the round still exits and continues
            AssertInt(r.PassThroughTargetId).IsEqual(2);
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDestroyed); // first Light detonated
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.HpDestroyed); // second Light killed by the through-round (no splash at dist 2)
        }

        [TestCase]
        public void Test_Apfsds_PunchesHeavyFront_WhereApWouldRicochet()
        {
            // The headline: APFSDS's +1 rank cracks a Heavy LOB that AP cannot. AP front: 3 − 1 − 3 = −1 → dead
            // stop. APFSDS front: 3 + 1 − 1 − 3 = 0 → penetrates, then exits into the Light behind.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var heavy1   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var light2   = Tank(2, TankClass.Light, Team.AI, new HexCoord(2, 0, -2), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Light]);
            var units    = new[] { attacker, heavy1, light2 };
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var resolver = new CombatResolver();

            // AP just bounces off the Heavy front (dead stop — front, not a side ricochet).
            var ap = resolver.PredictShot(attacker, heavy1, terrain, units, AmmoType.Ap);
            AssertThat(ap.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());

            var state = new BattleState(units, terrain, new Pcg32(1UL, 1UL));
            var r     = resolver.ResolveShot(state, 0, 1, AmmoType.Apfsds);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString()); // APFSDS cracks the lob
            AssertThat(r.PassedThrough).IsTrue();
            AssertInt(r.PassThroughTargetId).IsEqual(2);
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.HpDestroyed); // exited into the Light behind
        }

        [TestCase]
        public void Test_Heat_NeverRicochets_SideHitThatFailsIsADeadStop()
        {
            // A Light HEAT vs a Heavy SIDE fails the gate (1 + 1 + 0 − 3 = −1). An AP SIDE miss would REFLECT
            // (corner-bounce); HEAT is a shaped charge → dead stop, no bounce.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy1   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state    = new BattleState(new[] { attacker, heavy1 },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1, AmmoType.Heat);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString()); // stopped
            AssertThat(r.Bounced).IsFalse();                   // HEAT does NOT reflect
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]); // Heavy unharmed
        }

        [TestCase]
        public void Test_Ap_NoLongerPassesThrough_StopsAtFirstTank()
        {
            // Regression: AP over-penetration is REMOVED. A Heavy AP overkills the Light it hits but the round
            // stops there — the tank directly behind is safe.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var light1   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            light1.AmmoAp = 0; light1.AmmoHeat = 0; // empty → no detonation noise
            var light2   = Tank(2, TankClass.Light, Team.AI, new HexCoord(2, 0, -2), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Light]);
            var state    = new BattleState(new[] { attacker, light1, light2 },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1, AmmoType.Ap);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertThat(r.PassedThrough).IsFalse();             // AP never passes through
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light]); // tank behind safe
        }

        [TestCase]
        public void Test_Apfsds_SinglePassOnly_ThroughRoundDoesNotPassAgain()
        {
            // APFSDS hits the ONE tank behind, not the second. Heavy APFSDS → empty Light id1 → empty Light id2
            // (the single pass lands here) → Light id3. The carried hit on id2 has pass-through disabled, so
            // id3 is untouched. (Empty racks keep detonations out of the assertions.)
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var light1   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            light1.AmmoAp = 0;
            var light2   = Tank(2, TankClass.Light, Team.AI, new HexCoord(2, 0, -2), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Light]);
            light2.AmmoAp = 0;
            var light3   = Tank(3, TankClass.Light, Team.AI, new HexCoord(3, 0, -3), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Light]);
            var state    = new BattleState(new[] { attacker, light1, light2, light3 },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1, AmmoType.Apfsds);

            AssertThat(r.PassedThrough).IsTrue();              // primary passed through id1
            AssertInt(r.PassThroughTargetId).IsEqual(2);
            AssertThat(r.PassThroughHit.HasValue).IsTrue();
            AssertThat(r.PassThroughHit!.Value.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertThat(r.PassThroughHit!.Value.PassedThrough).IsFalse(); // carried round does NOT pass again
            AssertInt(state.Units[3].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light]); // third tank untouched
        }

        [TestCase]
        public void Test_Apfsds_PredictShot_ForeseesPassThrough_WithoutMutating()
        {
            // The preview mirrors the resolved APFSDS pass-through so the shot UI is honest — and mutates nothing.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var light1   = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            light1.AmmoAp = 0;
            var light2   = Tank(2, TankClass.Light, Team.AI, new HexCoord(2, 0, -2), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Light]);
            var units    = new[] { attacker, light1, light2 };
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));

            var r = new CombatResolver().PredictShot(attacker, light1, terrain, units, AmmoType.Apfsds);

            AssertThat(r.PassedThrough).IsTrue();
            AssertInt(r.PassThroughTargetId).IsEqual(2);
            AssertThat(r.PassThroughHit.HasValue).IsTrue();
            AssertThat(r.PassThroughHit!.Value.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertInt(light2.Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light]); // no mutation
        }

        // ── 14b. HEAT rework (CD-COMBAT-HEAT-REWORK 2026-07-10): fire-on-penetration, no pass-through ──
        [TestCase]
        public void Test_Heat_SetsFireOnPenetration_AndDoesNotPassThrough()
        {
            // A Medium HEAT penetrates a Heavy REAR (gate 2 + 1 + 1 − 3 = 1) → the Heavy SURVIVES (base 3 vs
            // HP 8) and is set on fire. HEAT does NOT pass through: a Light directly behind is untouched.
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var heavy1   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceRear), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var light2   = Tank(2, TankClass.Light, Team.AI, new HexCoord(2, 0, -2), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Light]);
            var state    = new BattleState(new[] { attacker, heavy1, light2 },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1, AmmoType.Heat);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertThat(r.SetsFire).IsTrue();                        // HEAT ignites the penetrated tank
            AssertThat(r.PassedThrough).IsFalse();                  // HEAT no longer passes through
            AssertThat(state.Units[1].IsActive).IsTrue();           // the Heavy survived the hit
            AssertInt(state.Units[1].FireTurns).IsGreater(0);       // …and is now burning
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light]); // tank behind untouched
        }

        [TestCase]
        public void Test_Apfsds_NeverRicochets_SideHitThatFailsIsADeadStop()
        {
            // A Light APFSDS vs a Heavy SIDE fails the gate (1 + 1 + 0 − 3 = −1). An AP SIDE miss would REFLECT;
            // APFSDS is a kinetic long-rod → dead stop, no bounce.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var heavy1   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceSide), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state    = new BattleState(new[] { attacker, heavy1 },
                                           new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));

            var r = new CombatResolver().ResolveShot(state, 0, 1, AmmoType.Apfsds);

            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
            AssertThat(r.Bounced).IsFalse();
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]);
        }

        // ── 15. HE control shell (CD-COMBAT-HE-CONTROL): face-based status, zero direct damage ──
        // HE has no penetration gate — it lands on any valid on-axis LOS shot and applies a deterministic
        // status chosen by the struck face: FRONT → block reaction/ambush, SIDE → track damage (−1 AP next
        // round), REAR → Fire. It deals no direct HP damage (rear Fire ticks separately in Phase 4).

        private static BattleState HeState(int facing, TankClass targetClass = TankClass.Heavy)
        {
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            attacker.AmmoHe = VsConfig.AmmoCarryHe; // Tank() only loads AP by default; give the HE rack rounds
            var target   = Tank(1, targetClass, Team.AI, new HexCoord(1, 0, -1), facing, VsConfig.MaxHp[(int)targetClass]);
            return new BattleState(new[] { attacker, target },
                                   new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6)), new Pcg32(1UL, 1UL));
        }

        [TestCase]
        public void Test_He_FrontHit_BlocksAmbush_DealsNoDamage()
        {
            var s = HeState(FacingForFace(FaceFront));
            var r = new CombatResolver().ResolveShot(s, 0, 1, AmmoType.He);
            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.HeImpact.ToString());
            AssertThat(r.HeEffect.ToString()).IsEqual(HeEffect.AmbushBlocked.ToString());
            AssertThat(s.Units[1].AmbushBlocked).IsTrue();
            AssertInt(r.DamageDealt).IsEqual(0);
            AssertInt(s.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]); // HE ignores armor AND deals no HP damage
        }

        [TestCase]
        public void Test_He_SideHit_TrackDamaged_DealsNoDamage()
        {
            var s = HeState(FacingForFace(FaceSide));
            var r = new CombatResolver().ResolveShot(s, 0, 1, AmmoType.He);
            AssertThat(r.HeEffect.ToString()).IsEqual(HeEffect.TrackDamaged.ToString());
            AssertThat(s.Units[1].TrackDamaged).IsTrue();
            AssertThat(s.Units[1].AmbushBlocked).IsFalse();
            AssertInt(s.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]);
        }

        [TestCase]
        public void Test_He_RearHit_SetsFire_DealsNoImmediateDamage()
        {
            var s = HeState(FacingForFace(FaceRear));
            var r = new CombatResolver().ResolveShot(s, 0, 1, AmmoType.He);
            AssertThat(r.HeEffect.ToString()).IsEqual(HeEffect.Fire.ToString());
            AssertInt(s.Units[1].FireTurns).IsEqual(1);
            AssertInt(s.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]); // burn ticks later, not on impact
        }

        [TestCase]
        public void Test_He_ConsumesHeRound_NotApRack()
        {
            var s = HeState(FacingForFace(FaceFront));
            int he0 = s.Units[0].AmmoHe, ap0 = s.Units[0].AmmoAp;
            new CombatResolver().ResolveShot(s, 0, 1, AmmoType.He);
            AssertInt(s.Units[0].AmmoHe).IsEqual(he0 - 1);
            AssertInt(s.Units[0].AmmoAp).IsEqual(ap0); // AP rack untouched
        }

        [TestCase]
        public void Test_He_Predict_MatchesFaceEffect_WithoutMutating()
        {
            var s = HeState(FacingForFace(FaceRear));
            var r = new CombatResolver().PredictShot(s.Units[0], s.Units[1], s.Terrain, s.Units, AmmoType.He);
            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.HeImpact.ToString());
            AssertThat(r.HeEffect.ToString()).IsEqual(HeEffect.Fire.ToString());
            AssertInt(s.Units[1].FireTurns).IsEqual(0); // preview mutates nothing
        }
    }
}
