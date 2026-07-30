// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: Does axis-locked deterministic combat + AI beam search fit the design?
// Date: 2026-06-01

using System;
using System.Collections.Generic;
using IronHex.Foundation;

namespace IronHex.VS.Core
{
    /// <summary>Action types the player / AI can submit.</summary>
    public enum ActionType { Move, Rotate, Shoot, SetAmbush, Extinguish, Push, EndTurn }

    /// <summary>A declared game action — validated and applied by TurnOrchestrator.</summary>
    public readonly struct GameAction
    {
        public ActionType   Type         { get; init; }
        public int          ActorId      { get; init; }
        public HexCoord     TargetHex    { get; init; } // Move destination
        public int          TargetId     { get; init; } // Shoot target unit id
        public int          FacingAxis   { get; init; } // Rotate / Ambush axis
        public AmmoType     Ammo         { get; init; } // Shoot shell type (default AP); HEAT = pass-through
    }

    /// <summary>Result of submitting an action.</summary>
    public enum ActionResult
    {
        Ok,
        NotYourTurn,
        InsufficientMp,           // not enough MP for a move / hull rotation
        IllegalTarget,    // target not reachable / valid
        InvalidAxis,      // not on a hex axis
        UnitNotActive,    // unit is Disabled or Destroyed
        Impassable,               // destination is not a valid board cell (difficult entry never rescues this)
        NoActionTokenRemaining,   // the activation's one Action Token is spent (Shoot/Ambush/Push/Extinguish)
        OutOfAmmo,        // rack empty — no rounds left to fire (combat-system.md §3.10)
        BattleOver,
    }

    /// <summary>
    /// 5-phase deterministic turn pipeline (ADR-0006), updated for IGOUGO side-phase activation
    /// (turn-structure.md — per-unit Initiative removed).
    /// Phase 1: Side-phase order build (first-mover side, then the other side).
    /// Phase 2: Player/AI input — the active side may activate ANY of its own living, not-acted units
    ///          in any order (squad orchestration, turn-structure.md Rule 3). The AI / headless runner
    ///          follow the deterministic default (ascending Id via CurrentActiveUnitId); a UI may
    ///          reorder freely, and SubmitAction accepts any pending unit of the active side.
    /// Phase 3: Reaction Fire.
    /// Phase 4: End-of-turn effects (fire damage for VS).
    /// Phase 5: New round / victory check.
    ///
    /// Synchronous, no async/await (control manifest).
    /// </summary>
    public sealed class TurnOrchestrator
    {
        private readonly BattleState    _state;
        private readonly CombatResolver _combat;

        public BattleState State => _state;
        public bool IsOver { get; private set; }
        public Team? Winner { get; private set; }

        public TurnOrchestrator(BattleState state, CombatResolver combat)
        {
            _state  = state  ?? throw new ArgumentNullException(nameof(state));
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
        }

        // ── Phase 1: IGOUGO side-phase order ──────────────────────────────────

        /// <summary>
        /// Builds the round's activation order: ALL living units of the first-mover side
        /// (ascending Id — a stand-in for the deployment_index tiebreak; the VS has no separate
        /// deployment_index field), then ALL living units of the other side (ascending Id).
        /// Replaces the former per-unit Initiative sort (turn-structure.md §Core Rules Phase 1).
        ///
        /// NOTE: this array is only the DEFAULT / suggested order. Phase 2 no longer walks it as a fixed
        /// cursor — SubmitAction enforces the active SIDE + each unit's HasActed flag, so within a side
        /// the controller may activate its units in any order (turn-structure.md Rule 3 squad orchestration).
        /// </summary>
        public void RunPhase1SideOrder()
        {
            Team firstSide  = VsConfig.PlayerFirst ? Team.Player : Team.AI;
            Team secondSide = firstSide == Team.Player ? Team.AI : Team.Player;

            var order = new List<int>();
            foreach (Team side in new[] { firstSide, secondSide })
            {
                var sideIds = new List<int>();
                foreach (ref var u in _state.Units.AsSpan())
                {
                    if (u.Team == side && u.IsActive) sideIds.Add(u.Id);
                }
                sideIds.Sort(); // ascending Id — deterministic deployment_index stand-in
                order.AddRange(sideIds);
            }
            _state.ActivationOrder = order.ToArray();
            _state.ActiveTurnIndex = 0;

            // Reset per-round unit flags
            foreach (ref var u in _state.Units.AsSpan())
            {
                u.HasActed          = false;
                u.FreeRotationUsed  = false;
                u.HexesMovedThisTurn = 0;
                u.MpSpentThisTurn    = 0;
                u.TokenActionsTaken  = 0; // the Action Token is restored (Reaction Fire spends none of its own)
                // −1 MP if suppressed OR track-damaged (HE side hit); NON-stacking (both cap at one −1).
                // (Push does NOT debuff MP — the pushed tank is merely repositioned, 2026-07-12 correction.)
                bool mpDebuff       = u.Suppressed || u.TrackDamaged;
                u.MpRemaining       = u.MaxMp - (mpDebuff ? VsConfig.SuppressionMpPenalty : 0);
                // FLOOR 0, not 1 (2026-07-30): a suppressed Heavy (1 MP) is pinned in place for the round and
                // still shoots. The old floor of 1 existed to guarantee the tank could act at all; the Action
                // Token guarantees that structurally now, so movement may legitimately reach zero.
                u.MpRemaining       = Math.Max(u.MpRemaining, 0);
                u.Suppressed        = false; // these debuffs expire at round start (after taking effect)
                u.TrackDamaged      = false;
                u.AmbushBlocked     = false;
                // Fresh movement log for this round's Reaction Fire trigger, SEEDED with the start position
                // as entry [0]. Entries [1..] are the hexes moved into this phase; the facing on entry i is
                // the direction trail[i-1]→trail[i]. A tank that never moves keeps a single-entry trail and
                // cannot "cross" any axis (only moved-into hexes trigger — turn-structure.md rule 9).
                _state.MoveTrail[u.Id].Clear();
                _state.MoveTrail[u.Id].Add(u.Position);
            }
        }

        // ── Phase 2: Submit an action for the current active unit ─────────────

        public (ActionResult result, ShotResult? shot) SubmitAction(GameAction action)
        {
            if (IsOver) return (ActionResult.BattleOver, null);

            // IGOUGO squad orchestration (turn-structure.md Rule 3): within the ACTIVE side-phase the
            // controller may activate ANY of its own living, not-yet-acted units in any order — there is
            // no fixed per-unit sequence. So we validate against the active SIDE + the unit's HasActed
            // flag, NOT against a single "current" cursor. (CurrentActiveUnitId still returns a
            // deterministic default for the AI / headless runner and as a UI's initial selection.)
            Team? side = ActiveSide();
            if (side is null) return (ActionResult.NotYourTurn, null); // phase over — caller runs Phase 3-5

            if (action.ActorId < 0 || action.ActorId >= _state.Units.Length)
                return (ActionResult.IllegalTarget, null);

            ref TankState actor = ref _state.Units[action.ActorId];
            if (actor.Team != side.Value) return (ActionResult.NotYourTurn, null); // the other side's phase
            if (!actor.IsActive)          return (ActionResult.UnitNotActive, null);
            if (actor.HasActed)           return (ActionResult.NotYourTurn, null);  // already used this round

            return action.Type switch
            {
                ActionType.Move     => ExecuteMove(ref actor, action.TargetHex),
                ActionType.Rotate   => ExecuteRotate(ref actor, action.FacingAxis),
                ActionType.Shoot    => ExecuteShoot(ref actor, action),
                ActionType.SetAmbush => ExecuteAmbush(ref actor, action.FacingAxis, action.Ammo),
                ActionType.Extinguish => ExecuteExtinguish(ref actor),
                ActionType.Push     => ExecutePush(action.ActorId, action.TargetId),
                ActionType.EndTurn  => ExecuteEndTurn(ref actor),
                _ => (ActionResult.IllegalTarget, null),
            };
        }

        /// <summary>
        /// Enumerate legal actions for a unit (used by AiPlanner — must return stable lexicographic order).
        /// ADR-0006: Move, Rotate, Shoot, Ambush, EndTurn.
        /// </summary>
        /// <summary>
        /// Enumerates legal actions for a unit in PRIORITY ORDER for AI beam search:
        /// Shoot > Move > Rotate > Ambush > EndTurn.
        /// ADR-0006: must return stable lexicographic order within each category.
        /// </summary>
        /// <param name="allowFriendlyFire">When false (default — used by the AI and the headless runner),
        /// same-team tanks are excluded as shoot targets, so the AI never fires on its own units. When true
        /// (the human player), allied tanks are offered as legal targets too — the player controls friendly
        /// fire deliberately (bank-shot ricochets off an ally, or sacrifice plays). Reaction Fire (Phase 3)
        /// stays enemy-only regardless: automatic fire must never friendly-fire a passing ally.</param>
        public IReadOnlyList<GameAction> EnumerateLegalActions(int unitId, bool allowFriendlyFire = false)
        {
            var actions = new List<GameAction>();
            ref TankState u = ref _state.Units[unitId];
            if (!u.IsActive) return actions;

            // 1. SHOOT — highest priority for AI beam search; ensures shots are always in beam top-N.
            // Requires an unspent Action Token and a non-empty rack (combat-system.md §3.10). Deliberately does
            // NOT consult MpRemaining: firing never costs MP, so a unit pinned at 0 MP still shoots.
            if (u.HasActionToken && !u.RackEmpty)
            {
                foreach (ref var target in _state.Units.AsSpan())
                {
                    // IsAlive (Active OR Disabled), not IsActive: a Disabled enemy is a legal
                    // "finishing shot" target (GDD §3.2 destroy path). The penetration gate in
                    // PredictShot still applies, so a finishing shot must still beat the armour.
                    // Friendly fire is player-only (allowFriendlyFire); the AI keeps the team filter.
                    if ((!allowFriendlyFire && target.Team == u.Team) || !target.IsAlive) continue;
                    var result = _combat.PredictShot(u, target, _state.Terrain, _state.Units);
                    if (result.Step != TerminalStep.NotOnAxis &&
                        result.Step != TerminalStep.OutOfRange &&
                        result.Step != TerminalStep.BlockedByLos &&
                        result.Step != TerminalStep.BlockedByUnit)
                    {
                        actions.Add(new GameAction { Type = ActionType.Shoot, ActorId = unitId, TargetId = target.Id });
                    }
                }
            }

            // 2. MOVE — gated by MP alone (the MP budget absorbed the old Max Move cap). Per-hex cost comes
            //    from the terrain; the difficult-entry guarantee (turn-structure.md rule 6) lets a unit that has
            //    spent NO MP yet enter any valid hex regardless of cost — the only reason a 1-MP Heavy can ever
            //    step onto a 2-MP foundation.
            for (int axis = 0; axis < 6; axis++)
            {
                HexCoord dest = HexGrid.Neighbor(u.Position, axis);
                if (!_state.Terrain.IsPassable(dest, u.Class) || IsOccupied(dest)) continue;
                if (CanAffordEntry(in u, dest))
                    actions.Add(new GameAction { Type = ActionType.Move, ActorId = unitId, TargetHex = dest });
            }

            // 3. ROTATE HULL — per-60°-step MP cost; offer each affordable facing. This is the armor-exposure
            //    decision: moving auto-turns the hull toward travel, so correcting the angle competes with
            //    distance for the same MP. Turret traverse is free and needs no action at all (see VsConfig).
            for (int axis = 0; axis < 6; axis++)
            {
                if (axis == u.Facing) continue;
                int rotCost = RotationCost(u, RotationSteps(u.Facing, axis));
                if (u.MpRemaining >= rotCost)
                    actions.Add(new GameAction { Type = ActionType.Rotate, ActorId = unitId, FacingAxis = axis });
            }

            // 4. AMBUSH — spends the Action Token to hold the shot as a reaction, so it needs an unspent
            //    token AND a shell (R2). Costs no MP, and leftover MP is irrelevant to whether it fires.
            if (!u.AmbushSet && !u.Suppressed && !u.AmbushBlocked && u.HasActionToken && !u.RackEmpty)
            {
                for (int axis = 0; axis < 6; axis++)
                    actions.Add(new GameAction { Type = ActionType.SetAmbush, ActorId = unitId, FacingAxis = axis });
            }

            // 5. EXTINGUISH — only while burning; spends the Action Token, so it competes with the shot rather
            //    than with movement: a burning tank may drive its full MP and still douse, but not also fire.
            if (u.FireTurns > 0 && u.HasActionToken)
                actions.Add(new GameAction { Type = ActionType.Extinguish, ActorId = unitId });

            // 5b. PUSH — shove an ADJACENT enemy along the pusher→target axis (combat-system.md §3.6).
            //     Enemy-only for the AI (allowFriendlyFire keeps the team filter); the human may also push
            //     allies via the scene. Costs the Action Token + the weight precondition (pusher strictly
            //     heavier: pusher − target ≥ 1), so pushing and firing are now mutually exclusive in one
            //     activation. (Out-pushing an equal/heavier tank is gated behind the Ram upgrade (Heavy Slot
            //     2B), whose Push-only bonus token would also restore push-and-fire — not modelled in the VS.)
            if (u.HasActionToken)
            {
                int uW = VsConfig.Weight[(int)u.Class];
                foreach (ref var t in _state.Units.AsSpan())
                {
                    if (t.Id == unitId || !t.IsAlive) continue;
                    if (!allowFriendlyFire && t.Team == u.Team) continue;
                    if (HexGrid.Distance(u.Position, t.Position) != 1) continue;
                    if (uW - VsConfig.Weight[(int)t.Class] >= 1)
                        actions.Add(new GameAction { Type = ActionType.Push, ActorId = unitId, TargetId = t.Id });
                }
            }

            // 6. END TURN always available
            actions.Add(new GameAction { Type = ActionType.EndTurn, ActorId = unitId });
            return actions;
        }

        // ── Phase 1a: End-of-side-phase Reaction Fire (twice per round) ────────

        /// <summary>The round's two side-phases in resolution order: the first_mover side, then the other.
        /// The runner activates a side fully, then calls <see cref="ExpireAmbushes"/> for it.</summary>
        public Team[] SidePhaseOrder()
            => VsConfig.PlayerFirst ? new[] { Team.Player, Team.AI } : new[] { Team.AI, Team.Player };

        /// <summary>
        /// INTERRUPT model — the SINGLE reaction-fire model (turn-structure.md §Phase 1a, revised 2026-07-12).
        /// Ambushers whose locked axis passes through
        /// <paramref name="moverId"/>'s CURRENT hex right now — in range and LOS-clear — ordered
        /// Light→Medium→Heavy then ascending Id (rule 10). Enemy-only: an ambusher never triggers on a unit
        /// of its own side. The caller fires each in turn AT THE MOMENT OF CROSSING (as the mover steps into
        /// the hex), rather than resolving the whole phase's movement in one boundary pass. The struck face is
        /// the mover's real geometry: ExecuteMove already turned its hull to the entry axis, so a normal shot
        /// at its current position/facing gives the crossing hit (perpendicular crossing → flank).
        /// </summary>
        public List<int> FindCoveringAmbushers(int moverId)
        {
            ref var mover = ref _state.Units[moverId];
            var result = new List<int>();
            if (!mover.IsActive) return result;
            foreach (ref var a in _state.Units.AsSpan())
            {
                if (!a.AmbushSet || !a.IsActive || a.Team == mover.Team) continue;
                if (HexGrid.AxisBetween(a.Position, mover.Position) != a.AmbushAxis) continue;
                int d = HexGrid.Distance(a.Position, mover.Position);
                if (d < 1 || d > a.MaxRange) continue;
                if (!_state.Terrain.HasLos(a.Position, mover.Position)) continue;
                result.Add(a.Id);
            }
            result.Sort((x, y) =>
            {
                int cx = (int)_state.Units[x].Class, cy = (int)_state.Units[y].Class;
                return cx != cy ? cx.CompareTo(cy) : x.CompareTo(y);
            });
            return result;
        }

        /// <summary>Fire one interrupt reaction: the ambusher shoots the crossing target with its LOCKED shell
        /// (rule: the shell chosen at declaration, not default AP), then returns to Idle — a fired ambush is
        /// spent (rule 13). Returns the resolved shot so the caller can animate it.</summary>
        public ShotResult ResolveAmbushReaction(int ambusherId, int targetId)
        {
            AmmoType ammo = _state.Units[ambusherId].AmbushAmmo;
            var shot = _combat.ResolveShot(_state, ambusherId, targetId, ammo);
            _state.Units[ambusherId].AmbushSet = false; // fired → spent
            _state.Log.Add($"  REACTION [{ambusherId}→{targetId}] {ammo} @cross: {shot.Step} dmg={shot.DamageDealt}");
            return shot;
        }

        /// <summary>Resolve the interrupt Reaction Fire triggered by <paramref name="moverId"/> arriving in its
        /// CURRENT hex: every enemy ambusher covering that hex (<see cref="FindCoveringAmbushers"/> order —
        /// Light→Medium→Heavy, ties by ascending Id) fires the locked shell in turn, stopping if the mover is
        /// destroyed. Returns whether the mover is still Active afterwards (the caller resumes its movement if
        /// so — drive-through is a conscious risk, not a stop). This is the non-animated equivalent of the
        /// interactive scene's per-move-step reaction loop; both share the same primitives, so headless/tests
        /// and the scene run the ONE interrupt model. Call it after each move step (a stationary tank never
        /// moves, so it never triggers — the "must have moved" rule lives in the caller, not a trail scan).</summary>
        public bool ResolveCrossingInterrupt(int moverId)
        {
            foreach (int ambusherId in FindCoveringAmbushers(moverId))
            {
                if (!_state.Units[moverId].IsAlive) break; // a prior reaction already killed it
                ResolveAmbushReaction(ambusherId, moverId);
            }
            return _state.Units[moverId].IsActive;
        }

        /// <summary>Expire the resolving side's UN-fired ambushes at a side-phase boundary (rule 13, one-round
        /// commitment). In the interrupt model the ambushes that triggered already cleared themselves on
        /// firing (<see cref="ResolveAmbushReaction"/>); this drops the ones the enemy never crossed.
        /// resolvingSide is the one OPPOSITE <paramref name="sideThatJustMoved"/>.</summary>
        public void ExpireAmbushes(Team sideThatJustMoved)
        {
            Team resolvingSide = sideThatJustMoved == Team.Player ? Team.AI : Team.Player;
            foreach (ref var u in _state.Units.AsSpan())
                if (u.Team == resolvingSide) u.AmbushSet = false;
        }

        // ── Phase 4: End-of-turn effects ──────────────────────────────────────

        public void RunPhase4EndOfTurn()
        {
            // Fire damage tick — static terrain only for VS
            foreach (ref var u in _state.Units.AsSpan())
            {
                if (u.FireTurns <= 0 || !u.IsActive) continue;
                u.FireTurns++;
                // Apply fire damage directly (simplified vs full ADR-0007 chain in production)
                int prevHp = u.Hp;
                u.Hp = Math.Max(u.Hp - VsConfig.FireDamagePerturn, VsConfig.HpDisabled);
                if (u.FireTurns >= VsConfig.FireMaxTurns && u.Hp == VsConfig.HpDisabled)
                    u.Hp = VsConfig.HpDestroyed; // auto-destroy at turn 3
                _state.Log.Add($"  FIRE_TICK [{u.Id}]: hp {prevHp}→{u.Hp}");
            }
        }

        // ── Phase 5: New round ────────────────────────────────────────────────

        /// <summary>Checks victory; if no winner, advances the round and runs Phase 1.</summary>
        public bool RunPhase5NewRound()
        {
            // Victory check: Annihilation — one side has no Active units
            bool playerWins = _state.ActiveCount(Team.AI)     == 0;
            bool aiWins     = _state.ActiveCount(Team.Player) == 0;
            if (playerWins || aiWins || _state.Round >= VsConfig.TurnLimitAnnihilation)
            {
                IsOver = true;
                Winner = playerWins ? Team.Player : aiWins ? Team.AI : (Team?)null;
                _state.Log.Add($"=== BATTLE OVER round={_state.Round} winner={Winner?.ToString() ?? "DRAW"} ===");
                return true;
            }
            _state.Round++;
            RunPhase1SideOrder();
            return false;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>
        /// The side whose side-phase is currently in progress, or null when both sides have finished
        /// acting this round (Phase 2 over → caller runs Phase 3-5). The first-mover side
        /// (VsConfig.PlayerFirst) holds the phase until every one of its living units HasActed; then
        /// the other side takes over. This is what enforces IGOUGO: a side cannot begin until the
        /// first-mover side is fully spent.
        /// </summary>
        public Team? ActiveSide()
        {
            Team first  = VsConfig.PlayerFirst ? Team.Player : Team.AI;
            Team second = first == Team.Player ? Team.AI : Team.Player;
            if (SideHasPendingUnit(first))  return first;
            if (SideHasPendingUnit(second)) return second;
            return null;
        }

        private bool SideHasPendingUnit(Team side)
        {
            foreach (ref var u in _state.Units.AsSpan())
                if (u.Team == side && u.IsActive && !u.HasActed) return true;
            return false;
        }

        /// <summary>
        /// The DEFAULT next unit to activate — the lowest-Id living, not-yet-acted unit of the active
        /// side, or -1 if the phase is over. This is the deterministic order the AI and headless runner
        /// follow; a human UI is free to pick any other pending unit of the active side instead (see
        /// <see cref="EnumeratePendingUnits"/>) — SubmitAction accepts any of them.
        /// </summary>
        public int CurrentActiveUnitId()
        {
            Team? side = ActiveSide();
            if (side is null) return -1;
            int best = -1;
            foreach (ref var u in _state.Units.AsSpan())
                if (u.Team == side.Value && u.IsActive && !u.HasActed && (best < 0 || u.Id < best))
                    best = u.Id;
            return best;
        }

        /// <summary>
        /// Every unit the active side MAY activate right now (living, not-yet-acted), ascending Id.
        /// A UI presents these as the free-order selection set (turn-structure.md Rule 3 squad
        /// orchestration). Empty when the phase is over.
        /// </summary>
        public IReadOnlyList<int> EnumeratePendingUnits()
        {
            var pending = new List<int>();
            Team? side = ActiveSide();
            if (side is null) return pending;
            foreach (ref var u in _state.Units.AsSpan())
                if (u.Team == side.Value && u.IsActive && !u.HasActed) pending.Add(u.Id);
            pending.Sort();
            return pending;
        }

        private bool IsOccupied(HexCoord hex)
        {
            foreach (ref var u in _state.Units.AsSpan())
                if (u.IsAlive && u.Position == hex) return true;
            return false;
        }

        private (ActionResult, ShotResult?) ExecuteMove(ref TankState actor, HexCoord dest)
        {
            // Not-a-board-cell is reported separately from occupied-by-a-tank so the difficult-entry rule below
            // can never be mistaken for a way onto an impassable hex (turn-structure.md rule 6 covers cost, not
            // passability — deep water stays refused no matter how much budget is on the table).
            if (!_state.Terrain.IsPassable(dest, actor.Class)) return (ActionResult.Impassable, null);
            if (IsOccupied(dest))              return (ActionResult.IllegalTarget, null);
            if (HexGrid.Distance(actor.Position, dest) != 1)
                return (ActionResult.IllegalTarget, null); // must be adjacent
            // MP is the single movement constraint (it absorbed the old Max Move cap, 2026-07-30).
            int cost = _state.Terrain.MoveCost(dest, actor.Class);
            if (!CanAffordEntry(in actor, dest)) return (ActionResult.InsufficientMp, null);
            // Difficult entry (turn-structure.md rule 6): a unit that has spent NO MP yet may enter any valid
            // hex regardless of cost, ending at 0 MP. Without this a 1-MP Heavy could never step onto a 2-MP
            // foundation — which would silently re-impose the class terrain barrier terrain.md removed.
            bool difficultEntry = cost > actor.MpRemaining;
            // GDD (turn-structure.md): moving 1 hex auto-rotates the hull to face the new
            // hex — strafing is not possible. Set facing to the movement axis.
            int? moveAxis = HexGrid.AxisBetween(actor.Position, dest);
            if (moveAxis.HasValue) actor.Facing = moveAxis.Value;
            actor.Position           = dest;
            _state.MoveTrail[actor.Id].Add(dest); // record entry for Reaction Fire trigger (§Phase 1a)
            actor.MpRemaining        = difficultEntry ? 0 : actor.MpRemaining - cost;
            actor.MpSpentThisTurn   += cost;
            actor.HexesMovedThisTurn++;
            actor.AmbushSet          = false; // movement cancels ambush
            // Difficult terrain (Forest) bites AFTER the entry is paid — that ordering is what makes the
            // entry itself always affordable (terrain.md 2026-07-12). Floors at 0.
            bool difficultGround = _state.Terrain.IsDifficult(dest);
            if (difficultGround)
            {
                actor.MpRemaining = Math.Max(0, actor.MpRemaining - VsConfig.DifficultTerrainMpPenalty);
            }
            _state.Log.Add($"  MOVE [{actor.Id}→{dest}] facing={actor.Facing} mp={actor.MpRemaining}"
                         + (difficultEntry ? " (difficult entry)" : "")
                         + (difficultGround ? " (difficult ground)" : ""));

            // Minefield: deterministic, no roll. Routed through CombatResolver so the overkill/detonation
            // rule applies exactly as it does to any other damage (ADR-0007 single-writer). The mine is
            // consumed whether or not it killed anyone. Nothing may read `actor` as alive past this point.
            if (_state.Terrain.CoverAt(dest).Type == Content.CoverType.Minefield)
            {
                _state.Terrain.ClearCover(dest);
                _state.Log.Add($"  MINE [{actor.Id}@{dest}] -{VsConfig.MineDamage}hp");
                _combat.ApplyCollisionDamage(_state, actor.Id, VsConfig.MineDamage);
            }
            return (ActionResult.Ok, null);
        }

        private (ActionResult, ShotResult?) ExecuteRotate(ref TankState actor, int newFacing)
        {
            if (newFacing < 0 || newFacing > 5) return (ActionResult.InvalidAxis, null);
            int steps = RotationSteps(actor.Facing, newFacing); // 0..3 (× 60°)
            if (steps == 0) return (ActionResult.IllegalTarget, null); // no-op
            int cost = RotationCost(actor, steps);
            if (actor.MpRemaining < cost) return (ActionResult.InsufficientMp, null);
            actor.Facing       = newFacing;
            actor.MpRemaining -= cost;
            actor.MpSpentThisTurn += cost;
            // Light's first 60° step of the turn is free — consume it on any rotation.
            if (actor.Class == TankClass.Light) actor.FreeRotationUsed = true;
            actor.AmbushSet    = false;
            _state.Log.Add($"  ROTATE [{actor.Id}→{newFacing}] steps={steps} cost={cost}");
            return (ActionResult.Ok, null);
        }

        /// <summary>Hex rotation distance in 60° steps between two facings (0..3).</summary>
        private static int RotationSteps(int from, int to)
        {
            int diff = Math.Abs(from - to);
            return Math.Min(diff, 6 - diff);
        }

        /// <summary>MP cost to rotate the HULL `steps` × 60°. Light's first step of the turn is free.
        /// Turret traverse is free and unlimited and never goes through this path.</summary>
        private static int RotationCost(in TankState actor, int steps)
        {
            int cost = steps * VsConfig.RotateStepMpCost;
            if (actor.Class == TankClass.Light && !actor.FreeRotationUsed)
                cost -= VsConfig.RotateStepMpCost; // one free step
            return cost < 0 ? 0 : cost;
        }

        /// <summary>True if <paramref name="actor"/> may legally enter <paramref name="dest"/> right now.
        /// Normally the terrain cost must fit in the remaining MP; the difficult-entry guarantee
        /// (turn-structure.md rule 6) additionally allows ANY valid hex when no MP has been spent yet this
        /// activation, which is what keeps every foundation reachable by a 1-MP Heavy.</summary>
        private bool CanAffordEntry(in TankState actor, HexCoord dest)
        {
            int cost = _state.Terrain.MoveCost(dest, actor.Class);
            if (cost >= VsConfig.FoundationImpassable) return false; // no budget buys deep water
            if (cost <= actor.MpRemaining) return true;
            return actor.MpSpentThisTurn == 0 && actor.MpRemaining > 0;
        }

        private (ActionResult, ShotResult?) ExecuteShoot(ref TankState actor, GameAction action)
        {
            if (action.TargetId < 0 || action.TargetId >= _state.Units.Length)
                return (ActionResult.IllegalTarget, null);
            ref var target = ref _state.Units[action.TargetId];
            // IsAlive, not IsActive: Disabled enemies are legal finishing-shot targets (GDD §3.2).
            // Already-Destroyed units are excluded (IsAlive is false for HP == -1).
            // Friendly fire is PERMITTED (player-controlled gambits — bank-shot / sacrifice): the team
            // filter is NOT applied here. A tank still cannot target itself (resolves as NotOnAxis below).
            if (!target.IsAlive)
                return (ActionResult.IllegalTarget, null);
            if (!actor.HasAmmo(action.Ammo)) return (ActionResult.OutOfAmmo, null); // §3.10 — no shells of that type
            // Firing spends the Action Token and NO MP — a unit with 0 MP left still shoots. Checked BEFORE
            // resolving so a token-less shot is side-effect-free. Reaction Fire (Phase 1a) resolves through
            // CombatResolver directly and never consumes a further token.
            if (!actor.HasActionToken) return (ActionResult.NoActionTokenRemaining, null);

            var shot = _combat.ResolveShot(_state, actor.Id, action.TargetId, action.Ammo);
            if (shot.Step == TerminalStep.NotOnAxis) return (ActionResult.InvalidAxis, null);
            if (shot.Step == TerminalStep.OutOfRange) return (ActionResult.IllegalTarget, null);

            actor.TokenActionsTaken++; // count only an actually-fired shot (on-axis, in-range)
            actor.AmbushSet = false;
            string outcome = shot.TargetDestroyed ? " DESTROYED" : shot.TargetDisabled ? " DISABLED" : "";
            _state.Log.Add($"  SHOOT [{actor.Id}→{action.TargetId}] {action.Ammo}: {shot.Step} dmg={shot.DamageDealt}{outcome}");
            return (ActionResult.Ok, shot);
        }

        /// <summary>
        /// Declare Ambush: hold this activation's shot as a Reaction Fire interrupt along a locked axis with a
        /// locked shell. turn-structure.md rules: (R2) declaring requires an UNSPENT shot — Ambush *is* your
        /// deferred shot, so you cannot fire this turn and also ambush (base cap 1); you MAY move/rotate first.
        /// (R1) the axis is the turret facing at declaration — it "cuts" the board, denying the enemy safe
        /// crossing. Costs 0 AP (the cost is your shot, not AP) and ends the turn. The locked shell is what the
        /// reaction fires (canon), not the default AP.
        /// </summary>
        private (ActionResult, ShotResult?) ExecuteAmbush(ref TankState actor, int axis, AmmoType ammo)
        {
            if (actor.Suppressed || actor.AmbushBlocked) return (ActionResult.IllegalTarget, null);
            if (axis < 0 || axis > 5) return (ActionResult.InvalidAxis, null);
            // R2: Ambush IS the token spend — it needs an unspent token to hold as the reaction (the VS has no
            // Autoloader/Fortress bonus tokens, so the flat base applies). Having already fired, pushed or
            // doused this turn leaves nothing to reserve. Leftover MP is irrelevant in both directions.
            if (!actor.HasActionToken) return (ActionResult.NoActionTokenRemaining, null);
            if (!actor.HasAmmo(ammo)) return (ActionResult.OutOfAmmo, null); // no shell of the type to lock
            actor.AmbushSet    = true;
            actor.AmbushAxis   = axis;
            actor.AmbushAmmo   = ammo;
            actor.TokenActionsTaken++; // the reaction on the enemy phase spends nothing further
            actor.HasActed     = true; // ambush ends the turn — HasActed drives phase progress (no cursor)
            _state.Log.Add($"  AMBUSH [{actor.Id} axis={axis} ammo={ammo}]");
            return (ActionResult.Ok, null);
        }

        /// <summary>
        /// "Потушить пожар": spend 1 AP to clear an active fire. Does NOT end the turn — a tank with AP
        /// to spare can extinguish and still act. This is the deterministic counter-play to HE-rear fire
        /// (the only multi-turn damage source): you trade tempo (a shot/move) for the burn.
        /// </summary>
        private (ActionResult, ShotResult?) ExecuteExtinguish(ref TankState actor)
        {
            if (actor.FireTurns <= 0) return (ActionResult.IllegalTarget, null); // not burning
            if (!actor.HasActionToken) return (ActionResult.NoActionTokenRemaining, null);
            actor.FireTurns   = 0;
            actor.TokenActionsTaken++; // dousing costs the shot, not the movement (MpRemaining untouched)
            _state.Log.Add($"  EXTINGUISH [{actor.Id}] fire out; mp={actor.MpRemaining} (token spent)");
            return (ActionResult.Ok, null);
        }

        /// <summary>
        /// Push (combat-system.md §3.6). Shoves an ADJACENT target one hex along the pusher→target axis for
        /// 1 AP. Precondition: pusher weight − target weight ≥ 1 (you can only shove a strictly LIGHTER class).
        /// Out-pushing an equal/heavier tank is gated behind the Ram upgrade (Heavy Slot 2B), NOT a base action —
        /// the VS has no upgrade system, so it is simply unavailable here (see upgrades-synergies.md). A push is NOT a shot —
        /// it never touches the shot cap, and the pusher keeps any remaining AP (it may push then fire). Facing
        /// is UNCHANGED (pure translation); on displacement the pusher advances into the vacated hex. Resolution
        /// + the push-into-overwatch and ambush-break interactions live in <see cref="PushUnit"/>/<see cref="Displace"/>.
        /// </summary>
        private (ActionResult, ShotResult?) ExecutePush(int pusherId, int targetId)
        {
            if (targetId < 0 || targetId >= _state.Units.Length) return (ActionResult.IllegalTarget, null);
            ref TankState pusher = ref _state.Units[pusherId];
            ref TankState target = ref _state.Units[targetId];
            if (!target.IsAlive || targetId == pusherId) return (ActionResult.IllegalTarget, null);

            // Adjacent + on a hex axis (the push travels along pusher→target).
            int? axis = HexGrid.AxisBetween(pusher.Position, target.Position);
            if (axis is null) return (ActionResult.InvalidAxis, null);
            if (HexGrid.Distance(pusher.Position, target.Position) != 1) return (ActionResult.IllegalTarget, null);

            if (!pusher.HasActionToken) return (ActionResult.NoActionTokenRemaining, null);

            // Weight precondition (§3.6): pusher must be strictly heavier than the target.
            if (VsConfig.Weight[(int)pusher.Class] - VsConfig.Weight[(int)target.Class] < 1)
                return (ActionResult.IllegalTarget, null);

            HexCoord targetOldHex = target.Position; // where the pusher advances to, if the target displaces
            pusher.TokenActionsTaken++; // push is not a SHOT but it IS the turn's one token action
            _state.Log.Add($"  PUSH [{pusherId}→{targetId}] axis={axis.Value}");
            bool displaced = PushUnit(pusherId, targetId, axis.Value);
            if (displaced) AdvancePusher(pusherId, targetOldHex); // pusher takes the vacated hex (2026-07-12)
            return (ActionResult.Ok, null);
        }

        /// <summary>
        /// Resolve a push of <paramref name="frontId"/> one hex along <paramref name="axis"/>, shoved by
        /// <paramref name="pusherId"/> (the original pusher on the first link, or the chain tank behind it on
        /// deeper links). Returns true if <paramref name="frontId"/> ended up displaced. Back-hex outcomes
        /// (combat-system.md §3.6): wall/off-board → pinned (2 dmg to front + 1 recoil to its pusher);
        /// lighter occupant → chain push (recurse), then front follows into the vacated hex; equal/heavier
        /// occupant → both pinned (front takes 2 dmg, nobody moves); free → displace. Cliff/water/ditch/mine/
        /// burning-hex outcomes are DEFERRED (the VS TerrainBoard models none of those types).
        /// </summary>
        private bool PushUnit(int pusherId, int frontId, int axis)
        {
            HexCoord back = HexGrid.Neighbor(_state.Units[frontId].Position, axis);

            // Wall / off-board → pinned: front takes wall damage, its pusher recoils; nobody moves (§3.6 wall row).
            // Impassable ground (deep water, anti-tank ditch) is CONSERVATIVELY folded into the pin case.
            // Canon wants instant-destroy for deep water and stuck-for-2-turns for a ditch (combat-system §3.6),
            // neither of which the spike models — but a pin is far closer to those than letting a tank be
            // shoved into deep water and simply stand there.
            if (!_state.Terrain.IsPassable(back, _state.Units[frontId].Class) || _state.Terrain.BlocksLos(back))
            {
                _combat.ApplyCollisionDamage(_state, frontId, VsConfig.WallPinDamage);
                if (pusherId >= 0 && pusherId != frontId && _state.Units[pusherId].IsAlive)
                    _combat.ApplyCollisionDamage(_state, pusherId, VsConfig.PushRecoilDamage);
                _state.Log.Add($"  PUSH_PIN [{frontId}] wall: -{VsConfig.WallPinDamage}hp; recoil[{pusherId}] -{VsConfig.PushRecoilDamage}");
                return false;
            }

            int occ = AliveUnitAt(back, exceptId: frontId);
            if (occ >= 0)
            {
                // Lighter tank behind → chain push it the same direction, then follow into the vacated hex.
                if (VsConfig.Weight[(int)_state.Units[occ].Class] < VsConfig.Weight[(int)_state.Units[frontId].Class])
                {
                    bool occMoved = PushUnit(frontId, occ, axis); // front is now the pusher of the chain link
                    if (!occMoved)
                    {
                        // The tank behind could not clear (wall / heavier further back) → front stays pinned.
                        // Intermediate tanks take no extra damage (§3.6 chain edge case).
                        _state.Log.Add($"  PUSH_CHAIN_PINNED [{frontId}] behind [{occ}]");
                        return false;
                    }
                    Displace(frontId, back, occupantVacated: true);
                    return true;
                }
                // Equal or heavier occupant → both pinned; only the front tank takes damage (§3.6).
                _combat.ApplyCollisionDamage(_state, frontId, VsConfig.BothPinnedDamage);
                _state.Log.Add($"  PUSH_PIN [{frontId}] vs equal/heavier [{occ}]: -{VsConfig.BothPinnedDamage}hp");
                return false;
            }

            // Free back hex → displace.
            Displace(frontId, back, occupantVacated: false);
            return true;
        }

        /// <summary>
        /// Move <paramref name="unitId"/> into <paramref name="dest"/> as a push displacement: FACING IS
        /// UNCHANGED (a shove is pure translation, Q1), and any Ambush it held is BROKEN (its held shot is
        /// dropped, unfired — Q2). A push inflicts NO AP debuff (2026-07-12 correction — Disoriented removed).
        /// Then the crossing is tested: if the displacement carried an ENEMY across a watching ally-ambusher's
        /// denial line, that ambusher's held reaction fires at the crossing hex (Q5a, reusing
        /// <see cref="ResolveCrossingInterrupt"/> — the single-interrupt model, enemy-only). Order matches
        /// canon: displace → crossing check → reaction.
        /// </summary>
        private void Displace(int unitId, HexCoord dest, bool occupantVacated)
        {
            ref TankState u = ref _state.Units[unitId];
            u.Position    = dest;   // facing UNCHANGED (Q1)
            u.AmbushSet   = false;  // a displaced ambusher loses its held shot (Q2)
            _state.MoveTrail[unitId].Add(dest);
            _state.Log.Add($"  PUSH_MOVE [{unitId}→{dest}] facing={u.Facing} (unchanged){(occupantVacated ? " chain" : "")}");
            // Push-into-overwatch (Q5a): a pushed enemy crossing an ally-ambusher's denial line triggers the
            // held reaction. FindCoveringAmbushers is enemy-only, so only the pusher's side reacts.
            ResolveCrossingInterrupt(unitId);
        }

        /// <summary>
        /// Advance the pusher into the hex its target just vacated (2026-07-12 correction — the pusher takes
        /// the pushed tank's old position). Only called when the target was actually DISPLACED (free/chain) —
        /// a pinned push leaves no vacated hex, so the pusher stays put. FACING IS UNCHANGED (pure translation),
        /// and the advance does NOT count against Max Move (it is a push side-effect, not a voluntary move).
        /// The advance is a movement into a hex, so it is subject to the crossing interrupt exactly like any
        /// mover: advancing into a hex on a watching ENEMY ambusher's denial line draws that reaction.
        /// </summary>
        private void AdvancePusher(int pusherId, HexCoord dest)
        {
            if (!_state.Units[pusherId].IsActive) return; // defensive: killed mid-resolution
            _state.Units[pusherId].Position = dest;       // facing UNCHANGED; Max Move untouched
            _state.MoveTrail[pusherId].Add(dest);
            _state.Log.Add($"  PUSH_ADVANCE [{pusherId}→{dest}] (pusher takes the vacated hex)");
            ResolveCrossingInterrupt(pusherId);
        }

        /// <summary>Id of the first living unit occupying <paramref name="hex"/> (other than
        /// <paramref name="exceptId"/>), or −1. Id == array index in the VS.</summary>
        private int AliveUnitAt(HexCoord hex, int exceptId)
        {
            for (int i = 0; i < _state.Units.Length; i++)
                if (i != exceptId && _state.Units[i].IsAlive && _state.Units[i].Position == hex)
                    return i;
            return -1;
        }

        private (ActionResult, ShotResult?) ExecuteEndTurn(ref TankState actor)
        {
            actor.HasActed = true; // HasActed drives phase progress; ActiveSide/CurrentActiveUnitId read it
            _state.Log.Add($"  END_TURN [{actor.Id}]");
            return (ActionResult.Ok, null);
        }
    }
}
