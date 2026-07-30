using System.Collections.Generic;
using System.Linq;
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
                Hp = hp, MpRemaining = VsConfig.MaxMp[(int)cls], AmmoAp = VsConfig.AmmoCarryAp,
            };

        /// <summary>Attacker at origin firing EAST onto a target one hex away; attacker is the sole active unit.</summary>
        private static TurnOrchestrator Stage(TankState attacker, TankState target, out BattleState state)
        {
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            state = new BattleState(new[] { attacker, target }, terrain, new Pcg32(1UL, 1UL))
            {
                ActivationOrder = new[] { attacker.Id }, // only the attacker takes a turn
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
            // An HE side hit sets TrackDamaged; at the next round start the unit loses 1 MP, then the flag clears.
            var attacker = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            attacker.TrackDamaged = true;
            var other    = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch     = Stage(attacker, other, out var state);

            orch.RunPhase1SideOrder(); // round-start reset applies the debuff

            AssertInt(state.Units[0].MpRemaining).IsEqual(VsConfig.MaxMp[(int)TankClass.Medium] - VsConfig.SuppressionMpPenalty);
            AssertThat(state.Units[0].TrackDamaged).IsFalse();     // expired after taking effect
            AssertThat(state.Units[0].HasActionToken).IsTrue();    // an MP debuff never costs the tank its deed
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
            // Dousing spends the ACTION TOKEN and leaves movement untouched (2026-07-30): the tank may still
            // drive its full MP, but it can no longer fire or ambush this activation.
            AssertInt(state.Units[0].MpRemaining).IsEqual(VsConfig.MaxMp[(int)TankClass.Medium]);
            AssertThat(state.Units[0].HasActionToken).IsFalse();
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
            AssertInt(state.Units[0].MpRemaining).IsEqual(VsConfig.MaxMp[(int)TankClass.Medium]); // no MP spent
            AssertThat(state.Units[0].HasActionToken).IsTrue();                                   // no token spent
        }

        // ── IGOUGO side-phase activation order (turn-structure.md — per-unit Initiative removed) ──
        [TestCase]
        public void Test_RunPhase1SideOrder_BuildsIgougoOrder_PlayerSideThenEnemySide_AscendingId()
        {
            // Arrange — mixed classes/ids on both sides, deliberately out of id order in the array,
            // to prove the order is side-first + ascending-id, NOT class or array-position based.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var units = new[]
            {
                Tank(4, TankClass.Heavy,  Team.AI,     new HexCoord(2, 0, -2), 0, VsConfig.MaxHp[(int)TankClass.Heavy]),
                Tank(1, TankClass.Medium, Team.Player, new HexCoord(1, 0, -1), 0, VsConfig.MaxHp[(int)TankClass.Medium]),
                Tank(3, TankClass.Light,  Team.AI,     new HexCoord(3, 0, -3), 0, VsConfig.MaxHp[(int)TankClass.Light]),
                Tank(0, TankClass.Light,  Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Light]),
                Tank(2, TankClass.Heavy,  Team.Player, new HexCoord(-1, 0, 1), 0, VsConfig.MaxHp[(int)TankClass.Heavy]),
            };
            var state = new BattleState(units, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());

            // Act
            orch.RunPhase1SideOrder();

            // Assert — VsConfig.PlayerFirst is true by default: all Player ids ascending (0,1,2),
            // then all AI ids ascending (3,4).
            AssertArray(state.ActivationOrder).IsEqual(new[] { 0, 1, 2, 3, 4 });
        }

        [TestCase]
        public void Test_RunPhase1SideOrder_ExcludesDisabledAndDestroyedUnits()
        {
            // Arrange — a Disabled (HP 0) and a Destroyed (HP -1) unit must not appear in the order.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var units = new[]
            {
                Tank(0, TankClass.Light,  Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Light]),
                Tank(1, TankClass.Medium, Team.Player, new HexCoord(1, 0, -1), 0, VsConfig.HpDisabled),
                Tank(2, TankClass.Heavy,  Team.AI,     new HexCoord(2, 0, -2), 0, VsConfig.HpDestroyed),
                Tank(3, TankClass.Light,  Team.AI,     new HexCoord(3, 0, -3), 0, VsConfig.MaxHp[(int)TankClass.Light]),
            };
            var state = new BattleState(units, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());

            // Act
            orch.RunPhase1SideOrder();

            // Assert — only the two Active units (0 = Player, 3 = AI) are activated this round.
            AssertArray(state.ActivationOrder).IsEqual(new[] { 0, 3 });
        }

        // ── Free squad orchestration within a side-phase (turn-structure.md Rule 3) ──
        [TestCase]
        public void Test_SubmitAction_ActivatesOwnUnitsInAnyOrder_WithinSidePhase()
        {
            // Three player units + one AI unit. The player activates its units OUT of ascending-id order
            // (2, then 0, then 1) — each is accepted. Then, once all player units have acted, the phase
            // hands over to the AI side. Proves the fixed per-unit cursor is gone.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var units = new[]
            {
                Tank(0, TankClass.Light,  Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Light]),
                Tank(1, TankClass.Medium, Team.Player, new HexCoord(1, 0, -1), 0, VsConfig.MaxHp[(int)TankClass.Medium]),
                Tank(2, TankClass.Heavy,  Team.Player, new HexCoord(2, 0, -2), 0, VsConfig.MaxHp[(int)TankClass.Heavy]),
                Tank(3, TankClass.Light,  Team.AI,     new HexCoord(3, 0, -3), 0, VsConfig.MaxHp[(int)TankClass.Light]),
            };
            var state = new BattleState(units, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            // The default suggestion is the lowest id (0), but the player is free to pick 2 first.
            AssertInt(orch.CurrentActiveUnitId()).IsEqual(0);
            AssertThat(orch.ActiveSide().ToString()).IsEqual(Team.Player.ToString());

            AssertThat(orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = 2 }).result.ToString())
                .IsEqual(ActionResult.Ok.ToString());
            AssertThat(orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = 0 }).result.ToString())
                .IsEqual(ActionResult.Ok.ToString());
            AssertThat(orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = 1 }).result.ToString())
                .IsEqual(ActionResult.Ok.ToString());

            // All player units acted → the side-phase advances to the AI.
            AssertThat(orch.ActiveSide().ToString()).IsEqual(Team.AI.ToString());
            AssertInt(orch.CurrentActiveUnitId()).IsEqual(3);
        }

        [TestCase]
        public void Test_SubmitAction_RejectsUnitOfTheInactiveSide()
        {
            // During the player side-phase an AI unit cannot be activated — IGOUGO keeps the sides
            // sequential (the AI phase only opens once the player side is fully spent).
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var units = new[]
            {
                Tank(0, TankClass.Light, Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Light]),
                Tank(1, TankClass.Light, Team.AI,     new HexCoord(3, 0, -3), 0, VsConfig.MaxHp[(int)TankClass.Light]),
            };
            var state = new BattleState(units, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = 1 }); // AI unit
            AssertThat(res.ToString()).IsEqual(ActionResult.NotYourTurn.ToString());
            AssertThat(state.Units[1].HasActed).IsFalse(); // untouched — the AI's turn has not begun
        }

        [TestCase]
        public void Test_EnumeratePendingUnits_ListsActiveSideNotActedUnits_ThenSwitchesSide()
        {
            // EnumeratePendingUnits is the UI's free-order selection set: it lists exactly the units the
            // active side may still activate, shrinking as they act, then flips to the other side.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var units = new[]
            {
                Tank(0, TankClass.Light,  Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Light]),
                Tank(1, TankClass.Medium, Team.Player, new HexCoord(1, 0, -1), 0, VsConfig.MaxHp[(int)TankClass.Medium]),
                Tank(2, TankClass.Light,  Team.AI,     new HexCoord(3, 0, -3), 0, VsConfig.MaxHp[(int)TankClass.Light]),
            };
            var state = new BattleState(units, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            AssertArray(orch.EnumeratePendingUnits().ToArray()).IsEqual(new[] { 0, 1 }); // both player units
            orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = 1 });
            AssertArray(orch.EnumeratePendingUnits().ToArray()).IsEqual(new[] { 0 });     // 1 has acted
            orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = 0 });
            AssertArray(orch.EnumeratePendingUnits().ToArray()).IsEqual(new[] { 2 });     // now the AI side
        }

        // ── Phase 1a Reaction Fire — canonical trigger, twice-per-round, ordering (turn-structure.md §Phase 1a) ──
        [TestCase]
        public void Test_ReactionFire_FiresAtEnemyThatMovedOntoAxis()
        {
            // A Medium locks an ambush along axis 0 during the player phase; in the enemy phase a Light
            // MOVES onto that axis → the player ambusher fires (rule 9 trigger) and, penetrating a Light on
            // any face, Disables it. The ambush is spent afterwards (rule 13).
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var ambusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var mover    = Tank(1, TankClass.Light,  Team.AI,     new HexCoord(2, -1, -1), 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { ambusher, mover }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0 });

            var (moveRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 1, TargetHex = new HexCoord(2, 0, -2) });
            AssertThat(moveRes.ToString()).IsEqual(ActionResult.Ok.ToString());

            orch.ResolveCrossingInterrupt(1); // the mover's crossing triggers the ambusher (interrupt model)

            AssertThat(state.Units[1].IsActive).IsFalse();
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.HpDisabled);
            AssertThat(state.Units[0].AmbushSet).IsFalse();
        }

        [TestCase]
        public void Test_ReactionFire_DoesNotFireAtStationaryEnemyOnAxis()
        {
            // An enemy already standing on the fire axis that never MOVES never triggers the interrupt (the
            // trigger is a move event — the caller only checks a unit when it steps into a hex). The un-fired
            // ambush still expires at the end of the opposing side's phase (rule 13, one-round).
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var ambusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero,        0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var sitter   = Tank(1, TankClass.Light,  Team.AI,     new HexCoord(2, 0, -2), 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { ambusher, sitter }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0 });
            // The sitter never moves → no interrupt is ever raised for it. Only the boundary expiry runs.
            orch.ExpireAmbushes(Team.AI); // end of the enemy phase clears the un-fired ambush

            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light]); // untouched
            AssertThat(state.Units[0].AmbushSet).IsFalse();
        }

        [TestCase]
        public void Test_ReactionFire_ResolvingSideIsTheOtherSide()
        {
            // The interrupt hits the mover from the OTHER side's ambusher: here a player tank crosses an AI
            // ambusher's axis, so the AI ambusher reacts (FindCoveringAmbushers is enemy-only).
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var mover    = Tank(0, TankClass.Light,  Team.Player, new HexCoord(2, -1, -1), 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var ambusher = Tank(1, TankClass.Medium, Team.AI,     HexCoord.Zero,           0, VsConfig.MaxHp[(int)TankClass.Medium]);
            ambusher.AmbushSet  = true;  // standing ambush along axis 0 (survives Phase 1 reset)
            ambusher.AmbushAxis = 0;
            var state = new BattleState(new[] { mover, ambusher }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            var (moveRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(2, 0, -2) });
            AssertThat(moveRes.ToString()).IsEqual(ActionResult.Ok.ToString());

            orch.ResolveCrossingInterrupt(0); // player mover crosses the AI ambusher's axis → the AI reacts

            AssertInt(state.Units[0].Hp).IsEqual(VsConfig.HpDisabled);
            AssertThat(state.Units[1].AmbushSet).IsFalse();
        }

        [TestCase]
        public void Test_ReactionFire_SameCrossingHex_ResolvesLowerClassBeforeLowerId()
        {
            // Canon rule 10 (interrupt model): when SEVERAL ambushers cover the SAME crossing hex they fire
            // Light→Medium→Heavy, ties by ascending Id. A Heavy (id 0) and a Medium (id 1) both cover hex H
            // from different axes; a Heavy mover (survives both shots) crosses into H. The Medium (id 1) must
            // log its reaction BEFORE the Heavy (id 0) despite owning the lower id.
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            HexCoord H      = HexGrid.Neighbor(HexGrid.Neighbor(HexCoord.Zero, 0), 0); // 2 hexes out along axis 0
            HexCoord bPos   = HexGrid.Neighbor(HexGrid.Neighbor(H, 2), 2);             // Medium 2 out along axis 2 from H
            HexCoord mStart = HexGrid.Neighbor(H, 4);                                  // Heavy mover starts adjacent to H
            int axisHeavy   = HexGrid.AxisBetween(HexCoord.Zero, H).Value;             // Heavy@origin → H
            int axisMedium  = HexGrid.AxisBetween(bPos, H).Value;                      // Medium@bPos  → H
            var heavy  = Tank(0, TankClass.Heavy,  Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var medium = Tank(1, TankClass.Medium, Team.Player, bPos,          0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var mover  = Tank(2, TankClass.Heavy,  Team.AI,     mStart,        0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state = new BattleState(new[] { heavy, medium, mover }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = axisHeavy });
            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 1, FacingAxis = axisMedium });

            orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 2, TargetHex = H }); // crosses into H
            orch.ResolveCrossingInterrupt(2); // both ambushers cover H → fire in class order

            int idxMedium = state.Log.FindIndex(l => l.Contains("REACTION [1"));
            int idxHeavy  = state.Log.FindIndex(l => l.Contains("REACTION [0"));
            AssertThat(idxMedium >= 0).IsTrue();
            AssertThat(idxHeavy  >= 0).IsTrue();
            AssertThat(idxMedium < idxHeavy).IsTrue(); // Medium (id 1) fired before Heavy (id 0)
        }

        // ── Per-activation shot cap (turn-structure.md: max_shots_per_turn) ────────────────────────────
        [TestCase]
        public void Test_SubmitShoot_SecondShotSameTurn_RejectedByActionToken()
        {
            // A Light fires once at a Heavy front — the shot bounces (Heavy survives) but still spends the
            // Action Token. A SECOND shot must be rejected even with all its MP untouched (kills the IGOUGO
            // alpha-strike). REGRESSION guarded twice over: shots were once gated on AP alone (a 3-AP Light
            // fired three times), and MP must never be spendable on a shot either.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var orch = Stage(attacker, target, out var state);

            var (res1, _) = orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });
            var (res2, shot2) = orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });

            AssertThat(res1.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertInt(state.Units[0].TokenActionsTaken).IsEqual(VsConfig.ActionTokensPerTurn); // exactly one fired
            AssertThat(res2.ToString()).IsEqual(ActionResult.NoActionTokenRemaining.ToString());
            AssertThat(shot2.HasValue).IsFalse();
            AssertThat(state.Units[0].HasActionToken).IsFalse();
            // MP is untouched by firing and could not have bought the second shot either.
            AssertInt(state.Units[0].MpRemaining).IsEqual(VsConfig.MaxMp[(int)TankClass.Light]);
        }

        [TestCase]
        public void Test_EnumerateLegalActions_OmitsShoot_AfterTokenSpent()
        {
            // Once the token is spent, the AI's legal-action set must drop Shoot entirely (so beam search
            // never plans a second shot) while MP-funded actions remain available.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var orch = Stage(attacker, target, out _);

            orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });
            var legal = orch.EnumerateLegalActions(0, allowFriendlyFire: true);

            AssertThat(legal.Any(a => a.Type == ActionType.Shoot)).IsFalse(); // no second shot offered
            AssertThat(legal.Any(a => a.Type == ActionType.Move)).IsTrue();   // but it can still act otherwise
        }

        [TestCase]
        public void Test_ActionToken_ResetsAtStartOfNextRound()
        {
            // The token is a per-round budget: after the round-boundary reset the tank may fire again.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var orch = Stage(attacker, target, out var state);

            orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });
            AssertInt(state.Units[0].TokenActionsTaken).IsEqual(1);

            orch.RunPhase1SideOrder(); // new round — Phase 1 reset

            AssertInt(state.Units[0].TokenActionsTaken).IsEqual(0);
            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });
            AssertThat(res.ToString()).IsEqual(ActionResult.Ok.ToString()); // can fire again this round
        }

        [TestCase]
        public void Test_ReactionFire_ConsumesNoFurtherActionToken()
        {
            // The token was spent at Ambush DECLARATION; the reaction itself costs nothing further, so after it
            // fires the ambusher's next activation starts with a full token. Mirror of
            // Test_ReactionFire_FiresAtEnemyThatMovedOntoAxis, asserting the token counter instead.
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var ambusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var mover    = Tank(1, TankClass.Light,  Team.AI,     new HexCoord(2, -1, -1), 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { ambusher, mover }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0 });
            orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 1, TargetHex = new HexCoord(2, 0, -2) });
            orch.ResolveCrossingInterrupt(1); // the crossing triggers the ambusher's reaction

            AssertThat(state.Units[1].IsActive).IsFalse();               // the reaction shot landed
            // The declaration already spent the token; the reaction adds nothing on top, and the round reset
            // hands it back. Asserted as "exactly one token action this activation" — the ambush itself.
            AssertInt(state.Units[0].TokenActionsTaken).IsEqual(1);
        }

        // ── Ambush rework: crossing trigger, locked ammo, hold-your-shot declaration ──────────────────
        [TestCase]
        public void Test_ReactionFire_FiresAtCrossing_AndSurvivingMoverDrivesOn()
        {
            // Interrupt fires the instant the mover enters an on-axis hex. Driving through is a conscious risk,
            // not a stop: a Medium that shrugs off a Light ambusher's shot at the crossing hex keeps going (a
            // Medium has Max Move 2, so it can cross and still take a second step), and the ambush is spent on
            // firing even though it did not kill.
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var ambusher = Tank(0, TankClass.Light,  Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Light]);
            var mover    = Tank(1, TankClass.Medium, Team.AI,     new HexCoord(2, -1, -1), 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var state = new BattleState(new[] { ambusher, mover }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0 });

            // Step 1: cross onto axis 0 → the interrupt fires at this hex.
            orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 1, TargetHex = new HexCoord(2, 0, -2) });
            bool survived = orch.ResolveCrossingInterrupt(1);

            AssertThat(survived).IsTrue();                        // the Heavy took the hit but is still Active
            AssertThat(state.Units[1].IsActive).IsTrue();
            AssertThat(state.Units[0].AmbushSet).IsFalse();       // ambush spent on firing, even without a kill

            // Step 2: it drives ON off the axis — movement continues after the reaction.
            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 1, TargetHex = new HexCoord(2, 1, -3) });
            AssertThat(res.ToString()).IsEqual(ActionResult.Ok.ToString());
        }

        [TestCase]
        public void Test_ReactionFire_UsesTheAmmoLockedAtDeclaration_NotDefaultAp()
        {
            // Ambush locks the selected shell at declaration; the reaction fires THAT shell. REGRESSION: the
            // prototype fired a default AP round regardless of the locked type. Assert the HEAT rack (not AP)
            // is the one that depletes.
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var ambusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Medium]);
            ambusher.AmmoHeat = VsConfig.AmmoCarryHeat; // give it HEAT to lock (helper only seeds AP)
            var mover    = Tank(1, TankClass.Light,  Team.AI,     new HexCoord(2, -1, -1), 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { ambusher, mover }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0, Ammo = AmmoType.Heat });
            orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 1, TargetHex = new HexCoord(2, 0, -2) });
            orch.ResolveCrossingInterrupt(1);

            AssertInt(state.Units[0].AmmoHeat).IsEqual(VsConfig.AmmoCarryHeat - 1); // HEAT fired
            AssertInt(state.Units[0].AmmoAp).IsEqual(VsConfig.AmmoCarryAp);         // AP untouched
        }

        [TestCase]
        public void Test_Ambush_RejectedAfterFiringThisTurn_HoldYourShotRule()
        {
            // Ambush IS the token spend — it holds the shot as a reaction — so it may only be declared while
            // the token is unspent. A tank that already fired this turn cannot also set an ambush.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var orch = Stage(attacker, target, out var state);

            var (shootRes, _)  = orch.SubmitAction(new GameAction { Type = ActionType.Shoot,     ActorId = 0, TargetId = 1 });
            var (ambushRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0 });

            AssertThat(shootRes.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertThat(ambushRes.ToString()).IsEqual(ActionResult.NoActionTokenRemaining.ToString());
            AssertThat(state.Units[0].AmbushSet).IsFalse(); // never entered ambush
        }

        [TestCase]
        public void Test_Ambush_PersistsThroughEnemyPhase_ExpiresOnlyAtItsOwnBoundary()
        {
            // The player's ambush must stay armed for the WHOLE enemy phase (so its axis/turret stay drawn
            // while the enemy moves) and expire only at the END of the enemy phase (rule 13, one-round). The
            // player→AI boundary expires AI-side ambushes, so it must NOT clear the player's ambush.
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var ambusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var enemy    = Tank(1, TankClass.Light,  Team.AI,     new HexCoord(3, -1, -2), 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { ambusher, enemy }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0 });
            orch.ExpireAmbushes(Team.Player);                // player→AI boundary (expires AI side, not the player)
            AssertThat(state.Units[0].AmbushSet).IsTrue();   // still armed while the enemy moves
            orch.ExpireAmbushes(Team.AI);                    // AI→end boundary (player's un-fired ambush expires)
            AssertThat(state.Units[0].AmbushSet).IsFalse();  // now cleared (rule 13)
        }

        [TestCase]
        public void Test_Ambush_SurvivesTheEnemyActuallyMoving_NotJustTheBoundary()
        {
            // Reproduces the scene's live-battle loop step-by-step: the enemy MOVES during its phase and the
            // player's ambush viz must stay up the whole time. The prior test only crosses the two boundaries;
            // this one submits a real enemy Move in between to catch anything that clears the ambush mid-phase.
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var ambusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var enemy    = Tank(1, TankClass.Light,  Team.AI,     new HexCoord(3, -1, -2), 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { ambusher, enemy }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0 });
            AssertThat(state.Units[0].AmbushSet).IsTrue();   // armed on our turn

            orch.ExpireAmbushes(Team.Player);                // player→AI boundary: expires AI-side ambushes only
            AssertThat(state.Units[0].AmbushSet).IsTrue();   // still armed as the enemy phase begins

            // Enemy takes an actual step (one hex, OFF our axis) and we run the interrupt check for it: no
            // crossing → no fire → the ambush stays armed while the enemy is moving.
            var (moveRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 1, TargetHex = new HexCoord(2, -1, -1) });
            AssertThat(moveRes).IsEqual(ActionResult.Ok);
            orch.ResolveCrossingInterrupt(1);                // off-axis move → no covering ambusher → nothing fires
            AssertThat(state.Units[0].AmbushSet).IsTrue();   // MUST still be armed while the enemy is moving
        }

        [TestCase]
        public void Test_FindCoveringAmbushers_DetectsEnemyOnTheLockedAxis_AndReactionFiresAndSpends()
        {
            // INTERRUPT model (scene): an ambusher covers any enemy currently sitting on its locked axis
            // (in range + LOS). ResolveAmbushReaction fires the LOCKED shell and spends the ambush (rule 13).
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            HexCoord onAxis = HexGrid.Neighbor(HexGrid.Neighbor(HexCoord.Zero, 0), 0); // 2 hexes out along axis 0
            var ambusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var enemy    = Tank(1, TankClass.Light,  Team.AI,     onAxis,        3, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { ambusher, enemy }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();
            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0, Ammo = AmmoType.Ap });

            var covering = orch.FindCoveringAmbushers(1);
            AssertInt(covering.Count).IsEqual(1);
            AssertInt(covering[0]).IsEqual(0);

            var shot = orch.ResolveAmbushReaction(0, 1);
            AssertThat(state.Units[0].AmbushSet).IsFalse();                   // spent on firing (rule 13)
            AssertThat(shot.Step != TerminalStep.NotOnAxis
                    && shot.Step != TerminalStep.OutOfRange).IsTrue();        // a real, on-axis reaction shot
        }

        [TestCase]
        public void Test_FindCoveringAmbushers_IgnoresEnemyOffTheLockedAxis()
        {
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            HexCoord offAxis = HexGrid.Neighbor(HexCoord.Zero, 2); // one hex along a DIFFERENT axis than 0
            var ambusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var enemy    = Tank(1, TankClass.Light,  Team.AI,     offAxis,       0, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { ambusher, enemy }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();
            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0, Ammo = AmmoType.Ap });

            AssertInt(orch.FindCoveringAmbushers(1).Count).IsEqual(0); // off the locked axis → no reaction
        }

        [TestCase]
        public void Test_ExpireAmbushes_ClearsTheResolvingSidesUnfiredAmbush_OneRoundRule()
        {
            // An ambush the enemy never crossed still expires at the end of the enemy phase (rule 13).
            var terrain  = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var ambusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero,          0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var enemy    = Tank(1, TankClass.Light,  Team.AI,     new HexCoord(3, -1, -2), 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { ambusher, enemy }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();
            orch.SubmitAction(new GameAction { Type = ActionType.SetAmbush, ActorId = 0, FacingAxis = 0 });

            orch.ExpireAmbushes(Team.AI); // sideThatJustMoved = AI → resolving side = Player, whose ambush drops
            AssertThat(state.Units[0].AmbushSet).IsFalse();
        }

        // ── Push (combat-system.md §3.6) ───────────────────────────────────────────────────────────────
        // Shared setup: a Player pusher acts first (VsConfig.PlayerFirst); RunPhase1SideOrder inits AP/flags.

        [TestCase]
        public void Test_Push_FreeBackHex_DisplacesTarget_PusherAdvancesIntoVacatedHex_FacingUnchanged()
        {
            // Q1 + 2026-07-12 correction: a push is a pure translation — the Light moves 1 hex along the
            // pusher→target axis and KEEPS its facing; the PUSHER advances into the hex the target vacated
            // (also keeping its facing). No AP debuff.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            HexCoord tgtStart = HexGrid.Neighbor(HexCoord.Zero, 0);          // adjacent East of pusher
            HexCoord back     = HexGrid.Neighbor(tgtStart, 0);              // empty back hex further East
            var pusher = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var target = Tank(1, TankClass.Light, Team.AI,     tgtStart,      2, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { pusher, target }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.Push, ActorId = 0, TargetId = 1 });

            AssertThat(res.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertThat(state.Units[1].Position == back).IsTrue();      // target displaced one hex
            AssertInt(state.Units[1].Facing).IsEqual(2);               // target facing UNCHANGED (Q1)
            AssertThat(state.Units[0].Position == tgtStart).IsTrue();  // pusher advanced into the vacated hex
            AssertInt(state.Units[0].Facing).IsEqual(0);               // pusher facing UNCHANGED
        }

        [TestCase]
        public void Test_Push_InflictsNoApDebuff_TargetHasFullApNextRound()
        {
            // 2026-07-12 correction: a push no longer disorients — the pushed tank keeps its FULL AP next round.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var pusher = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero,            0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var target = Tank(1, TankClass.Light, Team.AI,     HexGrid.Neighbor(HexCoord.Zero, 0), 2, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { pusher, target }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();
            orch.SubmitAction(new GameAction { Type = ActionType.Push, ActorId = 0, TargetId = 1 });

            orch.RunPhase1SideOrder(); // next round recomputes MP from debuffs

            AssertInt(state.Units[1].MpRemaining).IsEqual(VsConfig.MaxMp[(int)TankClass.Light]); // full MP — no debuff
        }

        [TestCase]
        public void Test_Push_EqualWeight_Rejected_AndNotOffered()
        {
            // Precondition pusher−target ≥ 1 fails for equal weight → Push is rejected AND not enumerated.
            // Out-pushing an equal-class tank is now gated behind the Ram upgrade (Heavy Slot 2B), not a base
            // action — the VS has no upgrade system, so an equal-weight push is simply unavailable.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var pusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero,            0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var target = Tank(1, TankClass.Medium, Team.AI,     HexGrid.Neighbor(HexCoord.Zero, 0), 2, VsConfig.MaxHp[(int)TankClass.Medium]);
            var state = new BattleState(new[] { pusher, target }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.Push, ActorId = 0, TargetId = 1 });
            AssertThat(res.ToString()).IsEqual(ActionResult.IllegalTarget.ToString());

            bool offersPush = false;
            foreach (var a in orch.EnumerateLegalActions(0, allowFriendlyFire: false))
                if (a.Type == ActionType.Push && a.TargetId == 1) offersPush = true;
            AssertThat(offersPush).IsFalse();
        }

        [TestCase]
        public void Test_Push_WallBackHex_Pinned_TargetTakesDamage_PusherRecoils_NoMove()
        {
            // §3.6 wall row: the back hex is off-board (not in the valid set) → pinned. Target takes wall
            // damage, the pusher takes recoil, neither moves.
            HexCoord pusherPos = HexCoord.Zero;
            HexCoord tgtPos     = HexGrid.Neighbor(HexCoord.Zero, 0);
            // Valid set EXCLUDES the target's back hex → it reads as a wall.
            var terrain = new TerrainBoard(new[] { pusherPos, tgtPos });
            var pusher = Tank(0, TankClass.Heavy, Team.Player, pusherPos, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var target = Tank(1, TankClass.Light, Team.AI,     tgtPos,     2, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { pusher, target }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.Push, ActorId = 0, TargetId = 1 });

            AssertThat(state.Units[1].Position == tgtPos).IsTrue();       // target did not move
            AssertThat(state.Units[0].Position == pusherPos).IsTrue();    // pinned → pusher does NOT advance
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Light] - VsConfig.WallPinDamage);
            AssertInt(state.Units[0].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy] - VsConfig.PushRecoilDamage);
        }

        [TestCase]
        public void Test_Push_EqualOrHeavierBehind_BothPinned_OnlyFrontTakesDamage()
        {
            // §3.6 equal/heavier row: the back hex holds an equal-weight tank → both pinned. Only the front
            // (pushed) tank takes damage; the occupant is untouched and nobody moves.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            HexCoord frontPos = HexGrid.Neighbor(HexCoord.Zero, 0);
            HexCoord occPos    = HexGrid.Neighbor(frontPos, 0);
            var pusher = Tank(0, TankClass.Heavy,  Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var front  = Tank(1, TankClass.Medium, Team.AI,     frontPos,      2, VsConfig.MaxHp[(int)TankClass.Medium]);
            var occ    = Tank(2, TankClass.Medium, Team.AI,     occPos,        2, VsConfig.MaxHp[(int)TankClass.Medium]);
            var state = new BattleState(new[] { pusher, front, occ }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.Push, ActorId = 0, TargetId = 1 });

            AssertThat(state.Units[1].Position == frontPos).IsTrue();     // front pinned
            AssertThat(state.Units[0].Position == HexCoord.Zero).IsTrue(); // pinned → pusher does NOT advance
            AssertInt(state.Units[1].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Medium] - VsConfig.BothPinnedDamage);
            AssertThat(state.Units[2].Position == occPos).IsTrue();       // occupant did not move
            AssertInt(state.Units[2].Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Medium]); // untouched
        }

        [TestCase]
        public void Test_Push_LighterBehind_ChainPush_BothDisplaced()
        {
            // §3.6 lighter row: the back hex holds a LIGHTER tank → chain push. The lighter tank is shoved
            // first into the free hex behind it, then the front tank follows into the vacated hex.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            HexCoord frontPos = HexGrid.Neighbor(HexCoord.Zero, 0);
            HexCoord lightPos  = HexGrid.Neighbor(frontPos, 0);
            HexCoord lightBack = HexGrid.Neighbor(lightPos, 0);
            var pusher = Tank(0, TankClass.Heavy,  Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var front  = Tank(1, TankClass.Medium, Team.AI,     frontPos,      2, VsConfig.MaxHp[(int)TankClass.Medium]);
            var light  = Tank(2, TankClass.Light,  Team.AI,     lightPos,      2, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { pusher, front, light }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.Push, ActorId = 0, TargetId = 1 });

            AssertThat(state.Units[2].Position == lightBack).IsTrue();   // lighter tank chained back
            AssertThat(state.Units[1].Position == lightPos).IsTrue();    // front followed into the vacated hex
            AssertThat(state.Units[0].Position == frontPos).IsTrue();    // pusher advanced into the front's old hex
        }

        [TestCase]
        public void Test_Push_DisplacedAmbusher_LosesAmbush()
        {
            // Q2: a displaced ambusher loses its held shot (Ambush breaks); being pushed does not fire its own
            // held shot. Base weight — no bonus for being in Ambush.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var pusher   = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var ambusher = Tank(1, TankClass.Light, Team.AI,     HexGrid.Neighbor(HexCoord.Zero, 0), 2, VsConfig.MaxHp[(int)TankClass.Light]);
            ambusher.AmbushSet  = true;   // AI ambusher dug in (survives Phase 1 reset)
            ambusher.AmbushAxis = 3;
            var state = new BattleState(new[] { pusher, ambusher }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.Push, ActorId = 0, TargetId = 1 });

            AssertThat(state.Units[1].AmbushSet).IsFalse();          // ambush broken by displacement
            AssertThat(state.Units[0].Position == HexGrid.Neighbor(HexCoord.Zero, 0)).IsTrue(); // pusher advanced in
        }

        [TestCase]
        public void Test_Push_IntoAllyOverwatch_TriggersHeldReaction()
        {
            // Q5a: pushing an ENEMY across a watching ally-ambusher's denial line fires that ambusher's held
            // reaction at the crossing hex (enemy-only crossing-fire). Here a Player Heavy shoves an AI Light
            // onto hex H, which lies on a Player Medium's locked axis 0 → the Medium reacts and Disables it.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            HexCoord H         = HexGrid.Neighbor(HexGrid.Neighbor(HexCoord.Zero, 0), 0); // on ambush axis 0, 2 out
            HexCoord tgtStart  = HexGrid.Neighbor(H, 2);                                  // off-axis, adjacent to H
            HexCoord pusherPos = HexGrid.Neighbor(tgtStart, 2);                           // pushes tgtStart → H (axis 5)
            var ambusher = Tank(0, TankClass.Medium, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Medium]);
            var pusher   = Tank(1, TankClass.Heavy,  Team.Player, pusherPos,     0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var target   = Tank(2, TankClass.Light,  Team.AI,     tgtStart,      0, VsConfig.MaxHp[(int)TankClass.Light]);
            ambusher.AmbushSet  = true;
            ambusher.AmbushAxis = 0; // denial line East through H
            var state = new BattleState(new[] { ambusher, pusher, target }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.Push, ActorId = 1, TargetId = 2 });

            AssertThat(res.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertThat(state.Units[2].Position == H).IsTrue();       // pushed onto the denial line
            AssertThat(state.Units[2].IsActive).IsFalse();           // the ally reaction hit it
            AssertThat(state.Units[0].AmbushSet).IsFalse();          // held shot spent
        }

        [TestCase]
        public void Test_Push_SpendsTheActionToken_SoPushThenFireIsRejected()
        {
            // BEHAVIOUR CHANGE 2026-07-30 (was Test_Push_IsNotAShot_..._MayPushThenFire): push is still not a
            // SHOT (no shell, no axis/range gate) but it IS a token action, so shoving and shooting are now
            // mutually exclusive within one activation. The canon release valve is the Ram upgrade's Push-only
            // bonus token, which the VS does not model. A Heavy pushes a Light East, then its shot is refused.
            var terrain = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 6));
            var pusher = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var target = Tank(1, TankClass.Light, Team.AI,     HexGrid.Neighbor(HexCoord.Zero, 0), 2, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { pusher, target }, terrain, new Pcg32(1UL, 1UL));
            var orch  = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            orch.SubmitAction(new GameAction { Type = ActionType.Push, ActorId = 0, TargetId = 1 });
            AssertInt(state.Units[0].TokenActionsTaken).IsEqual(1);      // the push consumed the turn's deed
            AssertThat(state.Units[0].HasActionToken).IsFalse();
            // MP is untouched by the push — it is the token, not movement, that pushing costs.
            AssertInt(state.Units[0].MpRemaining).IsEqual(VsConfig.MaxMp[(int)TankClass.Heavy]);

            var (shootRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });
            AssertThat(shootRes.ToString()).IsEqual(ActionResult.NoActionTokenRemaining.ToString());
        }
        // ── Two-currency economy: MP + Action Token (turn-structure.md rules 6 / 6a, 2026-07-30) ──────
        // These cover the rules that did not exist under the AP economy and so had no prior coverage.

        [TestCase]
        public void Test_ZeroMp_UnitStillShoots_CurrenciesAreIndependent()
        {
            // THE load-bearing invariant of the split: MP and the Action Token never convert. A tank that has
            // spent every point of movement is still fully lethal, and a tank that has fired still has all its
            // movement. Getting this wrong (treating 0 MP as "done") is the classic port regression, because
            // under the AP economy 0 AP genuinely did mean finished.
            var attacker = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var target   = Tank(1, TankClass.Light, Team.AI, new HexCoord(2, -1, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch = Stage(attacker, target, out var state);

            // Heavy has 1 MP: one hex of movement leaves it at zero.
            var (moveRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(1, 0, -1) });
            AssertThat(moveRes.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertInt(state.Units[0].MpRemaining).IsEqual(0);
            AssertThat(state.Units[0].HasActionToken).IsTrue();

            // Shoot must still be BOTH enumerated and accepted at 0 MP.
            var legal = orch.EnumerateLegalActions(0, allowFriendlyFire: true);
            AssertThat(legal.Any(a => a.Type == ActionType.Shoot)).IsTrue();
            var (shootRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });
            AssertThat(shootRes.ToString()).IsEqual(ActionResult.Ok.ToString());

            // …and the shot cost no MP (it was already 0, but the assertion pins the direction of the rule).
            AssertInt(state.Units[0].MpRemaining).IsEqual(0);
        }

        [TestCase]
        public void Test_FiringCostsNoMp_SoAFullBudgetSurvivesTheShot()
        {
            // The mirror of the above: spending the token must not touch movement.
            var attacker = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var target   = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var orch = Stage(attacker, target, out var state);

            orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });

            AssertInt(state.Units[0].MpRemaining).IsEqual(VsConfig.MaxMp[(int)TankClass.Light]); // all 3 MP intact
            AssertThat(state.Units[0].HasActionToken).IsFalse();
            // With the token gone the unit may still move its full budget.
            var (moveRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(0, 1, -1) });
            AssertThat(moveRes.ToString()).IsEqual(ActionResult.Ok.ToString());
        }

        [TestCase]
        public void Test_DifficultEntry_HeavyEntersTwoMpHexAsItsFirstMove_ThenIsRefused()
        {
            // turn-structure.md rule 6: a unit that has spent NO MP may enter any passable hex regardless of
            // cost, ending at 0 MP. Without this a 1-MP Heavy could never step onto a 2-MP foundation, which
            // would silently re-impose the class terrain barrier terrain.md deliberately removed on 2026-07-12.
            var costly = new HexCoord(1, 0, -1);
            var terrain = new TerrainBoard(
                HexGrid.Disk(HexCoord.Zero, 6),
                null,
                new Dictionary<HexCoord, int> { [costly] = 2 });
            var heavy = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var state = new BattleState(new[] { heavy }, terrain, new Pcg32(1UL, 1UL))
            {
                ActivationOrder = new[] { 0 },
            };
            var orch = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            AssertInt(state.Units[0].MpRemaining).IsEqual(1); // Heavy budget is below the entry cost

            var legal = orch.EnumerateLegalActions(0, allowFriendlyFire: true);
            AssertThat(legal.Any(a => a.Type == ActionType.Move && a.TargetHex == costly)).IsTrue();

            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = costly });
            AssertThat(res.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertThat(state.Units[0].Position == costly).IsTrue();
            AssertInt(state.Units[0].MpRemaining).IsEqual(0); // the whole budget went into the difficult entry
            AssertThat(state.Units[0].HasActionToken).IsTrue(); // and it can still shoot from there
        }

        [TestCase]
        public void Test_DifficultEntry_RefusedOnceAnyMpHasBeenSpent()
        {
            // The guarantee is exactly "at least one hex per activation" — not a general discount. A Light that
            // has already moved cannot use it to overrun its budget.
            var costly = new HexCoord(2, -1, -1);
            var terrain = new TerrainBoard(
                HexGrid.Disk(HexCoord.Zero, 6),
                null,
                new Dictionary<HexCoord, int> { [costly] = 2 });
            var light = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            var state = new BattleState(new[] { light }, terrain, new Pcg32(1UL, 1UL))
            {
                ActivationOrder = new[] { 0 },
            };
            var orch = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();

            // Two 1-MP steps leave 1 MP — below the 2-MP entry, and MP has been spent, so no rescue.
            orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(1, 0, -1) });
            orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(1, -1, 0) });
            AssertInt(state.Units[0].MpRemaining).IsEqual(1);

            var legal = orch.EnumerateLegalActions(0, allowFriendlyFire: true);
            AssertThat(legal.Any(a => a.Type == ActionType.Move && a.TargetHex == costly)).IsFalse();

            var (res, _) = orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = costly });
            AssertThat(res.ToString()).IsEqual(ActionResult.InsufficientMp.ToString());
            AssertInt(state.Units[0].MpRemaining).IsEqual(1); // rejection is side-effect-free
        }

        [TestCase]
        public void Test_SuppressedHeavy_FloorsAtZeroMp_ButKeepsItsActionToken()
        {
            // Status MP penalties floor at 0, NOT 1 (changed 2026-07-30). The old floor of 1 AP existed purely to
            // guarantee the tank could still do something on its turn; the inalienable Action Token guarantees
            // that structurally, so a suppressed Heavy is pinned in place for the round — and still shoots.
            var heavy = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            heavy.Suppressed = true;
            var other = Tank(1, TankClass.Light, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch  = Stage(heavy, other, out var state);

            orch.RunPhase1SideOrder(); // round-start reset applies the debuff

            AssertInt(state.Units[0].MpRemaining).IsEqual(0);       // 1 - 1 = 0, no floor of 1
            AssertThat(state.Units[0].HasActionToken).IsTrue();     // agency preserved by the token, not by MP

            var legal = orch.EnumerateLegalActions(0, allowFriendlyFire: true);
            AssertThat(legal.Any(a => a.Type == ActionType.Move)).IsFalse();   // genuinely pinned
            AssertThat(legal.Any(a => a.Type == ActionType.Shoot)).IsTrue();   // genuinely still dangerous
        }

        [TestCase]
        public void Test_ExtinguishSpendsTheToken_SoDousingAndFiringAreExclusive_ButMovementIsFree()
        {
            // Extinguish moved from 1 AP to the Action Token (2026-07-30): the movement block was dropped, so a
            // burning tank may drive AND douse, but dousing now costs it the shot. This is the single biggest
            // balance consequence of routing utility through the token and is flagged as an open question in
            // turn-structure.md — pinning it here so a future retune is a deliberate edit, not a silent drift.
            var burning = Tank(0, TankClass.Light, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Light]);
            burning.FireTurns = 1;
            var target = Tank(1, TankClass.Heavy, Team.AI, new HexCoord(1, 0, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Heavy]);
            var orch = Stage(burning, target, out var state);

            var (douseRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Extinguish, ActorId = 0 });
            AssertThat(douseRes.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertInt(state.Units[0].FireTurns).IsEqual(0);
            AssertInt(state.Units[0].MpRemaining).IsEqual(VsConfig.MaxMp[(int)TankClass.Light]); // movement untouched

            var (shootRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Shoot, ActorId = 0, TargetId = 1 });
            AssertThat(shootRes.ToString()).IsEqual(ActionResult.NoActionTokenRemaining.ToString());

            var (moveRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(0, 1, -1) });
            AssertThat(moveRes.ToString()).IsEqual(ActionResult.Ok.ToString()); // …but it may still drive off
        }

        [TestCase]
        public void Test_HullRotationCostsMp_AndCompetesWithDistance()
        {
            // The trade-off that replaced "move or shoot": a Heavy (1 MP) may advance OR square its hull up, never
            // both — and moving auto-turns the hull toward travel, so the angle it arrives at is the path's, not
            // the player's. Turret traverse is free and is not modelled as an action at all.
            var heavy = Tank(0, TankClass.Heavy, Team.Player, HexCoord.Zero, 0, VsConfig.MaxHp[(int)TankClass.Heavy]);
            var other = Tank(1, TankClass.Light, Team.AI, new HexCoord(3, -2, -1), FacingForFace(FaceFront), VsConfig.MaxHp[(int)TankClass.Light]);
            var orch  = Stage(heavy, other, out var state);

            // Move one hex north-east: the hull auto-rotates onto the travel axis and the budget is gone.
            var (moveRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(0, 1, -1) });
            AssertThat(moveRes.ToString()).IsEqual(ActionResult.Ok.ToString());
            int arrivedFacing = state.Units[0].Facing;
            AssertInt(state.Units[0].MpRemaining).IsEqual(0);

            // No MP left to correct the exposed angle.
            var (rotRes, _) = orch.SubmitAction(new GameAction { Type = ActionType.Rotate, ActorId = 0, FacingAxis = (arrivedFacing + 3) % 6 });
            AssertThat(rotRes.ToString()).IsEqual(ActionResult.InsufficientMp.ToString());
            AssertInt(state.Units[0].Facing).IsEqual(arrivedFacing); // rejection is side-effect-free
        }
    }
}
