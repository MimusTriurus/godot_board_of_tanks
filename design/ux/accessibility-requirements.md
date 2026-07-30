# Accessibility Requirements — Iron Hex

> **Status**: Approved
> **Author**: Studio + ux-designer
> **Last Updated**: 2026-05-31
> **Tier Committed**: WCAG 2.1 Level AA

---

## Overview

Iron Hex commits to **WCAG 2.1 Level AA** as its accessibility baseline. These requirements apply to all player-facing screens and interactions. Engine: Godot 4.6 (AccessKit integration available in 4.5+, confirmed present in 4.6).

Target inputs: Keyboard/Mouse (PC primary), Full Touch (Mobile), Partial Gamepad. Requirements are scoped to these input methods.

---

## In Scope

- All battle-map UI elements (HUD, action menus, info panels, status strip)
- All Garage UI elements (squad builder, supply display, upgrade cards)
- All Campaign screens (mission select, branch choice, inter-battle flow)
- Victory, Game Over, and any full-screen overlay

## Out of Scope (by exception)

- **Gameplay graphics (hex grid, tank sprites, VFX)**: Visual game elements (terrain, unit positions, fire effects) are NOT required to meet contrast or text-alternative requirements. These are core game content, not UI. However, Readability Pillar design already demands high-contrast grid legibility as a game design goal.
- **Screen reader announcements of mid-battle game state**: Full real-time board state narration (all unit positions on every tick) is out of scope for MVP. Focused-unit and focused-hex announcements (Tap-to-Inspect) are IN scope.
- **Subtitle/closed captioning**: No voice-over or significant audio-only narrative in the MVP scope.

---

## Visual Requirements

### 1. Contrast

| Element Type | Minimum Contrast Ratio | Standard |
|---|---|---|
| Body text and UI labels | 4.5:1 | WCAG 1.4.3 AA |
| Large text (≥ 18pt or ≥ 14pt bold) | 3:1 | WCAG 1.4.3 AA |
| UI component boundaries (buttons, inputs, focus indicators) | 3:1 against adjacent background | WCAG 1.4.11 AA |
| Graphical icons that convey meaning | 3:1 | WCAG 1.4.11 AA |

All contrast ratios measured against the actual rendered background in the default visual style.

### 2. Color Independence

No information may be conveyed by color alone. Every color-coded state must also communicate its meaning through one of: shape, icon, label, animation, or position.

**Iron Hex examples**:
- Move range highlighted in blue AND marked with a distinct tile pattern or icon, not only by color
- Fire range highlighted in red AND marked with a target indicator, not only by color
- Friendly vs. enemy units distinguished by icon/shape/position in addition to faction color
- Ambush state uses a distinct icon (eye/reticle) in addition to any color ring

### 3. Text Legibility

- All in-game text set at a minimum **12pt effective size** at the device's default resolution and DPI
- No text on the battle map smaller than 10pt (damage numbers, status effect labels)
- Font must be a legible sans-serif or clearly readable typeface — decorative fonts may be used for titles and headers only, not data text
- Text resizing: UI text elements must remain readable if the OS accessibility font size is increased to 130% (no content clipping or truncation at 130%)

---

## Input Requirements

### 4. Keyboard Navigation

All interactive elements must be reachable and operable via keyboard alone. No interaction requires simultaneous key chords beyond Shift + key.

- Every interactive element has a visible focus indicator (outline, ring, or equivalent) meeting the 3:1 contrast requirement
- Tab order follows a logical reading / action sequence (left-to-right, top-to-bottom within each screen; see per-screen nav order in individual UX specs)
- No keyboard trap: pressing Escape or Back always returns to the previous state without requiring a mouse

### 5. Touch Targets

All interactive elements meet a **minimum 44 × 44 dp** touch target size on mobile (per `technical-preferences.md`). This constrains the minimum hex cell size at mobile screen densities. Overlapping touch targets must have adequate spacing (≥ 8 dp gap) to prevent accidental activation of adjacent targets.

### 6. Gamepad Support (Partial)

Gamepad navigation is required for the battle screen and the Garage. It is **not required** for campaign map screens in MVP. Where gamepad navigation is provided:
- D-pad navigates between discrete interactive elements
- A / Cross confirms; B / Circle cancels (consistent with standard convention)
- No required simultaneous multi-button inputs (no L3+R3 style combos)

---

## Audio Requirements

### 7. Audio Independence

No critical gameplay information may be conveyed by audio alone. Every audio cue that communicates a state change must also have a visual equivalent.

**Iron Hex examples**:
- Ambush trigger fire: audio sound PLUS visible fire animation and Battle Log entry
- AI intent flash: audio tone PLUS visual icon on unit hex
- Turn exhaustion (0 MP **and** Action Token spent): audio tick PLUS visual "done" indicator on unit tile. A unit with 0 MP but an unspent token must NOT receive either cue — it is not done.

### 8. Volume Controls

Separate volume controls for music and sound effects must be accessible from settings. Target: at minimum, a Master volume slider, with Music and SFX sliders independently adjustable.

---

## Motion Requirements

### 9. No Seizure-Risk Content

No content may flash more than **3 times per second** (WCAG 2.3.1). Flash is defined as a rapid alternation between high-contrast states.

### 10. Reduced Motion

A **Reduced Motion** setting must be provided. When enabled:
- UI transitions (screen slides, panel fade-ins) are instant or reduced to a cross-fade ≤ 100 ms
- The Intent Flash (0.5 s icon display) persists but its reveal animation is instant
- Ambush trigger fire plays the result state immediately rather than a full animation sequence
- Hex grid unit movement is instantaneous rather than animated

This setting addresses vestibular disorder accessibility. Godot 4.6 Engine Note: Reduced Motion should read the OS-level preference (where available) as the default.

---

## Screen Reader Requirements

### 11. Focus Announcements

All interactive elements must have accessible labels readable by the OS screen reader (via Godot 4.6 AccessKit integration). Required announcements:

| Context | Announcement Format |
|---|---|
| Hex cell (battle map) | "[Unit name], [class], [HP / max HP], [MP remaining], action token [held/spent], [status effects]" or "[Terrain type], [movement cost], [cover bonus]" if empty |
| Hex cell (no unit, no terrain) | "Empty hex" |
| Action menu item | "[Action name], costs [N MP / your action / nothing], [available / unavailable — reason]". The reason must name the missing currency: "insufficient MP", "action already spent", or "only a [shot/push/ambush]-only token remains" |
| Modal card (focused) | "[Card title]. [Outcome summary]. [Cost / reward]." |
| Modal card (selected) | "[Card title] selected." |
| Squad builder tank card | "[Tank name], [class], [HP / max], [crew status], [upgrade slots]" |
| Supply transaction | "Cost: [N] supply. Remaining: [balance − cost]." |
| Persistent Status Strip tile | "[Unit name], [class], not yet acted / acted, [PLAYER / ENEMY] PHASE" |
| Intent Flash | "[AI unit name] [action type]." (simultaneous with visual flash) |
| Battle Log new entry | Announced in sequence as it appears |
| Confirm button | "Confirm [action name] — [consequence]." |
| Cancel button | "Cancel." |

### 12. Screen Reader Compatibility

Iron Hex targets screen reader compatibility with:
- **PC**: Windows Narrator and NVDA (primary); JAWS (best-effort)
- **Mobile**: iOS VoiceOver and Android TalkBack

Godot 4.6 AccessKit provides the accessibility tree integration. All UI Control nodes must have `accessibility_name` set; all buttons and interactive nodes must have `accessibility_role` configured.

---

## Testing Requirements

Before each phase gate, accessibility must be verified:

| Test | Method | Required At |
|---|---|---|
| Contrast ratios | Automated scan + manual spot-check with contrast analyzer | Pre-production gate |
| Keyboard-only playthrough | Manual test — complete one battle, enter/exit Garage, one campaign decision — keyboard only | Pre-production gate |
| Touch target sizing | Godot export + device test on smallest supported screen | Pre-production gate |
| Screen reader label audit | Automated scan for missing `accessibility_name` nodes | Pre-production gate |
| Reduced motion toggle | Manual test — enable reduced motion, play one battle | Alpha gate |
| Screen reader playthrough | Manual test with Narrator / VoiceOver — navigate menus and complete one battle | Alpha gate |
| Seizure-risk scan | PEAT tool scan or equivalent | Pre-release |

---

## Future Enhancements (Post-Baseline)

These are not committed for MVP but are tracked for future sprints:

| Enhancement | Benefit |
|---|---|
| Colorblind modes (deuteranopia, protanopia, tritanopia palette swaps) | Extends reach to ~8% of male players |
| Configurable UI scale (75% / 100% / 125% / 150%) | Benefits low-vision and high-density displays |
| High-contrast mode (UI only, not gameplay graphics) | Low-vision accessibility |
| Extended Intent Flash duration (settable: 0.5 s / 1.0 s / 1.5 s) | Cognitive accessibility for players who need more time to read AI intent |
| Battle Log expansion (full game log, not just last 5 actions) | Navigation accessibility for players using screen readers |

---

## Open Questions

1. **AccessKit maturity**: Godot 4.6 AccessKit integration was confirmed available in 4.5+. Verify that `accessibility_name` and `accessibility_role` are fully supported on Android TalkBack in Godot 4.6 — this has not been tested on the project yet.
2. **Colorblind modes**: WCAG AA does not require colorblind modes, but hex grid color coding (move range, fire range, faction colors) is a high-risk area. Recommend adding a colorblind mode audit during Alpha even if full modes are deferred.
3. **Font selection**: The required typeface has not been chosen (pending art bible). Chosen font must meet WCAG legibility requirements — this must be verified once the font is selected.
