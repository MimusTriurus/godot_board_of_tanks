# ADR-0012: Scene Management & Application Composition Root

## Status
Accepted

## Date
2026-05-31

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core (scene tree / lifecycle / loading) |
| **Knowledge Risk** | LOW–MEDIUM — the scene-transition API (`SceneTree.ChangeSceneToPacked`, `ResourceLoader.LoadThreadedRequest` / `LoadThreadedGetStatus` / `LoadThreadedGet`) is stable from the training baseline; Godot 4.6 introduced no breaking change to scene swapping. Autoload persistence semantics unchanged. |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/current-best-practices.md`, ADR-0009 (campaign FSM/flow), ADR-0015 (render layers), ADR-0011 (device context / modal capture), ADR-0004 (save/resume), ADR-0005 (config load) |
| **Post-Cutoff APIs Used** | None novel. Uses stable `ResourceLoader.LoadThreadedRequest`/`LoadThreadedGetStatus`/`LoadThreadedGet`, `SceneTree.ChangeSceneToPacked`, autoload (singleton root). |
| **Verification Required** | (1) Autoload-hosted POCOs (event bus, CampaignDirector) survive `ChangeSceneToPacked` and a freed previous scene; (2) threaded preload + `LoadThreadedGetStatus` polling does not stall the frame (async, not busy-wait); (3) peak resident memory with battle assets loaded stays < 512 MB after the previous screen is freed; (4) quit during inter-battle `Formation` step resumes at `Formation` on next launch |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0009 (`CampaignDirector` meta-FSM + `InterBattleStep` + `ResumeFrom` — the transition authority); ADR-0004 (`ISaveFileAdapter` save/resume); ADR-0005 (`GameConfig` loaded once at boot); ADR-0003 (`ISimulationEventBus` — the persistent object screens subscribe to); ADR-0015 (in-scene render structure each screen owns); ADR-0011 (device context + recursive-`mouse_filter` modal/transition input lockout) — all must be Accepted before implementation |
| **Enables** | Application bootstrap; every screen-flow story (main menu → campaign → garage → battle → victory/game-over); save-resume story |
| **Blocks** | Any cross-screen navigation, battle-launch, or resume story cannot be implemented until this ADR is Accepted |
| **Ordering Note** | Pure Presentation/application-layer decision. Carries no exclusive GDD technical requirement (architecture coverage is already complete); it documents how the existing POCO simulation is hosted and how screens are swapped around it. Consumes ADR-0011's device-context + modal-capture contract. |

## Context

### Problem Statement
Iron Hex has multiple screens (Main Menu, Campaign Map, Garage / inter-battle flow,
Battle, Victory, Game Over, Settings) but the simulation is a set of **plain C# POCOs**
(`CampaignDirector`, `GarageManager`, `TurnOrchestrator`, `ISimulationEventBus`, the save
adapter, the loaded `GameConfig`) that must **outlive visual scene swaps** — a campaign run
persists as the player moves Battle ↔ Garage ↔ Campaign. No ADR defines who owns these
objects across scene changes, how a new scene is wired to them, how scene transitions are
driven (by `CampaignDirector`'s meta-FSM + the resumable `InterBattleStep` flow, ADR-0009),
how assets are preloaded to stay within the 512 MB ceiling without frame hitches, or how a
quit/resume re-enters at the saved flow step.

### Constraints
- **Dependency injection over singletons** (coding standard): systems receive dependencies; they do not reach into a global by name.
- **POCO purity** (ADR-0002): the sim objects are not `Node`s and carry no `using Godot;` — they must **not** live in the scene tree (or `ChangeScene` would free them).
- **Core knows nothing about scenes**: `CampaignDirector` (ADR-0009) must not call Godot scene APIs or reference a `ScreenId`.
- **512 MB memory ceiling**; only one heavyweight screen resident at a time.
- **Event-bus lifecycle** (ADR-0003): a screen must unsubscribe in `_ExitTree()`/`OnExit()` before it is freed.

### Requirements
- Sim objects persist across every scene swap within a session; freed scenes never strand event-bus subscriptions.
- Transitions are driven by the campaign FSM/flow, not scattered across scenes.
- Asset loads are threaded with a loading screen; input is locked during a transition.
- Quit then relaunch resumes at the exact saved `InterBattleStep`.

## Decision

A **single persistent composition root (`GameRoot`, the project's only autoload)** hosts every
long-lived object; a **`SceneManager` service** (owned by `GameRoot`) swaps the single active
screen scene beneath it and **push-injects** the sim dependencies into each new screen.

**`GameRoot` — composition root + persistent host (the one accepted autoload).**
At boot it: loads `GameConfig` (ADR-0005), constructs the `ISimulationEventBus` (ADR-0003),
the `ISaveFileAdapter` (ADR-0004), `CampaignDirector` + `GarageManager` (ADR-0009), the
ADR-0011 input/accessibility services, and the `SceneManager` + `CampaignFlowCoordinator`. These
objects live on `GameRoot` (an autoload child of `/root`, **not** of `current_scene`), so a
`ChangeSceneToPacked` that frees the old screen leaves them untouched. **Screens never read
`GameRoot` by name** — `GameRoot` *pushes* a `GameServices` bundle into each screen via
`IScreen.Initialize(...)`. (One composition-root autoload that injects dependencies is the
accepted reading of "DI over singletons"; the banned pattern is many systems pulling state from
named autoloads.)

**`SceneManager` — the transition/preload service.**
`RequestTransition(ScreenId, context)` runs an `async Task` coroutine (wrapped in try/catch →
`GD.PushError`; never bare `async void`, which would swallow an exception and strand the game
input-locked). Step order is **sequencing-critical** (see Risks — verified with godot-specialist):
1. Raise the loading overlay (lightweight persistent node on its own top `CanvasLayer`; `Layer`
   index above all screen layers per ADR-0015) and lock input via ADR-0011's recursive
   `Control` input-disable (the 4.5+ single-property recursive disable, not manual per-node iteration).
   The recursive `Control` disable does **not** silence the non-`Control` `BoardInputTranslator`
   (it listens on `_UnhandledInput`), so the lock must **also** set
   `BattleInputController.InputEnabled = false` when leaving the Battle screen (godot-specialist, re-run 6).
2. Call the **current** screen's `OnExit()` *now*, while it is still validly in-tree — it
   unsubscribes from the event bus (ADR-0003) **and from any C# service events it holds**
   (`IInputDeviceContext.DeviceChanged`, `IAccessibilitySettings.SettingsChanged` — ADR-0011), and
   **nulls its heavy resource references** (atlases, `AudioStream`s) so the imminent deferred free
   reclaims less.
3. `ResourceLoader.LoadThreadedRequest(scenePath)`; poll `LoadThreadedGetStatus(path, progress)` by
   awaiting `SceneTree.SignalName.ProcessFrame` between checks (**never** a main-thread busy-wait;
   `progress` is a pre-allocated `Godot.Collections.Array`, read as `(float)progress[0]`).
4. `LoadThreadedGet` → `ChangeSceneToPacked(packed)`. This `QueueFree()`s the old `current_scene`
   (freed at the **next idle frame** — a one-frame double-resident overlap is unavoidable; see Risks).
5. **Await one more `ProcessFrame`** so the new scene root's `_Ready()` has run before injection.
6. Call the new root's `IScreen.Initialize(services, context)` — by contract `Initialize` may now
   safely read `_Ready()`-cached node references; it stores injected deps and wires the presenter.
7. Lower the overlay / release the input lock.

Only one screen scene is resident at a time (512 MB). **Contract:** a screen must **not** call
`RequestTransition` from inside its own `_Ready()` (only from user input or a deferred event).

**`CampaignFlowCoordinator` — the Core↔scene bridge.**
`CampaignDirector` stays scene-blind: it exposes `CurrentPhase` / `CurrentStep` and raises
domain events / returns results. The `CampaignFlowCoordinator` (Presentation, owned by `GameRoot`)
observes those transitions and maps `{CampaignPhase, InterBattleStep} → ScreenId`, then calls
`SceneManager.RequestTransition`. The inter-battle steps (`Outcome → Trophies → Selection →
Formation → Preparation → InBattle`, ADR-0009) map to Garage sub-views; `InBattle` triggers the
Battle screen.

**Battle entry/exit.** On `InBattle`, the coordinator constructs the per-battle `TurnOrchestrator`
(Core) from `CampaignState` (squad + AI config from `CampaignDirector`), then `Initialize`s the
Battle scene's `BattlePresenter` (ADR-0015) with the orchestrator + event bus. On `BattleEndedEvent`,
the resulting `BattleResult` flows to `CampaignDirector.ApplyBattleResult` (ADR-0006/0009), the
Battle scene is freed, and the coordinator transitions to the `Outcome` step.

**Resume.** At boot, if a `CampaignState` exists, `GameRoot` loads it →
`CampaignDirector.ResumeFrom(state)` → coordinator reads `CurrentStep` → `SceneManager`
transitions to the matching screen. A quit mid-`Formation` resumes at `Formation`.

### Architecture Diagram
```
  /root
   └─ GameRoot (AUTOLOAD = composition root; persists across all scene swaps)
        ├─ owns POCOs (NOT in scene tree → survive ChangeScene):
        │     ISimulationEventBus · GameConfig · ISaveFileAdapter
        │     CampaignDirector · GarageManager   (ADR-0009)
        │     InputDeviceContext · AccessibilitySettings · IInputBindingStore (ADR-0011)
        ├─ SceneManager  ──RequestTransition(ScreenId)──▶ overlay+lock → prev OnExit() (null heavy refs)
        │                                                  → threaded preload → ChangeSceneToPacked (old QueueFree'd)
        │                                                  → await ProcessFrame (new _Ready ran) → IScreen.Initialize (push DI)
        ├─ CampaignFlowCoordinator  ◀─observes CampaignDirector CurrentPhase/Step─┐
        │        maps {CampaignPhase, InterBattleStep} → ScreenId ────────────────┘ (Core stays scene-blind)
        └─ LoadingOverlay (own top CanvasLayer; input locked during transition)

   current_scene = ONE IScreen at a time:  MainMenu | CampaignMap | Garage | Battle | Victory | GameOver
        (each receives GameServices via Initialize; unsubscribes in OnExit before free)
```

### Key Interfaces
```csharp
public enum ScreenId { Boot, MainMenu, CampaignMap, Garage, Battle, Victory, GameOver, Settings }

// Push-DI bundle injected into every screen. Screens never reference GameRoot by name.
public sealed class GameServices
{
    public ISimulationEventBus Events { get; init; }
    public GameConfig Config { get; init; }
    public IInputDeviceContext Input { get; init; }
    public IAccessibilitySettings Accessibility { get; init; }
    public IReadOnlyCampaignView Campaign { get; init; }   // read-only campaign/garage facade
    // Battle screen additionally receives its per-battle TurnOrchestrator via screenContext.
}

// Implemented by each screen's root Node. Implementors MUST be `partial`
// (they use [Export]/[Signal]). Lifecycle: OnExit() is called on the OUTGOING
// screen before the swap; Initialize() is called on the INCOMING screen AFTER its
// _Ready() has run (SceneManager awaits one ProcessFrame), so it may safely read
// _Ready()-cached node references.
// CONTRACT — `_Ready()` MUST be synchronous (no `await` inside it). The
// SceneManager guarantees only that the deferred `_Ready()` ran by the awaited
// ProcessFrame; a coroutine `_Ready()`'s continuations may not have resolved, so
// `Initialize` could observe half-built state (godot-specialist, re-run 6).
// CONTRACT — OnExit() MUST unsubscribe BOTH Godot signals/event-bus handlers AND
// any C# events held on injected services (IInputDeviceContext.DeviceChanged,
// IAccessibilitySettings.SettingsChanged — ADR-0011). A freed Node's C# event
// subscribers are NOT auto-disconnected and will leak / call back into a freed
// node (godot-specialist, re-run 6).
public interface IScreen
{
    void Initialize(GameServices services, object screenContext);   // post-_Ready DI injection; _Ready() must be synchronous
    void OnExit();                                                  // unsubscribe event bus + C# service events; null heavy refs
}

public interface ISceneManager
{
    void RequestTransition(ScreenId target, object context = null); // coroutine: preload→swap→inject→free
    ScreenId Current { get; }
    bool IsTransitioning { get; }
}
```

## Alternatives Considered

### Alternative 1: Additive scenes, show/hide
- **Description**: Instantiate every screen once and toggle `Visible`/`process` instead of swapping.
- **Pros**: Instant transitions; no reload; trivial state retention.
- **Cons**: All screens' assets stay resident — battle map + unit atlases + garage portraits together blow the 512 MB mobile ceiling; hidden scenes still cost memory and `_Process` discipline.
- **Rejection Reason**: Violates the memory ceiling; the game never needs two heavyweight screens at once.

### Alternative 2: Direct `ChangeSceneToFile` from each scene
- **Description**: Each screen calls `GetTree().ChangeSceneToFile(path)` itself; no manager, no composition root.
- **Pros**: Zero infrastructure.
- **Cons**: No DI re-wiring point (each scene must find the sim objects somehow → global pull / autoload coupling); no threaded preload or loading screen (synchronous load hitch); transition logic scattered and duplicated; sim-object ownership across swaps undefined; resume logic has no home.
- **Rejection Reason**: Cannot satisfy DI-over-singletons, threaded loading, or the campaign-driven/resumable transition requirements.

## Consequences

### Positive
- Sim POCOs live exactly once, off the scene tree, and survive every swap — no re-load of campaign state between screens.
- One transition authority (FSM → coordinator → `SceneManager`) instead of scattered `ChangeScene` calls.
- Push-DI keeps screens testable and free of global lookups; Core stays scene-blind.
- Threaded preload + loading overlay removes transition hitches and respects the memory ceiling.

### Negative
- A single autoload is a global; discipline is required to keep it a *composition root* (push-only) and prevent it becoming a god-object that screens pull from.
- The `CampaignFlowCoordinator` is an extra indirection between Core state and scene swaps (the cost of keeping Core scene-blind).

### Risks
- **A sim POCO accidentally made a `Node` / added to a scene** → freed on `ChangeScene`, campaign state lost. *Mitigation:* sim objects are constructed by `GameRoot` and held as plain C# fields; CI grep asserts `CampaignDirector`/`GarageManager`/`TurnOrchestrator` do not extend `Node`. Verification (1).
- **Screen fails to unsubscribe in `OnExit()`** → freed-node event callback / leak (ADR-0003 strong-ref risk). This includes **C# service events** (`IInputDeviceContext.DeviceChanged`, `IAccessibilitySettings.SettingsChanged` — ADR-0011), which are not auto-disconnected when a `Node` is freed. *Mitigation:* `SceneManager` calls `OnExit()` before free; a base-screen helper auto-unsubscribes both event-bus handlers and held C# service events; covered by the `IScreen` lifecycle contract (godot-specialist, re-run 6).
- **Coroutine `_Ready()` strands `Initialize`** → if a screen's `_Ready()` itself `await`s, the one-`ProcessFrame` gate does not guarantee its continuations ran, so `Initialize` may observe half-built state. *Mitigation:* `IScreen` contract requires `_Ready()` to be synchronous; do deferred work in `Initialize` instead (godot-specialist, re-run 6).
- **Busy-wait on `LoadThreadedGetStatus`** → frame stall during transition. *Mitigation:* poll via `await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame)`; never a synchronous loop (same rule as ADR-0011/0015).
- **Unavoidable one-frame double-resident spike** → `ChangeSceneToPacked` `QueueFree()`s the old scene; it is reclaimed at the next idle frame, so old + new briefly coexist. There is **no API to force a synchronous free**. *Mitigation:* the outgoing `OnExit()` (step 2, **before** the load) nulls heavy resource refs so the deferred free reclaims less; budget the **worst-case pairing explicitly** — Battle (largest) → Garage (next largest) must together fit < 512 MB; measure peak resident on device (Verification 3). (godot-specialist B1.)
- **`Initialize` runs before the new scene's `_Ready()`** → null `_Ready()`-cached node refs. *Mitigation:* `SceneManager` awaits one `ProcessFrame` after `ChangeSceneToPacked` before calling `Initialize` (step 5); the `IScreen` contract documents this ordering. (godot-specialist Claim 5 — was a blocking implementation ambiguity.)
- **`OnExit()` called after the swap** → invoked on an already-`QueueFree()`d node, undefined node-tree behavior. *Mitigation:* `OnExit()` runs in step 2, **before** `ChangeSceneToPacked` (step 4). (godot-specialist B4.)
- **Async boot not complete before first transition** → if `GameConfig` load or POCO construction has an async tail, a transition requested too early sees half-built services. *Mitigation:* `GameRoot` exposes a boot-ready gate; `SceneManager.RequestTransition` is a no-op (queued) until boot completes. (godot-specialist B2.)
- **Large-scene instantiation hitch** → threaded load defers disk I/O, **not** main-thread `Instantiate()` CPU cost; a complex Battle scene can still hitch on `ChangeSceneToPacked`. *Mitigation:* keep the overlay up through the swap (it is); profile Battle-scene instantiation separately from load. (godot-specialist B7.)
- **`GameRoot` becomes a pulled-from god-object** → hidden coupling, untestable screens. *Mitigation:* screens receive `GameServices` only via `Initialize`; CI grep bans `GameRoot.Instance`-style static access from screen code.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| campaign-operations.md | 5-step inter-battle flow with resume from last completed step; Battle ↔ Garage ↔ Campaign navigation in one sitting | `CampaignFlowCoordinator` maps `InterBattleStep`/`CampaignPhase` → `ScreenId`; `ResumeFrom` + boot-time transition restores the saved step |
| campaign-operations.md §5 | Victory / Game Over screens assembled from campaign data | `CampaignDirector.BuildVictoryData`/`BuildGameOverData` (ADR-0009, data only) handed to the Victory/GameOver screen via `screenContext` on transition |
| .claude/docs/technical-preferences.md | 512 MB memory ceiling; 60 fps | One screen resident at a time; threaded preload avoids load-time frame hitches |

## Performance Implications
- **CPU**: Transition cost is the asset load (off the main thread); per-frame cost is zero between transitions. Coordinator mapping is O(1) per FSM step.
- **Memory**: Bounded to one screen + the small persistent POCO set on `GameRoot`. Previous screen freed each swap.
- **Load Time**: Threaded preload with a loading overlay; perceived hitch eliminated; budget verified on device.
- **Network**: N/A.

## Migration Plan
Greenfield. Order: (1) `GameRoot` autoload + boot composition (config, bus, save adapter, campaign/garage, input services); (2) `ISceneManager` with threaded preload + loading overlay + input lockout; (3) `IScreen` base + `GameServices`; (4) `CampaignFlowCoordinator` mapping FSM/step → `ScreenId`; (5) wire each screen (MainMenu → CampaignMap → Garage → Battle → Victory/GameOver); (6) boot-time resume via `CampaignDirector.ResumeFrom`; (7) verification items on device.

## Validation Criteria
- Sim POCOs retain state across a Battle→Garage→Battle round-trip (integration test: a value set in Garage is readable after a battle).
- No screen-code path statically pulls from `GameRoot` (CI grep) — all dependencies arrive via `Initialize`.
- `CampaignDirector`/`GarageManager`/`TurnOrchestrator` do not extend `Node` (CI grep — same enforcement family as ADR-0002).
- Quit during `Formation` → relaunch resumes at `Formation` (integration test against saved `CampaignState`).
- Peak resident memory after a Garage→Battle transition (previous screen freed) is < 512 MB on the target device.
- Transition does not drop a frame below the 60 fps budget while the loading overlay is shown (threaded load, async poll).

## Related Decisions
- ADR-0009 (Campaign & Garage Persistence — FSM, `InterBattleStep`, `ResumeFrom`, Victory/GameOver data)
- ADR-0003 (Event Bus — the persistent object screens subscribe to; `_ExitTree` unsubscribe)
- ADR-0004 (Save/Load — boot-time resume; atomic writes per flow step)
- ADR-0005 (Data Config — `GameConfig` loaded once at boot on `GameRoot`)
- ADR-0011 (Input/Platform — device context + recursive `mouse_filter` transition lockout)
- ADR-0015 (Rendering/UI — each screen's in-scene render structure; `BattlePresenter` wiring)
- campaign-operations.md (inter-battle flow + Victory/Game Over)
