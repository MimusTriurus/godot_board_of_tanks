using GdUnit4;
using IronHex.Foundation;
using IronHex.VS.Core;
using static GdUnit4.Assertions;

namespace IronHex.Tests.Unit.Combat
{
    /// <summary>
    /// Targeting legality around the Disabled state (GDD §3.2: a Disabled tank may be destroyed by a
    /// "finishing shot"). REGRESSION: the orchestrator filtered shoot targets by <c>IsActive</c>, which
    /// excludes Disabled (HP 0) tanks, so the player could never finish or chain-detonate a downed enemy.
    /// The fix uses <c>IsAlive</c> (Active OR Disabled) while keeping the penetration gate intact.
    /// </summary>
    [TestSuite]
    public class TurnOrchestratorTest
    {
        private const int FaceFront = 0;

        /// <summary>Target facing that presents the requested face to a shot fired along axis 0 (East).</summary>
        private static int FacingForFace(int faceTier) => faceTier switch
        {
            FaceFront => 3, // faces back toward the attacker → front hit
            2         => 0, // rear
            _         => 4, // side
        };

        private static TankState Tank(int id, TankClass cls, Team team, HexCoord pos, int facing, int hp)
            => new()
            {
                Id = id, Class = cls, Team = team, Position = pos, Facing = facing,
                Hp = hp, ApRemaining = VsConfig.MaxAp[(int)cls], AmmoAp = VsConfig.AmmoCarryAp,
            };

        /// <summary>Attacker at origin firing EAST onto a target one hex away; attacker is the sole active unit.</summary>
        private static TurnOrchestrator Stage(TankState attacker, TankState target, out BattleState state)
        {
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            state = new BattleState(new[] { attacker, target }, terrain, new Pcg32(1UL, 1UL))
            {
                InitiativeOrder = new[] { attacker.Id }, // only the attacker takes a turn
                ActiveTurnIndex = 0,
            };
            return new TurnOrchestrator(state, new CombatResolver());
        }

        [TestCase]
        public void Test_EnumerateLegalActions_IncludesDisabledEnemy_AsFinishingShotTarget()
        {
            // Arrange — Medium can penetrate a Light front; the Light is already Disabled (HP 0).
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var disabled = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.HpDisabled);
            var orch = Stage(attacker, disabled, out _);

            // Act
            var legal = orch.EnumerateLegalActions(0);

            // Assert — the Disabled enemy is offered as a shoot target.
            bool canShootDisabled = false;
            foreach (var a in legal)
                if (a.Type == ActionType.Shoot && a.TargetId == 1) canShootDisabled = true;
            AssertThat(canShootDisabled).IsTrue();
        }

        [TestCase]
        public void Test_SubmitShoot_PenetratingFinishingShot_DestroysDisabledTank()
        {
            // Arrange — Medium → Light front penetrates; target is Disabled (HP 0).
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var disabled = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.HpDisabled);
            var orch = Stage(attacker, disabled, out var state);

            // Act
            var (res, shot) = orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });

            // Assert — the finishing shot is accepted and the tank goes from Disabled to Destroyed.
            AssertThat(res.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertThat(shot.HasValue).IsTrue();
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDestroyed); // -1
        }

        [TestCase]
        public void Test_SubmitShoot_NonPenetratingFinishingShot_Ricochets_LeavesTankDisabled()
        {
            // Arrange — Light → Heavy front ricochets (margin 1−1−3 = −3). The Heavy is Disabled (HP 0).
            // The penetration gate must still protect it: a finishing shot that cannot pen does nothing.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var disabled = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.HpDisabled);
            var orch = Stage(attacker, disabled, out var state);

            // Act
            var (_, shot) = orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });

            // Assert — ricochet, and the tank remains Disabled (NOT destroyed).
            AssertThat(shot.HasValue).IsTrue();
            AssertThat(shot!.Value.Step.ToString()).IsEqual(TerminalStep.Ricocheted.ToString());
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDisabled); // still 0
        }

        [TestCase]
        public void Test_EmptyRack_CannotShoot_NotOfferedAndRejected()
        {
            // §3.10: a tank with an empty rack cannot fire — no Shoot in legal actions, and a forced
            // Shoot is rejected with OutOfAmmo.
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            attacker.AmmoAp = 0; // empty rack
            var enemy = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch = Stage(attacker, enemy, out var state);

            var legal = orch.EnumerateLegalActions(0);
            bool anyShoot = false;
            foreach (var a in legal) if (a.Type == ActionType.Shoot) anyShoot = true;
            AssertThat(anyShoot).IsFalse(); // empty rack offers no shot

            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });
            AssertThat(res.ToString()).IsEqual(ActionResult.OutOfAmmo.ToString());
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light]); // enemy untouched
        }

        // ── Friendly fire (player-controlled gambits; AI stays enemy-only) ──────────

        [TestCase]
        public void Test_FriendlyFire_DirectShotOnAlly_IsResolved()
        {
            // A deliberately-submitted shot on an ALLIED tank is now legal (player gambit). Medium → ally
            // Light front penetrates (margin 2−1−1 = 0; dmg 3 → hp 3→0, excess 0 < Light overkill 2 → Disabled).
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var ally     = Tank(1, TankClass.Light, Team.Player, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch     = Stage(attacker, ally, out var state);

            var (res, shot) = orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });

            AssertThat(res.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertThat(shot.HasValue).IsTrue();
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDisabled); // ally took the hit
        }

        [TestCase]
        public void Test_FriendlyFire_OfferedToPlayer_NotToAI()
        {
            // The same allied target is enumerated as a Shoot ONLY when allowFriendlyFire is set (the human
            // player). The default enumeration (AI / runner) excludes allies, so the AI never fires on its own.
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var ally     = Tank(1, TankClass.Light, Team.Player, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch     = Stage(attacker, ally, out _);

            bool aiSeesAlly = false, playerSeesAlly = false;
            foreach (var a in orch.EnumerateLegalActions(0))                            // default: AI
                if (a.Type == ActionType.Shoot && a.TargetId == 1) aiSeesAlly = true;
            foreach (var a in orch.EnumerateLegalActions(0, allowFriendlyFire: true))   // player
                if (a.Type == ActionType.Shoot && a.TargetId == 1) playerSeesAlly = true;

            AssertThat(aiSeesAlly).IsFalse();     // AI never targets allies
            AssertThat(playerSeesAlly).IsTrue();  // player may
        }

        // ── HE control-effect consumption (CD-COMBAT-HE-CONTROL) ────────────────
        [TestCase]
        public void Test_He_TrackDamaged_CostsMinusOneApNextRound()
        {
            // An HE side hit sets TrackDamaged; at the next round start the unit loses 1 AP, then the flag clears.
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            attacker.TrackDamaged = true;
            var other    = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch     = Stage(attacker, other, out var state);

            orch.RunPhase1Initiative(); // round-start reset applies the debuff

            AssertInt(state.Units[0].ApRemaining).IsEqual(VsConfig.MaxAp[(int)TankClass.Medium] - VsConfig.SuppressionApPenalty);
            AssertThat(state.Units[0].TrackDamaged).IsFalse(); // expired after taking effect
        }

        [TestCase]
        public void Test_He_AmbushBlocked_UnitCannotSetAmbush()
        {
            // An HE front hit sets AmbushBlocked → the unit is not offered any SetAmbush action.
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            attacker.AmbushBlocked = true;
            var other    = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch     = Stage(attacker, other, out _);

            bool offersAmbush = false;
            foreach (var a in orch.EnumerateLegalActions(0, allowFriendlyFire: true))
                if (a.Type == ActionType.SetAmbush) offersAmbush = true;
            AssertThat(offersAmbush).IsFalse();
        }

        // ── Extinguish fire ("потушить пожар", 1 AP) — counter-play to HE-rear fire ──
        [TestCase]
        public void Test_Extinguish_ClearsFire_CostsOneAp_DoesNotEndTurn()
        {
            // A burning unit spends 1 AP to douse the fire; the flag clears, AP drops by the cost, and the
            // turn is NOT ended (the unit may still act with any remaining AP).
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            attacker.FireTurns = 1;
            var other    = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch     = Stage(attacker, other, out var state);

            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.Extinguish, ActorId = 0 });

            AssertThat(res.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertInt(state.Units[0].FireTurns).IsEqual(0);                                             // fire out
            AssertInt(state.Units[0].ApRemaining).IsEqual(VsConfig.MaxAp[(int)TankClass.Medium] - VsConfig.ExtinguishApCost);
            AssertThat(orch.CurrentActiveUnitId()).IsEqual(0);                                          // still this unit's turn
        }

        [TestCase]
        public void Test_Extinguish_NotOffered_AndRejected_WhenNotBurning()
        {
            // A unit that is not on fire is never offered Extinguish, and a forced submit is rejected.
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var other    = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch     = Stage(attacker, other, out var state);

            bool offered = false;
            foreach (var a in orch.EnumerateLegalActions(0, allowFriendlyFire: true))
                if (a.Type == ActionType.Extinguish) offered = true;
            AssertThat(offered).IsFalse();

            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.Extinguish, ActorId = 0 });
            AssertThat(res.ToString()).IsEqual(ActionResult.IllegalTarget.ToString());
            AssertInt(state.Units[0].ApRemaining).IsEqual(VsConfig.MaxAp[(int)TankClass.Medium]); // no AP spent
        }
    }
}
