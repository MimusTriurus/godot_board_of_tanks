using GdUnit4;
using IronHex.Foundation;
using IronHex.VS.Core;
using static GdUnit4.Assertions;

namespace IronHex.Tests.Unit.Combat
{
    /// <summary>
    /// Integrity tests for the mechanic-bench scenarios (ScenarioCatalog). These do NOT re-test the
    /// combat rules (CombatResolverTest owns that) — they pin that each scripted board's GEOMETRY actually
    /// produces the outcome its on-screen Hypothesis promises, so a coordinate typo can't silently ship a
    /// "test scene" that demonstrates the wrong thing. Each scenario's units are built fresh per assert
    /// (ResolveShot mutates); Id == array index is assumed (the sim keys units by index).
    /// </summary>
    [TestSuite]
    public class ScenarioCatalogTest
    {
        private static BattleState Build(int scenarioIndex)
        {
            var sc      = ScenarioCatalog.All[scenarioIndex];
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, sc.BoardRadius), sc.LosBlockers);
            return new BattleState(sc.BuildUnits(), terrain, new Pcg32(sc.FixedSeed ?? 1UL, 1UL));
        }

        // ── Scenario 1: Firing range — the captioned matrix reads must hold ─────
        [TestCase]
        public void Test_Scenario1_FiringRange_MatrixReadsMatchCaption()
        {
            var s = Build(1);
            var resolver = new CombatResolver();
            // #0 Heavy is the shooter; dummies on the 6 spokes.
            TankState H = s.Units[0];
            // SW spoke (#3) = Heavy FRONT → ricochet (3−1−3 = −1).
            AssertThat(resolver.PredictShot(H, s.Units[3], s.Terrain, s.Units).Step.ToString())
                .OverrideFailureMessage("SW Heavy-front should ricochet").IsEqual(TerminalStep.Ricocheted.ToString());
            // W spoke (#4) = Heavy SIDE → penetrate (3+0−3 = 0).
            AssertThat(resolver.PredictShot(H, s.Units[4], s.Terrain, s.Units).Step.ToString())
                .OverrideFailureMessage("W Heavy-side should penetrate").IsEqual(TerminalStep.Penetrated.ToString());
            // E spoke (#1) = Light FRONT → penetrate for base 5 +1 band = 6.
            var e = resolver.PredictShot(H, s.Units[1], s.Terrain, s.Units);
            AssertThat(e.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertInt(e.DamageDealt).OverrideFailureMessage("E Light-front dmg").IsEqual(6);
        }

        // ── Scenario 2: Over-penetration corridors — A skewers, B stops, C passes ──
        [TestCase]
        public void Test_Scenario2_CorridorA_SkewersAndDetonates()
        {
            var s = Build(2);
            var r = new CombatResolver().ResolveShot(s, 0, 1); // Heavy #0 → live Light #1
            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertThat(r.Detonated).OverrideFailureMessage("A: live Light should detonate").IsTrue();
            AssertThat(r.PassedThrough).OverrideFailureMessage("A: round should still pass through").IsTrue();
            AssertInt(r.PassThroughTargetId).IsEqual(2);
        }

        [TestCase]
        public void Test_Scenario2_CorridorB_IntactMediumStopsTheRound()
        {
            var s = Build(2);
            var r = new CombatResolver().ResolveShot(s, 3, 4); // Heavy #3 → intact Medium #4 (rear)
            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Penetrated.ToString());
            AssertThat(r.TargetDisabled).OverrideFailureMessage("B: Medium killed (Disabled)").IsTrue();
            AssertThat(r.PassedThrough).OverrideFailureMessage("B: intact front should stop the round").IsFalse();
            AssertInt(s.Units[5].Hp).OverrideFailureMessage("B: tank behind safe")
                .IsEqual(VsConfig.MaxHp[(int)TankClass.Light]);
        }

        [TestCase]
        public void Test_Scenario2_CorridorC_BreachedExitLetsRoundPass()
        {
            var s = Build(2);
            var r = new CombatResolver().ResolveShot(s, 6, 7); // Heavy #6 → breached-front Medium #7
            AssertThat(r.PassedThrough).OverrideFailureMessage("C: breached exit should let the round pass").IsTrue();
            AssertInt(r.PassThroughTargetId).IsEqual(8);
        }

        // ── Scenario 3: Ricochet bank-shot bounces into the off-axis Light ──────
        [TestCase]
        public void Test_Scenario3_Ricochet_BankShotsTheHiddenLight()
        {
            var s = Build(3);
            var r = new CombatResolver().ResolveShot(s, 0, 1); // Light #0 → Heavy #1 flank
            AssertThat(r.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
            AssertThat(r.Bounced).IsTrue();
            AssertInt(r.BounceTargetId).OverrideFailureMessage("should bank-shot #2").IsEqual(2);
            AssertInt(s.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]); // Heavy untouched (ricochet)
        }

        // ── Scenario 4: Detonation chain — splash, chain, firebreak ─────────────
        [TestCase]
        public void Test_Scenario4_DetonationChain_SplashChainAndFirebreak()
        {
            var s = Build(4);
            var r = new CombatResolver().ResolveShot(s, 0, 1); // Heavy #0 → 1-HP detonator #1
            AssertThat(r.Detonated).IsTrue();

            AssertInt(s.Units[1].Hp).OverrideFailureMessage("#1 detonator destroyed").IsEqual(VsConfig.HpDestroyed);
            AssertInt(s.Units[2].Hp).OverrideFailureMessage("#2 Medium double-splashed (T + #3's chain) 5→1").IsEqual(1); // 5 − 2 − 2
            AssertInt(s.Units[3].Hp).OverrideFailureMessage("#3 live Disabled chains → destroyed").IsEqual(VsConfig.HpDestroyed);
            AssertInt(s.Units[4].Hp).OverrideFailureMessage("#4 empty Disabled killed (firebreak)").IsEqual(VsConfig.HpDestroyed);
            AssertInt(s.Units[5].Hp).OverrideFailureMessage("#5 ALLY not spared 3→1").IsEqual(1);          // 3 − 2 splash
            AssertInt(s.Units[6].Hp).OverrideFailureMessage("#6 reached only via #3's chain 5→3").IsEqual(3);
        }
    }
}
