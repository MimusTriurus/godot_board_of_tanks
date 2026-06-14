# ADR-0015: Rendering & UI Architecture (Presentation Layer)

## Status
Accepted

## Date
2026-05-31

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Rendering / UI |
| **Knowledge Risk** | HIGH — Godot 4.6 is post-LLM-cutoff; rendering & UI both changed in 4.4–4.6 |
| **References Consulted** | `docs/engine-reference/godot/modules/rendering.md`, `docs/engine-reference/godot/modules/ui.md`, `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md`, `design/art/art-bible.md` |
| **Post-Cutoff APIs Used** | `TileMapLayer` (4.3+ replacement for `TileMap`); 4.6 dual-focus system; AccessKit screen reader (4.5); Shader Baker (4.5); `CanvasModulate`; Compatibility renderer (OpenGL 3.3 / WebGL 2). TFM: single `net9.0` / `net9.0-android` per ADR-0004 — `IronHex.Presentation.csproj` (first `Godot.NET.Sdk` assembly) targets `net9.0` (`net9.0-android` for the Android export). |
| **Verification Required** | (1) `TileMapLayer` tile rotation is **90°-only** — confirm hex 60° road/asymmetric orientations are authored as separate atlas frames. (2) Confirm StyleBoxTexture nine-slice renders chamfer crisply at mobile density. (3) Confirm shared desaturation `ShaderMaterial` does not break 2D batch under Compatibility. (4) Confirm Garage portrait preload via `ResourceLoader.LoadThreadedRequest()` holds the ≤100ms open budget on a reference mobile device. (5) Confirm `CanvasModulate` board tint does not bleed onto the HUD CanvasLayer. (6) Bake all custom shaders via Shader Baker; confirm no first-frame mobile stall. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0002 (Deterministic Simulation Core Boundary), ADR-0003 (Event Bus Architecture) — both must be Accepted before this is implemented. Reads (does not depend on acceptance of): ADR-0010 (Terrain State Model — `IReadOnlyTerrainQuery`), ADR-0007 (Combat Resolution — `IReadOnlyBoardQuery`), ADR-0005 (Data Config Pipeline — visual config). |
| **Enables** | Presentation / UI epics; the HUD spec (`design/ux/hud.md`); per-screen UX implementation. |
| **Blocks** | All Presentation/UI/VFX implementation stories; closes the final architecture coverage gap before the Pre-Production gate. |
| **Ordering Note** | Related-but-unwritten ADR-0011 (Input/Platform) and ADR-0012 (Scene Management) carry no exclusive TRs and do not block this ADR. This ADR defines the rendering boundary; input mapping and scene-flow detail remain their responsibility. If 0011/0012 are written later, they consume this ADR's layer contract, not vice-versa. |

## Context

### Problem Statement
The Iron Hex simulation core (ADR-0001–0014) is complete and deliberately engine-isolated: pure C# POCOs in `IronHex.Foundation`/`IronHex.Core`, raising `readonly record struct` events over `ISimulationEventBus`, with no Godot dependency. What is undefined is the **Presentation layer**: how the hex board, terrain, units, HUD, threat overlays, and VFX are actually rendered in Godot 4.6 — and how that layer consumes the simulation without violating the determinism boundary. This is the last architecture coverage gap before Pre-Production (it closes `TR-upgrades-synergies-012` and the four presentation partials `combat-015`, `ai-013`, `ai-014`, `campaign-012`).

### Constraints
- **Engine:** Godot 4.6, **Compatibility renderer** (OpenGL 3.3 / WebGL 2 — chosen for cross-platform PC + Mobile; not Forward+).
- **Performance:** 60fps / 16.6ms; ≤1000 draw calls/frame; 512MB total memory ceiling (mobile-constrained), 64MB texture sub-budget (art bible §8.B.1).
- **Determinism boundary (ADR-0002):** Presentation may **read** sim state via read-only query interfaces and **subscribe** to events; it must **never** write sim state (`direct_unit_hp_write`, `direct_supply_write`, `direct_*_state_write` are forbidden) and must never use Godot `[Signal]` for simulation events.
- **Input/Accessibility:** PC (mouse/keyboard) + Mobile (touch), 44×44 dp touch targets, **no hover-only interactions**, keyboard-only navigation, WCAG 2.1 AA, AccessKit screen reader (`design/ux/accessibility-requirements.md`).
- **Visual contracts:** the art bible (`design/art/art-bible.md`) — semantic color palette, chamfered-rectangle UI grammar, Nearest filtering (Linear portraits), atlas-by-render-layer, no `Light2D`, flip-book VFX, ≤0.5s consequence beats.

### Requirements
- Render the full hex board (9×9–11×11), Foundation + Cover terrain, up to ~12 units (+wrecks), threat-ray/selection overlays, and the HUD within the draw-call and frame budgets.
- Consume `ISimulationEventBus` events and `IReadOnlyBoardQuery`/`IReadOnlyTerrainQuery` reads only; zero sim-state writes.
- Decouple animation playback from logic resolution (`TR-combat-015`): the sim resolves instantly and synchronously; the Presentation plays the resulting events over wall-clock time without perturbing the sim.
- Render AI intent icon + "Why?" + battle log (`TR-ai-013`) and the debug overlay (`TR-ai-014`); the victory-narrative renderer (`TR-campaign-012`); Garage UI within latency budgets (`TR-upgrades-012`: open ≤100ms / select ≤50ms / confirm ≤200ms).

## Decision

Adopt **Approach A — Godot node composition** for the Presentation layer, structured as a layered `CanvasLayer` stack that consumes the simulation through the ADR-0002/0003 boundary.

### Render Layer Stack (draw order, bottom → top)

| Layer | Node | Content |
|-------|------|---------|
| **L0 — Terrain** | `TileMapLayer` (one shared TileSet atlas) | Foundation tiles (open/road/forest/urban/water/ruins) |
| **L1 — Cover** | `TileMapLayer` (one shared atlas) | Cover overlays (fire/flood/smoke/brokencover/minefield) as semi-transparent tiles |
| **L2 — Board Overlays** | custom `Node2D` with `_Draw()` | Threat rays, selection brackets, move/fire-range — procedurally drawn (hard full-opacity lines for rays per art bible §3.3) |
| **L3 — Units** | `Node2D` per unit: base `Sprite2D` + composited damage-overlay `Sprite2D` children | Tank sprites, facing, damage states, faction markers |
| **L4 — HUD** | `Control` tree on its own `CanvasLayer` | Screen-space tactical-console HUD (separate batch group — accepted) |

The four board layers (L0–L3) are **z-ordered children of a single board `CanvasLayer`** (one canvas), not four independent CanvasLayers. A `CanvasModulate` node is a **child of that board `CanvasLayer`** and drives board temperature shifts (planning cool-neutral, garage warm, death blue-grey per art bible §2/§4). A `CanvasModulate` only affects the canvas of its own `CanvasLayer`, so this single node tints L0–L3 uniformly. The HUD (L4) lives on a **separate** `CanvasLayer` (a different canvas) the `CanvasModulate` cannot reach — so the tint never bleeds onto the HUD. (A `CanvasModulate` placed on one of four sibling board CanvasLayers would tint only that one layer — hence the single-board-canvas structure.)

### Terrain & Cover
`TileMapLayer` (the 4.3+ replacement for the deprecated `TileMap`), one shared TileSet atlas per layer → one batch per layer regardless of map size. **`TileMapLayer` atlas-tile rotation is 90°-only**; hex facing needs 60° increments, so directional road / asymmetric tiles are authored as **six separate atlas frames** (overriding the art-bible §8.D item 8 hope of rotating one asset). 90°-only rotation may still be used for axis-aligned urban building footprints. (Note: Godot 4.6 added free rotation for *scene* tiles, but Iron Hex roads are *atlas* tiles — the 90°-only limit still applies; do not assume the 4.6 changelog's scene-tile rotation covers them.)

### Units
One `Node2D` per unit holding a base `Sprite2D` plus additive damage-overlay `Sprite2D` children (per art bible §5.2). Facing uses **discrete 6-direction sprites**, not runtime rotation (runtime rotation aliases the flat sprite at the 32×32 mobile floor and muddies the silhouette read; batching is identical since both share the atlas). The disabled-state desaturation uses a **single shared `ShaderMaterial`** (not a per-node material override) to preserve 2D batching. Board-unit desaturation is a **binary** state (disabled on / enabled off): all desaturated units share the same uniform value, so the one material instance is sufficient and the batch is never broken. Any *progressive* per-unit greyscale (the crew-death beat) is confined to the illustrated **portrait** as a CPU-side `modulate` tween (art bible §5.3) and never applied to board sprites — so no per-instance board `ShaderMaterial` is ever required. The shader sampler parameter is typed `Texture` (not `Texture2D`, changed in 4.4).

### Simulation → Presentation Consumption
Presentation nodes receive the `ISimulationEventBus` via an `Initialize(bus)` call before being added to the tree (per ADR-0003), subscribe to the concrete C# delegate events, and **unsubscribe in `_ExitTree()`** (required — prevents freed-node callbacks). Board/terrain reads go through `IReadOnlyBoardQuery` / `IReadOnlyTerrainQuery`. The Presentation assembly has no reference to the simulation's `internal Raise*`/mutation surface, so "never write sim state" is enforced at the compile boundary.

### Animation / Logic Decoupling (TR-combat-015)
The simulation resolves a turn instantly and synchronously and emits its events; the Presentation buffers them in a `Queue<SimEvent>` drained by a coroutine-style processor that plays each beat over wall-clock time via `CreateTween()` + `await ToSignal(tween, Tween.SignalName.Finished)` (a fresh `Tween` per beat — never reused). A `_isPlaying` gate serializes beats. On `BattleEndedEvent` and before `_ExitTree()`, the queue is `Clear()`-ed to prevent stale-event processing on freed nodes. Animation duration never feeds back into the sim — the simulation's outcome is already final when the first frame plays.

### VFX, Lighting, Shaders
VFX are flip-book `AnimatedSprite2D` / `SpriteFrames` (no `GPUParticles2D` clouds during play, per art bible §1). Board temperature = `CanvasModulate` (no screen-space post-process shader). **No `Light2D`** — flat lighting; muzzle flash and garage warmth are sprite overlays / modulate. All custom shaders (desaturation, drain) are pre-compiled via the **4.5 Shader Baker** to avoid first-frame mobile stalls; the crew-death portrait greyscale drain is a CPU-side `modulate` animation, not a fragment shader.

### HUD & Input
The HUD is a `Control` tree with a custom `Theme`. Chamfered-rectangle elements (art bible §3.3) use **`StyleBoxTexture` nine-slice** assets (Godot 4.6 `StyleBoxFlat` supports only rounded corners, not 45° chamfers) — consistent with the nine-slice UI assets already planned in art bible §8.A. The HUD honors the **4.6 dual-focus system** (keyboard/gamepad focus is separate from mouse/touch): all interactive controls set `focus_mode = All`, use `focus_neighbor_*` wiring and `grab_focus()` for keyboard-only nav, and never rely on hover. **AccessKit** screen-reader support requires `accessible_name` set explicitly on icon-only controls (it is not inferred from texture content).

### Garage UI Latency (TR-upgrades-012)
Targets open ≤100ms / select ≤50ms / confirm ≤200ms with a `Control`-tree UI. Portrait textures for the current roster are **preloaded during the battle→garage transition** via `ResourceLoader.LoadThreadedRequest()` — never cold-loaded on `Control._Ready()`, which can spike 20–80ms on mobile and break the open budget. The preload is gated by **async** polling of `LoadThreadedGetStatus()` (await `SceneTree.SignalName.ProcessFrame` between checks; `progress` is a pre-allocated `Godot.Collections.Array`, read as `(float)progress[0]`) — **never a main-thread busy-wait** — before the garage scene opens. (This preload runs inside the ADR-0012 `SceneManager` transition coroutine.)

### Key Interfaces

```csharp
// Presentation consumes the existing Foundation boundary (ADR-0002/0003):
//   ISimulationEventBus  — subscribe in Initialize(bus); unsubscribe in _ExitTree()
//   IReadOnlyBoardQuery  — unit/board reads (no writes)
//   IReadOnlyTerrainQuery — terrain reads (ADR-0010)

// Presentation-internal: animation queue draining sim events over wall-clock.
// The concrete node is `BattleRenderer : Node, IBattlePresenter` — unifying the
// `BattleRenderer` name used in ADR-0002/0003/0010 code examples with this interface.
public interface IBattlePresenter
{
    void Initialize(ISimulationEventBus bus, IReadOnlyBoardQuery board,
                    IReadOnlyTerrainQuery terrain);
    // events are buffered and played; the sim is never called back into.
}
```

### Architecture Diagram

```
IronHex.Core (sim)                IronHex.Presentation (Godot.NET.Sdk)
─────────────────                 ─────────────────────────────────────
TurnOrchestrator ──raises──▶ ISimulationEventBus
                                     │ (subscribe / _ExitTree unsubscribe)
                                     ▼
                              Queue<SimEvent>  ──Tween beats──▶ render
   IReadOnlyBoardQuery   ◀──reads── BattlePresenter
   IReadOnlyTerrainQuery ◀──reads──     │
                                        ├─ CanvasLayer "Board" (one canvas) ── CanvasModulate (tints L0–L3 only)
                                        │     ├─ L0 TileMapLayer (terrain)                                    z_index 0
                                        │     ├─ L1 TileMapLayer (cover)                                      z_index 1
                                        │     ├─ L2 Node2D _Draw (rays/brackets)                              z_index 2
                                        │     └─ L3 Node2D units (Sprite2D + overlays, shared ShaderMaterial) z_index 3
                                        └─ CanvasLayer "HUD" (separate canvas) Control (StyleBoxTexture, dual-focus, AccessKit)
                                              (CanvasModulate cannot reach a different canvas — HUD untinted)
   (Presentation never writes sim state — enforced at the assembly boundary)
```

## Alternatives Considered

### Alternative 1: Single custom-drawn canvas (`RenderingServer` / one big `_Draw`)
- **Description:** Draw the entire board, units, and overlays immediately from one Node2D `_Draw()` / `RenderingServer` calls; minimal scene nodes.
- **Pros:** Maximum control; minimal node overhead; single batch in principle.
- **Cons:** Reinvents `TileMapLayer` atlas batching and culling by hand; loses editor tooling, the TileSet workflow, and `AnimatedSprite2D`; harder to maintain; no free Control/Theme/AccessKit for the HUD.
- **Rejection Reason:** Throws away Godot's mature 2D tooling for a hand-rolled renderer with no draw-call benefit at our scale (~10–21 calls/frame either way). Higher risk, lower velocity.

### Alternative 2: Hybrid (TileMapLayer terrain + nodes + `_Draw` only for procedural overlays)
- **Description:** Same as Approach A but framed as a distinct "hybrid."
- **Pros / Cons:** Functionally identical to A — A already uses `TileMapLayer` for tiles, nodes for units/HUD, and `_Draw` only for the procedural overlay layer (L2).
- **Rejection Reason:** Not a separate approach; it *is* Approach A. Folded in.

## Consequences

### Positive
- Idiomatic Godot 4.6 2D — leverages `TileMapLayer`, `Control`/`Theme`, `AnimatedSprite2D`, AccessKit, Shader Baker.
- Clean determinism boundary: Presentation compiles against read-only queries + event bus only; sim writes are impossible by construction.
- Draw-call budget is comfortable (~10–21/frame estimate, art bible §8.B.3) — atlas-by-layer keeps texture binds to ~4.
- Animation decoupling makes the sim independently testable and replay-stable while the Presentation animates freely.
- Accessibility (dual-focus, AccessKit, no-hover) is engine-supported and designed in from the start.

### Negative
- Six authored road/asymmetric orientations per directional tile (no 60° rotation) — more art assets than the art-bible's rotation hope.
- Chamfered UI requires authored nine-slice textures rather than a built-in StyleBox property — more UI art, but already planned in art bible §8.A.
- HUD on a separate CanvasLayer is a distinct batch group (accepted, unavoidable).

### Risks
- **`TileMapLayer` rotation is 90°-only** — hex 60° orientations must be separate atlas frames. *Mitigation:* author 6 frames for directional tiles; reserve rotation for axis-aligned urban footprints. (No engine workaround.)
- **`StyleBoxFlat` has no chamfer** — *Mitigation:* `StyleBoxTexture` nine-slice (chosen) per art bible §8.A.
- **Garage portrait cold-load spikes (20–80ms mobile)** — *Mitigation:* preload via `ResourceLoader.LoadThreadedRequest()` on the battle→garage transition.
- **`CanvasModulate` tint bleeding onto HUD / not tinting all board layers** — *Mitigation:* the four board layers (L0–L3) are z-ordered children of a **single** board `CanvasLayer`, and `CanvasModulate` is a child of that board layer — so it tints exactly that one canvas (L0–L3) uniformly. The HUD lives on a **separate** `CanvasLayer`, which a `CanvasModulate` cannot reach (it only affects its own canvas), so the tint never bleeds onto L4. Do **not** split L0–L3 across multiple sibling CanvasLayers — one `CanvasModulate` cannot tint more than its own canvas. Verify in the scene tree.
- **Stale events on freed nodes** — *Mitigation:* `Clear()` the anim queue on `BattleEndedEvent` and before `_ExitTree()`; **`Kill()` the active in-flight `Tween` in `_ExitTree()`** (a live tween finishing after teardown would call back into a freed node — `Clear()`-ing the queue alone does not stop the running beat); always unsubscribe from the bus in `_ExitTree()`.
- **AccessKit names not inferred** — *Mitigation:* set `accessible_name` explicitly on every icon-only control (implementation checklist item).
- **API drift (4.4–4.6):** `AnimationPlayer` name properties return/accept `StringName` (cache as `static readonly StringName`); shader texture params are `Texture` not `Texture2D`; `Resource.Duplicate(true)` no longer deep-copies external resources (use `DuplicateDeep()` if garage-preview clones a stat `Resource`).

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| combat-system.md | TR-combat-system-015 — animation budgets decoupled from logic | Presentation render-queue plays buffered sim events over wall-clock (≤0.5s beats); sim resolves instantly and is never blocked or perturbed |
| ai-system.md | TR-ai-system-013 — intent icon + "Why?" + battle log render | L2 `_Draw`/HUD render the intent icon (Event Accent color, art bible §7.C-7); "Why?" + log are Control panels reading event/log data |
| ai-system.md | TR-ai-system-014 — debug overlay (non-shipped) | Optional L2 overlay node toggled off in shipped builds |
| campaign-operations.md | TR-campaign-operations-012 — victory-narrative renderer | Control-tree victory screen consumes `BattleEndedEvent` + campaign data (data side ADR-0009) |
| upgrades-synergies.md | TR-upgrades-synergies-012 — Garage UI input-latency budgets | Control-tree Garage with portrait preload; open ≤100ms / select ≤50ms / confirm ≤200ms |
| terrain.md / tank-classes.md / turn-structure.md | Board, unit, and phase rendering | TileMapLayer terrain/cover, Sprite2D units with 6-facing silhouettes, phase-driven CanvasModulate states |

## Performance Implications
- **CPU:** Low. Event-driven rendering; no per-frame sim polling. Animation queue is one active Tween at a time.
- **Memory:** Within the 64MB texture sub-budget (art bible §8.B.1) — ~4.2MB uncompressed art, <1.5MB GPU-resident compressed. Garage portrait preload is transient (~750KB–1.1MB).
- **Load Time:** Battle→garage transition does threaded portrait preload (gated) to protect the ≤100ms open budget. Shader Baker removes first-frame compile stalls.
- **Draw calls:** ~10–21/frame at full board (art bible §8.B.3) vs. the ≤1000 budget — large headroom; atlas-by-layer keeps binds to ~4.
- **Network:** N/A (single-player).

## Migration Plan
Greenfield — no existing Presentation code. New `IronHex.Presentation` scenes/nodes are authored against the existing Foundation interfaces. No migration of prior code required.

## Validation Criteria
1. Full-board frame holds 60fps / ≤1000 draw calls on a reference mobile device (profile a 11×11 map, 6 units, all cover types, 2 active threat rays).
2. Foundation/Core unit tests still run headless (no Godot) — Presentation adds no upward dependency.
3. Garage opens ≤100ms / select ≤50ms / confirm ≤200ms on the reference mobile device with portraits preloaded.
4. Keyboard-only playthrough of one battle + garage with no hover dependence; AccessKit reads all interactive controls.
5. A resolved turn animates fully while a determinism replay of the same seed produces identical sim state (animation does not perturb the sim).
6. The six `TileMapLayer` verify-checklist items (Engine Compatibility above) are confirmed against Godot 4.6 before the first Presentation story is marked Done.

## Related Decisions
- ADR-0002 — Deterministic Simulation Core Boundary (the boundary this ADR consumes)
- ADR-0003 — Event Bus Architecture (`ISimulationEventBus` consumption)
- ADR-0010 — Terrain State Model (`IReadOnlyTerrainQuery`)
- ADR-0005 — Data Config Pipeline (visual config values)
- ADR-0009 — Campaign & Garage Persistence (data side of the victory renderer + garage)
- ADR-0011 (Input/Platform) and ADR-0012 (Scene Management) — planned, will consume this layer contract
- `design/art/art-bible.md` — the visual contracts this ADR implements
