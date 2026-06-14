# ADR-0004: Save/Load Serialization

## Status
Accepted

## Date
2026-05-30

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core |
| **Knowledge Risk** | LOW (serialization logic) / MEDIUM (file I/O path for mobile platforms) |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md` |
| **Post-Cutoff APIs Used** | None — `System.Text.Json` source generation is .NET 8 inbox; `OS.GetUserDataDir()` unchanged in 4.4–4.6 |
| **Verification Required** | (1) **TFM RESOLVED 2026-05-31 — single `net9.0` project-wide** (`net9.0-android` for Presentation's Android export). `.NET 9` is mandatory for Google Play / Android 15+ (16 KB page size, Godot 4.5 requirement); no `net8.0`-exclusive API is in use, so all three assemblies (Foundation/Core/Presentation) target `net9.0` — see §Engine Compatibility decision note. This closes the carried net8/net9 BLOCKING item; ADR-0001 §Verification and ADR-0002 §Migration are amended to `net9.0`. (2) Verify `System.IO.File.WriteAllText` works at `OS.GetUserDataDir()` path on iOS and Android test devices. (3) Confirm `[JsonSerializable]` source generation produces correct output for `HexCoord` (readonly record struct) in a class library project. (4) Add `<JsonSerializerIsReflectionEnabledByDefault>false</JsonSerializerIsReflectionEnabledByDefault>` to `IronHex.Foundation.csproj` to catch accidental reflection-path serialization at build time. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (HexCoord in save DTOs), ADR-0002 (BattleState is a POCO, Pcg32 state must be saved) |
| **Enables** | ADR-0009 (Campaign & Garage persistence — registers profile.json, extends campaign.json, adds AtomicWrite), feature stories for save/load screens |
| **Blocks** | Campaign save/load stories, mid-battle quicksave stories — cannot be implemented until this ADR is Accepted |
| **Ordering Note** | ADR-0005 (Data Config) is independent and can proceed in parallel. |

## Context

### Problem Statement
Iron Hex must persist three types of state:

1. **Campaign state**: Tank fleet condition, crew ranks, installed upgrades, supply points, and mission progress. This survives the process exit and must load correctly on the next session.
2. **Battle state**: The full in-progress `BattleState` (positions, HP, AP, terrain, Pcg32 RNG state, turn number). This enables mid-battle suspend/resume on mobile and deterministic replay for debugging.
3. **Player profile (cross-campaign)**: Persistent unlockables (squad presets, modifiers, Veteran availability), the persistent loss-log graveyard, and lifetime stats. This scope must survive a **Game Over** — unlocks earned mid-run are never revoked by losing the run. Written **atomically** the moment an unlock is earned. (Defined in ADR-0009; this ADR registers the scope.)

Without a defined serialization strategy, each system will invent its own persistence approach — mixing Godot `ConfigFile`, `Resource` serialization, and raw binary — making migration, testing, and mobile compatibility fragile.

The POCO determinism boundary (ADR-0002) constrains the solution: `BattleState` and all game-world types contain no `Godot.*` imports, so serialization must use a pure C# library. Godot's `ResourceSaver`/`ConfigFile` are forbidden for simulation state.

### Constraints
- **POCO boundary** (ADR-0002): Serialization logic must be in `IronHex.Foundation` or `IronHex.Core` — no `Godot.*` imports
- **File I/O in Presentation**: `OS.GetUserDataDir()` is a Godot API — must stay in `IronHex.Presentation`; Foundation cannot call it
- **AOT / IL2CPP safety**: Mobile exports use IL2CPP; reflection-based serialization fails at runtime; source generation required
- **Cross-platform paths**: Save files must land in the correct writable directory on each platform (Windows `%APPDATA%`, macOS `~/Library/Application Support`, iOS sandboxed, Android internal)
- **Versioning**: Save format will evolve with game updates; old saves must load (migration) or fail gracefully (incompatible warning)
- **Android .NET 9**: Google Play requires 16KB page support for Android 15+ — mandates `.NET 9`. Affects `TargetFramework` in all `.csproj` files.

### Requirements
- Campaign save must preserve: fleet HP/upgrades, crew rank/injury, supply points, mission index
- Battle quicksave must preserve: complete `BattleState` including `Pcg32` RNG state for deterministic resume
- Save must complete in < 100 ms on a mobile device
- Load must detect corrupt files gracefully (log + fallback to new game, not crash)
- Save format must carry a version field and support forward migration
- All save/load logic must be unit-testable without Godot (Foundation/Core layer)

## Decision

### 1. Serialization Library: System.Text.Json with Source Generation

`System.Text.Json` (inbox in .NET 8+) with `[JsonSerializable]` source generation. Reasons:
- Zero external NuGet dependency
- AOT-safe under IL2CPP (source generation replaces reflection)
- Fully supports `sealed record`, `readonly record struct` (including `HexCoord`) without custom converters
- JSON output is human-readable — save files are debuggable in any text editor
- Source generation enforces compile-time JSON contract discovery (catches missing types at build)

### 2. Layer Separation

| Responsibility | Layer | Assembly |
|---|---|---|
| DTO types (`CampaignSaveData`, etc.) | Foundation | `IronHex.Foundation` |
| Source generation context | Foundation | `IronHex.Foundation` |
| `SaveSerializer` (obj → JSON → obj) | Foundation | `IronHex.Foundation` |
| `SaveMigrator` (version upgrade) | Foundation | `IronHex.Foundation` |
| `ISaveFileAdapter` interface | Foundation | `IronHex.Foundation` |
| `GodotSaveFileAdapter` (actual file I/O) | Presentation | `IronHex.Presentation` |
| Save/load orchestration (when to save/load) | Presentation | `IronHex.Presentation` |

### 3. Save File Locations

All paths relative to `OS.GetUserDataDir()` (resolved in Presentation layer):

```
{userDataDir}/
  saves/
    profile.json        — cross-campaign PlayerProfile; atomic write; survives Game Over (ADR-0009)
    campaign.json       — campaign state; carries CampaignState run aggregate (ADR-0009); overwritten on each save
    battle_state.json   — mid-battle quicksave (overwritten on each save)
  backups/
    profile.json.bak    — previous good profile (rotated before each atomic write)
    campaign.json.bak   — previous good save (rotated before each write)
  replays/
    battle_{id}.json    — optional replay log (future feature; architecture planned)
```

### 4. Save Data Types (DTOs)

All types are in `IronHex.Foundation.Persistence`. All use `sealed record` or `sealed record struct` — no inheritance hierarchy.

```csharp
// src/Foundation/Persistence/SaveDtos.cs
namespace IronHex.Foundation.Persistence;

// ── Campaign ─────────────────────────────────────────────────────────
public sealed record CampaignSaveData(
    int SaveVersion,            // current: 1
    string CampaignId,
    int CurrentMissionIndex,
    int[] CompletedMissions,
    int SupplyPoints,
    TankSaveData[] Fleet);

public sealed record TankSaveData(
    int UnitId,
    string TankClass,           // "Light" | "Medium" | "SPG" | "Heavy"
    int CurrentHp,
    string?[] UpgradeSlots,     // length 3; null = empty slot
    CrewMemberSaveData[] Crew);

public sealed record CrewMemberSaveData(
    string Role,                // "Commander" | "Gunner" | "Driver" | "Loader"
    string Rank,                // "Recruit" | "Fighter" | "Veteran" | "Ace"
    bool IsInjured);

// ⚠️ DEFERRED FOLLOW-UP (flagged 2026-05-31, ADR-0013 + ADR-0014): these two DTOs are
// known-THIN for the full crew/upgrade domain. CrewMemberSaveData lacks the chosen Veteran
// skill, per-condition counters, wound severity/remaining-battles, and brotherhood progress
// (ADR-0013 CrewState). TankSaveData.UpgradeSlots (string?[]) cannot represent the
// Locked/UnlockedPending/Chosen/Burned/Destroyed state machine or the A/B option
// (ADR-0014 UpgradeLoadout). Expanding them is a persistence-schema decision (expand these
// DTOs under the existing DTO-mapping pattern vs serialize the domain records directly) to be
// resolved in a dedicated pass — NOT folded into a config change. The init-only combat-state
// flag fields (CrewSkillFlags / UpgradeFlags on UnitStateSaveData) were added 2026-05-31; the
// persistent-progression DTO expansion remains open.
//
// [JsonSerializable] REGISTRATION CHECKLIST for that pass (engine-specialist CONCERN
// 2026-05-31 — named here so the follow-up is no longer open-ended; see §5):
//   • Option A — EXPAND DTOs (DTO-mapping pattern): no NEW context entries needed beyond
//     the expanded CrewMemberSaveData / TankSaveData (already reachable transitively via
//     [JsonSerializable(typeof(CampaignSaveData))]). Add only any NEW leaf collection type
//     introduced (e.g. ConditionCounters[] if modelled as an array).
//   • Option B — SERIALIZE DOMAIN RECORDS directly (ADR-0013/0014 Foundation records): add
//     explicit standalone entries — [JsonSerializable(typeof(CrewState))],
//     typeof(TankCrew[]), typeof(CrewMember[]), typeof(ConditionCounters),
//     typeof(UpgradeLoadout)], typeof(UpgradeLoadout[]), typeof(UpgradeSlot[]). Non-flags
//     enums carry their own [JsonConverter(JsonStringEnumConverter<T>)]; [Flags] masks
//     persist as raw int (no entry needed). UpgradeEntry[] is config-side (ConfigJsonContext,
//     ADR-0005), NOT this save context.
// Under JsonSerializerIsReflectionEnabledByDefault=false a missing entry is a runtime IL2CPP
// failure on first device use, so the chosen branch's entries MUST land with the DTO pass.

// ── Battle State ──────────────────────────────────────────────────────
public sealed record BattleStateSaveData(
    int SaveVersion,            // current: 1
    int BattleId,
    int TurnNumber,
    string CurrentPhase,        // matches TurnPhase enum name
    Pcg32SaveData Rng,
    UnitStateSaveData[] Units,
    TerrainCellSaveData[] TerrainCells);

public sealed record Pcg32SaveData(ulong State, ulong Inc);

public sealed record UnitStateSaveData(
    int UnitId,
    HexCoord Position,          // serializes as {"q":0,"r":0,"s":0}
    int FacingAxis,
    int CurrentHp,
    int ApRemaining,
    int StatusFlags,            // UnitStatusFlags bitmask
    int CrewSkillFlags,         // CrewSkillFlags bitmask — baked at battle setup (ADR-0013 §4). Distinct bit space from StatusFlags.
    int UpgradeFlags,           // UpgradeFlags bitmask  — baked at battle setup (ADR-0014 §4). Distinct bit space from StatusFlags / CrewSkillFlags.
    int FactionId);

// Bit-layout note (added 2026-05-31): StatusFlags, CrewSkillFlags, and UpgradeFlags are
// THREE SEPARATE int bitmasks with independent bit spaces — they are never OR-ed together.
// CrewSkillFlags is populated from CrewRoster.GetActiveSkillFlags (ADR-0013), UpgradeFlags
// from UpgradeSlots.GetActiveFlags (ADR-0014), both at BattleSetupFactory time and treated
// as init-only during a battle (read by CombatResolver; never mutated mid-battle).

public sealed record TerrainCellSaveData(
    HexCoord Cell,
    string CoverState);         // CoverState enum name
```

### 4a. Campaign & Profile Scopes (ADR-0009 amendment)

ADR-0009 introduces two aggregates that persist through this serialization stack.
Their canonical record definitions live in ADR-0009 §1 (`IronHex.Foundation.Persistence`);
this ADR registers them as save scopes and source-gen types.

**`profile.json` — `PlayerProfile` (THIRD save scope, cross-campaign).** Holds
`UnlockedPresets` (`HashSet<string>`), `UnlockedModifiers` (`HashSet<string>`),
`VeteranUnlocked` (bool), the persistent `LossLog` (`List<LossLogEntry>` graveyard),
and `LifetimeStats`. Written **atomically the moment an unlock is earned** (see §8
`AtomicWrite`) so a later Game Over or crash cannot revoke it. Independent
`SchemaVersion` and migration path from `campaign.json`.

**`campaign.json` — extended to carry `CampaignState` (the resumable run).** Beyond
the original campaign fields it now persists: `OperationIndex`, `BattlePosition`,
`CurrentBranch` (`BranchFlag`), the inter-battle `FlowStep` index (for mid-flow
resume), `GarageState`, the campaign `Pcg32` state (2× `ulong`, by value),
`ActiveModifiers`, and `IsVeteranRun`. Written at the end of every inter-battle
flow step and at "To Battle".

### 5. Source Generation Context

```csharp
// src/Foundation/Persistence/SaveDataJsonContext.cs
using System.Text.Json;
using System.Text.Json.Serialization;
namespace IronHex.Foundation.Persistence;

[JsonSerializable(typeof(CampaignSaveData))]
[JsonSerializable(typeof(BattleStateSaveData))]
[JsonSerializable(typeof(PlayerProfile))]              // ADR-0009 profile.json scope
[JsonSerializable(typeof(CampaignState))]              // ADR-0009 campaign.json extension
// Concrete collection types are source-gen-safe on .NET 8 / IL2CPP, but explicit
// registration avoids a silently-missed nested serializer (ADR-0009 verification §5):
[JsonSerializable(typeof(HashSet<string>))]
[JsonSerializable(typeof(List<LossLogEntry>))]
[JsonSourceGenerationOptions(
    WriteIndented    = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
internal partial class SaveDataJsonContext : JsonSerializerContext { }
```

### 6. SaveSerializer (Foundation — pure C#)

```csharp
// src/Foundation/Persistence/SaveSerializer.cs
using System.Text.Json;
namespace IronHex.Foundation.Persistence;

/// <summary>
/// Stateless serializer. Converts save DTOs to/from JSON strings.
/// No file I/O — that is the Platform/Presentation layer's responsibility.
/// All methods are pure C# and unit-testable without Godot.
/// </summary>
public static class SaveSerializer
{
    public static string Serialize(CampaignSaveData data) =>
        JsonSerializer.Serialize(data, SaveDataJsonContext.Default.CampaignSaveData);

    public static CampaignSaveData? DeserializeCampaign(string json)
    {
        try { return JsonSerializer.Deserialize(json, SaveDataJsonContext.Default.CampaignSaveData); }
        catch (JsonException) { return null; }
    }

    public static string Serialize(BattleStateSaveData data) =>
        JsonSerializer.Serialize(data, SaveDataJsonContext.Default.BattleStateSaveData);

    public static BattleStateSaveData? DeserializeBattleState(string json)
    {
        try { return JsonSerializer.Deserialize(json, SaveDataJsonContext.Default.BattleStateSaveData); }
        catch (JsonException) { return null; }
    }
}
```

### 7. SaveMigrator (Foundation — version upgrade chain)

```csharp
// src/Foundation/Persistence/SaveMigrator.cs
namespace IronHex.Foundation.Persistence;

public static class SaveMigrator
{
    public const int CurrentCampaignVersion  = 1;
    public const int CurrentBattleVersion    = 1;

    /// <summary>
    /// Migrates a loaded CampaignSaveData forward to CurrentCampaignVersion.
    /// Returns null and sets error if the save version is too new (from a future build).
    /// </summary>
    public static (CampaignSaveData? data, string? error) MigrateCampaign(CampaignSaveData raw)
    {
        if (raw.SaveVersion > CurrentCampaignVersion)
            return (null, $"Save version {raw.SaveVersion} requires a newer game version.");
        // Version 1 → current: no migration needed (we're at v1)
        return (raw, null);
    }

    // Future: add MigrateCampaignV1ToV2(), MigrateCampaignV2ToV3(), etc.
}
```

### 8. ISaveFileAdapter (Foundation interface — Presentation implements)

```csharp
// src/Foundation/Persistence/ISaveFileAdapter.cs
namespace IronHex.Foundation.Persistence;

/// <summary>
/// Abstraction over file I/O. Foundation defines the interface; Presentation implements it.
/// This keeps Foundation free of Godot.OS and System.IO path concerns.
/// </summary>
public interface ISaveFileAdapter
{
    void Write(string relativePath, string json);
    void AtomicWrite(string relativePath, string json);  // write-temp → rename (ADR-0009)
    string? Read(string relativePath);     // null if file not found
    bool Exists(string relativePath);
    void Delete(string relativePath);
    void Copy(string fromPath, string toPath);  // for backup rotation
}
```

### 9. GodotSaveFileAdapter (Presentation — file I/O implementation)

```csharp
// src/Presentation/Persistence/GodotSaveFileAdapter.cs
using Godot;
using System.IO;
using IronHex.Foundation.Persistence;
namespace IronHex.Presentation.Persistence;

/// <summary>
/// File I/O adapter using OS.GetUserDataDir() for the base path (Godot API)
/// and System.IO.File for actual reads/writes (works on all platforms when
/// given the absolute path from Godot's user:// directory).
/// </summary>
public sealed class GodotSaveFileAdapter : ISaveFileAdapter
{
    private readonly string _baseDir;

    public GodotSaveFileAdapter()
    {
        _baseDir = OS.GetUserDataDir();
    }

    private string Abs(string rel) =>
        Path.Combine(_baseDir, rel.Replace('/', Path.DirectorySeparatorChar));

    public void Write(string relativePath, string json)
    {
        var abs = Abs(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(abs)!);
        File.WriteAllText(abs, json);
    }

    /// <summary>
    /// Atomic write: write to a temp file, then rename over the target.
    /// File.Move(overwrite) is an atomic rename on Windows NTFS and Android
    /// ext4/f2fs because OS.GetUserDataDir() is always on the same volume as the
    /// temp file. CAVEAT (engine-specialist): .NET does not fsync the parent
    /// directory, so a hard power-loss mid-rename may lose the directory-entry
    /// change — the .bak rotation remains the backstop against that case.
    /// </summary>
    public void AtomicWrite(string relativePath, string json)
    {
        var abs = Abs(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(abs)!);
        var tmp = abs + ".tmp";
        File.WriteAllText(tmp, json);
        File.Move(tmp, abs, overwrite: true);  // atomic rename (same volume)
    }

    public string? Read(string relativePath)
    {
        var abs = Abs(relativePath);
        return File.Exists(abs) ? File.ReadAllText(abs) : null;
    }

    public bool Exists(string relativePath) => File.Exists(Abs(relativePath));
    public void Delete(string relativePath) => File.Delete(Abs(relativePath));

    public void Copy(string fromPath, string toPath) =>
        File.Copy(Abs(fromPath), Abs(toPath), overwrite: true);
}
```

### 10. Pcg32 Save/Load Support

Add to `Pcg32` in Foundation:

```csharp
// src/Foundation/Rng/Pcg32.cs — additions
public Pcg32SaveData GetSaveState() => new(State: _state, Inc: _inc);
public static Pcg32 FromSaveState(Pcg32SaveData saved) =>
    new() { _state = saved.State, _inc = saved.Inc };
// Note: requires making _state/_inc settable; use init-only private setter or constructor.
```

### 11. Save / Load Orchestration Pattern

```csharp
// Saving (called from Presentation on pause/quit)
var campaignDto = CampaignMapper.ToSaveData(campaignState);
var json        = SaveSerializer.Serialize(campaignDto);
// Backup the previous good save before writing
if (_fileAdapter.Exists("saves/campaign.json"))
    _fileAdapter.Copy("saves/campaign.json", "backups/campaign.json.bak");
_fileAdapter.Write("saves/campaign.json", json);

// Loading (called from Presentation on game start)
var json = _fileAdapter.Read("saves/campaign.json");
if (json == null) return null;  // no save → new game
var raw = SaveSerializer.DeserializeCampaign(json);
if (raw == null) { /* corrupt — show error, fallback to backup */ return null; }
var (migrated, error) = SaveMigrator.MigrateCampaign(raw);
if (error != null) { /* incompatible version — show error */ return null; }
var campaignState = CampaignMapper.FromSaveData(migrated!);
```

### Architecture Diagram

```
Foundation Layer (IronHex.Foundation — no Godot)
┌──────────────────────────────────────────────────────────────────────┐
│  SaveDtos.cs          — CampaignSaveData, BattleStateSaveData, …     │
│  SaveDataJsonContext  — [JsonSerializable] source generation context  │
│  SaveSerializer       — Serialize/Deserialize (pure C#, testable)    │
│  SaveMigrator         — version upgrade chain                        │
│  ISaveFileAdapter     — interface: Write/Read/Exists/Delete/Copy     │
└──────────────────────────────────────────────────────────────────────┘
          ↑ implemented by
Presentation Layer (IronHex.Presentation — Godot allowed)
┌──────────────────────────────────────────────────────────────────────┐
│  GodotSaveFileAdapter                                                │
│    OS.GetUserDataDir()  →  base path  (Godot API)                   │
│    System.IO.File.WriteAllText(abs, json)  (pure C#)                │
│                                                                      │
│  SaveGameManager (orchestrator)                                      │
│    calls SaveSerializer → GodotSaveFileAdapter                       │
│    handles backup rotation, error dialogs                            │
└──────────────────────────────────────────────────────────────────────┘
```

## Alternatives Considered

### Alternative 1: Godot ConfigFile / ResourceSaver
- **Description**: Use Godot's built-in `ConfigFile` (INI-style) or `ResourceSaver` (`.tres` files) for all persistence.
- **Pros**: Godot-native; editor-preview-able resources; familiar to GDScript developers
- **Cons**: Requires `GodotObject` or `Resource` base classes → imports Godot into Core → violates the POCO boundary established in ADR-0002. `BattleState` and simulation types would need `GodotObject` inheritance. **Forbidden by `godot_types_in_foundation_or_core`.**
- **Rejection Reason**: Hard architectural violation.

### Alternative 2: Binary Serialization (BinaryWriter / BinaryReader)
- **Description**: Custom binary format for compact save files.
- **Pros**: Smallest file size; fastest I/O; no external dependency
- **Cons**: Save files are opaque blobs — unreadable without the exact format spec; version migration requires reconstructing the binary layout per version; any field addition/removal breaks compatibility; debugging a corrupt save is extremely difficult.
- **Rejection Reason**: Operational cost far exceeds the file-size benefit. JSON saves for a hex tactics game are < 50 KB — trivial on all target platforms.

### Alternative 3: Newtonsoft.Json (Json.NET)
- **Description**: Popular NuGet serialization library.
- **Pros**: Rich API; mature; handles many edge cases automatically
- **Cons**: External NuGet dependency with no benefit over `System.Text.Json` for this project's needs; source generation story is more complex; larger binary size; IL2CPP compatibility requires the same source-gen approach anyway.
- **Rejection Reason**: `System.Text.Json` is inbox in .NET 8+ and covers all requirements without an additional dependency.

### Alternative 4: MessagePack-CSharp
- **Description**: Binary serialization with code generation, popular for game state.
- **Pros**: Very fast; compact binary; AOT-safe with source generation
- **Cons**: External NuGet dependency; binary format not human-readable (hard to inspect saves during development); overkill for < 50 KB save files.
- **Rejection Reason**: Operational complexity and dev-time debugging cost outweigh performance gain at this scale.

## Consequences

### Positive
- `SaveSerializer` is pure C# — fully unit-testable without Godot (headless `dotnet test`)
- `ISaveFileAdapter` makes the save system mockable in tests — can inject `InMemorySaveFileAdapter` to test save/load flows without touching the filesystem
- Source generation is AOT-safe → no IL2CPP issues on iOS/Android
- JSON files are human-readable → developers can inspect and hand-edit saves during development
- Backup rotation protects against partial-write corruption (e.g., device battery death mid-save)

### Negative
- JSON is larger than binary (but still < 50 KB for a 3-tank battle — negligible)
- Source generation context must be updated when new DTO types are added — it will not fail loudly if a type is missing from `[JsonSerializable]`; it fails at runtime on first use. The `JsonSerializerIsReflectionEnabledByDefault=false` flag converts this to a build-time error.
- `CampaignMapper` (DTO ↔ domain object conversion) is boilerplate that must be kept in sync with both the domain model and the DTO. A domain model change requires a DTO update AND a migration entry.

### Risks
- **Android .NET 9 requirement** (**RESOLVED 2026-05-31**): Google Play requires 16KB page alignment for Android 15+ targets (Godot 4.5 release note), which requires `.NET 9` (not .NET 8). **Decision (final): all `.csproj` files target a single `net9.0`** (`net9.0-android` for Presentation's Android export) from the outset — not deferred, not multi-targeted. Rationale: no `net8.0`-exclusive API is in use; a single TFM avoids multi-target build overhead and a cross-runtime `System.Text.Json`/IL2CPP serialization-determinism surface for zero benefit. ADR-0001/0002 scaffold steps amended `net8.0`→`net9.0` accordingly. This is the sole blocker that previously prevented flipping ADR-0001–0014 to Accepted.
- **Missing type in JsonContext**: If a developer adds a new DTO type but forgets to add `[JsonSerializable(typeof(NewDtoType))]` to the context, serialization fails at runtime (not compile time) unless `JsonSerializerIsReflectionEnabledByDefault=false` is set. *Mitigation*: Set this flag in `IronHex.Foundation.csproj`; add a CI test that calls `Serialize`/`Deserialize` for every registered DTO type.
- **Migration chain breaks**: If a developer adds a field to a DTO without creating a migration entry (defaulting missing fields), old saves silently load with wrong defaults. *Mitigation*: Require migration entry for every breaking DTO change; code review checklist item.
- **File corruption on mobile**: iOS/Android may interrupt write mid-file (suspend, battery). *Mitigation*: Backup rotation (copy existing save to `.bak` before writing new one); on load, fall back to `.bak` if primary is corrupt.
- **`Pcg32` private field access**: `FromSaveState` needs to set `_state` and `_inc` directly. In C#, a private field cannot be set from outside the struct. *Mitigation*: Add a `public static Pcg32 FromSaveState(Pcg32SaveData saved)` factory method inside the `Pcg32` struct itself, or use init-only private setters with a factory constructor `Pcg32(Pcg32SaveData)`. Keep this constructor separate from the normal `Pcg32(seed, sequence)` constructor.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|---|---|---|
| `campaign-operations.md` | Campaign progress (missions completed, current mission index) must persist between sessions | `CampaignSaveData.CompletedMissions` + `CurrentMissionIndex` |
| `garage-supply.md` | Tank HP and upgrade slots must persist between battles | `TankSaveData.CurrentHp` + `UpgradeSlots` |
| `crew-system.md` | Crew rank and injury status must persist between battles and sessions | `CrewMemberSaveData.Rank` + `IsInjured` |
| `upgrades-synergies.md` | Installed upgrades must survive the between-battle garage phase and reload correctly | `TankSaveData.UpgradeSlots` (string?[] — nullable to represent empty slots) |
| `garage-supply.md` | Supply points balance must persist between battles | `CampaignSaveData.SupplyPoints` |
| `turn-structure.md` | Mid-battle suspend/resume must restore exact game state including current turn and phase | `BattleStateSaveData.TurnNumber` + `CurrentPhase` + full `UnitStateSaveData[]` + `TerrainCellSaveData[]` |
| `combat-system.md` | Deterministic resume requires restoring the exact RNG state | `Pcg32SaveData(State, Inc)` captures the full PCG32 state; `Pcg32.FromSaveState` restores it |

## Performance Implications
- **CPU**: `System.Text.Json` serialize/deserialize for a 3-tank battle state ≈ 1–5 ms. Campaign save ≈ 0.5 ms. Well within the 100 ms save-complete budget.
- **Memory**: Campaign save JSON ≈ 5–10 KB. Battle state JSON ≈ 20–40 KB. Negligible.
- **Load Time**: `System.IO.File.ReadAllText` + JSON parse ≈ 5–15 ms on mobile storage. Acceptable for a loading screen.
- **Network**: Not applicable (single-player; save files are local).

## Migration Plan
No existing code. Greenfield. Implementation order:
1. Create `src/Foundation/Persistence/` directory with `SaveDtos.cs`, `SaveDataJsonContext.cs`, `SaveSerializer.cs`, `SaveMigrator.cs`, `ISaveFileAdapter.cs`
2. Add `[JsonConstructor]` to any DTO constructors that need explicit deserialization wiring
3. Add `<JsonSerializerIsReflectionEnabledByDefault>false</JsonSerializerIsReflectionEnabledByDefault>` to `IronHex.Foundation.csproj`
4. Create `src/Presentation/Persistence/GodotSaveFileAdapter.cs`
5. Create `src/Presentation/Persistence/SaveGameManager.cs` (orchestrator)
6. Add `Pcg32.GetSaveState()` / `Pcg32.FromSaveState()` to `IronHex.Foundation/Rng/Pcg32.cs`
7. Write Foundation unit tests for `SaveSerializer` and `SaveMigrator` (no Godot needed)
8. Write Presentation integration tests using `InMemorySaveFileAdapter` mock

## Validation Criteria

| Test | Expected Result |
|------|----------------|
| `SaveSerializer.Serialize(campaign)` | Produces valid JSON with camelCase keys |
| `DeserializeCampaign(json)` round-trip | All fields preserved, equality holds |
| `DeserializeCampaign(corrupt_json)` | Returns null without throwing |
| `SaveMigrator.MigrateCampaign(v1_data)` | Returns same data (no migration needed at v1) |
| `SaveMigrator.MigrateCampaign(v_future)` | Returns error string, data is null |
| `SaveSerializer` runs without Godot | `dotnet test IronHex.Foundation.Tests` passes headlessly |
| `HexCoord` round-trips through JSON | `{q:1,r:-1,s:0}` → `HexCoord(1,-1,0)` |
| `Pcg32.FromSaveState(rng.GetSaveState())` | Restored RNG produces identical sequence to original |
| Save + load campaign, continue playing | Game state identical to pre-save |
| Battery-death simulation: corrupt primary, load | Falls back to `.bak`, game continues |
| Android `System.IO.File.WriteAllText` at `OS.GetUserDataDir()` | File written and readable on Android test device |

## Related Decisions
- ADR-0001 — `HexCoord` appears in `UnitStateSaveData.Position` and `TerrainCellSaveData.Cell`; source generation handles `readonly record struct` natively
- ADR-0002 — `BattleState` (POCO) maps to `BattleStateSaveData`; `Pcg32` state captured in `Pcg32SaveData`
- ADR-0003 — Event payload structs are `readonly record struct` in Foundation; same pattern applies to DTOs here (but DTOs use `sealed record`, not struct, for nullable field flexibility)
- ADR-0009 — registers `profile.json` (third scope) + extends `campaign.json` to carry `CampaignState`; adds `ISaveFileAdapter.AtomicWrite`; adds `PlayerProfile`, `CampaignState`, `HashSet<string>`, `List<LossLogEntry>` to the JSON context. This ADR's amendment unblocks ADR-0009 reaching Accepted.
- `design/gdd/campaign-operations.md` — defines what campaign state must persist
- `design/gdd/crew-system.md` — defines crew rank/injury persistence requirements
- `design/gdd/garage-supply.md` — defines supply points and upgrade slot persistence
