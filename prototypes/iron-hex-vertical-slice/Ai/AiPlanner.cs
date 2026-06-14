// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: Does axis-locked deterministic combat + AI beam search fit the design?
// Date: 2026-06-01
// *** THIS IS THE CRITICAL RISK-002 SPIKE ***
// Measures DeepClone × beam × horizon × 8 units ≤ 100 ms.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using IronHex.Foundation;

namespace IronHex.VS.Ai
{
    using Core;

    /// <summary>
    /// AI difficulty configuration (replaces GameConfig.Ai for the VS).
    /// In production, all values load from game-config.json (ADR-0005/ADR-0008).
    /// </summary>
    public sealed class AiConfig
    {
        public int   BeamWidth    { get; init; } = VsConfig.AiBeamWidthVeteran;
        public int   Horizon      { get; init; } = VsConfig.AiHorizonVeteran;
        public float ErrorRate    { get; init; } = VsConfig.AiErrorRateVeteran;
        public float[] Personality { get; init; } = VsConfig.PersonalityBalanced;
        // [0]=AttackWeight, [1]=DefenseWeight, [2]=RetreatWeight
    }

    /// <summary>
    /// Three-layer AI: Personality → Utility scoring → Goal FSM (ADR-0008).
    /// Uses beam search with forward state projection for multi-turn planning.
    ///
    /// Performance spike target: ≤100 ms for 8 units × 3-turn horizon on target hardware.
    /// </summary>
    public sealed class AiPlanner
    {
        private readonly AiConfig       _config;
        private readonly CombatResolver _combat;
        private readonly Pcg32          _aiRng; // SEPARATE stream from battle RNG (ADR-0008)

        /// <summary>Elapsed time of the last call to <see cref="ChooseBestAction"/>, for profiling.</summary>
        public long LastPlanningMs { get; private set; }

        public AiPlanner(AiConfig config, CombatResolver combat, Pcg32 aiRng)
        {
            _config = config  ?? throw new ArgumentNullException(nameof(config));
            _combat = combat  ?? throw new ArgumentNullException(nameof(combat));
            _aiRng  = aiRng   ?? throw new ArgumentNullException(nameof(aiRng));
        }

        /// <summary>
        /// Selects the best action for <paramref name="unitId"/> using beam search.
        /// Returns EndTurn if no improving action found.
        /// Mutates NO state — returns the chosen action only; caller applies it.
        /// </summary>
        public GameAction ChooseBestAction(BattleState state, int unitId)
        {
            var sw = Stopwatch.StartNew();

            var orchestrator = new TurnOrchestrator(state, _combat);
            var legalActions = orchestrator.EnumerateLegalActions(unitId);

            if (legalActions.Count == 0)
            {
                sw.Stop(); LastPlanningMs = sw.ElapsedMilliseconds;
                return new GameAction { Type = ActionType.EndTurn, ActorId = unitId };
            }

            // Score each action at depth=1 (fast path — most actions at depth 1 anyway)
            var scored = new List<(float score, GameAction action)>(legalActions.Count);
            foreach (var action in legalActions)
            {
                float s = ScoreActionDepth(state, action, _config.Horizon);
                scored.Add((s, action));
            }

            // Sort descending; take top BeamWidth candidates
            scored.Sort((a, b) => b.score.CompareTo(a.score));
            int beamTop = Math.Min(_config.BeamWidth, scored.Count);

            // Error rate: Recruit AI occasionally picks sub-optimal action
            int chosenIdx = 0;
            if (_config.ErrorRate > 0f && _aiRng.NextUInt(100U) < (uint)(_config.ErrorRate * 100f))
            {
                // Pick a random non-optimal action from the beam
                chosenIdx = (int)_aiRng.NextUInt((uint)beamTop);
            }

            sw.Stop();
            LastPlanningMs = sw.ElapsedMilliseconds;
            return scored[chosenIdx].action;
        }

        // ── Beam search: score an action at given horizon depth ───────────────

        private float ScoreActionDepth(BattleState state, GameAction action, int depthRemaining)
        {
            // Apply action to a cloned state (ADR-0008: use cloned sandbox, not real state)
            BattleState clone = state.DeepClone();
            var cloneOrchestrator = new TurnOrchestrator(clone, _combat);

            var (result, _) = cloneOrchestrator.SubmitAction(action);
            if (result == ActionResult.BattleOver) return float.MaxValue; // battle-ending action

            // Immediate utility of this state
            float utility = EvaluateState(clone, action.ActorId);

            // Recurse for multi-turn horizon (beam: take best child)
            if (depthRemaining > 1 && result == ActionResult.Ok)
            {
                int nextUnit = cloneOrchestrator.CurrentActiveUnitId();
                if (nextUnit >= 0 && clone.Units[nextUnit].Team == Team.AI)
                {
                    var nextActions = cloneOrchestrator.EnumerateLegalActions(nextUnit);
                    float bestChild = float.MinValue;
                    int   evaluated = 0;
                    foreach (var childAction in nextActions)
                    {
                        if (evaluated++ >= _config.BeamWidth) break; // limit width per level
                        float childScore = ScoreActionDepth(clone, childAction, depthRemaining - 1);
                        if (childScore > bestChild) bestChild = childScore;
                    }
                    if (bestChild > float.MinValue)
                        utility = utility * 0.5f + bestChild * 0.5f; // blend immediate + future
                }
            }

            return utility;
        }

        // ── Utility evaluation ────────────────────────────────────────────────

        private float EvaluateState(BattleState state, int perspectiveUnitId)
        {
            ref TankState self = ref state.Units[perspectiveUnitId];
            float attackScore  = 0f;
            float defenseScore = 0f;
            float retreatScore = 0f;

            // Attack score: potential damage to enemies reachable from current position
            foreach (ref var enemy in state.Units.AsSpan())
            {
                if (enemy.Team == self.Team || !enemy.IsActive) continue;
                var pred = _combat.PredictShot(self, enemy, state.Terrain, state.Units);
                if (pred.Step == TerminalStep.Penetrated || pred.Step == TerminalStep.PenetratedCrit)
                {
                    float dmgFraction = (float)pred.DamageDealt / Math.Max(1, enemy.MaxHp);
                    attackScore += dmgFraction;
                }
                else if (pred.Step == TerminalStep.Ricocheted)
                {
                    // Reward being in fire range even if bounced — positioning value
                    attackScore += 0.1f;
                }
            }

            // Defense score: penalty for being on an axis where an enemy can shoot us
            foreach (ref var enemy in state.Units.AsSpan())
            {
                if (enemy.Team == self.Team || !enemy.IsActive) continue;
                var pred = _combat.PredictShot(enemy, self, state.Terrain, state.Units);
                if (pred.Step == TerminalStep.Penetrated || pred.Step == TerminalStep.PenetratedCrit)
                    defenseScore -= (float)pred.DamageDealt / Math.Max(1, self.MaxHp);
            }

            // Retreat score: reward moving away from low HP
            if (self.IsActive)
            {
                float hpFraction = (float)self.Hp / self.MaxHp;
                retreatScore = hpFraction < 0.4f ? (1f - hpFraction) * 0.5f : 0f;
            }

            float[] w = _config.Personality;
            return w[0] * attackScore + w[1] * defenseScore + w[2] * retreatScore;
        }
    }
}
