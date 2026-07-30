# HUD Design — Iron Hex Battle HUD

> **Status**: Approved (ux-review 2026-06-01 — 0 blocking, 5 advisory)
> **Author**: user + ux-designer
> **Last Updated**: 2026-07-30
> **Template**: HUD Design
>
> **Revision 2026-07-30 (AP -> MP + Action Token):** the AP pip row is replaced by an **MP pip row plus an Action Token indicator** (`turn-structure.md` Design History). The two currencies must never share a visual language: MP is square pips, the token is a hexagon, and the token's held/spent state is the load-bearing readout — a unit at 0 MP is still lethal, and the HUD is what has to say so. New hard requirement: restricted bonus tokens (Shoot-only / Push-only / Ambush-only) must display *what they can pay for*.

---

## HUD Philosophy

**"All information, always framed."**

The battle HUD is a tactical operations console: every decision-relevant datum is permanently
visible in the screen frame so the player can read the **board** — not the UI. The board is
sacred; the HUD serves it.

**Design constraint (from Art Bible §7.A.4):** The board owns the center; the HUD owns the
frame. No HUD element overlaps the active grid un-dismissably. During the resolution phase,
all panels except the phase label drop to 50% opacity — the board takes over.

**Philosophy band:** Information-dense (all decision-relevant data always visible) — comparable
to StarCraft II or Advance Wars — without competing with the board. The frame is the display;
the player commands through it.

**What this rules out:**
- Floating labels or bars above unit sprites (board clutter — exceptions: 16×16dp status
  glyphs anchored to sprite, per Art Bible C-3)
- Any HUD element the player must dismiss mid-battle to see the board
- Hover-only interactions (mobile constraint; platform policy)

---

## Information Architecture

### Full Information Inventory

All in-battle information items extracted from GDD UI Requirements sections:

| # | Information | Source GDD |
|---|-------------|-----------|
| 1 | Active unit: name, class, current HP / max HP | Tank Classes |
| 2 | Active unit: MP pips (current / max) | Turn Structure / Tank Classes |
| 2a | Active unit: **Action Token indicator** — held/spent, and *which actions each held token may pay for* | Turn Structure / Upgrades |
| 3 | Active unit: action buttons (Move / Shoot / Ambush / End Turn) | Turn Structure |
| 4 | Active unit: loaded ammo type + carry counts | Combat |
| 5 | Active unit: active status effects (icon stack) | Combat / Tank Classes |
| 6 | Active unit: burn counter (Fire N/3) | Combat |
| 7 | Active unit: limited-use upgrade count (e.g. "Blitz 1/1") | Upgrades |
| 8 | Active unit: aim-angle preview (Gunner Fighter crew skill only) | Crew |
| 9 | Phase banner: whose side-phase is active (PLAYER PHASE / ENEMY PHASE), plus per-unit acted-markers | Turn Structure |
| 10 | Phase label: PLAYER PHASE / AI PHASE / RESOLUTION | Turn Structure |
| 11 | Round counter / turn limit countdown | Turn Structure |
| 12 | End Turn button | Turn Structure |
| 13 | Victory condition progress (KotH hold counter, Supply Lines captures, etc.) | Turn Structure |
| 14 | AI intent icon (above acting tank, 0.5 s before action) | AI |
| 15 | "Why?" on-demand explanation tooltip | AI |
| 16 | Battle log: last 5 AI actions (persistent panel) | AI |
| 17 | Targeting overlay: target armor-zone highlight | Combat |
| 18 | Targeting overlay: penetration prediction ("Will penetrate / Will bounce") | Combat |
| 19 | Targeting overlay: push outcome prediction | Combat |
| 20 | Ammo Detonation alert (2 s, center screen) | Combat |
| 21 | In-world status glyphs: Bastion border, Suppression icon (anchored to sprite) | Tank Classes |
| 22 | In-world status glyphs: Fire/On Fire, Disabled, Ambush-set, Done | Combat / Tank Classes |
| 23 | Non-active tank: HP + status when selected (inspect) | Tank Classes |
| 24 | Non-active tank: full stat block + crew + upgrades (detail panel) | Tank Classes / Crew |

### Categorization

| Category | Rule |
|----------|------|
| **Must Show** | Always visible; player needs it for core decisions every turn |
| **Contextual** | Visible only when state triggers it; disappears when state ends |
| **On Demand** | Player must actively request it (tap/click) |
| **Hidden** | Communicated through the board / audio; never an on-screen panel |

| # | Information | Category | Rationale |
|---|-------------|----------|-----------|
| 1 | Active unit: name / class / HP | **Must Show** | Every decision references this unit's status |
| 2 | Active unit: MP pips | **Must Show** | Every move and hull rotation costs MP; player must always see the movement budget |
| 2a | Active unit: Action Token indicator | **Must Show** | The token is the turn's single deed (shoot / overwatch / push / douse / repair). It is the scarcer of the two currencies and the one the player will misread if it is implicit — see the note below on restricted tokens |
| 3 | Action buttons | **Must Show** | Primary interaction point for the active turn |
| 4 | Loaded ammo type + counts | **Must Show** | Fog-of-war: enemy can't see it; player must always know their load |
| 5 | Status effect icon stack | **Must Show** | Active statuses affect every action choice |
| 6 | Burn counter (Fire N/3) | **Must Show** | A countdown to tank destruction; critical timer |
| 7 | Limited-use upgrade count | **Contextual** | Shown only when active unit has a limited-use upgrade |
| 8 | Aim-angle preview | **Contextual** | Shown only during fire declaration + Gunner Fighter active |
| 9 | Phase banner + acted-markers | **Must Show** | Turn Structure GDD: player must always know whose side-phase is active and which of their units still have an action available |
| 10 | Phase label | **Must Show** | Player must always know whose turn it is |
| 11 | Round counter / turn limit | **Must Show** | Turn-limit win conditions require visible countdown |
| 12 | End Turn button | **Must Show** | Permanent commitment action |
| 13 | Victory condition progress | **Contextual** | Shown only in KotH / Supply Lines / Breakthrough; hidden in Annihilation |
| 14 | AI intent icon | **Contextual** | Shown only during AI turn, 0.5 s before execution |
| 15 | "Why?" tooltip | **On Demand** | Player requests; expires start of next AI turn |
| 16 | Battle log (last 5 AI actions) | **Must Show** | AI GDD: "always visible during battle" |
| 17 | Targeting: armor-zone highlight | **Contextual** | Only during fire declaration hover |
| 18 | Targeting: penetration prediction | **Contextual** | Only during fire declaration hover |
| 19 | Targeting: push prediction | **Contextual** | Only during push declaration |
| 20 | Ammo Detonation alert | **Contextual** | Only when a detonation fires; 2 s then fades |
| 21–22 | In-world status glyphs | **Contextual** | Visible on unit sprite only while state is active |
| 23 | Non-active unit HP + status | **Contextual** | Shown in bottom bar on unit selection / inspect |
| 24 | Full detail panel | **On Demand** | Tap/click to expand; never blocks board by default |

**Conflict check — philosophy vs. Must Show count:** Must Show list has 10 permanent items (the Action Token indicator was added 2026-07-30; it sits beside the MP pips in the same Z3 section and adds no new zone).
For a tactics game requiring all-decision-relevant data, this is within the "information-dense"
philosophy band committed to in §HUD Philosophy. No conflict with "board is sacred" —
all Must Show items anchor to the screen frame (strip, phase label, bottom bar, battle log),
never overlapping the grid.

---

## Layout Zones

Layout is defined by Art Bible §7.A.4. This section maps information items to zones and
documents the ASCII wireframe. **The board owns the center — no persistent HUD element
overlaps the active grid.**

### Zone Map

```
┌─────────────────────────────────────────────────────────────────┐
│ [Z1 TOP-LEFT]                         [Z2 TOP-RIGHT]            │
│  Phase banner + acted-markers          Phase label              │
│  (portrait tile per tank, unordered)   Round / turn counter     │
│                                        End Turn button          │
├───────────────────────────────────────────┬─────────────────────┤
│                                           │ [Z4 RIGHT SIDEBAR]  │
│                                           │ PC only — collap-   │
│         H E X   G R I D                  │ ses on mobile       │
│         (no HUD overlay permitted)        │                     │
│                                           │ Full stat block     │
│                                           │ Crew condition      │
│                                           │ Upgrade slots       │
│                                           │ Battle log (5 rows) │
├───────────────────────────────────────────┴─────────────────────┤
│ [Z3 BOTTOM BAR — full width]                                     │
│  Portrait · Name · Class · HP | MP pips · Token | Ammo badges   │
│  Status icon row                    |  Action button row        │
│  [Mobile: battle log compact 3-line right of status]            │
└─────────────────────────────────────────────────────────────────┘
```

### Board-space overlays (NOT HUD zones — rendered on the hex grid layer)

These are transient, procedural, and anchored to board positions. They are NOT persistent
UI furniture. Per Art Bible §7.A.1: only the selection indicator and threat rays are
permitted board-space elements.

| Overlay | Trigger | Duration |
|---------|---------|---------|
| Selection indicator (L-bracket corners) | Unit selected | Persistent while selected |
| Threat ray (6 fire axes) | Fire declaration | During targeting |
| Armor-zone facing highlight on target | Fire declaration hover | During targeting |
| In-world status glyphs (16×16dp) | Status active on unit | Persistent while status active |
| AI intent icon | AI action chosen | 0.5 s before execution |
| Ammo Detonation alert | Detonation fires | 2 s, center screen, then fade |
| Bastion border pulse | Bastion active | While Bastion active |
| Suppression glyph on hex | Suppression applied | While suppressed |

### Zone Details

| Zone | Anchor | Visibility | Opacity in Resolution Phase |
|------|--------|-----------|----------------------------|
| Z1 — Phase banner + acted-markers | Top-left | Always | 50% |
| Z2 — Phase / Turn / End Turn | Top-right | Always | Phase label 100%; rest 50% |
| Z3 — Bottom bar | Bottom, full width | Always | 50% |
| Z4 — Right sidebar | Right edge, PC only | Always; collapses to drawer on mobile | 50% |

**Mobile drawer rule (mobile Z4 replacement):** tap active unit in Z3 → bottom drawer
expands to ~40% screen height (vertical clip + opacity, 180ms ease-out); contains full
stat block, crew, upgrades. Battle log shown as 3-line compact strip in Z3 bottom-right.

### Battle Log Placement

- **PC:** persistent 5-row panel at the bottom of Z4 (right sidebar), always visible.
- **Mobile:** compact 3-line strip at the right of Z3 (bottom bar), Must Show.
  Full log accessible via "Why?" panel flow (On Demand, after AI turn).

---

## HUD Elements

Each element is specified with: zone, category, visual form, update behavior, and binding
constraints from Art Bible §7 and interaction-patterns.md.

---

### Z1 — Phase Banner + Acted-Markers (top-left)

> **Design note:** This zone replaced the per-unit Initiative turn-order strip when Iron Hex
> moved to parameterized IGOUGO (`design/gdd/turn-structure.md`). There is no per-round
> turn-order queue: within a side's phase, the controller activates its own living units in
> any order it chooses. The readout communicates two things only — **whose side-phase is
> active** and **who on that side still has an action left** — not a ranked sequence.

**Category:** Must Show
**Visual form:** A prominent **Phase banner** (`PLAYER PHASE` / `ENEMY PHASE`, side order
set by `first_mover` — default player-first) above an unordered horizontal row of portrait
tiles, one per living tank on the currently-active side. Each tile: unit portrait thumbnail +
class colour border. Tiles are **not ranked or reordered** — position in the row is stable
per unit (e.g. deployment order) and carries no gameplay meaning.
- Tile size: minimum 44×44dp (touch-accessible; portrait is the tap target for inspect).
- Not-yet-acted tile: full brightness, class colour border.
- Acted tile (has acted this side-phase): dimmed to 50% opacity + checkmark glyph overlay
  (shape backup per Art Bible C-3/C-4 — never dim-only).
- Destroyed: removed immediately; remaining tiles animate to fill the gap (120ms ease-out).

**Update behavior:**
- Phase banner cross-fades (200ms) on each side-phase transition; all tiles for the newly
  active side reset to not-yet-acted (full brightness) simultaneously.
- On unit activation completing (any Turn-End Option), that unit's tile transitions to
  acted state: dim + checkmark, 120ms ease-out.
- No reorder animation exists — since there is no rank, tiles never slide to reflect a
  changed order (Alpha-era reorder-tint behavior is retired with the Initiative system).

**Tooltip (on hover PC / long-press mobile):** unit summary: `[Name] · [Class] · [Acted / Not yet acted]`.
Art Bible typography: Body 14px.

**Art Bible binding:** chamfered-rectangle tile borders ≥2dp at 3:1 contrast (C-1).
Tile colour border is class-semantic + luminance-distinct (C-3).

---

### Z2 — Phase Label + Round Counter + End Turn (top-right)

#### Phase Label
**Category:** Must Show
**Visual form:** All-caps heading, Semi-bold 600, 20px, tracked +0.05em.
States: `PLAYER PHASE` (Player Cyan `#2A9EB8`), `AI PHASE` (Enemy Red `#C84040`),
`RESOLUTION` (neutral `#9AA0B4`).
**Update behavior:** cross-fade 200ms on phase transition.

#### Round Counter / Turn Limit + Victory Condition Progress
**Category:** Must Show (round counter always; victory progress Contextual — shown only in
objective modes: KotH, Supply Lines, Breakthrough)

**Default state (Annihilation / no objective):**
`Round 3 / Turn 6 of 8` — monospaced value, Body 14px Semi-bold 600.
Turn limit countdown turns Amber `#D4A843` when ≤2 turns remain, paired with a
clock/hourglass glyph (C-2: amber + shape backup).

**Objective mode state (KotH / Supply Lines / Breakthrough):**
The round counter **swaps** to show victory condition progress instead. Round info moves to
a tooltip (long-press / hover on this element reveals `Round N of 8` + remaining turn count).
The swap is seamless — same position in Z2, same visual budget.

| Mode | Progress display | Example |
|------|-----------------|---------|
| King of the Hill | Hold counter: `🏁 HEX A: 2/3 held` (rounds opponent must dislodge) | Hex icon + fraction |
| Supply Lines | Capture count: `🔗 2/3 captured` | Chain icon + fraction |
| Breakthrough | Distance: `→ Zone B: 1/3 hexes` | Arrow icon + fraction |
| Annihilation | Turn counter only (round) | `Round 3 / Turn 6 of 8` |

Icon: outlined flat 16×16dp per mode (color + shape — C-2 compliant). Progress fraction shown
as `X/Y` monospaced (Value 14px). An Amber `#D4A843` tint with clock glyph still appears on
the progress element when ≤2 turns remain (urgency signal is mode-agnostic).

This placement was chosen because: (a) round counter and victory progress are both
"how much time / progress left" information — the same cognitive category; (b) swapping them
keeps Z2 at the same visual density on all platforms; (c) it avoids a dedicated banner that
would consume vertical space on mobile.

#### End Turn Button
**Category:** Must Show
**Visual form:** Chamfered rectangle, 56×48dp (largest interactive element — high-consequence
commit; size communicates weight). Label: `END TURN`, Semi-bold 600, 14px.
**States:** default → border `#4A5068`; hover (PC) → border `#7A8AAA`, 80ms;
press → border `#2A9EB8` + bg darken 10%, 80ms. No scale transform.
**Disabled during AI turn / resolution:** opacity 40%, not interactive.

---

### Z3 — Bottom Bar (active unit)

The bottom bar activates for the currently-acting or selected unit.

#### Unit Identity + HP
**Category:** Must Show
**Visual form:** Left section. Portrait (48×48dp chamfered), unit name (Heading 20px Semi-bold),
class badge (icon + label, Body 14px), **HP as discrete pips** (one pip per HP point; max HP
≤20 for all classes). Spent HP pips → `#4A5068`; remaining → class-semantic colour tint on
`#22252E`. Numeric value `HP 14/18` (monospaced Value 14px Semi-bold) shown alongside pips.
Pip row is consistent with MP pips: exact HP values matter in a tactics game where penetration
thresholds and overkill rules reference specific numbers — percentage ambiguity of a bar is
counter to the "every loss is traceable" pillar.
- Pip width: sized to fit max HP (20 pips max) within the left section of Z3 at ≥4dp each;
  at 20 pips the row is 80dp+gaps — viable on mobile (Z3 full-width).
- Distinction from MP pips: HP pips are horizontal, smaller (≤4dp), and not interactive.
  MP pips are larger (square, ≥8dp) and animate on spend. Layout keeps them in separate rows.

#### MP Pips
**Category:** Must Show
**Visual form:** Center section, upper row. Row of filled square pips (`#2A9EB8`), one per max MP
(1–3 base, up to 6 with Road + auras + Blitz — the row must expand gracefully; bonus MP pips
render with a lighter fill so the player can see which of their movement is temporary).
Spent pips → `#4A5068`, animate left-to-right (80ms per pip on spend, instant restore
on turn reset). MP icon: filled square (per Art Bible §7.A.3).
Reduced MP (Suppression / Track Damaged / Dreadnought / AI hesitation): remaining pips render
normally; denied pips render as a crossed-out pip with the causing status's glyph overlaid.
**A unit at 0 MP must not read as "finished"** — see the Action Token indicator below; the
distinction between "cannot move" and "cannot act" is the single most important thing this
row and the token row communicate together.

#### Action Token Indicator
**Category:** Must Show
**Visual form:** Center section, lower row, immediately beneath the MP pips and visually
distinct from them: a **chamfered hexagonal token** (not a square pip — shape must
disambiguate currency at a glance per C-2), 20×20dp, filled Player Cyan `#2A9EB8` while held,
→ `#4A5068` with a checkmark cut-out once spent. Animates with a single 120ms press-down when
consumed (heavier than an MP pip's tick — it is the turn's one deed).

**Restricted tokens.** A unit may hold a second token that only pays for one action type
(Autoloader / Rapid Fire → Shoot, Ram → Push, Fortress → Ambush; `upgrades-synergies.md`).
The indicator therefore shows **what each held token can buy, not just how many are held**:
each token carries the glyph of its permitted action(s) — the base token shows a generic
"action" glyph, a restricted token shows the specific one (gun / ram / reticle).
This is a hard requirement, not polish: without it a player taps Extinguish with an
Autoloader token in hand, is refused, and cannot see why. The Action Buttons row must
agree with it — a button unaffordable *only* because the remaining token is restricted uses
the unavailable style plus the restricted-token glyph, so the refusal is legible before the tap.

**Wording rule.** Never label this "AP" or reuse the square pip shape for it. The two
currencies were split precisely so the player stops doing arithmetic across them
(`turn-structure.md` Design History 2026-07-30); a shared visual language would undo that.

#### Ammo Badges
**Category:** Must Show
**Visual form:** Right of the MP / token rows. Each ammo type: icon + count `AP×3` (here "AP"
is the armour-piercing shell, not action points — the removed currency's name must not be
reintroduced anywhere else in this HUD). Active/loaded type: badge filled Player Cyan;
inactive: dim `#4A5068`. Updated on ammo switch / use.

#### Status Effect Icon Stack
**Category:** Must Show (while statuses are active)
**Visual form:** Below HP. Row of 24×24dp flat outlined icons, one per active status.
Each status: unique shape glyph, unique luminance-distinct colour (C-3). Statuses:

| Status | Glyph shape | Semantic colour | Luminance note |
|--------|------------|-----------------|----------------|
| Suppressed | Crossed shield | Amber `#D4A843` | L≈55 |
| On Fire | Flame | Flame Orange `#E85C30` | L≈48 |
| Disabled | Broken track | Grey `#7A8AAA` | L≈50 |
| Ambush-set | Eye / reticle | Amber `#D4A843` | L≈55 + shape disambiguates from Suppressed (C-2) |
| Done / Acted | Checkmark | Muted `#4A5068` | L≈30 |

Burn counter (Fire N/3): numeric overlay on the Fire glyph. `1/3`, `2/3`, `3/3`.
At `3/3` the counter turns bold — destruction is imminent.

#### Action Buttons
**Category:** Must Show
**Visual form:** Right section, row of 48×48dp chamfered icon-buttons (Art Bible §7.A.3).
Buttons: Move · Rotate Hull · Rotate Turret · Shoot · Ambush · (per-tank ability if applicable).
- Active / available: outlined white stroke on `#22252E`.
- Selected / declared: filled Player Cyan `#2A9EB8`, stroke inverts `#22252E`.
- Unavailable (insufficient MP): opacity 40%, not interactive, MP-pip glyph on the button.
- Unavailable (token already spent): opacity 40%, not interactive, spent-token glyph on the button.
- Unavailable (a token remains but is restricted to another action): opacity 40% plus the
  restricted-token glyph — the player must be able to tell "I have nothing left to act with"
  apart from "what I have left can only shoot".
- **Rotate Turret is never disabled by cost** (it is always free); it is disabled only by the
  Trench arc restriction, which uses its own glyph.
- Limited-use upgrade badge (e.g. "Blitz 1/1"): small numeric badge bottom-right of button.

#### Battle Log (mobile, compact)
**Category:** Must Show (mobile)
**Visual form:** 3-line compact text strip, right of status icon row, Body 14px, `#9AA0B4`.
Most recent entry topmost. On AI turn: newest entry highlighted `#2A9EB8` momentarily.

---

### Z4 — Right Sidebar (PC only)

#### Full Stat Block
**Category:** On Demand (PC: always expanded by default; collapsible)
**Visual form:** Chamfered panel. Sections: Class stats (HP/Armor F·S·R/Pen/Dmg/MP/Range/threat range),
Crew (3 slots, rank badge + name + condition icon), Upgrade slots (3 slots, state + chosen name).
Typography: labels Body 14px, values Value 14px monospaced Semi-bold.

#### Battle Log (PC)
**Category:** Must Show (PC)
**Visual form:** 5-row panel at bottom of sidebar, chronological (newest top).
Each row: turn icon + action summary, Body 14px, `#9AA0B4`.
"Why?" button: small On Demand button at top-right of log panel; activates last-AI-action
explanation tooltip (bottom of screen, expires at next AI turn start).

---

### Board-space: Targeting Overlays

#### Penetration Prediction
**Category:** Contextual (fire declaration hover only)
**Visual form:** Small panel anchoring to targeting cursor or target unit.
`Will penetrate` → text in `#2A9EB8` (Player Cyan). `Will bounce` → text in `#C84040`.
Effective pen value vs. armor value shown: `Pen 12 vs. Armor 10 ✓`.
**Disappears:** on cursor move away from target / fire cancel.

#### Armor-Zone Highlight
**Category:** Contextual (fire declaration hover only)
**Visual form:** Color overlay on the struck armor face of the target sprite.
Front arc → Amber flash; Side arc → Orange; Rear arc → Enemy Red.
Paired with facing arrow on the target hex.

#### Push Outcome Prediction
**Category:** Contextual (push declaration only)
**Visual form:** Arrow overlay on target hex indicating push direction; destination hex
highlighted green (clear) or red (blocked/chain). Text: `Push → [hex]` or `Blocked`.

#### Ammo Detonation Alert
**Category:** Contextual (Ammo Detonation only)
**Visual form:** Center screen, large (Display 28px, Semi-bold). Detonation banner,
e.g. `AMMO DETONATION`. Appears instantly at full opacity;
holds 2 s; fades out 300ms ease-in. Reduced-motion: hold 2 s, instant fade.
Audio: distinct detonation sound (specified in sound design). *(The old per-crit-result
pop-up is removed — combat is deterministic, CD-COMBAT-NO-CRIT; the only special outcome is a detonation.)*

---

## Dynamic Behaviors

### Phase Transitions

| Trigger | HUD Response |
|---------|-------------|
| Player Phase begins | Phase label cross-fades to `PLAYER PHASE` (200ms); Z1 tiles for the player's living tanks reset to not-yet-acted (full brightness); bottom bar activates once the player selects their first unit (any order — free squad orchestration). |
| AI Phase begins | Phase label → `AI PHASE`; Z1 tiles for the AI's living tanks reset to not-yet-acted; bottom bar deactivates action buttons (opacity 40%); AI intent icon appears above acting unit 0.5 s before action. |
| Resolution phase | Phase label → `RESOLUTION`; all zones except phase label drop to 50% opacity; board is fully readable. |
| New round | Z1 banner and tiles reset at the start of each side-phase (see Player Phase / AI Phase begins above) — there is no round-start reorder, since tiles are never ranked. |

### Unit Selection / Inspect

| Trigger | HUD Response |
|---------|-------------|
| Player selects own unit | Bottom bar populates with that unit's data; stat panel (Z4 / mobile drawer) updates. |
| Player taps non-active allied unit | Bottom bar shows unit summary (condensed: HP, MP remaining, token held/spent, status icons); action buttons replaced with inspect state. |
| Player taps enemy unit | Bottom bar shows enemy-visible data only (class, HP if visible, active status glyphs). Fog-of-war: loaded ammo type and whether the unit still holds its Action Token are hidden — an enemy's unspent token is exactly the "is that thing about to shoot me" information the fog is meant to withhold. |
| Second tap (mobile) | Bottom drawer expands to full detail panel (180ms ease-out clip). |

### Status Changes

| Trigger | HUD Response |
|---------|-------------|
| Suppression applied | Suppression glyph appears on unit's hex (board-space); MP pip row updates showing denied pips with the suppression overlay; the **Action Token indicator is explicitly left unchanged** (a suppressed unit still shoots — if the token dimmed here the player would misread Suppression as a disable); status icon added to Z3 stack. |
| Fire status applied | Fire glyph appears on unit sprite; burn counter `1/3` overlaid; status icon added to stack. |
| Fire counter advances | Numeric overlay updates `2/3` → `3/3`; at `3/3` counter goes bold. |
| Unit Disabled | Disabled glyph appears; bottom bar for that unit shows Disabled state; tile in Z1 marks acted (dim + checkmark) if not already. |
| Unit Destroyed | Tile removed from Z1 (remaining tiles slide to fill, 120ms); board transition handles destruction VFX. |
| Bastion activated (Heavy stationary) | Hex border pulse applied to Heavy's hex (board-space); if Heavy is selected, front armor value in Z4 shows bolded +3. |

### Resolution Phase HUD Behavior

During the resolution phase (shot animation, push, detonation, etc.):
- All HUD panels drop to 50% opacity.
- Targeting overlays and board-space animations are the primary communication channel.
- No user input is accepted during resolution; End Turn button is disabled.
- HUD returns to 100% opacity when resolution completes and active player's input is expected.

---

## Platform & Input Variants

Input methods: Keyboard/Mouse (PC primary) / Full Touch (Mobile). Partial Gamepad.
No hover-only interactions anywhere (platform policy; mobile constraint).

### PC Layout

- Z4 right sidebar is **always visible** (persistent, not toggled).
- Battle log: 5-row persistent panel in Z4.
- Keyboard shortcut hints (Caption 11px, `#4A5068`) visible alongside action buttons and
  End Turn — only when no touch input detected in the last 30 seconds (platform-adaptive).
- Hover state on interactive elements: border `#4A5068` → `#7A8AAA`, 80ms. All hover states
  also have a non-hover equivalent (keyboard focus / gamepad selection) — no information
  is conveyed by hover alone.

### Mobile Layout

- Z4 right sidebar **collapses**. Replaced by bottom drawer (tap unit → expand, 180ms ease-out).
- Battle log: 3-line compact strip in Z3 bottom-right (Must Show, condensed).
- All touch targets ≥44×44dp; action buttons 48×48dp; End Turn 56×48dp.
- Bottom drawer touch target: full-width drag handle at drawer top (≥44dp height).
- MP pips and the Action Token indicator: display-only (not interactive), may be smaller than 44dp.
- No keyboard shortcut hints displayed.

### Gamepad (Partial)

- Focus ring: chamfered border highlight (same as keyboard focus state) rendered on
  focused element. Must use dual-focus system (Godot 4.6): mouse/touch focus and
  keyboard/gamepad focus are independent; both must be visually represented.
- Z1 phase-banner tiles: D-pad navigable; A (confirm) = inspect selected unit.
- Z3 action buttons: face-button mapped per control scheme.
- End Turn: dedicated mapping (suggest Start/Menu); size communicates weight.
- "Why?" button: accessible via shoulder button or bumper after AI turn.

### Safe Zone

All persistent HUD zones (Z1, Z2, Z3, Z4) must respect platform safe zones (8% inset from
screen edge on mobile). Board occupies the safe-zone content area; HUD anchors to safe-zone
edges, not screen edges.

---

## Accessibility

**Tier:** WCAG 2.1 Level AA (committed in `design/ux/accessibility-requirements.md`).

### Contrast (WCAG 1.4.3 / 1.4.11)

| Element | Min ratio | Note |
|---------|-----------|------|
| Body text, labels (14px+) | 4.5:1 | All stat labels, log entries |
| Large text (≥18pt or 14pt bold) | 3:1 | Heading 20px, Display 28px |
| UI component borders (chamfer) | 3:1 | Must be verified on real mobile hardware (C-1) |

### Color Independence (WCAG 1.4.1)

Every state communicated by color is ALSO communicated by shape/icon/label:
- Phase label: color + all-caps label text.
- Penetration prediction: color + ✓/✗ symbol + numeric comparison.
- Status glyphs: each status has a unique shape (C-3); luminance-distinct from each other.
- Amber warnings (suppression, low turn): amber + distinct shape glyph (C-2).
- MP pips spent: color change + pip changes to dim state (shape change if using filled vs. empty).
- Action Token spent: color change + a checkmark cut-out appears (shape change, not colour alone).
- Token restriction: conveyed by the permitted-action glyph (shape), never by colour alone.
- Phase banner + acted-marker tiles: not-yet-acted vs. acted communicated by opacity change **plus** a checkmark glyph overlay on acted tiles (never opacity alone) — see Art Bible C-4.

### Keyboard / Gamepad Navigation

- All interactive elements are reachable via Tab (keyboard) and D-pad (gamepad).
- Focus order: Z2 (End Turn) → Z3 action buttons → Z1 phase-banner tiles → Z4 sidebar elements.
- Each focusable element has a visible focus indicator (chamfered border highlight, same
  as hover state, always rendered — not hover-only).
- No focus traps: Esc / B-button always returns to the action button row.

### Screen Reader (AccessKit, Godot 4.5+)

- Z1 phase-banner tiles: accessible name = `"[UnitName], [Class], not yet acted / acted, PLAYER PHASE"`
  (side name reflects the currently active phase).
- Z3 bottom bar: accessible name = `"[UnitName], HP [X] of [Y], [X] MP remaining, action token [held/spent]"`.
  When a restricted bonus token is held, append what it can pay for: `"plus one shot-only token"`.
- Action buttons: name = button label + cost + current state (`"Shoot — costs your action, available"` / `"Move — 1 MP, available"` / `"Extinguish — needs your action, unavailable, only a shot-only token remains"`). The reason for unavailability must be spoken, not implied by dimming.
- End Turn: `"End Turn"` + disabled state announcement when not actionable.
- Status icons: accessible names per status (`"Suppressed"`, `"On Fire, 2 of 3 turns"`, etc.).
- Board-state screen reader (full position narration) is **out of scope** for MVP per
  `design/ux/accessibility-requirements.md` §Out of Scope.

### Reduced-Motion

- All transitions collapse to instant state change (no cross-fade, no slide, no clip animation).
- Phase banner + acted-marker tile reset (side-phase begins): instant snap, no cross-fade.
- Crit pop-up: hold 2 s, then instant dismiss.
- Selection indicator: appears at full scale immediately.
- Gated by system accessibility setting; applies across all platforms.

---

## Open Questions

1. ✅ **RESOLVED — HP display: discrete pips** (2026-06-01). HP uses a discrete pip row
   (max 20 pips, ≥4dp each, horizontal). See §HUD Elements — Unit Identity + HP.
   Rationale: exact HP values matter in a tactics game (penetration thresholds, overkill rules);
   consistent with MP pips; percentage ambiguity of a bar is counter to the readability pillar.

2. ✅ **RESOLVED — Victory condition progress: swaps with round counter in Z2** (2026-06-01).
   In objective modes (KotH/Supply Lines/Breakthrough) the round counter element swaps to show
   victory progress; round info available via tooltip. See §HUD Elements — Round Counter /
   Turn Limit + Victory Condition Progress.

3. **"Why?" button placement (advisory).** Specified as a small button in Z4 log panel (PC)
   and implied by the log strip (mobile). Consider a transient badge on the last log entry
   after each AI turn — more discoverable without cluttering the persistent UI. Resolve before
   the first AI-readability implementation story.

4. **No player journey map.** `design/player-journey.md` does not exist. Player emotional
   state on battle-screen arrival is inferred (high cognitive load, active decision-making)
   rather than mapped from a journey arc. Create the journey map to validate assumptions,
   especially for the crew-death emotional beat.
   Template: `.claude/docs/templates/player-journey.md` — or run `/ux-design` Phase 2b.

5. **Crew condition in bottom bar (mobile).** The crew's wound/rank state is accessible
   via the Z4 drawer on mobile, but the crew-death beat (flagged by CD and AD as the primary
   emotional moment) may need a more prominent notification at the moment of crew loss — not
   just a state change in the drawer. A brief overlay or bottom-bar flash should be considered.
   Design in the vertical slice phase before the first Crew implementation story.
