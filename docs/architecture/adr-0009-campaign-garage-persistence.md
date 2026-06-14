# ADR-0009: Campaign & Garage Persistence

## Status
Accepted

## Date
2026-05-30

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core |
| **Knowledge Risk** | LOW — `CampaignDirector` and `GarageManager` are sealed POCO classes in `IronHex.Core` with zero `using Godot;` imports. Persistence reuses ADR-0004's `SaveSerializer` (System.Text.Json source-gen). Post-cutoff engine changes (4.4–4.6) are invisible to these assemblies. |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md` |
| **Post-Cutoff APIs Used** | None in logic. File I/O is delegated to ADR-0004's `ISaveFileAdapter` (`GodotSaveFileAdapter` uses `OS.GetUserDataDir()` + `System.IO.File` for user:// paths — confirmed correct in 4.4–4.6 per ADR-0004). `OS.GetUserDataDir()` unchanged in 4.4–4.6. |
| **Android TFM** | Inherits ADR-0004's requirement: Android export needs the `net9.0-android` TFM (16 KB page support, Google Play Android 15+). `PlayerProfile`/`CampaignState` serialize on the same adapter stack — stories implementing campaign save on Android must use net9 to avoid an export-time TFM mismatch. |
| **Verification Required** | (1) Confirm all files in `src/Core/Campaign/` and `src/Core/Garage/` have no `using Godot;`. (2) Confirm `profile.json` write is atomic (write-temp → rename) and fires the moment an unlock is earned (survives a later Game Over) — test write-then-kill mid-campaign. Note (engine-specialist): `File.Move` rename is atomic on Windows NTFS and Android ext4/f2fs (same volume — `OS.GetUserDataDir()` is always same-filesystem), but .NET does not `fsync` the parent dir, so a hard power-loss during rename may lose the directory-entry change; the `.bak` rotation (ADR-0004) is the backstop. (3) Confirm the supply clamp `clamp(s+δ, 0, cap)` is applied after EVERY transaction (income and cost). (4) Confirm trophy hull-trait + random enemy-upgrade rolls draw from a campaign-scoped `Pcg32`, not System.Random. (5) Register `HashSet<string>` and `List<LossLogEntry>` explicitly in `SaveDataJsonContext` via standalone `[JsonSerializable(...)]` entries (concrete collection types ARE source-gen-safe on .NET 8 / IL2CPP — unlike the interface-typed `IReadOnlyDictionary` limitation in ADR-0005 — but explicit registration avoids a silently-missed nested-type serializer). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (HexCoord for trophy deployment-zone test), ADR-0002 (POCO boundary, `Pcg32`, synchronous logic), ADR-0003 (raises slot-unlock / garage-add events; listens to crew rank-up / death events via `ISimulationEventBus`), ADR-0004 (`SaveSerializer` + `ISaveFileAdapter` — adds `profile.json`, extends `campaign.json`), ADR-0005 (`GameConfig.Garage` costs + external `campaign/difficulty-table.json` / `reward-table.json`), ADR-0006 (consumes `BattleResult` — the registered `battle_result_handoff`), ADR-0008 (sets per-operation personality mix + difficulty on `AiPlanner` before each battle) |
| **Enables** | None — this is the top of the architecture stack (the meta-layer). All nine ADRs together complete the architecture blueprint. |
| **Blocks** | All campaign + garage implementation stories (campaign state machine, inter-battle flow, supply economy, trophy capture, reserve healing, persistent unlockables, save/resume) cannot begin until this ADR is Accepted |
| **Ordering Note** | Requires a small follow-up note on **ADR-0004** to register the third save scope `profile.json` and the extension of `campaign.json` to hold `CampaignState` (operation/battle counter, branch flags, garage roster, supply, inter-battle flow step index). Track as an ADR-0004 amendment before Accepted. **GDD reconciliation flagged**: campaign-operations.md (Op 2 Branch B = +3 supply) vs garage-supply.md (Op 2 Branch B = +8 supply, no 4th tank) disagree — the value lives in `reward-table.json` so this ADR is value-agnostic, but the two GDDs must be reconciled by the game-designer. |

## Context

### Problem Statement

`campaign-operations.md` and `garage-supply.md` define Iron Hex's meta-layer: a 5-operation campaign played as a state machine (CAMPAIGN_START → INTER_BATTLE_FLOW → BATTLE → … → CAMPAIGN_VICTORY / GAME_OVER), a 5-step inter-battle flow with resumable save points and a limited back-step policy, a hard-capped (15) supply economy funding repair / ammo / upgrades / trophy capture / reserve healing, and cross-campaign persistent unlockables (squad presets, modifiers, Veteran difficulty) that survive even a Game Over.

ADR-0006 already registered "IronHex.Core/Feature Garage system (ADR-0009)" as the consumer of `BattleResult`. ADR-0004 defined `campaign.json` + `battle_state.json` save files. But the campaign/garage module structure, the meta state machine, how `BattleResult` is converted into garage/supply mutations, the supply economy's deterministic arithmetic, and **the two distinct persistence scopes** (a resumable per-run campaign save vs. a cross-campaign player profile that must survive Game Over) are undefined.

The central design tension: unlocks earned mid-run must persist independently of the run's outcome — a player who reaches Game Over in Op 3 keeps everything they unlocked. This demands a persistence scope separate from the campaign save.

### Constraints

- **POCO boundary** (ADR-0002): `CampaignDirector` + `GarageManager` in `IronHex.Core` — no `using Godot;`; headlessly testable
- **Synchronous** (ADR-0002 `async_in_simulation` forbidden): all campaign/garage transitions are synchronous
- **Serialization** (ADR-0004 `godot_resource_serialization` forbidden): all persisted state via `SaveSerializer` (System.Text.Json source-gen) + `ISaveFileAdapter`; no Godot `ConfigFile`/`ResourceSaver`/`.tres`
- **Data-driven** (ADR-0005 `hardcoded_gameplay_values` forbidden): difficulty table, reward table, supply cap, all costs from external config
- **Deterministic RNG** (ADR-0002 `system_random_in_simulation` forbidden): trophy hull-trait + random enemy-upgrade rolls use a campaign-scoped `Pcg32`
- **HexCoord** (ADR-0001): the retreat trophy-capture exception (disabled enemy in the player's own deployment zone) is a `HexCoord` set test
- **Battle handoff** (ADR-0006): consumes `BattleResult` via the registered `battle_result_handoff` direct-call contract — never reads mid-battle state

### Requirements

- 5-operation campaign state machine with branch flags (RISK / SAFE / NONE) and per-operation difficulty escalation from the lookup table
- 5-step inter-battle flow with auto-skip conditions, limited back-step, and **resume from the last completed step** after a quit
- Supply economy: hard clamp [0, 15], income only on victory, integer-only costs, repair-after-fire surcharges, reserve healing, trophy capture limited by free garage slots
- Trophy capture honouring the retreat exception (disabled enemy in own deployment zone) — reads the `BattleResult` disabled-unit records (`HexCoord` + trophy eligibility from ADR-0006)
- Two persistence scopes: resumable `CampaignState` and cross-campaign `PlayerProfile` (unlocks, loss log, Veteran availability) written atomically the moment an unlock is earned
- Per-operation AI configuration handoff to `AiPlanner` (ADR-0008)
- Campaign rating computation, Victory/Game Over screen data assembly (data only — rendering is Presentation)

## Decision

Two `sealed` POCO classes in `IronHex.Core`:

- **`CampaignDirector`** — owns the campaign meta state machine, the inter-battle flow, branch resolution, difficulty/reward table lookups, `BattleResult` consumption, AI configuration handoff, rating computation, and unlock granting.
- **`GarageManager`** — owns the supply economy (clamp, income, costs), the garage tank roster, reserve healing, trophy capture, repair-after-fire, and the Slot-2+ safety net.

`CampaignDirector` orchestrates; it delegates all supply/garage arithmetic to `GarageManager` (the campaign system "does not own supply arithmetic" per the GDD). State is persisted as two serializable aggregates via ADR-0004's `SaveSerializer`.

### 1. Two Persistence Scopes

```
user:// (OS.GetUserDataDir())
  profile.json        ← NEW. PlayerProfile — cross-campaign, survives Game Over.
                         Written atomically the MOMENT an unlock is earned.
  campaign.json       ← EXTENDED (ADR-0004). CampaignState — the resumable run.
                         Written at the end of every inter-battle flow step + at "To Battle".
  battle_state.json   ← UNCHANGED (ADR-0004). Active battle snapshot.
  *.bak               ← backup rotation (ADR-0004).
```

```csharp
namespace IronHex.Foundation.Persistence;   // DTOs live in Foundation (ADR-0004 pattern)

// Cross-campaign, persistent. Never reset by Game Over.
public sealed record PlayerProfile(
    int SchemaVersion,
    HashSet<string> UnlockedPresets,      // "Classic","Wedge",...
    HashSet<string> UnlockedModifiers,    // "IronLimit","NoOverkill",...
    bool VeteranUnlocked,
    List<LossLogEntry> LossLog,           // persists across campaigns (graveyard)
    CampaignStats LifetimeStats);

// The resumable current run. Discarded/overwritten on a new campaign.
public sealed record CampaignState(
    int SchemaVersion,
    int OperationIndex,                   // 1–5
    int BattlePosition,                   // 1,2,3
    BranchFlag CurrentBranch,             // Risk | Safe | None
    InterBattleStep FlowStep,             // resume point
    GarageState Garage,                   // roster + supply (owned by GarageManager)
    ulong CampaignRngState0, ulong CampaignRngState1,  // campaign Pcg32 by value
    List<AppliedModifier> ActiveModifiers,
    bool IsVeteranRun);

public enum BranchFlag { Risk, Safe, None }
public enum InterBattleStep { Outcome, Trophies, Selection, Formation, Preparation, InBattle }
```

> **Atomic profile write**: an unlock earned mid-run calls `SaveProfile()` immediately (write-temp → rename), so a later Game Over or crash cannot revoke it. `CampaignState` and `PlayerProfile` are written through the same `ISaveFileAdapter` but are independent documents with independent `SchemaVersion`.
>
> **`ISaveFileAdapter` extension (ADR-0004 amendment)**: ADR-0004's `ISaveFileAdapter` exposes `Write`/`Copy` but no atomic-write primitive. This ADR adds `void AtomicWrite(string relativePath, string json)` to the interface — `GodotSaveFileAdapter` implements it as write-to-temp-then-rename so the atomic contract is encapsulated rather than left to each caller. Track as part of the ADR-0004 amendment (see Ordering Note).

### 2. Campaign State Machine

```csharp
public sealed class CampaignDirector
{
    public CampaignDirector(
        GameConfig config,
        CampaignTables tables,            // difficulty-table.json + reward-table.json (data-driven)
        Pcg32 campaignRng,                // campaign-scoped; distinct from battle/AI streams
        GarageManager garage,
        ISimulationEventBus bus,
        ISaveService saves);              // wraps SaveSerializer + ISaveFileAdapter (ADR-0004)

    public CampaignPhase Phase { get; private set; }

    // Lifecycle
    public void StartCampaign(string presetId, IReadOnlyList<string> modifierIds, bool veteran);
    public void ResumeFrom(CampaignState state);   // re-enter at FlowStep after a quit

    // Inter-battle flow (Step machine)
    public InterBattleStep CurrentStep { get; }
    public bool TryAdvanceStep();                  // auto-skips per GDD conditions
    public bool TryBackStep();                     // limited; blocked past irreversible actions
    public void SelectBranch(BranchFlag flag);     // Step 3; irrevocable
    public BattleSetup CommitToBattle();           // "To Battle" — saves, builds the battle setup

    // Battle handoff (ADR-0006 battle_result_handoff — CONSUMER side)
    public void ApplyBattleResult(in BattleResult result);  // converts outcome → supply/garage/unlocks

    // Campaign end
    public CampaignRating ComputeRating();
    public VictoryScreenData BuildVictoryData();   // data only; Presentation renders
    public GameOverData BuildGameOverData();
}

public enum CampaignPhase
{
    CampaignStart, InterBattleFlow, Battle, BranchPending,
    OperationEnd, CampaignVictory, GameOver
}
```

The five inter-battle steps are an explicit `InterBattleStep` enum; `TryAdvanceStep`/`TryBackStep` enforce the GDD auto-skip and back-step rules. The flow step index is persisted in `CampaignState` so a quit resumes at the last completed step.

### 3. BattleResult Consumption (the handoff)

`ApplyBattleResult` is the consumer end of ADR-0006's `battle_result_handoff`:

```
ApplyBattleResult(BattleResult result):
  1. Record outcome (Victory | Defeat). Retreat/dead-tie already resolved to one of these by ADR-0006.
  2. GarageManager.EvacuateOwnTanks(result)             // own HP=0 tanks return to garage
  3. GarageManager.AwardSupply(ComputeIncome(result))   // victory only; clamp applied
  4. Trophy phase (Step 2): for each result.DisabledUnits where TrophyEligible &&
       (Victory OR (Retreat && Hex ∈ playerDeploymentZone)):  // HexCoord set test (ADR-0001)
         offer capture (bounded by GarageManager.CapturesAvailable) or scrap (+1 supply)
  5. For each destroyed own tank: GarageManager.RecordLoss(...) → LossLog; fire Slot-2+ safety net
  6. If garage empty → Phase = GameOver; else continue flow
  7. Trigger crew rank-up check via bus; read crew wound/death for rating + narrative
```

### 4. Garage / Supply Economy (deterministic, pure)

```csharp
public sealed class GarageManager
{
    public GarageManager(GameConfig config, Pcg32 campaignRng, ISimulationEventBus bus);

    public int Supply { get; private set; }            // always in [0, cap]
    public IReadOnlyList<GarageTank> Tanks { get; }
    public int MaxSlots { get; private set; }           // 3 → 4 → 5 via branch expansion

    public void AwardSupply(int delta);                 // clamp(Supply+delta, 0, cap) — cap from config
    public bool TrySpend(int cost);                     // false + no mutation if cost > Supply
    public RepairQuote QuoteRepair(int tankId);         // hp_missing + fire surcharge + status (pure)
    public bool TryRepair(int tankId);                  // spends; HP→max
    public void ApplyReserveHealing(IReadOnlyList<int> deployedTankIds);  // +N HP per skipped cycle, wound clears
    public CaptureOutcome TryCaptureTrophy(int enemyUnitId, bool scrap);  // bounded by CapturesAvailable
    public int CapturesAvailable => Max(0, MaxSlots - Tanks.Count);
    public void ExpandSlots(int newMax);                // branch reward (Op2/Op3 Path A)
    public void RecordLoss(GarageTank tank, LossCause cause);  // → LossLog; Slot-2+ safety net

    public GarageState CaptureState();
    public void RestoreState(in GarageState state);
}
```

All numeric values (`SUPPLY_CAP`, per-HP repair cost, fire surcharges, slot costs, reserve heal rate, bonus values) come from `GameConfig.Garage` (ADR-0005). The supply clamp is applied after **every** transaction. Income is computed only on victory. The trophy hull-trait roll uses `campaignRng` (`Pcg32`).

### 5. Difficulty / Reward Tables & AI Handoff

`CampaignTables` wraps the two external JSON files (`difficulty-table.json`, `reward-table.json`), loaded via the ADR-0005 config pipeline. Before each battle, `CommitToBattle` resolves `difficulty = tables.Difficulty[op][pos][branch]` and the active personality pool, and calls `AiPlanner.ConfigureUnit(...)` (ADR-0008) for each enemy unit — the one-way config-in handoff (TR-ai-system-011). For Op 5 adaptive difficulty, the surviving squad composition is passed too.

### 6. Persistent Unlockables

Unlock conditions are evaluated at the moment their trigger fires (operation complete, campaign win, rating achieved). On unlock, `CampaignDirector` updates `PlayerProfile` and **immediately** calls `saves.SaveProfile(profile)` — so a Game Over later in the run cannot revoke it. `PlayerProfile` is loaded at app start and is the source of truth for which presets/modifiers/Veteran option appear on the new-campaign screen.

### Architecture Diagram

```
Presentation (IronHex.Presentation — Godot)
  CampaignFlowUI, GarageUI, VictoryScreen ──subscribe──► ISimulationEventBus (ADR-0003)
  drives step navigation via CampaignDirector calls; renders VictoryScreenData/GameOverData
══════════════════ DETERMINISM BOUNDARY ══════════════════════════════════════
  IronHex.Core
  ┌──────────────────────────────────────────────────────────────────────────┐
  │  CampaignDirector (sealed POCO)                                           │
  │   CampaignPhase FSM: Start→InterBattleFlow→Battle→…→Victory/GameOver      │
  │   InterBattleStep flow (auto-skip, limited back-step, resumable)          │
  │   ApplyBattleResult(BattleResult)  ◄── ADR-0006 battle_result_handoff     │
  │   difficulty/reward table lookup → AiPlanner.ConfigureUnit (ADR-0008)     │
  │   rating + VictoryScreenData/GameOverData (data only)                     │
  │   unlock granted → SaveProfile() immediately                             │
  └───────────────┬──────────────────────────────────────────────────────────┘
        delegates │ supply/garage arithmetic
                  ▼
  ┌──────────────────────────────────────────────────────────────────────────┐
  │  GarageManager (sealed POCO)                                              │
  │   supply clamp [0,cap]; income (victory only); integer costs              │
  │   repair (+fire surcharge); reserve healing; trophy capture (bounded);    │
  │   Slot-2+ safety net; loss log; campaignRng for hull-trait roll           │
  └──────────────────────────────────────────────────────────────────────────┘
                  │ CaptureState / RestoreState
                  ▼
  ┌──────────────────────────────────────────────────────────────────────────┐
  │  SaveService (wraps ADR-0004 SaveSerializer + ISaveFileAdapter)          │
  │   profile.json (PlayerProfile, atomic per-unlock) │ campaign.json (run)   │
  └──────────────────────────────────────────────────────────────────────────┘
  IronHex.Foundation: PlayerProfile, CampaignState, GarageState, LossLogEntry,
                      BranchFlag, InterBattleStep, CampaignRating, Pcg32, HexCoord
```

## Alternatives Considered

### Alternative 1: Two POCOs (`CampaignDirector` + `GarageManager`), two save scopes *(chosen)*

- **Description**: Campaign orchestration and garage economy as separate POCOs; `PlayerProfile` (profile.json) separate from `CampaignState` (campaign.json).
- **Pros**: Matches the GDD's explicit ownership split ("campaign does not own supply arithmetic"); unlocks persist atomically across Game Over; each class is independently unit-testable; reuses ADR-0004 serialization unchanged in shape.
- **Cons**: Two save documents to keep version-consistent; `CampaignDirector` must call `GarageManager` for every economy mutation (slight indirection).
- **Rejection Reason**: Not rejected — this is the decision.

### Alternative 2: Single combined save document

- **Description**: One save file holding profile + campaign + battle.
- **Pros**: One file to manage.
- **Cons**: Couples cross-campaign unlocks to the per-run save; a corrupted/overwritten campaign save risks losing persistent unlocks; cannot write unlocks atomically the moment earned.
- **Rejection Reason**: Unlocks must survive Game Over independently of run state — a hard GDD requirement. A combined document makes atomic per-unlock persistence fragile.

### Alternative 3: Single combined Campaign+Garage class

- **Description**: One `CampaignManager` owning both meta flow and supply arithmetic.
- **Pros**: Fewer classes; no inter-class calls.
- **Cons**: Violates the GDD's stated ownership boundary; a single class mixing state-machine flow with economy arithmetic is harder to test and reason about; the supply economy has its own rich rule set (clamp, surcharges, reserve healing) deserving isolation.
- **Rejection Reason**: Conflates two distinct responsibilities the GDDs explicitly separate.

## Consequences

### Positive

- The campaign meta state machine and inter-battle flow are explicit, resumable, and headlessly testable
- Cross-campaign unlocks persist atomically and survive Game Over (profile.json written the moment earned)
- `GarageManager` isolates the supply economy as pure deterministic arithmetic — every clamp, surcharge, and bonus is unit-testable with hand-built config
- The `BattleResult` consumer end is single-sourced (`ApplyBattleResult`) — no scattered post-battle mutations
- All values external (difficulty/reward tables + `GameConfig.Garage`) — balance iteration without recompile

### Negative

- **Requires an ADR-0004 amendment** to register `profile.json` as a third save scope and extend `campaign.json` to hold `CampaignState` (incl. the inter-battle flow step index).
- Two independent save documents must keep their `SchemaVersion` migration paths in sync.
- **GDD reconciliation needed**: Op 2 Branch B supply value disagrees between the two GDDs (3 vs 8). The ADR is value-agnostic (data-driven), but the game-designer must reconcile the GDDs and the `reward-table.json`.

### Risks

- **Profile write not atomic** → a crash mid-write corrupts unlocks. *Mitigation*: write-temp-then-rename via `ISaveFileAdapter` (ADR-0004 backup rotation); verification item (2).
- **Resume mid-flow lands on the wrong step or replays an irreversible action** (double capture, double supply spend). *Mitigation*: persist `InterBattleStep` after each completed step; back-step blocked past irreversible actions; integration test of quit-resume after a confirmed capture.
- **Supply clamp missed on one path** → supply exceeds 15 or goes negative. *Mitigation*: clamp lives only inside `AwardSupply`/`TrySpend`; no other writer to `Supply`; property has a private setter; unit tests on bonus-stacking and insufficient-supply.
- **Campaign RNG shared with battle/AI streams** → trophy roll perturbs combat replay. *Mitigation*: a distinct campaign-scoped `Pcg32`, state stored by value in `CampaignState`.
- **Stray Godot reference in Core**. *Mitigation*: CI grep over `src/Core/Campaign/` + `src/Core/Garage/`.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `campaign-operations.md` | 5-operation campaign state machine with branch flags + per-op difficulty escalation | `CampaignDirector` `CampaignPhase` FSM + `BranchFlag`; difficulty from `difficulty-table.json` lookup |
| `campaign-operations.md` | 5-step inter-battle flow, auto-skip, limited back-step, resume from last step | `InterBattleStep` enum; `TryAdvanceStep`/`TryBackStep`; step index persisted in `CampaignState` |
| `campaign-operations.md` | Branch selection irrevocable; Op 5 no branch | `SelectBranch` locks flag; `BranchFlag.None` for Op 5 |
| `campaign-operations.md` | Rating (Guard/Commander/Survival) computed at campaign end | `ComputeRating` from crew losses + named-tank survival |
| `campaign-operations.md` | Persistent unlockables survive Game Over; written when earned | `PlayerProfile` in profile.json; `SaveProfile()` called atomically on unlock |
| `campaign-operations.md` | Veteran difficulty separate ruleset, unlocked by any campaign completion | `PlayerProfile.VeteranUnlocked`; `IsVeteranRun` flag on `CampaignState` |
| `campaign-operations.md` | Per-op AI personality + difficulty handoff (one-way) | `CommitToBattle` → `AiPlanner.ConfigureUnit` (ADR-0008); never reads AI state back |
| `campaign-operations.md` | Difficulty + reward values external, never hardcoded | `CampaignTables` wraps `difficulty-table.json` / `reward-table.json` |
| `garage-supply.md` | Supply hard-capped [0,15]; clamp after every transaction | `GarageManager.AwardSupply`/`TrySpend`; clamp from `GameConfig.Garage.SupplyCap` |
| `garage-supply.md` | Income only on victory; 5 independent cumulative bonuses | `ComputeIncome(BattleResult)`; bonuses summed then clamped |
| `garage-supply.md` | Integer costs; repair = per-HP + fire surcharge + status | `QuoteRepair`/`TryRepair`; values from `GameConfig.Garage` |
| `garage-supply.md` | Reserve healing +N HP/cycle, wound clear schedule | `ApplyReserveHealing` on tanks not deployed; wound clears via crew bus event |
| `garage-supply.md` | Trophy capture bounded by free slots; retreat exception (own-zone disabled enemy) | `TryCaptureTrophy` bounded by `CapturesAvailable`; retreat exception via `HexCoord` deployment-zone test on `BattleResult.DisabledUnits` |
| `garage-supply.md` | Repair-after-fire: 2+ turn burn destroys Slot 2+ | `QuoteRepair` applies surcharge; `RecordLoss`/repair path strips Slot 2+ and fires safety net |
| `garage-supply.md` | Slot-2+ safety net: next tank gets free Slot 1, once per loss | `RecordLoss` sets a one-shot safety-net flag consumed by the next garage entry |
| `garage-supply.md` | Loss log persists across campaigns; mechanically inert | `PlayerProfile.LossLog` (profile.json), append-only, no gameplay effect |
| `garage-supply.md` | Game Over when garage empty; unlocks preserved | `ApplyBattleResult` → `GameOver` when `Tanks.Count == 0`; profile already saved |

## Performance Implications

- **CPU**: Campaign/garage operations are O(tanks) integer/branch logic, invoked at battle boundaries (not per frame). Negligible against the frame budget.
- **Memory**: `CampaignState` + `PlayerProfile` are small records (a few KB); loss log grows slowly (append-only, a few hundred bytes per entry).
- **Load Time**: Three small JSON reads at app start (profile) + campaign resume; milliseconds via `SaveSerializer`.
- **Network**: Not applicable (single-player, offline-first).

## Migration Plan

No existing code. Greenfield. Implementation order:

1. Amend ADR-0004 to: (a) register `profile.json` (PlayerProfile scope) + the `campaign.json` extension (CampaignState incl. flow step index); (b) add `[JsonSerializable(typeof(PlayerProfile))]`, `[JsonSerializable(typeof(CampaignState))]`, and explicit `[JsonSerializable(typeof(HashSet<string>))]` + `[JsonSerializable(typeof(List<LossLogEntry>))]` entries to `SaveDataJsonContext`; (c) add `void AtomicWrite(string relativePath, string json)` to `ISaveFileAdapter` (write-temp → rename) and implement it in `GodotSaveFileAdapter`.
2. Create `src/Foundation/Persistence/` DTOs: `PlayerProfile`, `CampaignState`, `GarageState`, `LossLogEntry`, `CampaignStats`, enums (`BranchFlag`, `InterBattleStep`, `CampaignPhase`, `CampaignRating`, `LossCause`).
3. Create `src/Foundation/Campaign/CampaignTables` loader (difficulty-table.json + reward-table.json) via the ADR-0005 pipeline.
4. Create `src/Core/Garage/GarageManager.cs` — supply clamp, income, costs, repair, reserve healing, trophy capture, safety net, loss log.
5. Create `src/Core/Campaign/CampaignDirector.cs` — FSM, inter-battle flow, branch resolution, `ApplyBattleResult`, AI handoff, rating, unlock granting, save/resume.
6. Wire `ISimulationEventBus` events (slot-unlock, garage-add) and crew rank-up/death subscriptions.
7. Wire Presentation: campaign flow UI drives `CampaignDirector` step calls; Victory/Game Over screens render `VictoryScreenData`/`GameOverData`.
8. GdUnit4 headless tests: full campaign FSM transitions; auto-skip + back-step rules; resume-from-step after quit (incl. post-capture); supply clamp + bonus stacking + insufficient-supply; repair-after-fire surcharge + Slot-2+ destruction; trophy capture bounds + retreat exception; reserve healing; rating computation (all three tiers + vacuous-truth edge case); profile persistence survives simulated Game Over; save/restore round-trip.

## Validation Criteria

| Test | Expected Result |
|------|----------------|
| Full 5-op campaign, win all, take all branches, no retreat | 14–15 battles; reaches `CampaignVictory` |
| Op 5 Step 3 | Single mission card; `BranchFlag.None` throughout |
| Branch selected then back-step attempted | Back-step blocked; flag unchanged |
| Quit after a confirmed capture, then resume | Resumes at Step 3 with capture preserved; cannot re-capture |
| Supply income with all bonuses from 13 | Clamped to 15; excess discarded |
| `TrySpend(cost > Supply)` | Returns false; Supply unchanged |
| Repair: 8 HP missing, burned 2+ turns | Cost = 8 + 2 surcharge = 10; Slot 2+ destroyed; safety net armed |
| Trophy capture, garage full | Capture unavailable; only scrap (+1 supply) offered |
| Retreat with disabled enemy in own deployment zone | That enemy capturable; all others not |
| Reserve tank skips 2 cycles | +4 HP total (capped at base HP); heavy wound cleared |
| Unlock earned, then Game Over same run | Unlock present in profile.json and in next campaign |
| Rating: 0 crew losses + all named tanks survive | Guard (★★★) |
| Rating: 1 named tank lost | Commander (★★☆) max |
| Campaign-scoped `Pcg32` | Distinct from battle/AI streams; trophy roll reproducible; combat replay unaffected |
| `RestoreState(CaptureState())` for campaign + garage | All fields identical; resume bit-identical |
| `src/Core/Campaign/` + `src/Core/Garage/` have no `using Godot;` | CI grep returns 0 matches |

## Related Decisions

- ADR-0001 — `HexCoord` deployment-zone test for the retreat trophy-capture exception
- ADR-0002 — POCO boundary, `Pcg32` (campaign-scoped stream), synchronous logic
- ADR-0003 — raises slot-unlock / garage-add events; subscribes to crew rank-up / death events
- ADR-0004 — **must be amended** to register `profile.json` + extend `campaign.json`; reuses `SaveSerializer` + `ISaveFileAdapter`
- ADR-0005 — `GameConfig.Garage` costs + external `campaign/difficulty-table.json` / `reward-table.json`
- ADR-0006 — **consumes `BattleResult`** (the registered `battle_result_handoff`); reads disabled-unit records (HexCoord + trophy eligibility)
- ADR-0008 — `CampaignDirector` sets per-operation personality + difficulty on `AiPlanner` (one-way config-in)
- `design/gdd/campaign-operations.md`, `design/gdd/garage-supply.md` — source rules; Op 2 Branch B supply value (3 vs 8) must be reconciled between the two GDDs
