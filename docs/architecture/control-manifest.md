# Control Manifest — Iron Hex

> **Engine**: Godot 4.6 · C# (.NET 9 / `net8.0` build — see Engine Version note)
> **Last Updated**: 2026-06-01
> **Manifest Version**: 2026-06-01
> **ADRs Covered**: ADR-0001, ADR-0002, ADR-0003, ADR-0004, ADR-0005, ADR-0006, ADR-0007, ADR-0008, ADR-0009, ADR-0010, ADR-0011, ADR-0012, ADR-0013, ADR-0014, ADR-0015
> **Status**: Active — regenerate with `/create-control-manifest` when ADRs change

`Manifest Version` is the date this manifest was generated. Story files embed this date
when created; `/story-readiness` compares a story's embedded version to this field to
detect stories written against stale rules.

This manifest is a programmer's quick-reference extracted from all Accepted ADRs,
technical preferences, and engine reference docs. For *why* each rule exists, see the
referenced ADR.

> **Engine Version Note (2026-06-01):** The project is pinned to Godot 4.6 across all
> ADRs and CI, but the current build scaffold targets Godot 4.5.2 mono / `net8.0` as
> tracked tech debt. Rules marked `[4.6-specific]` must be verified on the engine upgrade
> before the first Presentation/input story is started. See RISK-001 in
> `production/risk-register.md`.

---

## Foundation Layer Rules

*Applies to: `IronHex.Foundation` assembly — hex coordinates, event payloads, save DTOs,
config POCOs, Pcg32 RNG. No `using Godot;` anywhere in this assembly.*

### Required Patterns

- **Use `HexCoord` (cube coords, Q+R+S=0) as the sole type for all map cell positions.** Implement as `readonly record struct` in `IronHex.Foundation`. — ADR-0001
- **Enforce Q+R+S=0 invariant** at `HexCoord` construction via a primary-constructor body guard. — ADR-0001
- **All event payload types must be `readonly record struct`** in `IronHex.Foundation` with zero `Godot.*` imports. — ADR-0002, ADR-0003
- **All concrete event delegates must use `in` parameter** to prevent boxing of struct payloads. — ADR-0003
- **`ISimulationEventBus` interface exposes subscriptions only** — no `Raise*` methods visible outside Core. — ADR-0003
- **Add `<JsonSerializerIsReflectionEnabledByDefault>false</JsonSerializerIsReflectionEnabledByDefault>`** to `IronHex.Foundation.csproj` to catch missing `[JsonSerializable]` at build time. — ADR-0004
- **All save DTOs must be `sealed record` or `sealed record struct`** — no inheritance hierarchy. — ADR-0004
- **All save DTO types must carry a `SaveVersion` field;** use `SaveMigrator` to upgrade forward. — ADR-0004
- **All gameplay balance values must come from `GameConfig`** loaded from `res://assets/data/game-config.json` — never hardcoded. — ADR-0005
- **`ConfigLoader.Validate(config)` must be called at startup;** validation failure is unrecoverable (crash). — ADR-0005
- **All config section types must be `sealed record`.** Use `Dictionary<string, T>` (not `IReadOnlyDictionary`) for keyed lookups. — ADR-0005
- **Register explicitly in `ConfigJsonContext`:** types appearing only as dictionary values or array elements (`CoverBonusEntry`, `MovementCostEntry`, `UpgradeEntry`, `UpgradeEntry[]`) — transitive discovery is unreliable under IL2CPP trimming. — ADR-0005
- **All non-flags enums in DTOs must use the _generic_ `[JsonConverter(typeof(JsonStringEnumConverter<TEnum>))]`** — the non-generic runtime form is NOT AOT/IL2CPP-safe. — ADR-0013, ADR-0014
- **`[Flags]` enum fields (`CrewSkillFlags`, `UpgradeFlags`, `StatusFlags`) must be stored as raw `int` mask in DTOs** — flag combinations do not round-trip via the string converter. — ADR-0013, ADR-0014
- **All crew/upgrade collection types must be explicitly registered in `SaveDataJsonContext`** (e.g., `CrewState`, `UpgradeLoadout`, `UpgradeEntry[]`, `TankCrew[]`, `ConditionCounters`). — ADR-0013, ADR-0014
- **`HashSet<string>` and `List<LossLogEntry>` must be explicitly registered** in `SaveDataJsonContext`. — ADR-0009
- **`ConditionCounters` must use fixed named fields** (not a dictionary) to avoid enum-keyed-dict source-gen issues. — ADR-0013
- **Bit layouts of `StatusFlags`, `CrewSkillFlags`, `UpgradeFlags`** (separate `int` masks) must be documented in ADR-0004 to prevent collision. — ADR-0014
- **`HexCoord` must remain a `readonly record struct` with three `int` fields** for stable `Dictionary` key behaviour. — ADR-0010
- **`System.Collections.Immutable` must be referenced explicitly** in `.csproj` for mobile export. — ADR-0010
- **All three assemblies target `net9.0`;** `net9.0-android` for Presentation's Android export (16 KB page support, Google Play Android 15+). — ADR-0002

### Forbidden Approaches

- **Never use `Godot.Vector3I`, `Godot.Vector2I`, or `(int, int)` tuples as hex positions.** — ADR-0001
- **Never use `Godot.*` in `src/Foundation/` or `src/Core/`** — CI grep enforces this. — ADR-0001, ADR-0002
- **Never use Godot `ResourceSaver`, `ConfigFile`, or `Resource`-based serialization** for simulation state. — ADR-0004
- **Never use `System.IO.File` to read `res://`-prefixed paths** (fails in exported builds). — ADR-0004, ADR-0005
- **Never use reflection-based JSON serialization** in IL2CPP / AOT builds. — ADR-0004
- **Never use `Dictionary<string, IReadOnlyDictionary<K,V>>`** as a DTO property type — source generation does not support interface-typed dictionary properties. — ADR-0004, ADR-0005
- **Never hardcode balance values** inline in simulation code. — ADR-0005
- **Never use the non-generic `JsonStringEnumConverter`** without the type parameter — not AOT/IL2CPP safe. — ADR-0013, ADR-0014

### Performance Guardrails

- **`HexCoord` struct:** 12 bytes, stack-allocated, GC-free for temporaries. `DistanceTo` = 3 subtract + 3 abs + 1 shift; `Ring(5)` = 30 iterations; zero allocations for single-cell ops. — ADR-0001
- **`Pcg32.NextUInt()` ≈ 3–5 ns;** ~30 random calls per battle = <200 ns RNG overhead per turn. — ADR-0002
- **Zero heap allocation per event dispatch;** `readonly record struct` payloads are stack-allocated. — ADR-0003
- **Save must complete < 100 ms on mobile;** campaign save ≈ 5–10 KB, battle state ≈ 20–40 KB. — ADR-0004
- **Config load + parse ≈ 1–5 ms** at startup; negligible. — ADR-0005

---

## Core Layer Rules

*Applies to: `IronHex.Core` assembly — `TurnOrchestrator`, `CombatResolver`, `AiPlanner`,
`TerrainBoard`, `CrewRoster`, `UpgradeSlots`, `CampaignDirector`, `GarageManager`.
No `using Godot;` anywhere in this assembly.*

### Required Patterns

**Simulation boundary:**
- **All Core POCO classes must be `sealed` with no `using Godot;`** and must never extend `GodotObject` or any Godot base class. — ADR-0002, ADR-0006–0010, ADR-0013, ADR-0014
- **All Core classes receive `GameConfig` via constructor injection** — never a global singleton. — ADR-0005
- **All simulation phases and state transitions must be synchronous.** — ADR-0002, ADR-0006, ADR-0009

**RNG discipline:**
- **Use `Pcg32` as the sole RNG;** seed the battle stream as `(campaignTurnNumber << 32) | mapSeed`; pass by reference at construction, never as a singleton. — ADR-0002
- **Combat uses one shared `Pcg32` battle stream;** AI uses a separate stream seeded `battleSeed ^ AI_SALT`. — ADR-0007, ADR-0008
- **Never advance the real AI `Pcg32` stream during forward projection** — use `aiRng.Clone()` in sandbox clones. — ADR-0008
- **`TurnSnapshot` must capture `Pcg32` by value** (not a reference). — ADR-0006

**Turn structure:**
- **Phases 1, 3, 4, 5 run synchronously to completion;** Phase 2 is input-driven, stops waiting for commands. — ADR-0006
- **End-of-Turn sub-order is canonical** (Phase 2 under IGOUGO; was Phase 4): (1) combat fire tick → (2) terrain tick → (3) status decrement → (4) victory check → (5) turn-limit check. — ADR-0006
- **`TrySubmitAction` must be side-effect-free on rejection** — no state mutation if `ap_cost > ap_remaining`. — ADR-0006
- **Ambush trigger uses the entry event logged during the side-phase,** not current target presence at the Reaction Fire check (Phase 1a). — ADR-0006
- **Reaction Fire resolves in fixed class order:** Light → Medium → Heavy, tie-broken by ascending `deployment_index` (NOT initiative — Initiative system removed 2026-07-10); re-validate target state at resolution; resolves after EACH side-phase (twice/round). — ADR-0006
- **Dead-tie resolution uses `TurnConfig.DeadTieMetricOrder`** — never an arbitrary defender-wins ruling. — ADR-0006
- **`EnumerateLegalActions(unitId)` must return a stable lexicographic order:** `TurnActionType` enum → `TargetHex` (q asc, r asc) → `Axis` asc → `Ammo` enum. — ADR-0006
- **`GetVisibleView(faction)` must return an immutable value snapshot;** never expose hidden data (loaded ammo, Action-Token state, pre-reveal crew/upgrades). — ADR-0006

**Combat:**
- **Execute the four-step shot pipeline in strict Step 1→2→3→4 order;** any terminal result halts subsequent steps. — ADR-0007
- **Consume the `Pcg32` D6 draw only in Step 4** (crit roll); never earlier. — ADR-0007
- **HP sentinel: Disabled = 0; Destroyed = −1;** no other negative HP values persisted. — ADR-0007
- **Effective stats must be baked into `UnitCombatState` at battle setup** via `init`-only fields; never recomputed at runtime. — ADR-0007
- **`PredictShot` and `IsShotLegal` take no `Pcg32` parameter** and must never mutate `UnitCombatState`. — ADR-0007
- **Only `CombatResolver` may write HP, status effects, ammo counts, and hit-face history.** — ADR-0007
- **Ammo Detonation chain resolves nearest-first** with a `visited Set<int>` guard against double-detonation. — ADR-0007
- **Push chain recursion must be guarded at depth 8** (`throw InvalidOperationException`). — ADR-0007
- **Use `IReadOnlyBoardQuery` for Ammo Detonation adjacency** inside the resolver — the only board query permitted. — ADR-0007

**AI:**
- **AI must read only `VisibleBattleView`** (fog-filtered immutable snapshot); never raw `BattleState` hidden fields. — ADR-0008
- **`AttackScorer` must delegate to `CombatResolver.PredictShot`** — never re-implement combat rules. — ADR-0008
- **All AI weights/horizons/error-rates must come from `GameConfig.Ai`.** — ADR-0008
- **Forward projection must use a deep-cloned `BattleState` sandbox.** — ADR-0008
- **Veteran pattern counters reset at operation start;** no cross-operation learning. — ADR-0008
- **Expose `AiPlanner.Dispose()` / `Unsubscribe()`** to be called at battle end. — ADR-0008

**Terrain:**
- **All terrain queries must be O(1) array lookups** on `TerrainBoard` flat parallel arrays. — ADR-0010
- **Fire spread iteration must collect burning cells at tick start;** newly-ignited cells in the current tick must not participate in this tick's spread rolls. — ADR-0010
- **Fire spread D6 rolls and minefield D6 rolls must consume the battle `Pcg32`** in ascending `HexCoord` natural order. — ADR-0010
- **`FoundationType[]` must be mutated only by the flood tick** (`TickFlood`). — ADR-0010
- **Arrays passed to `TerrainBoard` must be copied by value;** `TerrainSnapshot` copies all arrays by element. — ADR-0010
- **`TurnOrchestrator` is the sole mediator** of unit–terrain coupling; `TerrainBoard` must never subscribe-and-mutate. — ADR-0010
- **`TerrainBoard` must implement `IReadOnlyTerrainQuery`;** consumers depend on the interface. — ADR-0010

**Campaign / Garage:**
- **`CampaignDirector` and `GarageManager` must be `sealed` POCOs** in `IronHex.Core`. — ADR-0009
- **Supply clamp `clamp(s+δ, 0, cap)`** must be applied after every transaction, inside `AwardSupply`/`TrySpend` only. — ADR-0009
- **`CampaignState` must be written at end of every inter-battle flow step** and at "To Battle." — ADR-0009
- **`PlayerProfile` (unlocks) must be written the moment an unlock is earned** — not deferred. — ADR-0009
- **Trophy hull-trait/enemy-upgrade rolls must use a campaign-scoped `Pcg32`** distinct from battle and AI streams. — ADR-0009
- **AI personality/difficulty handoff is one-way config-in;** `CampaignDirector` must never read AI state back. — ADR-0009

**Crew:**
- **Crew injury and promotion must use pure threshold/priority logic** — no `Pcg32` draw. — ADR-0013
- **Condition counters must be batched and applied once at battle end** via `ApplyBattleResults`. — ADR-0013
- **Crew skill flags must be baked into init-only unit combat state** at battle setup via `BattleSetupFactory.GetActiveSkillFlags`. — ADR-0013
- **`CrewRoster` must raise `CrewStateChangedEvent`** via `ISimulationEventBus` for every state change. — ADR-0013
- **`VeteranSkill` choice is immutable once set** — `ChooseVeteranSkill` rejects any second attempt. — ADR-0013

**Upgrades:**
- **Effect deltas and `UpgradeFlags` mask must be baked into init-only unit combat state** at battle setup. — ADR-0014
- **Per-battle limited-use counters must live in battle state** (not in `UpgradeSlots`). — ADR-0014
- **Supply purchases must delegate to `GarageManager.TrySpend`** — `UpgradeSlots` must never write supply directly. — ADR-0014
- **`ApplyBurnLoss` must be called only by `GarageManager`.** — ADR-0014
- **Slot choices are irreversible;** the unchosen option is permanently removed on `TryChooseUpgrade`. — ADR-0014
- **`GetActiveAuras` must be main-thread-only;** AI must use a board snapshot. — ADR-0014

**Event bus:**
- **`Raise*` methods on `SimulationEventBus` must be `internal`** — only Core simulation systems may raise events. — ADR-0003
- **Implement a re-entrancy guard (`_isDispatching` bool);** throw `InvalidOperationException` if a handler raises an event during dispatch. — ADR-0003
- **Add `[assembly: InternalsVisibleTo("IronHex.Core.Tests")]`** to allow test access to `Raise*`. — ADR-0003

### Forbidden Approaches

- **Never use `async`/`await` or threads in the simulation core.** — ADR-0002, ADR-0006, ADR-0008, ADR-0009
- **Never use Godot `[Signal]`/`EmitSignal`** for simulation→presentation communication. — ADR-0002
- **Never use `Godot.RandomNumberGenerator` or `System.Random`** in the simulation. — ADR-0002, ADR-0008
- **Never raise a simulation event from within an event handler** (re-entrancy). — ADR-0003
- **`direct_unit_hp_write` — only `CombatResolver` writes HP/status/ammo.** — ADR-0007
- **Never abort the AI beam search based on wall-clock time** — non-deterministic. — ADR-0008
- **Never use `System.Random` for the AI error-rate roll.** — ADR-0008
- **AI must never write Campaign state.** — ADR-0008
- **`terrain_event_subscription_mutation` — no terrain writes from event handlers.** — ADR-0010
- **`direct_foundation_write` — `FoundationType[]` mutated only by flood tick.** — ADR-0010
- **`direct_supply_write` — supply only via `GarageManager`.** — ADR-0009
- **`direct_crew_state_write` — crew progression only via `CrewRoster`.** — ADR-0013
- **`direct_upgrade_state_write` — upgrade slots only via `UpgradeSlots`.** — ADR-0014
- **`runtime_synergy_multiplier` — no runtime synergy graph;** synergies are emergent only. — ADR-0014
- **Never apply `GunDamaged` penalty to `PenBaseAp` (`init`-only);** apply only to local `pen_effective` variable per shot. — ADR-0007
- **No initiative to recompute** — the per-unit Initiative system was removed (IGOUGO, 2026-07-10); side-phase order comes from `first_mover`, not a recomputed queue. — ADR-0006
- **Never trigger Phase 3 via event-driven auto-advance.** — ADR-0006
- **No `AiPlanner` re-implementation of combat resolution logic;** always delegate to `CombatResolver`. — ADR-0008
- **No Godot `Resource` for `CrewRecord` or `UpgradeDefinition`.** — ADR-0013, ADR-0014
- **No `using Godot;` in `src/Core/Combat/`, `src/Core/Ai/`, `src/Core/Terrain/`, `src/Core/Crew/`, `src/Core/Upgrades/`, `src/Core/Campaign/`, `src/Core/Garage/`.** — CI grep enforced. — ADR-0007–0014

### Performance Guardrails

- **Shot resolution:** O(1) — four fixed steps, one optional Pcg32 draw. — ADR-0007
- **Push chains:** O(chain_length), depth cap 8. — ADR-0007
- **AI full 8-unit Veteran turn:** ≤ 100 ms on target hardware. A dedicated perf spike is REQUIRED before Production. — ADR-0008
- **AI peak memory:** ~K × horizon `BattleState` clones (~5 KB each); pooling/arena allocation recommended on mobile. — ADR-0008
- **Terrain state:** < 5 KB per battle; `Tick()` iterates ≤ 150 cells once per round. — ADR-0010
- **Campaign/garage operations:** O(tanks) at battle boundaries only; never per-frame. — ADR-0009
- **`ApplyBattleResults` (crew):** runs once per battle end over ≤ 5 tanks × 3 crew. — ADR-0013
- **Upgrade aura resolution:** bounded radius query per relevant turn, negligible at 3-tank scale. — ADR-0014
- **Full round for 3–8 tanks:** well under the 16.6 ms frame budget. — ADR-0006

---

## Presentation Layer Rules

*Applies to: `IronHex.Presentation` assembly — `BattleRenderer : Node, IBattlePresenter`,
`SceneManager`, `GameRoot`, `BoardInputTranslator`, all Control/UI nodes, shaders.*

### Required Patterns

**Scene boundary:**
- **Separate the project into three C# assemblies:** `IronHex.Foundation` (no Godot), `IronHex.Core` (no Godot), `IronHex.Presentation` (Godot SDK). — ADR-0002
- **Subscribe to `ISimulationEventBus` in `Initialize(ISimulationEventBus bus)`; unsubscribe in `_ExitTree()`.** — ADR-0002, ADR-0003, ADR-0015
- **`HexLayout` is the only class allowed to depend on `Godot.Vector2`** for screen↔hex conversion. — ADR-0001
- **`BattleRenderer` (concrete: `BattleRenderer : Node, IBattlePresenter`) buffers sim events in `Queue<SimEvent>`;** plays back via `CreateTween()` + `await ToSignal(tween, Tween.SignalName.Finished)` using a fresh `Tween` per beat. — ADR-0015
- **A `_isPlaying` gate must serialize beat playback.** — ADR-0015
- **Tween `Kill()` active tween and `Clear()` animation queue in `_ExitTree()`.** — ADR-0015
- **Animation must never feed back into or block the simulation.** — ADR-0015
- **All Godot scripts that use `[Export]` attributes or `[Signal]` delegates must be declared `partial`.** — current-best-practices.md
- **Signal delegates must use the `EventHandler` suffix:** `[Signal] public delegate void TurnStartedEventHandler(...)`. — current-best-practices.md
- **Off-thread AI planning lives in Presentation only** (Task.Run + `CallDeferred`); `AiPlanner`/`TurnOrchestrator` remain synchronous on the main thread. — ADR-0008
- **The optional Turn-Timer adapter must gate its `EndActiveTurn(TimeExpired)` call** so it never fires mid-phase-chain. — ADR-0006

**Scene management:**
- **`GameRoot` must be the only autoload;** it constructs all long-lived sim POCOs as plain C# fields off the scene tree. — ADR-0012
- **Screens must never reference `GameRoot` by name;** all dependencies arrive via `IScreen.Initialize(GameServices, context)`. — ADR-0012
- **`SceneManager.RequestTransition` follows the 7-step sequence:** raise overlay + lock input (including `BattleInputController.InputEnabled = false` for the board) → call `OnExit()` on outgoing screen → `LoadThreadedRequest` → `ChangeSceneToPacked` → await one `ProcessFrame` → `IScreen.Initialize` → release lock. — ADR-0012
- **`OnExit()` must be called before `ChangeSceneToPacked`** — while the outgoing screen is still validly in-tree. — ADR-0012
- **`_Ready()` on every `IScreen` must be synchronous** (no `await` inside it). — ADR-0012
- **`RequestTransition` must be an `async Task` wrapped in try/catch → `GD.PushError`; never `async void`.** — ADR-0012
- **Poll `LoadThreadedGetStatus` via `await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame)`;** `progress` is a pre-allocated `Godot.Collections.Array` read as `(float)progress[0]`. — ADR-0012, ADR-0015
- **`CampaignDirector`/`GarageManager`/`TurnOrchestrator` are plain C# fields on `GameRoot`, not `Node` instances.** — ADR-0012
- **Garage portrait textures must be preloaded during the battle→garage transition** via `ResourceLoader.LoadThreadedRequest()` — never cold-loaded on `Control._Ready()`. — ADR-0015

**Input:**
- **All input must be event-driven via `_UnhandledInput`/`_GuiInput`;** never per-frame `_Process` polling. — ADR-0011
- **All `InputMap` actions must be declared in `project.godot` before runtime use;** remap uses only `ActionEraseEvents`/`AddEvent`. — ADR-0011
- **Touch-to-mouse emulation must be disabled** (`Input.EmulateMouseFromTouch = false`). — ADR-0011
- **Board input is legal only during the local player's Phase 2;** `BattleInputController.InputEnabled` gates all other phases. — ADR-0011
- **Every mouse/touch action must have a keyboard equivalent.** — ADR-0011
- **All state-modifying actions must have a cancel path before commit.** — ADR-0011
- **Named `InputMap` action names must be cached as `static readonly StringName`.** — ADR-0011
- **Modal capture must use both `GrabFocus()` (keyboard/gamepad) and recursive `mouse_filter = IGNORE` (mouse).** — ADR-0011
- **All interactive `Control` targets must meet 44×44 dp minimum touch target.** — ADR-0011
- **Every screen must unsubscribe from both event-bus handlers AND C# service events** (`DeviceChanged`, `SettingsChanged`) in `OnExit()`. — ADR-0011, ADR-0012
- **The HUD `Theme` must define both focus `StyleBox` slots** (mouse-hover and keyboard/gamepad) for the 4.6 dual-focus system. `[4.6-specific]` — ADR-0011

**Rendering:**
- **Use `TileMapLayer` (not deprecated `TileMap`) with one shared TileSet atlas per layer.** — ADR-0015
- **L0–L3 board layers must be z-ordered children of a single board `CanvasLayer`.** — ADR-0015
- **`CanvasModulate` must be a child of the board `CanvasLayer`;** HUD must live on a separate `CanvasLayer`. — ADR-0015
- **Unit facing must use discrete 6-direction sprites,** not runtime rotation. — ADR-0015
- **Disabled-unit desaturation must use a single shared `ShaderMaterial`** across all desaturated units. — ADR-0015
- **Crew-death greyscale applies only to the portrait via CPU-side `modulate` tween** — not board sprites. — ADR-0015
- **All custom shaders must be pre-compiled via Shader Baker (4.5+)** to eliminate mobile first-frame stalls. — ADR-0015
- **Use `StyleBoxTexture` nine-slice for chamfered-rectangle UI elements;** `StyleBoxFlat` does not support 45° chamfers. — ADR-0015
- **Cache all `AnimationPlayer` name properties as `static readonly StringName`.** `[4.6-specific]` — ADR-0015
- **Save files: use `OS.GetUserDataDir()` in Presentation only** (never in Foundation or Core); `ISaveFileAdapter.AtomicWrite` (write-temp→rename). — ADR-0004
- **Read `res://` files using `Godot.FileAccess`** (via `GodotConfigFileLoader`). — ADR-0005
- **Place `.gdignore` in `res://assets/data/`** to prevent Godot from generating `.import` sidecar files for JSON. — ADR-0005
- **All focusable `Control` nodes must set `focus_mode = All`** and wire `focus_neighbor_*` for keyboard-only navigation. — ADR-0015
- **Icon-only controls must set `accessible_name` explicitly** (AccessKit does not infer from texture). — ADR-0015

**Node references:**
- **Cache node references in `_Ready()` via typed fields;** do not use `GetNode<T>()` in hot paths. — current-best-practices.md
- **All `[Export]` properties preferred over fields.** — current-best-practices.md
- **`FileAccess.Store*()` return value must be checked** (returns `bool` since 4.4). — current-best-practices.md

### Forbidden Approaches

- **`sim_poco_as_node` — sim POCOs must never extend `Node` or be in the scene tree.** — ADR-0012
- **`screen_pulls_from_composition_root` — screens must never pull from `GameRoot` via static access.** — ADR-0012
- **`synchronous_main_thread_scene_load` — never use blocking `ChangeSceneToFile` for heavy screens.** — ADR-0012
- **`per_frame_input_polling` — no input in `_Process`.** — ADR-0011
- **`runtime_inputmap_addaction` — no `InputMap.AddAction()` at runtime.** — ADR-0011
- **`touch_to_mouse_emulation` — must be disabled in project settings.** — ADR-0011
- **No hover-only interactions anywhere in the UI.** — ADR-0011
- **Presentation must never write simulation state** — only submit intents via `TrySubmitAction`/`EndActiveTurn`. — ADR-0002, ADR-0011
- **`light2d_on_board` — no `Light2D` on the board.** — ADR-0015
- **`screen_space_postprocess_board_tint` — board tint via `CanvasModulate`, not full-res post-process.** — ADR-0015
- **`per_node_unit_material_override` — no per-node `ShaderMaterial` override on board unit sprites** (breaks 2D batching). — ADR-0015
- **`animation_feedback_into_sim` — animation must never gate or feed back into the simulation.** — ADR-0015
- **No `GPUParticles2D` during play** (use flip-book `AnimatedSprite2D`/`SpriteFrames`). — ADR-0015
- **No additive show/hide scene architecture** (all screens resident simultaneously). — ADR-0012
- **`async void` for `RequestTransition`** — must be `async Task`. — ADR-0012
- **No L0–L3 split across sibling `CanvasLayer`s.** — ADR-0015
- **No progressive greyscale on board sprites** for crew-death beat — portrait only. — ADR-0015
- **No `TileMap`** (deprecated since 4.3; use `TileMapLayer`). — ADR-0015

### Performance Guardrails

- **Draw calls:** ≤ 1000/frame; estimated ~10–21/frame at full board with atlas-by-layer. — ADR-0015
- **Texture sub-budget:** ≤ 64 MB GPU-resident. — ADR-0015
- **Total memory ceiling:** 512 MB (mobile-constrained). — ADR-0012, ADR-0015
- **Garage UI latency:** open ≤ 100 ms / select A/B ≤ 50 ms / confirm purchase ≤ 200 ms. — ADR-0015
- **Peak scene double-resident spike:** Battle + Garage < 512 MB; `OnExit()` must null heavy refs. — ADR-0012
- **Visual input acknowledgment:** ≤ 1 frame (≤ 16 ms at 60 fps). — ADR-0011
- **One active `Tween` at a time** via `_isPlaying` gate. — ADR-0015

---

## Global Rules (All Layers)

### Naming Conventions

| Element | Convention | Example |
|---------|-----------|---------|
| Classes | PascalCase; `partial` where Godot requires | `CombatSystem`, `HexGrid` |
| Public properties/fields | PascalCase | `ArmorFront`, `InitiativeScore` |
| Private fields | `_camelCase` | `_currentHp`, `_apRemaining` |
| Signals/event delegates | PascalCase + `EventHandler` suffix | `HpChangedEventHandler`, `TurnEndedEventHandler` |
| Methods | PascalCase | `TakeDamage()`, `ResolveShot()` |
| Files | PascalCase matching class name | `CombatSystem.cs`, `HexGrid.cs` |
| Scenes/Prefabs | PascalCase matching root node | `BattleMap.tscn`, `TankUnit.tscn` |
| Constants | PascalCase | `MaxHp`, `BaseInitiative`, `SupplyCap` |

### Performance Budgets

| Target | Value |
|--------|-------|
| Target framerate | 60 fps |
| Frame budget | 16.6 ms |
| Draw calls | ≤ 1000/frame |
| Memory ceiling | 512 MB (mobile-constrained) |

### Approved Libraries / Addons

- **GdUnit4 (5.0.0)** — Godot-native C#/GDScript test framework (editor + CI). Install via Godot AssetLib.
- **System.Text.Json** (source generation) — save/config serialization; built into .NET, AOT/IL2CPP-safe.
- **Jolt 2D physics** — Godot 4.6 default; no external dependency.

### Forbidden APIs (Godot 4.6)

These APIs are deprecated or must not be used in this project:

| Forbidden | Use Instead | Since |
|-----------|------------|-------|
| `TileMap` | `TileMapLayer` | 4.3 |
| `PackedScene.instance()` | `PackedScene.instantiate()` | 4.0 |
| `yield()` | `await signal` | 4.0 |
| String-based `connect("signal", obj, "method")` | Typed signal connections | 4.0 |
| `Texture2D` in shader parameters | `Texture` base type | 4.4 |
| `duplicate()` for nested resources | `DuplicateDeep()` | 4.5 |
| `Resource.Duplicate(true)` deep copies | `Resource.DuplicateDeep()` | 4.5 |
| `$NodePath` in `_process()` | `@onready var` / cached `_Ready()` | — |
| `System.Random` (in simulation) | `Pcg32` | — |
| Reflection-based `System.Text.Json` | `[JsonSerializable]` source-gen | — |
| Non-generic `JsonStringEnumConverter` | `JsonStringEnumConverter<TEnum>` | — |
| `AnimationPlayer.CurrentAnimation` (string) | `AnimationPlayer.CurrentAnimation` (StringName) `[4.6]` | 4.6 |
| `StreamPeerTCP.*` methods | `StreamPeerSocket.*` `[4.6]` | 4.6 |
| `TCPServer.*` methods | `SocketServer.*` `[4.6]` | 4.6 |
| `Resource.Duplicate(true)` | `Resource.DuplicateDeep()` | 4.5 |

*Full list: `docs/engine-reference/godot/deprecated-apis.md`*

### Cross-Cutting Constraints

- **CI grep must assert no `using Godot;` in `src/Foundation/` or `src/Core/`.** — ADR-0001, ADR-0002
- **`IronHex.Foundation.csproj` and `IronHex.Core.csproj` must contain no `<PackageReference Include="GodotSharp"`.** — ADR-0002
- **All public APIs must have XML doc comments.** — coding-standards.md
- **All gameplay values must be data-driven (from `GameConfig`); never hardcoded.** — ADR-0005
- **All public methods must be unit-testable via dependency injection; no singletons.** — coding-standards.md
- **Test naming:** `[System][Feature]Test` class; `Test_[Scenario]_[Expected]()` methods. — coding-standards.md
- **Commits must use Conventional Commits format** (`feat:`, `fix:`, `chore:`, `docs:`, `test:`, `refactor:`) and reference story/task ID in body. — coding-standards.md
- **`rg --type gdscript` is a hard error** — always use `rg --glob "*.gd"` to search GDScript files. — current-best-practices.md
