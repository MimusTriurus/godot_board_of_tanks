# Technical Preferences

<!-- Populated by /setup-engine. Updated as the user makes decisions throughout development. -->
<!-- All agents reference this file for project-specific standards and conventions. -->

## Engine & Language

- **Engine**: Godot 4.6
- **Language**: C# (.NET 8+, primary), C++ via GDExtension (native plugins only)
- **Rendering**: Compatibility renderer (cross-platform PC + Mobile; Forward+ is overkill for 2D hex tactics)
- **Physics**: Jolt 2D (Godot 4.6 default)

## Input & Platform

<!-- Written by /setup-engine. Read by /ux-design, /ux-review, /test-setup, /team-ui, and /dev-story -->
<!-- to scope interaction specs, test helpers, and implementation to the correct input methods. -->

- **Target Platforms**: PC (Windows, macOS, Linux), Mobile (iOS, Android)
- **Input Methods**: Keyboard/Mouse, Touch
- **Primary Input**: Mouse/Keyboard (PC) / Touch (Mobile)
- **Gamepad Support**: Partial
- **Touch Support**: Full
- **Platform Notes**: Hex grid cell tap/click must work for both mouse and touch inputs. No hover-only interactions anywhere in the UI. All UI elements must be legible at mobile screen densities. Minimum touch target size: 44×44 dp.

## Naming Conventions

- **Classes**: PascalCase; `partial` where Godot requires it (e.g., `CombatSystem`, `HexGrid`, `TankController`)
- **Variables**: Public properties/fields PascalCase (`ArmorFront`, `InitiativeScore`); private fields `_camelCase` (`_currentHp`, `_apRemaining`)
- **Signals/Events**: PascalCase + `EventHandler` suffix for delegates (`HpChangedEventHandler`, `TurnEndedEventHandler`)
- **Methods**: PascalCase (`TakeDamage()`, `ResolveShot()`, `GetAdjacentHexes()`)
- **Files**: PascalCase matching class name (`CombatSystem.cs`, `HexGrid.cs`)
- **Scenes/Prefabs**: PascalCase matching root node (`BattleMap.tscn`, `TankUnit.tscn`)
- **Constants**: PascalCase (`MaxHp`, `BaseInitiative`, `SupplyCap`)

## Performance Budgets

- **Target Framerate**: 60fps
- **Frame Budget**: 16.6ms
- **Draw Calls**: ≤1000 per frame (2D hex map with 3-unit squads is well within this)
- **Memory Ceiling**: 512MB (mobile-constrained; hex map state + unit data must be lightweight)

## Testing

- **Framework**: GdUnit4 (Godot-native C# test framework; integrates with editor + CI)
- **Minimum Coverage**: 80% for gameplay logic systems (combat resolution, initiative, overkill); UI and visual systems excluded from coverage requirement
- **Required Tests**: Combat resolution formulas (penetration, overkill, crit table), initiative ordering, garage supply economy, all edge cases documented in GDDs

## Forbidden Patterns

<!-- Source of truth: docs/registry/architecture.yaml (forbidden_patterns). Mirror — keep in sync. -->

**Foundation / Core purity & determinism**
- `godot_types_in_foundation_or_core` — no `using Godot;` in `src/Foundation/` or `src/Core/` (ADR-0001/0002)
- `non_hexcoord_position_types` — hex positions only as `IronHex.Foundation.HexCoord` (ADR-0001)
- `godot_signals_in_simulation` — no `[Signal]`/`EmitSignal` in sim; use `ISimulationEventBus` (ADR-0002/0003)
- `async_in_simulation` — sim is synchronous; no `async`/`await`/threads in Core (ADR-0002)
- `system_random_in_simulation` — no `System.Random`/`Math` RNG; only the seeded `Pcg32` (ADR-0002)
- `reentrant_event_dispatch` — no raising an event while dispatching one (ADR-0003)
- `godot_resource_serialization` — saves use `System.Text.Json` source-gen, never Godot `Resource` (ADR-0004)
- `hardcoded_gameplay_values` — all balance values from `GameConfig`, never literals (ADR-0005)
- `system_io_for_res_paths` — `res://` reads via Godot `FileAccess`, not `System.IO` (ADR-0005)

**Single-writer state ownership**
- `direct_unit_hp_write` — HP/status/ammo only via `CombatResolver` (ADR-0007)
- `ai_wall_clock_search` — AI bounded by node count, never wall-clock abort (ADR-0008)
- `direct_supply_write` — supply only via `GarageManager` (clamped) (ADR-0009)
- `direct_foundation_write` — `FoundationType[]` mutated only by flood tick (ADR-0010)
- `terrain_event_subscription_mutation` — no terrain writes from event handlers (ADR-0010)
- `direct_crew_state_write` — crew progression only via `CrewRoster` (ADR-0013)
- `direct_upgrade_state_write` — upgrade slots only via `UpgradeSlots` (ADR-0014)
- `runtime_synergy_multiplier` — no runtime synergy graph; emergent only (ADR-0014)

**Rendering / Presentation**
- `light2d_on_board` — no `Light2D` on the board; flat-lit (ADR-0015)
- `screen_space_postprocess_board_tint` — board tint via `CanvasModulate`, not full-res post-process (ADR-0015)
- `per_node_unit_material_override` — shared `ShaderMaterial`, no per-node override (breaks 2D batch) (ADR-0015)
- `animation_feedback_into_sim` — animation never gates/feeds back into the sim (ADR-0015)

**Input (ADR-0011)**
- `per_frame_input_polling` — handle input in `_UnhandledInput`/`_GuiInput`, not `_Process` polling
- `runtime_inputmap_addaction` — only `ActionEraseEvents`/`AddEvent` on actions pre-declared in `project.godot`
- `touch_to_mouse_emulation` — emulate-mouse-from-touch must be disabled

**Scene management (ADR-0012)**
- `sim_poco_as_node` — sim POCOs must not extend `Node` / be in the scene tree (freed on `ChangeScene`)
- `screen_pulls_from_composition_root` — screens receive deps via `Initialize`, never pull from `GameRoot`
- `synchronous_main_thread_scene_load` — heavy screens use threaded preload, never blocking load

## Allowed Libraries / Addons

<!-- Add approved third-party dependencies here -->
<!-- Only add a library when actively integrating it, not speculatively -->
- **GdUnit4** — Godot-native C#/GDScript test framework (editor + CI). Install via Godot AssetLib. (ADR test stack)
- **System.Text.Json** (source generation) — save/config serialization; built into .NET, AOT/IL2CPP-safe (ADR-0004/0005)
- **Jolt 2D physics** — Godot 4.6 default; no external dependency

## Architecture Decisions Log

<!-- Quick reference linking to full ADRs in docs/architecture/. All Accepted 2026-05-31. -->
- **ADR-0001** Hex Coordinate System — cube coords `HexCoord` (q,r,s), flat-top, 6 axes; `HexLayout` (pixel↔hex) in Presentation only
- **ADR-0002** Deterministic Simulation Core Boundary — 3 assemblies (Foundation/Core/Presentation); `Pcg32` RNG; synchronous phase pipeline; no Godot in sim
- **ADR-0003** Event Bus Architecture — central `SimulationEventBus`; 28-event catalog; synchronous, no re-entrancy; subscribe/unsubscribe lifecycle
- **ADR-0004** Save/Load Serialization — `System.Text.Json` source-gen; 3 scopes (profile/campaign/battle); atomic write-temp→rename
- **ADR-0005** Data Config Pipeline — single `game-config.json` → `GameConfig` POCO; `ConfigLoader.Validate()` at boot; all balance data-driven
- **ADR-0006** Turn Structure Phase Pipeline — `TurnOrchestrator` driver-stepped 5-phase FSM; `TrySubmitAction`/`EndActiveTurn`; fog-filtered `GetVisibleView`
- **ADR-0007** Combat Resolution Pipeline — `CombatResolver`; 4-step deterministic shot; owns unit HP/status/ammo; `PredictShot` preview; 11 combat events
- **ADR-0008** AI Decision System — `AiPlanner`; personality→utility→goal FSM; bounded beam search; separate `Pcg32` stream; reads `VisibleBattleView`
- **ADR-0009** Campaign & Garage Persistence — `CampaignDirector` + `GarageManager`; meta-FSM + 5-step inter-battle flow; profile.json survives Game Over
- **ADR-0010** Terrain State Model — `TerrainBoard`; `FoundationType[]`+`CoverState[]`; 5 tick state machines; `IReadOnlyTerrainQuery`
- **ADR-0011** Input & Platform Architecture — InputMap + `Control` focus + `BoardInputTranslator`; intents via `TrySubmitAction`; dual-focus/AccessKit/remap
- **ADR-0012** Scene Management & Composition Root — persistent `GameRoot` autoload hosts sim POCOs off-tree; `SceneManager` threaded swap; `CampaignFlowCoordinator`
- **ADR-0013** Crew Rank Condition Tracking — `CrewRoster`; deterministic 7-priority injury; skill flags baked into init-only combat state
- **ADR-0014** Upgrade Slot State Machine — `UpgradeSlots`; per-tank 3-slot irreversible A/B; effect deltas + flag mask baked at setup; no runtime synergy graph
- **ADR-0015** Rendering/UI Architecture — 5-layer CanvasLayer stack; `BattleRenderer : IBattlePresenter` consumes events/queries, never writes sim; `CanvasModulate` tint; AccessKit

## Engine Specialists

<!-- Written by /setup-engine when engine is configured. -->
<!-- Read by /code-review, /architecture-decision, /architecture-review, and team skills -->
<!-- to know which specialist to spawn for engine-specific validation. -->

- **Primary**: godot-specialist
- **Language/Code Specialist**: godot-csharp-specialist (all .cs files — C# quality, [Signal] delegates, [Export] attributes, .csproj management, C#-specific Godot idioms)
- **Shader Specialist**: godot-shader-specialist (.gdshader files, VisualShader resources)
- **UI Specialist**: godot-specialist (no dedicated UI specialist — primary covers all Control node UI)
- **Additional Specialists**: godot-gdextension-specialist (GDExtension / native C++ bindings only — not a primary language)
- **Routing Notes**: Invoke primary (godot-specialist) for architecture decisions, ADR validation, scene structure, and cross-cutting code review. Invoke C# specialist for code quality, static typing, signal delegate patterns, and Godot 4.6 C# idioms. Invoke shader specialist for .gdshader files and visual effects. Invoke GDExtension specialist only when native extensions are required.

### File Extension Routing

<!-- Skills use this table to select the right specialist per file type. -->

| File Extension / Type | Specialist to Spawn |
|-----------------------|---------------------|
| Game code (.cs files) | godot-csharp-specialist |
| Shader / material files (.gdshader, VisualShader) | godot-shader-specialist |
| UI / screen files (Control nodes, CanvasLayer) | godot-specialist |
| Scene / prefab / level files (.tscn, .tres) | godot-specialist |
| Project config (.csproj, NuGet packages) | godot-csharp-specialist |
| Native extension / plugin files (.gdextension, C++) | godot-gdextension-specialist |
| General architecture review | godot-specialist |
