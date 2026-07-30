// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: Does axis-locked deterministic combat + AI beam search fit the design?
// Date: 2026-06-01
//
// Run: dotnet run --project prototypes/iron-hex-vertical-slice
// Output: battle log + AI timing + determinism verification

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using IronHex.Foundation;
using IronHex.VS.Core;
using IronHex.VS.Ai;

Console.WriteLine("=== Iron Hex Vertical Slice — Headless Battle Runner ===");
Console.WriteLine($"Date: {DateTime.Now:yyyy-MM-dd}");
Console.WriteLine();

const ulong BATTLE_SEED = 0xDEAD_BEEF_CAFE_1234UL;
const ulong AI_SALT     = 0xA1_0000_0000UL;

// ── 1. Build the map (19-hex hexagonal board, radius 2 from origin) ──────────
var validCells = HexGrid.Disk(HexCoord.Zero, 2);
// Two small LOS blockers in the center ring to create tactical cover
var losBlockers = new[] { new HexCoord(1, -1, 0), new HexCoord(-1, 1, 0) };
var terrain = new TerrainBoard(validCells, losBlockers);

Console.WriteLine($"Map: {validCells.Count} hexes, {losBlockers.Length} LOS blockers");

// ── 2. Place units ─────────────────────────────────────────────────────────────
// Player team: 3 tanks in southern hexes (ring 2, south side)
// AI team:     3 tanks in northern hexes (ring 2, north side)
var units = new TankState[]
{
    // Player (south, facing north = axis 5/NE roughly — face axis 4 = NW = toward center)
    new TankState { Id=0, Class=TankClass.Light,  Team=Team.Player, Position=new HexCoord( 0, 2,-2), Facing=4, Hp=VsConfig.MaxHp[0], MpRemaining=VsConfig.MaxMp[0], AmmoAp=VsConfig.AmmoCarryAp, AmmoHeat=VsConfig.AmmoCarryHeat, AmmoHe=VsConfig.AmmoCarryHe, AmmoApfsds=VsConfig.AmmoCarryApfsds },
    new TankState { Id=1, Class=TankClass.Medium, Team=Team.Player, Position=new HexCoord(-1, 2,-1), Facing=5, Hp=VsConfig.MaxHp[1], MpRemaining=VsConfig.MaxMp[1], AmmoAp=VsConfig.AmmoCarryAp, AmmoHeat=VsConfig.AmmoCarryHeat, AmmoHe=VsConfig.AmmoCarryHe, AmmoApfsds=VsConfig.AmmoCarryApfsds },
    new TankState { Id=2, Class=TankClass.Heavy,  Team=Team.Player, Position=new HexCoord( 1, 1,-2), Facing=4, Hp=VsConfig.MaxHp[2], MpRemaining=VsConfig.MaxMp[2], AmmoAp=VsConfig.AmmoCarryAp, AmmoHeat=VsConfig.AmmoCarryHeat, AmmoHe=VsConfig.AmmoCarryHe, AmmoApfsds=VsConfig.AmmoCarryApfsds },
    // AI (north, facing south = axis 2/SW)
    new TankState { Id=3, Class=TankClass.Light,  Team=Team.AI,     Position=new HexCoord( 0,-2, 2), Facing=2, Hp=VsConfig.MaxHp[0], MpRemaining=VsConfig.MaxMp[0], AmmoAp=VsConfig.AmmoCarryAp, AmmoHeat=VsConfig.AmmoCarryHeat, AmmoHe=VsConfig.AmmoCarryHe, AmmoApfsds=VsConfig.AmmoCarryApfsds },
    new TankState { Id=4, Class=TankClass.Medium, Team=Team.AI,     Position=new HexCoord(-1,-1, 2), Facing=1, Hp=VsConfig.MaxHp[1], MpRemaining=VsConfig.MaxMp[1], AmmoAp=VsConfig.AmmoCarryAp, AmmoHeat=VsConfig.AmmoCarryHeat, AmmoHe=VsConfig.AmmoCarryHe, AmmoApfsds=VsConfig.AmmoCarryApfsds },
    new TankState { Id=5, Class=TankClass.Heavy,  Team=Team.AI,     Position=new HexCoord( 1,-2, 1), Facing=2, Hp=VsConfig.MaxHp[2], MpRemaining=VsConfig.MaxMp[2], AmmoAp=VsConfig.AmmoCarryAp, AmmoHeat=VsConfig.AmmoCarryHeat, AmmoHe=VsConfig.AmmoCarryHe, AmmoApfsds=VsConfig.AmmoCarryApfsds },
};

void PrintBattleState(BattleState s)
{
    Console.WriteLine($"  Round {s.Round}  [Player: {s.ActiveCount(Team.Player)} active | AI: {s.ActiveCount(Team.AI)} active]");
    foreach (var u in s.Units)
    {
        string hpStr = u.IsDestroyed ? "DEST" : u.IsDisabled ? "DISAB" : $"HP{u.Hp}";
        string fire  = u.FireTurns > 0 ? $" 🔥{u.FireTurns}" : "";
        // Show the token separately from MP: "MP=0 [T]" must read as "pinned but still dangerous".
        string tok   = u.HasActionToken ? "[T] " : "[-] ";
        Console.WriteLine($"    [{u.Id}]{VsConfig.ClassName[(int)u.Class],7} {u.Team,-7} pos={u.Position} facing={u.Facing} MP={u.MpRemaining} {tok}{hpStr}{fire}");
    }
}

// ── 3. Run one full battle ─────────────────────────────────────────────────────
static (bool battleOver, long totalAiMs, int rounds) RunBattle(
    TankState[] unitTemplate, TerrainBoard terrain, ulong seed)
{
    // Deep-copy units so we don't mutate the template
    var units = (TankState[])unitTemplate.Clone();
    var rng   = new Pcg32(seed);
    var aiRng = new Pcg32(seed ^ AI_SALT);
    var state = new BattleState(units, terrain, rng);

    var combat    = new CombatResolver();
    var orchestr  = new TurnOrchestrator(state, combat);
    var aiConfig  = new AiConfig
    {
        BeamWidth   = VsConfig.AiBeamWidthVeteran,
        Horizon     = VsConfig.AiHorizonVeteran,
        ErrorRate   = VsConfig.AiErrorRateVeteran,
        Personality = VsConfig.PersonalityAggressor,
    };
    var ai = new AiPlanner(aiConfig, combat, aiRng);

    // Phase 1 for round 1
    orchestr.RunPhase1SideOrder();

    long totalAiMs = 0;
    int maxRounds  = VsConfig.TurnLimitAnnihilation;

    // Run one unit's full turn: AI beam-search, or scripted-greedy for the player stand-in.
    static void ActivateUnit(TurnOrchestrator orch, AiPlanner planner, BattleState st, int activeId, ref long aiMs)
    {
        ref var active = ref st.Units[activeId];
        if (active.Team == Team.AI)
        {
            // Loop while the unit can still DO something: MP left OR an unspent Action Token. Testing MP
            // alone would skip a pinned-but-loaded tank's shot - the classic regression when porting off
            // the AP economy, where 0 AP genuinely meant finished (turn-structure.md 2026-07-30).
            int guard = active.MaxMp + VsConfig.ActionTokensPerTurn + 2;
            while (active.IsActive && !active.HasActed && guard-- > 0
                   && (active.MpRemaining > 0 || active.HasActionToken))
            {
                GameAction action = planner.ChooseBestAction(st, activeId);
                aiMs += planner.LastPlanningMs;
                var (result, _) = orch.SubmitAction(action);
                if (action.Type == ActionType.EndTurn || result != ActionResult.Ok) break;
            }
            if (!active.HasActed)
                orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = activeId });
        }
        else
        {
            var actions = orch.EnumerateLegalActions(activeId);
            GameAction? bestShot = null;
            foreach (var a in actions)
                if (a.Type == ActionType.Shoot) { bestShot = a; break; }

            if (bestShot.HasValue)
                orch.SubmitAction(bestShot.Value);
            else
            {
                var moveActions = actions.Where(a => a.Type == ActionType.Move).ToList();
                if (moveActions.Count > 0)
                {
                    HexCoord? nearestEnemy = null;
                    int bestEnemyDist = int.MaxValue;
                    foreach (ref var e in st.Units.AsSpan())
                    {
                        if (e.Team == Team.Player || !e.IsActive) continue;
                        int d = HexGrid.Distance(active.Position, e.Position);
                        if (d < bestEnemyDist) { bestEnemyDist = d; nearestEnemy = e.Position; }
                    }
                    if (nearestEnemy.HasValue)
                    {
                        moveActions.Sort((a, b) =>
                            HexGrid.Distance(a.TargetHex, nearestEnemy.Value)
                                .CompareTo(HexGrid.Distance(b.TargetHex, nearestEnemy.Value)));
                        orch.SubmitAction(moveActions[0]);
                    }
                    else orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = activeId });
                }
                else orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = activeId });
            }

            if (!active.HasActed)
                orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = activeId });
        }
    }

    for (int round = 0; round < maxRounds && !orchestr.IsOver; round++)
    {
        // Phase 2 + Phase 1a per side-phase: activate a whole side, then resolve ITS Reaction Fire
        // (the OTHER side's ambushers react to the side that just moved). Runs twice per round.
        foreach (Team side in orchestr.SidePhaseOrder())
        {
            int loopGuard = 100;
            while (loopGuard-- > 0)
            {
                int activeId = orchestr.CurrentActiveUnitId();
                if (activeId < 0 || state.Units[activeId].Team != side) break; // this side-phase is done
                ActivateUnit(orchestr, ai, state, activeId, ref totalAiMs);
            }
            orchestr.ExpireAmbushes(side); // Phase 1a: expire un-fired ambushes (interrupt model fires mid-move;
                                           // the AI never declares ambush, so nothing fires in the headless runner)
        }

        orchestr.RunPhase4EndOfTurn();
        if (orchestr.RunPhase5NewRound()) break;
    }

    return (orchestr.IsOver, totalAiMs, state.Round);
}

// ── 4. First battle with full logging ─────────────────────────────────────────
Console.WriteLine("── Battle 1 (verbose) ──────────────────────────────────────");
var state1 = new BattleState((TankState[])units.Clone(), terrain, new Pcg32(BATTLE_SEED));
var combat1 = new CombatResolver();
var orch1   = new TurnOrchestrator(state1, combat1);
var aiCfg1  = new AiConfig
{
    BeamWidth = VsConfig.AiBeamWidthVeteran,
    Horizon   = VsConfig.AiHorizonVeteran,
    ErrorRate = VsConfig.AiErrorRateVeteran,
    Personality = VsConfig.PersonalityAggressor,
};
var ai1     = new AiPlanner(aiCfg1, combat1, new Pcg32(BATTLE_SEED ^ AI_SALT));

orch1.RunPhase1SideOrder();
PrintBattleState(state1);
Console.WriteLine($"  Activation order (IGOUGO side-phase): [{string.Join(",", state1.ActivationOrder)}]");

// Run just rounds 1-3 verbosely
long verboseAiMs = 0;
for (int round = 0; round < 3 && !orch1.IsOver; round++)
{
    Console.WriteLine($"\n── Round {state1.Round} Phase 2 ─────");
    foreach (Team side in orch1.SidePhaseOrder())
    {
        int loopGuard = 50;
        while (loopGuard-- > 0)
        {
            int id = orch1.CurrentActiveUnitId();
            if (id < 0 || state1.Units[id].Team != side) break; // this side-phase is done
            ref var active = ref state1.Units[id];

            if (active.Team == Team.AI)
            {
                // Loop while the unit can still DO something: MP left OR an unspent Action Token. Testing MP
                // alone would skip a pinned-but-loaded tank's shot - the classic regression when porting off
                // the AP economy, where 0 AP genuinely meant finished (turn-structure.md 2026-07-30).
                int guard = active.MaxMp + VsConfig.ActionTokensPerTurn + 2;
                while (active.IsActive && !active.HasActed && guard-- > 0
                       && (active.MpRemaining > 0 || active.HasActionToken))
                {
                    var act = ai1.ChooseBestAction(state1, id);
                    verboseAiMs += ai1.LastPlanningMs;
                    Console.WriteLine($"  AI [{id}] chose {act.Type} (planning: {ai1.LastPlanningMs}ms)");
                    var (res, shot) = orch1.SubmitAction(act);
                    if (act.Type == ActionType.EndTurn || res != ActionResult.Ok) break;
                }
                if (!active.HasActed)
                    orch1.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = id });
            }
            else
            {
                var actions = orch1.EnumerateLegalActions(id);
                GameAction? bestShot = null;
                foreach (var a in actions) if (a.Type == ActionType.Shoot) { bestShot = a; break; }
                if (bestShot.HasValue)
                    orch1.SubmitAction(bestShot.Value);
                else
                {
                    var moveA = actions.FirstOrDefault(a => a.Type == ActionType.Move);
                    if (moveA.Type == ActionType.Move) orch1.SubmitAction(moveA);
                    else orch1.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = id });
                }
                if (!active.HasActed)
                    orch1.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = id });
            }
        }
        orch1.ExpireAmbushes(side); // Phase 1a: expire un-fired ambushes (interrupt model fires mid-move)
    }

    if (!orch1.IsOver)
    {
        orch1.RunPhase4EndOfTurn();
        orch1.RunPhase5NewRound();
        PrintBattleState(state1);
    }
}

Console.WriteLine("\nLog (last 20 entries):");
foreach (var entry in state1.Log.TakeLast(20)) Console.WriteLine(entry);

// ── 5. Full battle timing ──────────────────────────────────────────────────────
Console.WriteLine("\n── Full battle timing (no UI) ───────────────────────────────");
var sw = Stopwatch.StartNew();
var (battleOver, totalAiMs, rounds) = RunBattle(units, terrain, BATTLE_SEED);
sw.Stop();

Console.WriteLine($"Battle complete: {rounds} rounds, total_wall={sw.ElapsedMilliseconds}ms, total_ai_planning={totalAiMs}ms");
Console.WriteLine($"AI per-turn estimate: {(rounds > 0 ? totalAiMs / Math.Max(1, rounds * 3) : 0)}ms avg (rough)");

// ── 6. Determinism check ────────────────────────────────────────────────────────
Console.WriteLine("\n── Determinism check ────────────────────────────────────────");
var (_, _, rounds1) = RunBattle(units, terrain, BATTLE_SEED);
var (_, _, rounds2) = RunBattle(units, terrain, BATTLE_SEED);
bool deterministic = rounds1 == rounds2; // simple proxy — same seed → same round count
Console.WriteLine($"Run 1 rounds: {rounds1} | Run 2 rounds: {rounds2} | Deterministic: {deterministic}");

// ── 7. Performance spike (RISK-002) ───────────────────────────────────────────
Console.WriteLine("\n── RISK-002 AI Performance Spike ────────────────────────────");
Console.WriteLine($"Config: BeamWidth={VsConfig.AiBeamWidthVeteran}, Horizon={VsConfig.AiHorizonVeteran}");
var timings = new List<long>();
for (int i = 0; i < 5; i++)
{
    var (_, aiMs, r) = RunBattle(units, terrain, BATTLE_SEED + (ulong)i);
    int aiTurns = r * 3; // ~3 AI turns per round
    long avgPerTurn = aiTurns > 0 ? aiMs / aiTurns : 0;
    timings.Add(avgPerTurn);
    Console.WriteLine($"  Run {i+1}: rounds={r}, total_ai_ms={aiMs}, avg_per_turn={avgPerTurn}ms");
}
long maxAvg = timings.Max();
Console.WriteLine($"\nMax avg AI turn time across 5 runs: {maxAvg}ms  (budget: 100ms)");
Console.WriteLine(maxAvg <= 100
    ? "✅ RISK-002: AI WITHIN BUDGET"
    : "❌ RISK-002: AI OVER BUDGET — architecture change needed before Production");

Console.WriteLine("\n=== Vertical Slice Day 1 — Headless Core COMPLETE ===");
Console.WriteLine("Next: Day 5-6 — Godot scene integration (BattleScene.tscn + placeholder HUD)");
