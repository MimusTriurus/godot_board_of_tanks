# ADR-0011: Input & Platform Architecture

## Status
Accepted

## Date
2026-05-31

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Input |
| **Knowledge Risk** | HIGH — Godot 4.6 is post-LLM-cutoff (training ≈ 4.3) |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md`, `design/ux/interaction-patterns.md`, `design/ux/accessibility-requirements.md`, `.claude/docs/technical-preferences.md` |
| **Post-Cutoff APIs Used** | Dual-focus system (4.6 — mouse/touch focus separate from keyboard/gamepad focus; note `grab_focus()` affects keyboard/gamepad focus only); AccessKit screen-reader integration on `Control` (4.5); SDL3 gamepad driver (4.5/4.6 — hotplug + OS-level mapping delegated to SDL); recursive `Control.mouse_filter` / focus disable across hierarchies (**4.5**, stable in 4.6) |
| **Verification Required** | (1) Dual-focus visual feedback renders correctly per device on touch + KB/gamepad; (2) SDL3 gamepad hotplug + remap round-trips through `InputMap`; (3) AccessKit announces focused `Control` on Windows (NVDA) and iOS (VoiceOver); (4) `InputEventScreenTouch` vs `InputEventMouseButton` disambiguation on Android (Godot emulates mouse from touch by default — must be disabled) |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0006 (TurnOrchestrator `TrySubmitAction` / `EndActiveTurn` / `EnumerateLegalActions` — the only sink for board intents); ADR-0001 (`HexLayout` screen↔`HexCoord`); ADR-0015 (`Control` tree / render-layer stack that input drives); ADR-0003 (event bus — input reads turn/phase lifecycle to know when player input is legal) — all must be Accepted before implementation |
| **Enables** | All Presentation input/HUD-interaction stories; the per-screen UX specs; `design/ux/hud.md` action-bar layout |
| **Blocks** | Any battle-map, garage, or campaign interaction story cannot be implemented until this ADR is Accepted |
| **Ordering Note** | Pure Presentation-layer decision. Carries no exclusive GDD technical requirement (architecture coverage is already complete without it); it documents the input architecture that the interaction-pattern library implies. ADR-0012 (Scene Management) consumes this layer's device-context + modal-capture contract. |

## Context

### Problem Statement
Iron Hex must accept four input methods — mouse, keyboard, touch (full), and gamepad
(partial, PC) — across three screen contexts (Battle Map, Garage, Campaign), translate
them into legal game intents, and route them **without the Presentation layer ever writing
simulation state**. No ADR currently defines how raw `InputEvent`s become
`TurnOrchestrator` submissions, how input parity is guaranteed across devices, or how the
platform/accessibility input contract (dual-focus feedback, AccessKit, reduced-motion,
remapping) is wired. `design/ux/interaction-patterns.md` (Approved) specifies the
per-pattern bindings; this ADR defines the architecture that delivers them.

### Constraints
- **Simulation purity** (ADR-0002/0015): input is `IronHex.Presentation` only; it submits
  intents via `TurnOrchestrator.TrySubmitAction` / `EndActiveTurn` and never mutates sim state.
- **Hex coordinate authority** (ADR-0001): screen→hex conversion happens **only** in `HexLayout`.
- **No hover-only affordances**; minimum 44×44 dp interactive targets; color is never the sole signal.
- **Phase-gated input** (ADR-0006): board action input is legal only during the local player's
  Phase 2; all other phases are read-only (inspect/pan still allowed).
- Touch is **full** (all screens); gamepad is **partial** (battle screen primary, per technical-preferences).

### Requirements
- Every mouse/touch action has a keyboard equivalent (input parity, interaction-patterns §Conventions).
- Visual input acknowledgment ≤ 1 frame (≤16 ms @ 60 fps).
- Every state-modifying action has a cancel path before commit.
- Remappable bindings persisted across sessions.
- Reduced-motion, screen-reader (AccessKit), and keyboard-only navigation are first-class.

## Decision

Adopt **Godot `InputMap` named actions + the built-in `Control` focus system for all
UI, plus a thin board `InputTranslator` for the hex grid.** Input is event-driven
(`_UnhandledInput` / `_GuiInput`), never per-frame polled.

**Three input planes, one rule (never write sim — submit intents):**

1. **UI plane (HUD, menus, modals)** — Standard `Control` nodes consume `_GuiInput` and use
   Godot's **focus system** for navigation. This gives keyboard/gamepad tab-navigation, the
   4.6 **dual-focus** behavior, and **AccessKit** screen-reader announcements essentially for
   free. Modal capture (Modal Card, Contextual Action Menu) uses the 4.6 **recursive
   `mouse_filter` / focus disable** to make the board untappable while a modal is open
   (interaction-patterns "When NOT to Use: inside modal overlays").

2. **Board plane (hex grid)** — A single `BoardInputTranslator` `Node` (child of the ADR-0015
   board group) handles `_UnhandledInput` for the grid: it converts the event screen position
   to a `HexCoord` via `HexLayout` (ADR-0001), disambiguates **tap vs. drag-pan** (a tap is a
   press+release within a small radius and time window; anything larger is a camera pan and
   produces no intent), and resolves the **Hex Cell Tap priority** (fire > move > inspect) by
   reading the current selection state + `TurnOrchestrator.EnumerateLegalActions(unitId)`. It
   produces a `BoardIntent` and hands it to the `BattleInputController`.

3. **Submission funnel** — `BattleInputController` maps a `BoardIntent` (or a UI command) to
   exactly one `TurnOrchestrator.TrySubmitAction(...)` / `EndActiveTurn(...)` call, gated by the
   turn/phase lifecycle it learns from the event bus (ADR-0003). `TrySubmitAction` is
   transactional (ADR-0006) — an illegal/over-budget intent is rejected and the controller
   surfaces a non-destructive "can't do that" cue rather than the board entering an invalid state.

**Platform / device context.** A `InputDeviceContext` (Presentation) tracks the **last-used
device class** (KeyboardMouse / Touch / Gamepad) by observing incoming event types. It exposes
`CurrentDevice` + a `DeviceChanged` C# event so the HUD can swap prompt glyphs and pick the
correct dual-focus visual-feedback style. Android's default touch→mouse emulation is **disabled**
(`Input.EmulateMouseFromTouch = false` equivalent project setting) so touch and mouse stay distinct.

**Accessibility plumbing (owned here, consumed elsewhere).**
- **Reduced-motion**: `InputDeviceContext`'s sibling `AccessibilitySettings` is the single source
  of the reduced-motion flag (OS hint OR in-game toggle, OR'd together). ADR-0015's animation
  layer **reads** this flag; ADR-0011 owns it.
- **AccessKit**: automatic for focusable `Control`s; icon-only controls must set `accessible_name`
  explicitly (also noted in ADR-0015). The board plane is not a `Control`, so the keyboard hex
  cursor focuses cells and emits the screen-reader strings specified per pattern in interaction-patterns.
- **Keyboard-only nav**: guaranteed by the focus system (UI) + the keyboard hex cursor (board).

**Remapping.** All bindings are declared as named `InputMap` actions in
`project.godot` (defaults). User overrides are persisted to a dedicated settings file
`input_bindings.json` at `OS.GetUserDataDir()` via the ADR-0004 `ISaveFileAdapter` (settings are
**not** a save scope — separate file, loaded at boot, applied with `InputMap.ActionEraseEvents` +
`AddEvent`). Gamepad physical-button mapping is delegated to the SDL3 driver (4.6).

### Architecture Diagram
```
   raw InputEvent (mouse / key / touch / SDL3 gamepad)
        │
        ├─ Control._GuiInput  ─────▶ Focus system (dual-focus, AccessKit) ─▶ UI command ─┐
        │   (HUD / menus / modals; recursive mouse_filter disable = modal capture)        │
        │                                                                                 ▼
        └─ BoardInputTranslator._UnhandledInput                                  BattleInputController
              │  screen pos ──HexLayout(ADR-0001)──▶ HexCoord                             │
              │  tap/drag disambiguation; priority fire>move>inspect                      │ maps to ONE
              │  reads selection + TurnOrchestrator.EnumerateLegalActions                 ▼
              └────────────────────────▶ BoardIntent ────────────▶  TurnOrchestrator.TrySubmitAction
                                                                     / EndActiveTurn   (ADR-0006)
   InputDeviceContext  ──CurrentDevice / DeviceChanged──▶ HUD glyphs + dual-focus style
   AccessibilitySettings ──ReducedMotion flag──▶ read by ADR-0015 animation layer
   (Presentation never writes sim state — only TrySubmitAction/EndActiveTurn submit intents)
```

### Key Interfaces
```csharp
// All in IronHex.Presentation. None touch simulation state.

public enum InputDeviceClass { KeyboardMouse, Touch, Gamepad }

public interface IInputDeviceContext
{
    InputDeviceClass CurrentDevice { get; }
    event Action<InputDeviceClass> DeviceChanged;   // C# event, NOT a Godot [Signal]
}

public interface IAccessibilitySettings
{
    bool ReducedMotion { get; }     // OS hint OR in-game toggle
    float IntentFlashHoldSeconds { get; }   // 0.5 default; extendable to 1.5 (a11y req)
    event Action SettingsChanged;
}

// Board intent — a request, never a state write.
public readonly record struct BoardIntent(BoardIntentKind Kind, HexCoord Target, int Axis);
public enum BoardIntentKind { Select, Move, FireAtAxis, RotateTurret, RotateHull, AmbushToggle, Inspect, Deselect }

// Rejection is explicit so the UI can show a distinct non-destructive cue per reason.
public enum SubmitResult { Accepted, IllegalAction, InsufficientAp, WrongPhase, NoActiveUnit }

// The single submission funnel.
public interface IBattleInputController
{
    // Never mutates state on rejection; returns WHY so the HUD picks the right "can't do that" cue.
    SubmitResult TrySubmit(BoardIntent intent);
    void RequestEndUnitTurn();
    void RequestEndPlayerTurn();          // → TurnOrchestrator.EndActiveTurn
    bool InputEnabled { get; }            // false outside the local player's Phase 2
}

// Remap persistence (uses ADR-0004 ISaveFileAdapter; NOT a save scope).
public interface IInputBindingStore
{
    void LoadAndApply();                  // input_bindings.json → InputMap
    void Save(IReadOnlyDictionary<StringName, InputEvent[]> overrides);
}
```

## Alternatives Considered

### Alternative 1: Central InputManager autoload
- **Description**: One autoload singleton polls `Input` each frame and dispatches every event to the active screen, bypassing the `Control` focus system.
- **Pros**: Single funnel; one place to reason about all input.
- **Cons**: Reinvents focus traversal, dual-focus, and AccessKit (which the `Control` system gives for free); per-frame polling wastes the frame budget; autoload coupling makes input untestable in isolation (violates DI coding standard).
- **Rejection Reason**: Throws away the engine's mature, accessibility-integrated UI input for a hand-rolled funnel — strictly worse on the project's accessibility and testability requirements.

### Alternative 2: Per-screen ad-hoc `_Input` handlers
- **Description**: Each screen writes its own `_Input` / `_UnhandledInput` with no shared abstraction or named-action layer.
- **Pros**: Minimal upfront structure; fast to prototype.
- **Cons**: No input-parity guarantee (easy to add a mouse path and forget the keyboard one); bindings hardcoded per screen → no remapping; duplicated tap/drag and priority logic; drift from interaction-patterns.md.
- **Rejection Reason**: Cannot guarantee the input-parity, remap, and cancellation conventions the Approved interaction-pattern library mandates.

## Consequences

### Positive
- Dual-focus, AccessKit, and keyboard/gamepad navigation come from the engine, not custom code.
- Named `InputMap` actions make remapping and input parity structural, not per-screen discipline.
- The `TrySubmitAction` funnel makes "Presentation never writes sim" enforceable and testable.
- Tap/drag disambiguation + modal capture are defined once, reused by every battle pattern.

### Negative
- Two input planes (Control focus vs. board translator) — contributors must know which plane a given interaction belongs to.
- The board plane is not a `Control`, so its accessibility (keyboard hex cursor + screen-reader strings) is hand-built, not inherited.

### Risks
- **Android touch→mouse emulation left on** → duplicate/contradictory events. *Mitigation:* disable emulation in project settings; assert distinct event types in a smoke test.
- **SDL3 gamepad remap differs from training-data `InputMap` assumptions** → bindings don't round-trip. *Mitigation:* Verification item (2); test hotplug + remap on a real pad before gamepad stories.
- **Tap/drag thresholds wrong on high-DPI mobile** → pans register as taps or vice-versa. *Mitigation:* thresholds are tuning knobs (dp-relative, not px); validate on a physical device.
- **Dual-focus feedback inconsistent across devices** → focus invisible on one input class. *Mitigation:* Verification item (1); per-device focus-style review at the a11y gate.
- **HUD Theme missing one dual-focus slot (4.6)** → in 4.6 the Theme has separate `StyleBox` slots for mouse-hover focus vs. keyboard/gamepad focus; filling only one renders that focus path invisible. *Mitigation:* the HUD `Theme` must define **both** focus `StyleBox`es; reviewed against both input methods at the a11y gate (godot-specialist B3).
- **`GrabFocus()` redirects keyboard/gamepad focus only (4.6)** → forcing focus onto a modal's first control does not move mouse focus. *Mitigation:* modal capture uses **both** `GrabFocus()` (keyboard/gamepad) **and** recursive `mouse_filter = IGNORE` (mouse) — both are required for full lockout (godot-specialist B4).
- **Board inside a `SubViewport` swallows input silently** → if ADR-0015 places the board group under a `SubViewportContainer`, `BoardInputTranslator._UnhandledInput` receives nothing unless `SubViewport.HandleInputLocally` is configured. *Mitigation:* confirm the ADR-0015 scene structure before implementing the translator; smoke-test asserts a board tap reaches the translator (godot-specialist B5).
- **Runtime `InputMap.AddAction` not persisted** → remap must only `ActionEraseEvents` + `AddEvent` on actions pre-declared in `project.godot`; `AddAction()` at runtime does not survive export. *Mitigation:* CI grep bans `InputMap.AddAction` outside init tooling (godot-specialist B1).
- **`InputDeviceContext` glyph thrash** → mouse-move + touch in the same frame could fire `DeviceChanged` repeatedly. *Mitigation:* only fire on an actual device-class transition (debounce).
- **C# service events leak across scene swaps** → `DeviceChanged` / `SettingsChanged` are C# events (not Godot `[Signal]`s); a screen `Node` freed by `ChangeSceneToPacked` is **not** auto-disconnected, so a surviving subscription calls back into a freed node. *Mitigation:* every screen unsubscribes these in `OnExit()` per the ADR-0012 `IScreen` lifecycle contract; the base-screen helper auto-unsubscribes (godot-specialist, re-run 6).
- **Per-event `StringName` allocation in input hot paths** → `BattleInputController` / `BoardInputTranslator` check named `InputMap` actions on every input event; passing C# `string` literals re-allocates a `StringName` each call. *Mitigation:* cache each action name as a `static readonly StringName` (micro-optimization; godot-specialist, re-run 6).
- **Per-action gamepad deadzone dropped on remap** → `IInputBindingStore.Save` carries `InputEvent[]` but not `ActionSetDeadzone` values. *Mitigation:* low severity (turn-based, partial gamepad); revisit the store schema if axis-based navigation is added (godot-specialist B2).

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| design/ux/interaction-patterns.md | Per-pattern mouse/touch/keyboard/gamepad bindings; input parity; ≤1-frame ack; cancel-before-commit; 44×44 dp | Named `InputMap` actions + `Control` focus deliver parity & cancel paths; event-driven handling meets the latency budget; board translator enforces tap targets |
| design/ux/accessibility-requirements.md | Keyboard-only nav; reduced-motion; screen reader; extendable intent-flash hold | Focus system + keyboard hex cursor; `AccessibilitySettings.ReducedMotion` source; AccessKit on Controls; `IntentFlashHoldSeconds` |
| turn-structure.md | Phase 2 is input-driven; transactional action submission | `BattleInputController` funnels intents to `TurnOrchestrator.TrySubmitAction` / `EndActiveTurn`; `InputEnabled` gates non-Phase-2 |
| .claude/docs/technical-preferences.md | Touch full, gamepad partial, no hover-only, mobile legibility | `InputDeviceContext` device classing; SDL3 gamepad scope; no hover-dependent paths; tap/drag for touch |

## Performance Implications
- **CPU**: Negligible — event-driven (`_UnhandledInput`/`_GuiInput`), no per-frame polling. Tap/drag disambiguation is O(1) per event.
- **Memory**: Trivial — a device-context flag, an accessibility-settings record, and the `InputMap` action set.
- **Load Time**: One `input_bindings.json` read at boot (small; via `ISaveFileAdapter`).
- **Network**: N/A (single-player).

## Migration Plan
Greenfield Presentation layer — no existing input code. Implementation order: (1) declare named
`InputMap` actions in `project.godot` + disable touch→mouse emulation; (2) `InputDeviceContext` +
`AccessibilitySettings`; (3) `IInputBindingStore` over the ADR-0004 adapter; (4) `BoardInputTranslator`
+ `BattleInputController` against the ADR-0006 `TurnOrchestrator` interface; (5) wire HUD `Control`
focus + modal capture; (6) verification items on a physical Android device + a gamepad.

## Validation Criteria
- Every interaction-patterns.md pattern is reachable by keyboard alone (parity audit).
- No code path in `IronHex.Presentation` input classes references a simulation mutator (CI grep, same enforcement as ADR-0002).
- `TrySubmit` returning any non-`Accepted` result leaves board + sim state unchanged (unit test against a fake `TurnOrchestrator`).
- Remap round-trips: change a binding → save → reboot → binding persists (integration test).
- On Android, a touch produces `InputEventScreenTouch` and **not** an emulated `InputEventMouseButton`.
- Reduced-motion toggle flips `AccessibilitySettings.ReducedMotion`, observed by the ADR-0015 animation layer.

## Related Decisions
- ADR-0001 (Hex Coordinate System — `HexLayout` screen↔hex)
- ADR-0006 (Turn Structure Phase Pipeline — `TrySubmitAction` / `EndActiveTurn` / `EnumerateLegalActions`)
- ADR-0015 (Rendering/UI — `Control` tree, render layers, reads `ReducedMotion`)
- ADR-0003 (Event Bus — turn/phase lifecycle that gates `InputEnabled`)
- ADR-0004 (Save/Load — `ISaveFileAdapter` reused for `input_bindings.json`)
- ADR-0012 (Scene Management — consumes device context + modal-capture contract) [planned]
- design/ux/interaction-patterns.md; design/ux/accessibility-requirements.md
