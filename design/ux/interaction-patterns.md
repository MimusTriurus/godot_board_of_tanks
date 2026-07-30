# Interaction Pattern Library

> **Status**: Approved
> **Author**: Studio + ux-designer
> **Last Updated**: 2026-07-30
>
> **Revision 2026-07-30 (AP -> MP + Action Token):** every cost in this library now names one of two
> independent currencies — **MP** (move, hull rotation, ammo switch) or the **Action Token** (the turn's
> single deed: shoot / ambush / push / extinguish / field repair). Turret rotation became free. Two
> interaction consequences worth calling out: a unit at **0 MP is still selectable and still dangerous**
> (do not mark it done), and an unavailable action must state *which* currency is missing, because
> "no MP", "action already spent", and "only a shot-only token remains" are three different situations
> the player must be able to tell apart. See `turn-structure.md` Design History.
> **Template**: Interaction Pattern Library

---

## Overview

This library defines the reusable interaction patterns, feedback behaviors, and navigation conventions for Iron Hex. All screens — Battle Map, Garage, Campaign — draw from this catalog to ensure consistent, predictable input across the game.

**Conventions:**
- **Touch targets**: All interactive elements ≥ 44 × 44 dp (mobile constraint — hex grid sizing is constrained by this)
- **Input parity**: All mouse/touch actions have keyboard equivalents. Gamepad is partial (battle screen primary)
- **Feedback latency**: Visual input acknowledgment within 1 frame (≤ 16 ms at 60 fps). Audio may be delayed ≤ 50 ms for mix
- **Cancellation**: Every action that modifies game state must have a cancel path before commit
- **Color independence**: Color never carries information alone — shape, label, or animation always co-signals

---

## Animation Standards

All animations must have reduced-motion equivalents. When the OS or game Reduced Motion setting is enabled, all animated transitions revert to their "Reduced-Motion Alt" behavior.

| Transition | Type | Duration | Easing | Reduced-Motion Alt |
|---|---|---|---|---|
| Hex cursor hover highlight | Instant appear | 0 ms | N/A | Same |
| Hex tap confirm pulse | Scale flash (1.0 → 1.05 → 1.0) | 80 ms | Ease-out | Instant flash (single frame) |
| Unit selection ring appear | Fade in | 100 ms | Ease-out | Instant |
| Move range highlight appear | Fade in | 120 ms | Ease-out | Instant |
| Axis ray overlay appear | Fade in | 100 ms | Ease-out | Instant |
| Impact angle preview icon appear | Fade in | 80 ms | Ease-out | Instant |
| Phase banner side-phase-start reveal | Sequential slide-in, 50 ms per tile | 300 ms total | Ease-out | Instant appear (all tiles simultaneously) |
| Intent Flash icon appear | Fade in | 80 ms | Ease-out | Instant (icon appears; holds full 0.5 s) |
| Intent Flash icon dismiss | Fade out | 80 ms | Ease-in | Instant dismiss |
| Tap-to-Inspect panel slide-in | Slide from nearest screen edge | 150 ms | Ease-out | Instant appear |
| Tap-to-Inspect panel dismiss | Slide back to edge | 100 ms | Ease-in | Instant disappear |
| Modal card appear | Fade in + scale 0.95 → 1.0 | 200 ms | Ease-out | Instant appear |
| Modal card dismiss | Fade out | 150 ms | Ease-in | Instant disappear |
| Battle log new entry slide-in | Slide from top edge of log | 120 ms | Ease-out | Instant appear |
| Supply counter update | Number count-down animation | 400 ms | Ease-out | Instant update |
| Modal card select elevation | Scale 1.0 → 1.03 | 80 ms | Ease-out | Instant (border only) |
| Squad preview panel update | Fade in of selected tank slot | 120 ms | Ease-out | Instant |

**Duration conventions:**
- **Instant (0–50 ms)**: Cursor / hover states — must feel immediate
- **Fast (50–150 ms)**: Button states, small confirmations — feels responsive
- **Standard (150–250 ms)**: Panel appearances, modals — feels deliberate without lag
- **Deliberate (300–500 ms)**: Sequence reveals, counter animations — feels satisfying
- **Extended (> 500 ms)**: Reserved for narrative / celebratory moments only (Victory screen, rank-up)

---

## Sound Standards

| Cue Name | Trigger | Character | Priority | Accessibility Note |
|---|---|---|---|---|
| Hex hover tick | Cursor moves to a new hex cell | Soft, neutral | Duckable | Visual cursor movement is primary signal |
| Hex confirm click | Hex Cell Tap resolves | Slightly heavier than hover tick | Medium | Hex pulse animation is primary |
| Unit selection | Unit Selection triggered | Heavier click + subtle mechanical tone | Medium | Selection ring is primary |
| Action menu open | Contextual Action Menu appears | Soft whoosh or deploy sound | Duckable | Menu visibility is primary |
| Action menu item hover | Focus moves to menu item | Soft tick | Duckable | Focus highlight is primary |
| Action menu confirm | Action selected from menu | Firm click | Medium | Status area text echo is primary |
| Action menu cancel | Menu dismissed | Soft dismissal tone | Duckable | Menu disappearance is primary |
| Targeting hum | Axis Ray Preview active (looping) | Subtle targeting hum | Duckable | Ray overlay is primary |
| Target highlighted | Target selected in Axis Ray | Click | Medium | Target marker icon is primary |
| Impact preview tone | Impact Angle Preview appears | Neutral preview tone — NOT a shot-fired sound | Duckable | Icon is primary |
| Ambush enter | Ambush Mode Toggle activated | Tense, quiet hold tone | Medium | Ambush indicator icon is primary |
| AI decision made | Intent Flash triggered | Soft neutral "decision" tone | Medium | Accessibility-critical: complements intent icon for screen reader users |
| Side-phase start banner | Phase banner + acted-markers populate | Subtle queue-reveal chime | Medium | Visual reveal is primary |
| Confirm commit | Confirm pressed (any context) | Decisive commit click | High | State change is primary — always plays |
| Cancel dismiss | Cancel pressed (any context) | Soft dismissal | Duckable | State revert is primary |
| Supply spend confirmed | Supply Transaction committed | Thematic spend sound (parts delivery, metal clink) | Medium | Counter animation is primary |
| Card select | Modal Card option highlighted | Soft selection click | Duckable | Card elevation is primary |

**Priority conventions:**
- **High**: Always plays; never ducked; critical audio feedback
- **Medium**: Plays unless High-priority audio is active; short and non-intrusive
- **Duckable**: Can be silenced or ducked under Medium / High sounds; purely decorative

---

## Pattern Catalog

| # | Pattern | Category | Primary Screen |
|---|---------|----------|----------------|
| 1 | [Hex Cell Tap](#hex-cell-tap) | Input | Battle Map |
| 2 | [Unit Selection](#unit-selection) | Input | Battle Map |
| 3 | [Contextual Action Menu](#contextual-action-menu) | Input / Navigation | Battle Map |
| 4 | [Axis Ray Preview](#axis-ray-preview) | Feedback | Battle Map |
| 5 | [Impact Angle Preview](#impact-angle-preview) | Feedback | Battle Map |
| 6 | [Ambush Mode Toggle](#ambush-mode-toggle) | Input | Battle Map |
| 7 | [Confirm / Cancel](#confirm--cancel) | Input | All |
| 8 | [Phase Banner + Acted-Markers](#phase-banner--acted-markers) | Data Display | Battle Map (HUD) |
| 9 | [Tap-to-Inspect](#tap-to-inspect) | Input | Battle Map |
| 10 | [Intent Flash](#intent-flash) | Feedback | Battle Map |
| 11 | [Battle Log](#battle-log) | Data Display | Battle Map |
| 12 | [Modal Card](#modal-card) | Navigation / Modal | Campaign, Garage |
| 13 | [Supply Transaction](#supply-transaction) | Feedback | Garage |
| 14 | [Squad Builder Display](#squad-builder-display) | Data Display | Garage |

---

## Patterns

---

### Hex Cell Tap

**Category**: Input
**Used In**: Battle Map

**Description**: The atomic primary action for all battle-screen interactions. A single tap (touch) or click (mouse) on any hex cell determines context from the current selection state and hex contents: unactivated friendly unit → Unit Selection; valid move target → move confirmation; fire target → fire confirmation; otherwise → Tap-to-Inspect. Every other battle input pattern builds on this foundation.

**Specification**:
- **Behavior**: On tap/click, resolve eligibility: (a) unactivated friendly unit present → trigger Unit Selection; (b) hex is in highlighted move range of active unit → begin move; (c) hex contains enemy and fire action is queued → begin fire targeting; (d) otherwise → Tap-to-Inspect. Ambiguous cases resolve in priority order: fire > move > inspect.
- **Input mapping**:
  - Mouse: Left click on hex cell
  - Touch: Single tap on hex cell
  - Keyboard: Arrow keys / WASD to move cursor; Enter or Space to confirm
  - Gamepad: D-pad / left stick to cursor; A / Cross to confirm
- **Visual feedback**: Cursor/hover hex shows a highlight ring (distinct from selection, move-range, and fire-range colors). Tapped hex pulses briefly to confirm input receipt.
- **Audio**: Soft tick on hover; slightly heavier click on confirm.
- **Touch target**: Hex cells must meet 44 × 44 dp minimum at mobile screen density.
- **Accessibility**: Keyboard cursor always visible. Screen reader announces focused hex: "[unit class and HP, or terrain type if empty]."

**When to Use**: Default battle-map interaction mode whenever no modal overlay is active.

**When NOT to Use**: Inside modal overlays (action menus, upgrade cards, confirmations) — those capture input independently and must dismiss before the grid becomes tappable again.

---

### Unit Selection

**Category**: Input
**Used In**: Battle Map

**Description**: Activating a friendly unit to begin spending its MP and its Action Token for the round. Triggered by a Hex Cell Tap on a hex containing an unactivated friendly tank. Sets the unit as active, highlights its move range, and opens the Contextual Action Menu. Only one unit can be active at a time. Re-tapping a selected unit's hex deselects it. Units that have **both** exhausted their MP and spent their Action Token show a "done" indicator and cannot be selected. **A unit with 0 MP but an unspent token is still selectable** — it can shoot, ambush, push, or douse from where it stands, and treating it as done would hide a live option (this is the most likely regression when porting from the AP economy, where 0 AP genuinely meant finished).

**Specification**:
- **Behavior**: On tap of friendly unit hex: (1) clear previous selection; (2) mark unit as active; (3) highlight move-range hexes; (4) open Contextual Action Menu; (5) emit `UnitSelectedEvent`. Fully-exhausted units (0 MP AND token spent): show done indicator on hex, do NOT transition to active.
- **Input mapping**: Inherits from Hex Cell Tap. No additional input binding required.
- **Visual feedback**: Active unit gains a selection ring (heavier than hover ring). Move-range hexes highlight in movement color. Done units: ring desaturated + done icon.
- **Audio**: Selection sound, heavier than hex-tap click.
- **Accessibility**: Focus announcement: "[Unit name], [class], [MP remaining] MP, action token [held/spent], [HP / max HP]."

**When to Use**: When the player wants to act with a specific friendly tank.

**When NOT to Use**: On enemy units (→ Tap-to-Inspect instead). On already-activated friendly units (done state — one activation per round by design).

---

### Contextual Action Menu

**Category**: Input / Navigation
**Used In**: Battle Map

**Description**: The per-unit action menu that appears immediately after Unit Selection. Lists all legal actions for the selected unit in its current state: **Move**, **Rotate Hull**, **Rotate Turret**, **Fire**, **Ambush** (Reaction Fire), **End Unit Turn**. Items are contextually enabled/disabled by remaining MP, Action Token state (including whether a held token is restricted to another action), ammo, and status effects — disabled items are shown (not hidden) to teach the system. The menu persists during action targeting and dismisses on confirm, cancel, or deselection.

**Specification**:
- **Behavior**: Appears on Unit Selection. Enabled items are actionable; disabled items shown greyed with reason visible. Selecting an action enters that action's mode (Move → move-range highlight; Fire → Axis Ray Preview; Ambush → Ambush Mode Toggle). Menu remains visible during targeting. Tapping outside the menu with no action in flight cancels and deselects. On mobile, positioned in a bottom action bar (not overlapping the hex grid).
- **Input mapping**:
  - Mouse/Touch: Click / tap menu item
  - Keyboard: Tab or arrow keys to cycle items; Enter / Space to select; Escape to cancel
  - Gamepad: D-pad to cycle; A / Cross to confirm; B / Circle to cancel
- **Visual feedback**: Focused item has a distinct highlight. Disabled items are desaturated + dash or lock glyph. Selected action name echoed in a persistent status area.
- **Audio**: Soft hover tick per item; confirm click on select; dismiss sound on cancel.
- **Accessibility**: All items keyboard-reachable in a defined tab order. Screen reader: "[Action], [cost — N MP or 'your action'], [available / reason unavailable]." The reason must name the missing currency: "insufficient MP", "action already spent", or "only a shot-only token remains".

**When to Use**: Always after Unit Selection on the battle map. Never on enemy turns.

**When NOT to Use**: Garage or Campaign — those screens have dedicated patterns (Modal Card, Supply Transaction).

---

### Axis Ray Preview

**Category**: Feedback
**Used In**: Battle Map

**Description**: When the player selects the **Fire** action for a unit, the game overlays the 6 axis rays emanating from the firing unit's hex onto the board. The ray aligned with the turret's current facing is highlighted as the active fire lane; the other 5 are shown as secondary / informational rays. The first enemy on each ray is the targetable unit (blocked by intervening units or solid terrain). This pattern implements the game's core "threat zones are rays, not circles" readability pillar.

**Specification**:
- **Behavior**: On Fire action selection: (1) overlay all 6 axis rays from the active unit's hex; (2) highlight the turret-facing ray as primary (active fire lane); (3) show the other 5 rays in a secondary / dimmer style; (4) mark the first hittable target on each ray; (5) rays blocked at the source or with no targets are truncated or absent. Player selects a target hex / unit to choose the fire axis — the turret rotates to match **at no cost** (turret traverse is always free since 2026-07-30), so any axis with a target is always selectable. Rays clear on cancel or action completion.
- **Input mapping**: Fire action selected via Contextual Action Menu; ray display is automatic. Player then uses Hex Cell Tap to select the target.
- **Visual feedback**: Active fire ray: bright, solid, colored line. Secondary rays: dimmer, dotted or faint. Target markers: icons on the first hittable unit per ray. Blocked or out-of-range rays: truncated or absent.
- **Audio**: Subtle targeting hum when rays appear; click when a target is highlighted.
- **Accessibility**: Keyboard cursor can traverse along a ray axis to reach a highlighted target. Screen reader announces fire axis and target: "[Axis direction], target: [unit class], [range], [facing angle]."

**When to Use**: Always when Fire is selected. Also shown informally on Tap-to-Inspect of an enemy unit (passive ray display of that unit's current threat axes).

**When NOT to Use**: During Move, Rotate, or Ambush actions. Enemy threat rays are NOT shown proactively — the player must deduce them (intentional hidden-information design per game pillars).

**Reference**: No screenshot yet.

---

### Impact Angle Preview

**Category**: Feedback
**Used In**: Battle Map (fire targeting phase)

**Description**: When a fire target is selected and the shot is pending confirmation, the game displays the expected impact result category **before** the player commits: **Direct hit**, **Glancing hit**, or **Ricochet**. This preview is fully deterministic — derived from turret angle, armor face, and armor value. The player must then confirm or cancel via the Confirm / Cancel pattern. Enabled by the Gunner Fighter crew skill as a passive; the pattern is defined here as the framework for any pre-commit shot outcome display.

**Specification**:
- **Behavior**: Once a fire target is selected (Hex Cell Tap on highlighted target): (1) compute the shot path deterministically; (2) display the impact result icon on the target unit's hex: Direct / Glancing / Ricochet; (3) show a brief arc indicator highlighting the impacted armor face (front / side / rear). Display persists until confirmed or cancelled.
- **Input mapping**: Display is automatic on target selection. Confirm / Cancel pattern handles commitment.
- **Visual feedback**: Icon on target unit — solid arrow (Direct), angled arrow (Glancing), bounce arrow (Ricochet). Arc indicator: a partial ring segment on the target hex highlighting the impacted face.
- **Audio**: Subtle preview tone — neutral, NOT a shot-fired sound (must not feel like the action has already resolved).
- **Accessibility**: Screen reader announces: "Predicted result: [Direct / Glancing / Ricochet], impacting [Front / Side / Rear] armor face."

**When to Use**: During the fire-targeting confirmation step only, before the player commits to shooting.

**When NOT to Use**: Move, Rotate, or Ambush actions. Not shown during the AI's turn.

**Reference**: No screenshot yet.

---

### Ambush Mode Toggle

**Category**: Input
**Used In**: Battle Map

**Description**: The player spends the Action Token on Reaction Fire standby instead of firing now. The active unit enters a watching state: it will automatically fire on the first enemy unit that enters its current turret fire axis during the enemy's next action phase. Ambush is a committed declaration once the enemy phase begins — it cannot be cancelled mid-enemy-phase. Before the enemy phase starts, the player may cancel ambush freely, and the Action Token is returned unspent. Visual cues clearly distinguish an ambushing unit from an acted ("done") unit.

**Specification**:
- **Behavior**: On Ambush selection from Contextual Action Menu: (1) spend the Action Token (the reaction itself will cost nothing further); (2) set the unit to Ambush state; (3) close the action menu (no further actions for this unit this round); (4) show ambush indicator on the unit's hex. During enemy phase: if an enemy enters the ambushing unit's turret axis, auto-fire resolves using Axis Ray Preview visuals for the triggered shot. Ambush state clears after trigger OR at round end, whichever comes first.
- **Cancellation**: Before the enemy phase begins, ambush can be freely cancelled via the standard Confirm / Cancel pattern and the Action Token is refunded (leftover MP was never consumed by ambush in the first place). Once the enemy phase begins, ambush is locked — the unit fires automatically or holds until round end.
- **Input mapping**: Selected via Contextual Action Menu. Cancel via Confirm / Cancel pattern (free, before enemy phase only).
- **Visual feedback**: Ambush state: distinct indicator on unit hex (e.g., eye or targeting reticle icon — clearly different from the "done" acted indicator and from the "active" selected ring). Trigger: fire animation plays identical to player-initiated fire.
- **Audio**: Ambush mode enter: tense, quiet tone. Trigger fire: same impact sounds as player-initiated fire.
- **Accessibility**: Ambush state announced on hex focus: "[Unit name], in Ambush — watching [axis direction]." Trigger is logged in Battle Log.

**When to Use**: When the player wants to leave a unit watching a specific axis rather than spending its one action now.

**When NOT to Use**: Units that have already spent their Action Token cannot enter Ambush (unless Fortress granted an Ambush-only bonus token). **Remaining MP is irrelevant** — a unit with 0 MP ambushes perfectly well. AI ambush triggers use the same visual feedback but are not player-initiated.

---

### Confirm / Cancel

**Category**: Input
**Used In**: All screens

**Description**: The universal two-state gate that sits between intent and commitment for any action that modifies game state. After a player selects an action and its target (move destination, fire target, upgrade choice), a Confirm / Cancel pair appears before the action is executed. **Confirm** commits irrevocably (for most actions); **Cancel** backs out to the previous state without cost. This pattern enforces the "every action has an escape hatch before commit" convention.

**Specification**:
- **Behavior**: Appears automatically when an action is ready to execute but not yet committed. Two distinct interactive elements: Confirm (positive action — executes) and Cancel (negative action — reverts to pre-selection state). Positioned without occluding the hex being confirmed. On mobile, anchored to the bottom action bar. Confirm cannot be triggered by the same input gesture that selected the target (prevents accidental double-tap confirmation on touch).
- **Input mapping**:
  - Mouse/Touch: Explicit tap / click on Confirm or Cancel button
  - Keyboard: Enter or Y to confirm; Escape or N to cancel
  - Gamepad: A / Cross to confirm; B / Circle to cancel (standard console convention)
- **Visual feedback**: Confirm button: primary color, solid fill. Cancel button: secondary or neutral, outline or subdued fill. Neither auto-activates on hover — deliberate input required.
- **Audio**: Confirm: decisive click / confirm sound. Cancel: soft dismissal sound.
- **Accessibility**: Both elements keyboard-reachable. Tab order: Cancel first, Confirm second (reduces accidental confirmation risk). Screen reader: "Confirm [action name] — [cost or consequence] / Cancel."

**When to Use**: Before any action that modifies game state and is difficult to reverse (fire, move, upgrade purchase, branch selection).

**When NOT to Use**: For "End Turn" — a single-tap confirm without a double-confirm dialog is acceptable to avoid friction on the most frequent action. This is an intentional exception.

---

### Tap-to-Inspect

**Category**: Input
**Used In**: Battle Map

**Description**: A non-destructive peek at any hex or unit's full information without selecting or activating it. Triggered by Hex Cell Tap on a hex that does not match a higher-priority action (see Hex Cell Tap priority rules). Shows a contextual info panel with unit stats, terrain details, or AI action history ("Why?" explainer). The panel dismisses on any subsequent tap outside or on Escape / B. No game state changes.

**Specification**:
- **Behavior**: On trigger: (1) open info panel anchored to the tapped hex; (2) populate with contextual data — unit: class, HP, MP remaining, Action Token state, status effects, ammo type (token state and ammo are own-side only — both are fog-of-war on enemies); terrain: type, cover bonus, fire state; AI unit: last action + "Why?" explainer. Panel does NOT select the unit or change game state. Auto-closes on next grid tap or Escape.
- **"Why?" AI explainer**: When the inspected unit is AI-controlled, the panel includes the last AI action and a plain-language rationale (sourced from the AI decision log). This satisfies the ai-system.md "Why?" button requirement.
- **Input mapping**:
  - Mouse/Touch: Tap / click a hex with no higher-priority action pending
  - Keyboard: Enter / Space on a hex when no action is queued (or a dedicated Inspect key — TBD)
  - Gamepad: Y / Triangle for inspect (distinct from A / Cross confirm)
- **Visual feedback**: Info panel slides in from the nearest screen edge without covering the unit. Clear dismiss affordance (X button or tap-outside).
- **Audio**: Soft info-reveal sound. No impact or action sounds.
- **Accessibility**: Panel content fully read by screen reader in order: "[Unit name], [class], [HP / max], [MP remaining], [action token held or spent], [status effects], [last AI action if applicable]."

**When to Use**: Any time the player wants information about a hex or unit without committing an action.

**When NOT to Use**: Inside modal overlays (action menus, upgrade cards) — those have their own inline stat displays.

---

### Modal Card

**Category**: Navigation / Modal
**Used In**: Campaign (mission select, branch choice), Garage (upgrade A/B choice)

**Description**: A focused, full-attention modal presenting a binary or small-set decision that must be resolved before the game continues. Used for campaign branch selection (Safe vs. Risk path), mission choice (intel-card comparison), and upgrade slot A/B selection. Blocking — no other input accepted until the player commits. Each option is a self-contained card with all decision-relevant information visible without scrolling.

**Specification**:
- **Behavior**: On trigger: (1) darken / blur background; (2) present 1–2 choice cards side-by-side (landscape) or stacked (portrait / mobile); (3) player may examine each card; (4) selecting a card highlights it; (5) Confirm / Cancel fires before locking (campaign and upgrade choices are irreversible — confirmation is mandatory). Background taps do NOT dismiss the modal.
- **Card contents** (minimum): Option name; primary outcome summary (2–4 lines); supply reward or cost; risk level (campaign branches); upgrade effect and supply cost (upgrade cards).
- **Input mapping**:
  - Mouse/Touch: Tap a card to select; Confirm to commit
  - Keyboard: Left/Right arrow or Tab to switch cards; Enter to confirm; Escape to cancel (where allowed)
  - Gamepad: D-pad left/right to switch; A / Cross to confirm
- **Visual feedback**: Selected card: elevated (shadow / scale / border highlight). Non-selected card: subdued but readable. Confirm button activates only after a card is selected.
- **Audio**: Card select: soft click. Confirm: heavier commit sound. Background music volume reduced during modal.
- **Accessibility**: Both cards keyboard-reachable. Screen reader: "[Option name]. [Outcome summary]. [Reward / cost]." Post-confirm: "[Option name] chosen."

**When to Use**: Consequential, irreversible, or attention-demanding binary decisions. Always blocking.

**When NOT to Use**: Informational overlays with no decision (→ Tap-to-Inspect). Mid-battle single confirmations (→ Confirm / Cancel alone). Choices with more than 4 options (→ dedicated list screen).

---

### Phase Banner + Acted-Markers

**Category**: Data Display
**Used In**: Battle Map (persistent HUD element)

**Description**: The always-visible readout of IGOUGO side-phase state (`design/gdd/turn-structure.md`). A prominent **Phase banner** shows whose side-phase is currently active — `PLAYER PHASE` / `ENEMY PHASE`, with side order set by the data-driven `first_mover` parameter (default player-first). Below the banner, each living unit on the active side appears as an unordered tile showing whether it has already acted this side-phase. There is no ranked turn-order queue: within a side's phase, the controller (player or AI planner) activates its own living units in any order it chooses — free squad orchestration. This pattern replaces the removed per-unit Initiative turn-order strip; design intent is "always know whose phase it is, and who on your side still has a move" rather than a predicted sequence.

**Specification**:
- **Behavior**: Banner and tiles reset at the start of each side-phase — all living units on the newly active side flip to not-yet-acted (full brightness). As each unit completes its activation (any Turn-End Option), its tile transitions to acted (dimmed + checkmark). Tiles do NOT reorder or rank at any point — position in the row is stable (e.g. deployment order) and carries no gameplay meaning, since the controller may activate its units in any sequence. Strip remains visible during all player actions and is never occluded by the Contextual Action Menu or action panels.
- **Layout**: Horizontal strip along one screen edge (top-left — see HUD spec Z1). Each tile: unit portrait thumbnail + class colour border. Minimum tile size: 44 × 44 dp.
- **Visual feedback**: Not-yet-acted tile: full brightness, class colour border. Acted tile: dimmed to 50% opacity + checkmark glyph overlay (shape backup — never dim-only, per color-independence convention). Side-phase transition: banner cross-fades; tiles for the new side reset simultaneously.
- **Audio**: Subtle queue-reveal chime at each side-phase start.
- **Accessibility**: Tiles focusable via keyboard. Screen reader: "[Unit name], [class], not yet acted / acted, PLAYER PHASE" (phase name reflects whichever side-phase is currently active).

**When to Use**: Always during active battle rounds. Hidden on Garage, Campaign, Victory screens.

**When NOT to Use**: The banner and tiles are display-only throughout — not interactive on either the player's or the enemy's turn. There is no mid-phase queue reorder to design for — squad activation order is chosen live by the controller, not computed or displayed in advance.

---

### Intent Flash

**Category**: Feedback
**Used In**: Battle Map (enemy turn)

**Description**: A brief (0.5 s) icon displayed on an AI unit's hex immediately after that unit's action is selected — before the action animation plays. The intent flash is the game's honesty signal: it tells the player *what* the AI decided and *where* it is acting, giving a moment to read and respond cognitively before the board state changes. Informational only — not interactive.

**Specification**:
- **Behavior**: Within 1 frame of AI action selection: (1) display an intent icon on the acting AI unit's hex; (2) icon represents the action type; (3) icon displays for exactly 0.5 s; (4) action animation then plays. Battle Log entry for this action is written simultaneously with the intent flash.
- **Icon set** (minimum):
  - Move: directional arrow
  - Fire: crosshair
  - Rotate: rotation arc
  - Ambush: eye / targeting reticle
  - End turn: check or shield
- **Input mapping**: Not interactive. No input accepted during intent flash display.
- **Visual feedback**: Icon appears at the AI unit's hex. Duration: 0.5 s, then fades or disappears cleanly.
- **Audio**: Soft, neutral "decision made" tone — distinct from shot-fired or action-complete sounds.
- **Accessibility**: Intent flash triggers a simultaneous screen reader announcement: "[AI unit name] [action type]." An accessibility option to extend the display from 0.5 s to 1.5 s (or until player confirms) should be offered — see `accessibility-requirements.md`.

**When to Use**: Every AI action, every enemy turn.

**When NOT to Use**: Player actions. Ambush trigger fire (the trigger is immediate — no pre-flash; fire animation plays directly).

---

### Battle Log

**Category**: Data Display
**Used In**: Battle Map

**Description**: A scrollable panel showing the last 5 game actions (prioritizing AI actions per ai-system.md). Updated after each action completes. Each entry is a brief, plain-language description of what happened and to whom. Primary reference for players who want to review recent events, trace action chains, or confirm what an Ambush trigger fired at. Also serves as the accessibility equivalent for players who missed timed animation feedback (intent flash, impact effects).

**Specification**:
- **Behavior**: Reverse-chronological order (most recent at top). Each entry: action type + acting unit + affected unit or hex + outcome. New entries slide in after each action resolves; oldest drops off when the log exceeds 5 entries. On mobile, panel may be collapsed to a small indicator (dot or counter) when not actively reviewed. Log persists for the full battle — does not clear between rounds.
- **Entry format examples**: "Heavy [name] moved to D4." | "Light [name] fired at Medium [name] — Direct hit, 2 damage." | "Medium [name] entered Ambush, East axis." | "[Enemy name] triggered [name]'s Ambush — Ricochet."
- **Input mapping**: Scroll via mouse wheel / two-finger swipe / keyboard arrow. Tap to expand if collapsed.
- **Visual feedback**: New entry highlights briefly (slide-in or flash). Enemy entries may be styled distinctly from player entries for rapid scanning (e.g., different icon prefix or subtle tint).
- **Audio**: Silent — log is a reference panel. Audio cues are owned by the originating actions.
- **Accessibility**: New entries announced by screen reader as they appear. Full log navigable by keyboard. Screen reader navigates entries sequentially without interrupting the announcement of the previous entry.

**When to Use**: Throughout the battle. Collapsed by default on mobile; expanded on demand.

**When NOT to Use**: Garage, Campaign, Victory screens — those have their own event / narrative log displays.

---

### Supply Transaction

**Category**: Feedback
**Used In**: Garage

**Description**: The spend-confirm pattern for any supply-consuming action in the Garage: repair a tank, purchase an upgrade slot, trigger a reserve heal. The player always sees their current supply total, the cost, and their remaining balance before committing. Because supply is the core anti-grind economy (capped at 15), every spend is treated as consequential — no friction-free auto-spend.

**Specification**:
- **Behavior**: When a player selects a supply-costing action: (1) show the action with its cost prominently alongside the current supply total; (2) show the resulting supply balance after the spend; (3) if the action would bring supply to or below the reserve threshold (TBD in balance config), show a warning indicator; (4) player confirms via Confirm / Cancel. On confirm: deduct supply, update display immediately, emit event. Supply total updates without animation delay (prevents double-spend confusion).
- **Cost display format**: "Cost: [N] supply. [Current] → [Remaining]."
- **Insufficient funds**: Action button disabled with cost shown in a locked state. Do NOT open the transaction panel for unaffordable actions.
- **Input mapping**:
  - Mouse/Touch: Select action → Confirm / Cancel
  - Keyboard: Tab / arrow to navigate; Enter to confirm; Escape to cancel
  - Gamepad: A / Cross on action; A to confirm; B to cancel
- **Visual feedback**: Persistent supply total in Garage HUD. On spend: brief counter animation to new value. Warning: supply total turns amber or shows caution icon when spend would leave ≤ 2 supply (threshold TBD).
- **Audio**: Confirm: supply-spend sound (thematic — parts delivery, fuel gauge, etc.). Cancel: dismissal sound.
- **Accessibility**: Screen reader: "[Action name] costs [N] supply. Current: [total]. Remaining after: [total − cost]. Confirm or Cancel." Insufficient funds: "[Action name] requires [N] supply — not enough."

**When to Use**: Any supply-costing action in the Garage.

**When NOT to Use**: Non-supply Garage actions (inspection, squad selection, camera). Not used in battle — supply is Garage-only.

---

### Squad Builder Display

**Category**: Data Display
**Used In**: Garage (pre-battle squad formation)

**Description**: The inter-battle screen where the player selects which 3 tanks from their garage roster will deploy in the next battle. Presents the full roster as a selectable list, shows the selected squad's combined profile (class spread, crew health, upgrade loadouts), and enforces the 3-tank deployment constraint. The "Deploy" button is locked until a valid squad is confirmed.

**Specification**:
- **Behavior**: On entering Squad Formation step: (1) display all garage tanks (damaged tanks show HP indicator; reserve-healing tanks show heal-in-progress); (2) player selects up to 3 tanks; (3) a squad preview panel shows the 3 selected tanks with class, HP, crew, and upgrades; (4) Deploy button enabled only with exactly 3 selected (or fewer if garage has fewer than 3 — emergency case); (5) Confirm / Cancel gates the final deploy commitment.
- **Tank card contents** (minimum): Class icon + name; current HP / max HP; crew condition (healthy / wounded / heavy-wounded); active upgrade loadout (up to 3 slots); supply repair cost if damaged.
- **Unavailable tanks**: Shown but non-selectable, with an explanation indicator (destroyed, not yet in garage).
- **Input mapping**:
  - Mouse/Touch: Tap card to toggle selection (up to 3)
  - Keyboard: Tab / arrow to navigate; Space to toggle; Enter to confirm squad
  - Gamepad: D-pad to navigate; A / Cross to toggle; Start or Y to confirm
- **Visual feedback**: Selected tank: highlighted border or checkmark. Count indicator: "[N] / 3 selected." Deploy button: active at 3 selected, grayed otherwise. Squad preview panel updates live as selections change.
- **Audio**: Card select: soft selection click. Squad preview: brief animation as selected tank appears in preview slots.
- **Accessibility**: Card announced on focus: "[Tank name], [class], [HP / max], [crew status], [upgrade slots]." Selected state: "[Tank name] selected — [N] of 3." Deploy: "Deploy — [tank 1], [tank 2], [tank 3]. Confirm?"

**When to Use**: Pre-battle squad formation step in the inter-battle flow (campaign-operations.md step 2).

**When NOT to Use**: In-battle (squad composition locked). Victory and Game Over screens.

---

## Gaps & Patterns Needed

Patterns identified in the GDDs but not yet formalized in this library:

| Pattern | Source | Priority | Notes |
|---------|--------|----------|-------|
| Victory / Game Over Screen | campaign-operations.md §5 | Medium | Scrollable narrative blocks + rating display; complex enough for a dedicated pattern |
| Crew Rank-Up Notification | crew-system.md | Medium | Celebratory moment when a crew member advances (Fighter → Veteran → Ace) |
| Trophy Capture Display | combat-system.md (overkill rule) | Low | Feedback when an enemy tank is captured as a trophy unit |
| End Turn Confirmation | turn-structure.md | High | Flagged as a Confirm/Cancel exception — needs its own lightweight pattern definition to resolve the friction tradeoff before the HUD spec is finalized |
| Debug Overlay | ai-system.md §8 | Dev-only | Top-3 scored AI actions display for dev/debug builds; not a player-facing pattern |
| Unit Status Indicator | tank-classes.md (suppression icon), combat-system.md (fire, disabled) | High | Visual icon overlay on unit hex showing suppression, fire, disabled states; needed before battle map HUD spec |
| Garage Text Input (tank rename) | garage-supply.md L103 | Low | Text field for renaming tanks in Garage; generic UI input component not yet defined |

---

## Open Questions

1. **Battle Log scope**: The ai-system.md spec says "last 5 AI actions." Should the log also include player actions interleaved (full game log), or remain AI-action-focused? If AI-only, player actions are not recorded — potential confusion when players forget their own sequence.
2. **Inspect key binding**: No dedicated keyboard binding assigned for Tap-to-Inspect (currently TBD in the pattern spec). Candidate: `I` key or `F` key. Needs assignment before implementation.
3. **End Turn exception**: Confirm / Cancel explicitly notes End Turn as an exception. A lightweight End Turn confirmation pattern (dedicated button with a 0.3 s hold, or single-tap without a second confirmation) needs to be agreed before the HUD spec is written.
4. **Mobile action bar layout**: Multiple patterns reference "bottom action bar on mobile" without a defined layout. Deferred to `design/ux/hud.md` — that spec must be written before the action bar position is considered final.
5. ✅ **RESOLVED** — Accessibility tier established as WCAG 2.1 Level AA in `design/ux/accessibility-requirements.md`.
6. **Gamepad navigation completeness**: Partial gamepad support is planned for PC. Contextual Action Menu and Modal Card gamepad navigation paths need verification against Godot 4.6's Input Map before they are implementation-ready. **Additional note**: Y / Triangle serves as the "Inspect" button on the Battle Map (Tap-to-Inspect) but "Confirm squad" in the Garage (Squad Builder). This context-split is technically valid (different screens) but creates muscle-memory friction — flag for gamepad UX testing and consider consolidating to A / Cross for Squad Builder confirm.
