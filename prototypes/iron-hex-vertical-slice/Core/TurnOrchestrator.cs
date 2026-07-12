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
        ShotCapReached,   // unit already fired its MaxShotsPerTurn this activation (RF is a separate budget)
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
                u.ShotsFiredThisTurn = 0; // per-activation shot cap resets each round (RF counted separately)
                // −1 AP if suppressed OR track-damaged (HE side hit); no stacking (both cap at one −1).
                bool apDebuff       = u.Suppressed || u.TrackDamaged;
                u.ApRemaining       = u.MaxAp - (apDebuff ? VsConfig.SuppressionApPenalty : 0);
                u.ApRemaining       = Math.Max(u.ApRemaining, 1); // floor 1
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
            // Requires AP, a non-empty rack (combat-system.md §3.10), AND the per-activation shot cap not yet
            // reached — a tank fires at most MaxShotsPerTurn in its own turn (Reaction Fire is separate).
            if (u.ApRemaining >= 1 && !u.RackEmpty && u.ShotsFiredThisTurn < VsConfig.MaxShotsPerTurn)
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

            // 4. AMBUSH — holds this turn's shot as a reaction, so it needs an unspent shot AND a shell
            //    (R2). Free to declare (0 AP); the cost is the deferred shot.
            if (!u.AmbushSet && !u.Suppressed && !u.AmbushBlocked
                && u.ShotsFiredThisTurn < VsConfig.MaxShotsPerTurn && !u.RackEmpty)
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

        // ── Phase 1a: End-of-side-phase Reaction Fire (twice per round) ────────

        /// <summary>The round's two side-phases in resolution order: the first_mover side, then the other.
        /// The runner activates a side fully, then calls <see cref="ResolveReactionFire"/> for it.</summary>
        public Team[] SidePhaseOrder()
            => VsConfig.PlayerFirst ? new[] { Team.Player, Team.AI } : new[] { Team.AI, Team.Player };

        /// <summary>
        /// Reaction Fire for ONE side-phase boundary (turn-structure.md §Phase 1a). Call immediately after
        /// the side-phase of <paramref name="sideThatJustMoved"/> concludes: the OTHER (resolving) side's
        /// Ambush-state tanks (rule 8) evaluate their trigger against that side's movement this phase and
        /// fire if an enemy ENTERED their locked fire axis (rule 9 / trigger table — tested via MoveTrail,
        /// so a tank that never moved cannot trigger). Ambushers resolve Light→Medium→Heavy, then ascending
        /// Id — the VS deployment_index stand-in (rule 10); each shot uses normal combat resolution
        /// (rule 11) and mutates state before the next ambusher fires. After resolving, the resolving
        /// side's ambushers return to Idle whether or not they fired (rule 13). The runner calls this TWICE
        /// per round — once per side-phase; Reaction Fire is no longer a single end-of-round pass.
        ///
        /// Round-1 note: after the first-mover side moves, the resolving side has not acted yet, so it has
        /// no ambushers — that first pass fires nothing (turn-structure.md AC). The reciprocal second pass
        /// CAN fire in the VS demo (its 19-hex board ignores the canon min_deployment_separation guarantee
        /// that keeps Round 1 shot-free); that guarantee is a battle-setup rule, not enforced by the VS.
        /// </summary>
        public void ResolveReactionFire(Team sideThatJustMoved)
        {
            Team resolvingSide = sideThatJustMoved == Team.Player ? Team.AI : Team.Player;

            // Ambushers of the resolving side, ordered Light→Medium→Heavy then ascending Id (rule 10).
            var ambushers = new List<int>();
            foreach (ref var u in _state.Units.AsSpan())
                if (u.Team == resolvingSide && u.AmbushSet && u.IsActive) ambushers.Add(u.Id);
            ambushers.Sort((a, b) =>
            {
                int ca = (int)_state.Units[a].Class, cb = (int)_state.Units[b].Class;
                return ca != cb ? ca.CompareTo(cb) : a.CompareTo(b); // class, then deployment_index (Id)
            });

            foreach (int ambusherId in ambushers)
            {
                if (!_state.Units[ambusherId].IsActive) continue; // guard against a prior shot's side effects
                var (targetId, crossHex, crossFacing) = FindReactionCrossing(ambusherId, sideThatJustMoved);
                if (targetId >= 0)
                {
                    // Fire at the CROSSING hex with the facing the target had while driving through it, so the
                    // struck face is the real geometry of the crossing (perpendicular crossing → side hit).
                    // Temporarily relocate the target for the geometry calc; its HP/status/ammo changes persist,
                    // its position is restored (it already finished moving this phase — the board is static).
                    AmmoType ammo = _state.Units[ambusherId].AmbushAmmo;
                    ref var tgt = ref _state.Units[targetId];
                    HexCoord savedPos = tgt.Position; int savedFacing = tgt.Facing;
                    tgt.Position = crossHex; tgt.Facing = crossFacing;
                    var shot = _combat.ResolveShot(_state, ambusherId, targetId, ammo);
                    tgt.Position = savedPos; tgt.Facing = savedFacing;
                    _state.Log.Add($"  REACTION [{ambusherId}→{targetId}] {ammo} @cross{crossHex}: {shot.Step} dmg={shot.DamageDealt}");
                }
            }

            // Rule 13: every Ambush-state tank on the RESOLVING side returns to Idle, fired or not.
            foreach (ref var u in _state.Units.AsSpan())
                if (u.Team == resolvingSide) u.AmbushSet = false;
        }

        /// <summary>
        /// INTERRUPT model (used by the interactive scene): ambushers whose locked axis passes through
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

        /// <summary>Expire the resolving side's UN-fired ambushes at a side-phase boundary (rule 13, one-round
        /// commitment). In the interrupt model the ambushes that triggered already cleared themselves on
        /// firing; this drops the ones the enemy never crossed. Same side semantics as
        /// <see cref="ResolveReactionFire"/>: resolvingSide is the one OPPOSITE <paramref name="sideThatJustMoved"/>.</summary>
        public void ExpireAmbushes(Team sideThatJustMoved)
        {
            Team resolvingSide = sideThatJustMoved == Team.Player ? Team.AI : Team.Player;
            foreach (ref var u in _state.Units.AsSpan())
                if (u.Team == resolvingSide) u.AmbushSet = false;
        }

        /// <summary>
        /// Finds the Reaction Fire target for an ambusher and the exact hex/facing to resolve the shot at:
        /// the nearest enemy of <paramref name="movingSide"/> that CROSSED the ambusher's locked axis during
        /// the phase just concluded. "Crossed" = its MoveTrail has a moved-into hex (index ≥ 1) that lies on
        /// the axis, within range, LOS-clear — the first such hex is where the reaction fires (turn-structure
        /// crossing rule: driving through the kill zone no longer escapes; the enemy need not END on the axis).
        /// The facing returned is the direction the target drove INTO that hex, so the struck face is the true
        /// geometry of the crossing (perpendicular crossing → flank exposed). Enemy-only: allies crossing the
        /// axis never trigger and are never hit (automatic fire must not friendly-fire).
        /// Returns (-1, default, 0) when no enemy crossed within a valid shot.
        /// </summary>
        private (int targetId, HexCoord crossHex, int crossFacing) FindReactionCrossing(int ambusherId, Team movingSide)
        {
            HexCoord origin = _state.Units[ambusherId].Position;
            int axis        = _state.Units[ambusherId].AmbushAxis;
            int range       = _state.Units[ambusherId].MaxRange;

            int bestId = -1, bestDist = int.MaxValue;
            HexCoord bestHex = default;
            int bestFacing = 0;
            foreach (ref var cand in _state.Units.AsSpan())
            {
                if (cand.Team != movingSide || !cand.IsActive) continue;
                var trail = _state.MoveTrail[cand.Id];
                // Entries [1..] are hexes moved INTO this phase (entry [0] is the start position — a tank that
                // never moved has only [0] and cannot cross). Take the FIRST on-axis, in-range, LOS-clear hex.
                for (int i = 1; i < trail.Count; i++)
                {
                    HexCoord hex = trail[i];
                    if (HexGrid.AxisBetween(origin, hex) != axis) continue;
                    int d = HexGrid.Distance(origin, hex);
                    if (d < 1 || d > range) continue;
                    if (!_state.Terrain.HasLos(origin, hex)) continue;
                    int crossFacing = HexGrid.AxisBetween(trail[i - 1], hex) ?? cand.Facing; // drove in along this dir
                    if (d < bestDist) { bestDist = d; bestId = cand.Id; bestHex = hex; bestFacing = crossFacing; }
                    break; // first valid crossing for this candidate
                }
            }
            return (bestId, bestHex, bestFacing);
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
            _state.MoveTrail[actor.Id].Add(dest); // record entry for Reaction Fire trigger (§Phase 1a)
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
            // Per-activation shot cap (turn-structure.md): a tank fires at most MaxShotsPerTurn in its own
            // turn even with AP to spare. Checked BEFORE resolving so an over-cap shot is side-effect-free.
            // Reaction Fire (Phase 1a) resolves through CombatResolver directly and never touches this counter.
            if (actor.ShotsFiredThisTurn >= VsConfig.MaxShotsPerTurn) return (ActionResult.ShotCapReached, null);

            var shot = _combat.ResolveShot(_state, actor.Id, action.TargetId, action.Ammo);
            if (shot.Step == TerminalStep.NotOnAxis) return (ActionResult.InvalidAxis, null);
            if (shot.Step == TerminalStep.OutOfRange) return (ActionResult.IllegalTarget, null);

            actor.ApRemaining--;
            actor.ShotsFiredThisTurn++; // count only an actually-fired shot (on-axis, in-range)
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
            // R2: Ambush holds the tank's shot, so it needs an unspent shot to hold (VS has no Autoloader, so
            // the effective cap is the flat base). Firing already this turn → nothing left to reserve.
            if (actor.ShotsFiredThisTurn >= VsConfig.MaxShotsPerTurn) return (ActionResult.ShotCapReached, null);
            if (!actor.HasAmmo(ammo)) return (ActionResult.OutOfAmmo, null); // no shell of the type to lock
            actor.AmbushSet    = true;
            actor.AmbushAxis   = axis;
            actor.AmbushAmmo   = ammo;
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
            if (actor.ApRemaining < VsConfig.ExtinguishApCost) return (ActionResult.InsufficientAp, null);
            actor.FireTurns   = 0;
            actor.ApRemaining -= VsConfig.ExtinguishApCost;
            _state.Log.Add($"  EXTINGUISH [{actor.Id}] fire out; AP={actor.ApRemaining}");
            return (ActionResult.Ok, null);
        }

        private (ActionResult, ShotResult?) ExecuteEndTurn(ref TankState actor)
        {
            actor.HasActed = true; // HasActed drives phase progress; ActiveSide/CurrentActiveUnitId read it
            _state.Log.Add($"  END_TURN [{actor.Id}]");
            return (ActionResult.Ok, null);
        }
    }
}
