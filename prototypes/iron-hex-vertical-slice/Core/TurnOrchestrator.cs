// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: Does axis-locked deterministic combat + AI beam search fit the design?
// Date: 2026-06-01

using System;
using System.Collections.Generic;
using IronHex.Foundation;

namespace IronHex.VS.Core
{
    /// <summary>Action types the player / AI can submit.</summary>
    public enum ActionType { Move, Rotate, Shoot, SetAmbush, Extinguish, EndTurn }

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
        InsufficientAp,
        IllegalTarget,    // target not reachable / valid
        InvalidAxis,      // not on a hex axis
        UnitNotActive,    // unit is Disabled or Destroyed
        MoveCapReached,   // unit already moved its Max Move hexes this turn
        OutOfAmmo,        // rack empty — no rounds left to fire (combat-system.md §3.10)
        BattleOver,
    }

    /// <summary>
    /// 5-phase deterministic turn pipeline (ADR-0006).
    /// Phase 1: Initiative recalc.
    /// Phase 2: Player/AI input (tank-by-tank in initiative order).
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

        // ── Phase 1: Initiative ───────────────────────────────────────────────

        public void RunPhase1Initiative()
        {
            var scored = new List<(int score, int id)>();
            foreach (ref var u in _state.Units.AsSpan())
            {
                if (!u.IsActive) continue;
                int score = VsConfig.InitiativeBase[(int)u.Class];
                // Clamp to class cap (no modifiers in VS spike)
                score = Math.Min(score, VsConfig.InitiativeCap[(int)u.Class]);
                u.Initiative = score;
                scored.Add((score, u.Id));
            }
            // Sort descending by initiative, tie-break by class (Light > Medium > Heavy = lower index)
            scored.Sort((a, b) =>
            {
                int c = b.score.CompareTo(a.score);
                if (c != 0) return c;
                // tie-break: lower class index = higher priority (Light = 0 acts first)
                return _state.Units[a.id].Class.CompareTo(_state.Units[b.id].Class);
            });
            _state.InitiativeOrder = new int[scored.Count];
            for (int i = 0; i < scored.Count; i++)
                _state.InitiativeOrder[i] = scored[i].id;
            _state.ActiveTurnIndex = 0;

            // Reset per-round unit flags
            foreach (ref var u in _state.Units.AsSpan())
            {
                u.HasActed          = false;
                u.FreeRotationUsed  = false;
                u.HexesMovedThisTurn = 0;
                // −1 AP if suppressed OR track-damaged (HE side hit); no stacking (both cap at one −1).
                bool apDebuff       = u.Suppressed || u.TrackDamaged;
                u.ApRemaining       = u.MaxAp - (apDebuff ? VsConfig.SuppressionApPenalty : 0);
                u.ApRemaining       = Math.Max(u.ApRemaining, 1); // floor 1
                u.Suppressed        = false; // these debuffs expire at round start (after taking effect)
                u.TrackDamaged      = false;
                u.AmbushBlocked     = false;
            }
        }

        // ── Phase 2: Submit an action for the current active unit ─────────────

        public (ActionResult result, ShotResult? shot) SubmitAction(GameAction action)
        {
            if (IsOver) return (ActionResult.BattleOver, null);

            int activeId = CurrentActiveUnitId();
            if (activeId < 0) return (ActionResult.NotYourTurn, null);
            if (action.ActorId != activeId) return (ActionResult.NotYourTurn, null);

            ref TankState actor = ref _state.Units[activeId];
            if (!actor.IsActive) return (ActionResult.UnitNotActive, null);

            return action.Type switch
            {
                ActionType.Move     => ExecuteMove(ref actor, action.TargetHex),
                ActionType.Rotate   => ExecuteRotate(ref actor, action.FacingAxis),
                ActionType.Shoot    => ExecuteShoot(ref actor, action),
                ActionType.SetAmbush => ExecuteAmbush(ref actor, action.FacingAxis),
                ActionType.Extinguish => ExecuteExtinguish(ref actor),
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
            // Requires both AP and a non-empty rack (combat-system.md §3.10) — no shells, no shot.
            if (u.ApRemaining >= 1 && !u.RackEmpty)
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

            // 2. MOVE — gated by AP AND the hard Max Move per-turn hex cap.
            if (u.ApRemaining >= VsConfig.MoveApCost[(int)u.Class] && u.HexesMovedThisTurn < u.MaxMove)
            {
                for (int axis = 0; axis < 6; axis++)
                {
                    HexCoord dest = HexGrid.Neighbor(u.Position, axis);
                    if (_state.Terrain.IsValid(dest) && !IsOccupied(dest))
                        actions.Add(new GameAction { Type = ActionType.Move, ActorId = unitId, TargetHex = dest });
                }
            }

            // 3. ROTATE — per-60°-step cost; offer each affordable facing.
            for (int axis = 0; axis < 6; axis++)
            {
                if (axis == u.Facing) continue;
                int rotCost = RotationCost(u, RotationSteps(u.Facing, axis));
                if (u.ApRemaining >= rotCost)
                    actions.Add(new GameAction { Type = ActionType.Rotate, ActorId = unitId, FacingAxis = axis });
            }

            // 4. AMBUSH
            if (u.ApRemaining >= 1 && !u.AmbushSet && !u.Suppressed && !u.AmbushBlocked)
            {
                for (int axis = 0; axis < 6; axis++)
                    actions.Add(new GameAction { Type = ActionType.SetAmbush, ActorId = unitId, FacingAxis = axis });
            }

            // 5. EXTINGUISH — only while burning; 1 AP clears the fire (counter-play to HE-rear fire).
            if (u.FireTurns > 0 && u.ApRemaining >= VsConfig.ExtinguishApCost)
                actions.Add(new GameAction { Type = ActionType.Extinguish, ActorId = unitId });

            // 6. END TURN always available
            actions.Add(new GameAction { Type = ActionType.EndTurn, ActorId = unitId });
            return actions;
        }

        // ── Phase 3: Reaction Fire ─────────────────────────────────────────────

        public void RunPhase3ReactionFire()
        {
            // For each ambush-set unit, fire at any enemy that moved into or across the locked axis this round.
            // VS simplification: fire at any active enemy on the ambush axis within range.
            foreach (ref var ambusher in _state.Units.AsSpan())
            {
                if (!ambusher.AmbushSet || !ambusher.IsActive) continue;
                // Find best target on the axis (nearest)
                int bestTargetId = -1;
                int bestDist     = int.MaxValue;
                foreach (ref var candidate in _state.Units.AsSpan())
                {
                    if (candidate.Team == ambusher.Team || !candidate.IsActive) continue;
                    int? axis = HexGrid.AxisBetween(ambusher.Position, candidate.Position);
                    if (axis == ambusher.AmbushAxis)
                    {
                        int d = HexGrid.Distance(ambusher.Position, candidate.Position);
                        if (d <= ambusher.MaxRange && d < bestDist)
                        {
                            bestDist = d; bestTargetId = candidate.Id;
                        }
                    }
                }
                if (bestTargetId >= 0)
                {
                    var shot = _combat.ResolveShot(_state, ambusher.Id, bestTargetId);
                    _state.Log.Add($"  REACTION [{ambusher.Id}→{bestTargetId}]: {shot.Step} dmg={shot.DamageDealt}");
                }
                ambusher.AmbushSet = false;
            }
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
            RunPhase1Initiative();
            return false;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>Returns the Id of the current active unit in Phase 2, or -1 if phase is over.</summary>
        public int CurrentActiveUnitId()
        {
            while (_state.ActiveTurnIndex < _state.InitiativeOrder.Length)
            {
                int id = _state.InitiativeOrder[_state.ActiveTurnIndex];
                ref var u = ref _state.Units[id];
                if (u.IsActive && !u.HasActed) return id;
                _state.ActiveTurnIndex++; // skip disabled/already-acted
            }
            return -1; // all units have acted
        }

        private bool IsOccupied(HexCoord hex)
        {
            foreach (ref var u in _state.Units.AsSpan())
                if (u.IsAlive && u.Position == hex) return true;
            return false;
        }

        private (ActionResult, ShotResult?) ExecuteMove(ref TankState actor, HexCoord dest)
        {
            if (!_state.Terrain.IsValid(dest) || IsOccupied(dest))
                return (ActionResult.IllegalTarget, null);
            if (HexGrid.Distance(actor.Position, dest) != 1)
                return (ActionResult.IllegalTarget, null); // must be adjacent
            // Max Move is a HARD per-turn hex cap, separate from AP (CD blocking condition).
            if (actor.HexesMovedThisTurn >= actor.MaxMove)
                return (ActionResult.MoveCapReached, null);
            int cost = VsConfig.MoveApCost[(int)actor.Class];
            if (actor.ApRemaining < cost) return (ActionResult.InsufficientAp, null);
            // GDD (turn-structure.md): moving 1 hex auto-rotates the hull to face the new
            // hex — strafing is not possible. Set facing to the movement axis.
            int? moveAxis = HexGrid.AxisBetween(actor.Position, dest);
            if (moveAxis.HasValue) actor.Facing = moveAxis.Value;
            actor.Position           = dest;
            actor.ApRemaining       -= cost;
            actor.HexesMovedThisTurn++;
            actor.AmbushSet          = false; // movement cancels ambush
            _state.Log.Add($"  MOVE [{actor.Id}→{dest}] facing={actor.Facing}");
            return (ActionResult.Ok, null);
        }

        private (ActionResult, ShotResult?) ExecuteRotate(ref TankState actor, int newFacing)
        {
            if (newFacing < 0 || newFacing > 5) return (ActionResult.InvalidAxis, null);
            int steps = RotationSteps(actor.Facing, newFacing); // 0..3 (× 60°)
            if (steps == 0) return (ActionResult.IllegalTarget, null); // no-op
            int cost = RotationCost(actor, steps);
            if (actor.ApRemaining < cost) return (ActionResult.InsufficientAp, null);
            actor.Facing       = newFacing;
            actor.ApRemaining -= cost;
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

        /// <summary>AP cost to rotate `steps` × 60°. Light's first step of the turn is free.</summary>
        private static int RotationCost(in TankState actor, int steps)
        {
            int cost = steps * VsConfig.RotateStepApCost;
            if (actor.Class == TankClass.Light && !actor.FreeRotationUsed)
                cost -= VsConfig.RotateStepApCost; // one free step
            return cost < 0 ? 0 : cost;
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
            if (actor.ApRemaining < 1) return (ActionResult.InsufficientAp, null);

            var shot = _combat.ResolveShot(_state, actor.Id, action.TargetId, action.Ammo);
            if (shot.Step == TerminalStep.NotOnAxis) return (ActionResult.InvalidAxis, null);
            if (shot.Step == TerminalStep.OutOfRange) return (ActionResult.IllegalTarget, null);

            actor.ApRemaining--;
            actor.AmbushSet = false;
            string outcome = shot.TargetDestroyed ? " DESTROYED" : shot.TargetDisabled ? " DISABLED" : "";
            _state.Log.Add($"  SHOOT [{actor.Id}→{action.TargetId}] {action.Ammo}: {shot.Step} dmg={shot.DamageDealt}{outcome}");
            return (ActionResult.Ok, shot);
        }

        private (ActionResult, ShotResult?) ExecuteAmbush(ref TankState actor, int axis)
        {
            if (actor.Suppressed || actor.AmbushBlocked) return (ActionResult.IllegalTarget, null);
            if (actor.ApRemaining < 1) return (ActionResult.InsufficientAp, null);
            if (axis < 0 || axis > 5) return (ActionResult.InvalidAxis, null);
            actor.AmbushSet    = true;
            actor.AmbushAxis   = axis;
            actor.ApRemaining -= 1;
            actor.HasActed     = true; // ambush ends the turn
            _state.Log.Add($"  AMBUSH [{actor.Id} axis={axis}]");
            AdvanceToNextUnit();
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
            if (actor.ApRemaining < VsConfig.ExtinguishApCost) return (ActionResult.InsufficientAp, null);
            actor.FireTurns   = 0;
            actor.ApRemaining -= VsConfig.ExtinguishApCost;
            _state.Log.Add($"  EXTINGUISH [{actor.Id}] fire out; AP={actor.ApRemaining}");
            return (ActionResult.Ok, null);
        }

        private (ActionResult, ShotResult?) ExecuteEndTurn(ref TankState actor)
        {
            actor.HasActed = true;
            AdvanceToNextUnit();
            _state.Log.Add($"  END_TURN [{actor.Id}]");
            return (ActionResult.Ok, null);
        }

        private void AdvanceToNextUnit() => _state.ActiveTurnIndex++;
    }
}
