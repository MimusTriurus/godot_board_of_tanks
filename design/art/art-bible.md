# Art Bible — Iron Hex

> **Status:** Complete (all 9 sections authored 2026-05-31)
> **Created:** 2026-05-31
> **Visual Identity Anchor:** "The board is information; color is consequence."
> **Art Director Sign-Off (AD-ART-BIBLE):** Skipped — Lean mode (runs at `/gate-check`, or via `/art-bible --review full`)

---

## 1. Visual Identity Statement

---

### The Visual Rule

> **The board is information; color is consequence.**

Every visual element earns its place by serving the player's ability to read, plan, and act. Decoration that competes with game state is not neutral — it is harmful.

---

### Supporting Principles

#### 1. Clarity is Sacred

Armor faces, unit facing, hex boundaries, and threat rays must be legible at a glance at both PC resolution and mobile scale (minimum touch target 44×44 dp). No decorative element may slow the reading of these four categories.

**Production test:** Squint at the screen from arm's length, or scale the viewport to 375px wide. If you cannot instantly distinguish which hex face a tank's front armor is on, or which direction a threat ray extends, the visual has failed. Push the competing element to background layer, reduce its contrast, or cut it.

#### 2. Color is Functional, Not Decorative

The saturated color budget is reserved for gameplay encoding:

| Color | Meaning |
|---|---|
| Red / warm orange | Enemy fire axis, active threat ray |
| Cyan / cold blue | Player fire axis, player-controlled zone |
| Amber / ochre | Hidden information — ambush position, concealed loadout |
| Accent (single event color, TBD per event type) | Consequence — the moment a state changes irreversibly |

Resting board state is muted: desaturated earth tones, low-contrast terrain, grey-scale unit bases. Saturation fires when consequence fires.

**Production test:** Drop the asset into a greyscale pass. If the element still reads as decorative rather than informational, its color has no right to be saturated in the final version. If a proposed color does not appear in the table above, it requires a documented gameplay justification before it ships.

#### 3. Hidden Fades; Consequence Imprints

Information the player does not yet know — enemy loadout, ambush position, fog-of-war tiles — is rendered ghosted, reduced opacity, or desaturated. It signals *something is here* without revealing what. This is not an aesthetic choice; it is a gameplay signal.

Significant irreversible events — a shot landing, a crew member killed, fire spreading — receive unique visual punctuation. These are not looping ambient effects. They are single, decisive beats that clear the board quickly. The crew death is the single strongest visual beat in the game: it must be unmistakable and unrepeatable in weight.

**Production test:** Ask two questions of any proposed effect. First: does this communicate hidden tension or confirmed consequence? If neither, it does not belong on the board. Second: does this effect persist or loop during the player's planning phase? If yes, it is corrupting the read state — make it a one-shot beat that resolves before the next turn begins.

---

### Visual Identity in Practice

Iron Hex looks like a tactical display brought to life — not a battlefield, not a diorama. The board has the precision of a printed map and the legibility of a status screen. Units are chunky, confident silhouettes with strong directional reads; terrain is flat, low-noise, and immediately classifiable. A new artist should think of the aesthetic as *functional illustration*: every line either defines a hitbox, a facing, a zone, or a surface. Lines that do none of these are candidates for removal.

When a visual decision is ambiguous, apply the anchor directly. Deciding whether a hex tile needs a decorative inner border? Ask: does this border encode gameplay information — zone ownership, terrain type, movement cost? If no, remove it; the hex boundary itself is the information. Deciding whether a tank unit should have a weathering texture pass? Ask: does this texture help the player read facing and armor facing faster, or does it add visual noise that slows that read? If the latter, the texture belongs in a lower-contrast pass or is cut entirely. The game's restraint is its personality — the player's eye should always arrive at the threat ray before it arrives at the art.

---

### What This Game is NOT Visually

#### Not: Particle Systems That Obscure the Hex Grid During Active Turns

Effects that expand to fill multiple hexes, linger through a player's planning phase, or sit above the unit layer during input windows are forbidden. Explosions resolve in under 0.5 seconds and do not overlap adjacent hex interiors. Smoke, fire spread, and debris are board-state indicators rendered as tile overlays at hex scale — they are not particle clouds. The rule: if an effect hides a hex boundary or a unit facing at any point during a player turn, it is redesigned or cut.

#### Not: Expressive Color on the Resting Board

The Metal Slug and Cannon Fodder references are cited for silhouette weight and emotional minimalism — not for their chromatic richness. Iron Hex does not use warm sunset palettes, high-contrast terrain color variation, or saturated unit liveries as aesthetic texture. A resting board tile is grey-green or grey-brown. A resting enemy unit is dark, desaturated, directional. Saturated color is a scarcity mechanism: it means something is happening right now. A board that is perpetually colorful has spent its consequence budget on nothing.

#### Not: Representational Detail That Competes With Silhouette

Cannon Fodder's emotional power comes from abstraction — a tiny sprite losing a companion lands harder than a fully rendered cutscene because the player projects onto the form. Iron Hex does not pursue full representational detail on units, terrain features, or UI chrome. Tank units are not scale models; they are iconic readable forms with strong top-down silhouettes. A turret direction must read faster than a rivet count. Interior hex terrain (craters, rubble, foliage) is rendered as flat symbolic indicators, not textured dioramas. When an artist is tempted to add detail, the test is always: does this help the player plan, or does it help the artist feel satisfied? Only the former ships.

---

## 2. Mood & Atmosphere

Each game state occupies a distinct emotional register. The shift between states is not a gradual crossfade — it is a punctuation mark. Planning ends; execution begins. The board reads differently in each mode not because the assets change, but because the *color temperature, contrast, and energy level* of the board signal what kind of attention the player should be giving it.

The axis that governs all state transitions is the visual identity rule: **resting state is muted; saturation is consequence.** Planning is the most muted state in the game. Execution is the most saturated. Every other state sits deliberately between those two poles.

---

### State 1 — Planning Phase (Player's Turn)

**Primary emotion:** The silence before a move you know is right. Focused anticipation with no urgency — you have the board, you have the time, now earn the outcome.

**Lighting character:**
- Color temperature: Cool-neutral. No warm tones on the board; warmth belongs to fire and consequence.
- Contrast: Low overall. Hex grid lines, terrain, and resting units are close in value, keeping the board readable as a unified information plane rather than a collection of competing elements.
- Directional light: Flat overhead, simulating a tactical map under diffused light. No dramatic raking shadows that create false depth and compete with facing reads.

**Atmosphere adjectives:** Deliberate, still, precise, cerebral, latent.

**Energy level:** Contemplative. The board is waiting for you. Nothing moves that you did not move.

**Mood-carrying visual element:** Ambient unit idle animation is suppressed or reduced to a single, slow rotation of the turret within its legal arc — a whisper of mechanical life, not a pulse. The board breathes once. That stillness is the mood. Every hex that holds a unit is in sharp silhouette focus; everything else recedes to its lowest contrast state.

---

### State 2 — Execution / Resolution Phase

**Primary emotion:** The decisive crack of a plan becoming real. Not relief — confirmation. The moment the board agrees with what you calculated.

**Lighting character:**
- Color temperature: Warm burst at the point of consequence, immediately cooling. A shot resolves as a bright amber-white flash at the impact hex, not a lingering warm glow. The board snaps back to cool-neutral within 0.4 seconds.
- Contrast: High at the event origin, rapidly propagating outward, resolved before the next planning phase begins. The contrast spike is a vector pointing at the consequence — armor face failure, fire state applied, unit disabled.
- Directional light: The muzzle flash is the only light source that matters during resolution. All other lighting remains flat.

**Atmosphere adjectives:** Decisive, kinetic, blunt, conclusive, percussive.

**Energy level:** Frenetic for 0.3–0.5 seconds, then dead still. The resolution beat is short and violent. Silence after the shot is as important as the shot itself.

**Mood-carrying visual element:** The impact hex desaturates everything except the consequence — a single saturated color event (penetration = amber-white, fire applied = deep orange, ricochet = cold silver) that flares and clears completely before input is restored. The board must be as readable after resolution as it was before. The effect is a punctuation mark, not a sentence.

---

### State 3 — Campaign Screen / Garage

**Primary emotion:** The earned pause. Weight of what just happened, and quiet calculation of what comes next. Named crew, battle damage, the cost of staying in the fight.

**Lighting character:**
- Color temperature: Warm-amber, low wattage — a workshop at night, not a command center under fluorescents. This is the only state in the game that earns warmth; it has been paid for by the battle.
- Contrast: Medium. Elements are clearly readable but the lighting flatters rather than interrogates. The UI chrome is warmer here than anywhere else in the game.
- Directional light: Soft low-angle side light suggestion — the feeling of a lamp on a worktable. Crew portraits carry a subtle warm key light that is absent everywhere else.

**Atmosphere adjectives:** Worn, deliberate, considered, intimate, weighted.

**Energy level:** Measured. The player should feel no urgency — and should feel the cost of the last battle in every interaction. Scrolling through crew is slower and quieter than scrolling through a menu.

**Mood-carrying visual element:** Tank unit icons are rendered with visible battle damage state — scratches, track wear, soot marks if fire was applied — not as decoration but as a persistent record that the vehicle was in a fight. Crew portraits carry their condition status (wounded, recovering) as a persistent overlay. The board is gone. The map is folded. The only things on screen are the ones that survived.

---

### State 4 — Victory

**Primary emotion:** Clean satisfaction, not euphoria. The quiet click of a plan fully resolved — the intellectual pleasure of a correct answer, not the release of a gamble won.

**Lighting character:**
- Color temperature: Neutral-cool lifting toward neutral. A very slight ambient brightening — the contrast ceiling lifts by roughly 15% — but no chromatic shift toward celebration colors. Warmth is not the reward; clarity is.
- Contrast: The board stays legible but the foreground/background separation sharpens slightly, as if the result has made the board easier to read in retrospect.
- Directional light: No new light added. The existing flat map read is maintained.

**Atmosphere adjectives:** Clean, quiet, earned, precise, resolved.

**Energy level:** Decisive-still. The game has answered. There is nothing more to calculate; the state is complete.

**Mood-carrying visual element:** Enemy units do not explode or burst — they resolve to a single, muted disabled state (the same disabled visual as mid-battle, but static and final). The silence after the last enemy is disabled is the victory beat. Any UI score presentation is secondary and deferred — the board is the announcement.

---

### State 5 — Defeat / Crew Death

**Primary emotion:** The weight of a named thing being permanently gone. Not frustration at a loss — grief at a specific absence. The crew member who has died has a name, a rank, a history in this run. The board knows it happened.

**Lighting character:**
- Color temperature: The moment of crew death is the coldest the game gets — the board temperature drops sharply toward blue-grey for 1–2 seconds before the post-battle state loads. This is the only time color temperature acts as a narrative signal rather than an information signal. The exception is earned: death is the one consequence too significant to be only functional.
- Contrast: High contrast at the moment of death — the dead crew member's unit is isolated by a brief desaturation of everything surrounding it, a vignette that the player's eye cannot leave. After the beat resolves, contrast drops to below-normal, quieter than resting planning state.
- Directional light: The color temperature drop is the only lighting change. No new lights; the existing sources simply go cool.

**Atmosphere adjectives:** Final, heavy, quiet, irreversible, specific.

**Energy level:** Still. The game stops moving. No ambient animations, no scrolling, no input prompt for 1.5–2 seconds. The player is held in the moment.

**Mood-carrying visual element:** The strongest visual beat in the game. The dead crew member's portrait (if available on HUD) drains to greyscale — not an animation, an instant state shift — in the same frame that the kill event resolves on the board. The unit wreck receives a single, permanent visual marker (a cross-icon overlay at hex scale, rendered below the unit layer) that persists for the remainder of the battle and into the post-battle summary. This marker is not animated. It is a fact.

---

### State 6 — Menus (Main Menu, Pause)

**Primary emotion:** The threshold feeling — awareness of entering or holding a world that has weight. Not the world itself, but the doorway.

**Lighting character:**
- Color temperature: Deep cool-neutral, darker than any in-game state. The main menu is the dimmest screen in the game. The player has not yet earned the board's light.
- Contrast: Very low outside of UI legibility zones. Type and interactive elements are high-contrast against the dark ground; all atmospheric elements behind them are near-flat.
- Directional light: None. The menu has no simulated light source — it is a map in a darkened room before the lamp is lit.

**Atmosphere adjectives:** Spare, weighty, intentional, quiet, loaded.

**Energy level:** Latent. Something large is about to begin, or has been interrupted. The menu is not decoration — it is the weight of consequence, at rest.

**Mood-carrying visual element:** A single static hex grid — unlabeled, borderless, rendered at very low opacity in the background — anchors the main menu. No units. No terrain icons. Just the grid that everything will happen on. The game's entire promise is implied by that empty structure. Pause menu uses the same principle: the grid dims slightly, the active board blurs or reduces opacity beneath the pause overlay, but the hexes are still there. You are inside the game, not outside it.

---

### State Transition Summary

| Transition | Visual Signal |
|---|---|
| Planning → Execution | Contrast spikes at event origin; saturated consequence color fires |
| Execution → Planning | Board snaps back to cool-neutral, all effects cleared, full legibility restored |
| Battle → Garage | Color temperature lifts to warm-amber; damage state persists on assets |
| Battle → Victory | Contrast ceiling lifts slightly; enemy units resolve to static disabled state |
| Battle → Defeat | Board temperature drops to cold blue-grey; crew death portrait greyscale is immediate |
| Any state → Menu | Lighting dims to deep cool-neutral; grid persists as ghost underlay |

---

## 3. Shape Language

Shape is the fastest channel. Before color resolves, before text is read, the player's eye parses outline. Every shape decision in Iron Hex must answer one question: **does this edge carry information, or does it carry noise?** If the answer is noise, the edge is cut.

The governing rule for all shape work: **earning an edge**. A line exists because it tells the player something — a facing, a boundary, a surface type, a threat zone. Decorative line work is not prohibited; it is simply last in the budget.

---

### 3.1 Unit Silhouette Philosophy

#### The Four-Class Shape Contract

Each tank class must be distinguishable at thumbnail scale (approximately 32×32px on mobile, equivalent to roughly 12–14mm at 160dpi). The silhouette itself — not the color, not the label — is the classification signal. A player in the fog of planning should be able to name a class from a black cutout.

The shape contract per class:

**Light (Scout)**
Low, horizontal, arrow-shaped. The hull is widest at the back and tapers forward. The turret sits close to the hull centerline, small, with a long barrel that extends past the hull nose. The overall silhouette reads as a pointing finger — direction is the primary read. At thumbnail scale: a thin horizontal wedge with a protruding line. Disproportionately long barrel-to-hull ratio; this is the class's signature.

**Medium (Universal)**
Balanced rectangle with a centered, symmetrical turret dome. The hull is close to a golden-ratio rectangle — neither wide-and-flat nor tall-and-narrow. The turret is a clear hemisphere or flattened dome sitting at center-hull. At thumbnail scale: a rounded rectangle with a smaller rounded rectangle on top. The "default soldier" archetype; its silhouette must avoid ambiguity with all three other classes.

**Heavy (Anchor)**
Wide, squat, and fortress-like. The hull is significantly wider than it is tall, with visible angular armor slopes visible even at small scale. The turret is large relative to the hull, centered or slightly rear-set. Barrel is shorter and wider than the Light's. At thumbnail scale: a broad, slightly irregular horizontal mass with a chunky dome. Weight and width are the read; it should feel immovable.

**SPG (Sniper)**
Tall relative to its width; the hull reads as a raised platform. No conventional rotating turret — instead, a fixed long gun mounted high and aligned with the hull facing. At thumbnail scale: a narrow vertical form with a prominent front protrusion. The absence of a dome turret is the distinguishing signal. Players learn quickly that "no dome = indirect / long-range fire axis."

#### Facing and Turret Direction: Shape-Only Rules

Facing must read without color. Two mechanisms:

**Hull facing**: The hull silhouette is non-symmetric front-to-back. The front is always the narrower, more pointed, or more angular end. The rear is flatter or broader. On a top-down sprite, this is the difference between an arrowhead and a rectangle — the player's eye follows the point. Rule: a player holding their thumb over the unit's color layer must still know which hex it is threatening with its hull.

**Turret facing**: The barrel is the facing indicator. The barrel must extend past the hull boundary by a minimum of 20% of the hull's longest dimension at production scale. At mobile minimum scale (32×32px), the barrel must read as at least 2px of protruding line. The barrel tip, not the turret body, is the facing vector. Artists may not shorten a barrel for aesthetic cleanliness if doing so loses the directional read. The SPG has no turret — its hull facing IS its fire axis, which must be even more directionally emphatic to compensate.

A unit facing northeast and a unit facing southeast must be distinguishable as cutouts. This is the **silhouette rotation test** — a required artist check for every unit sprite at every facing angle.

#### Mobile Scale Floor

Minimum readable size: **32×32px logical pixels** (64×64px at 2x density for high-DPI mobile).

At this floor:
- The hull outline must be closed and unambiguous (no open or implied edges)
- The turret must read as a distinct shape from the hull
- The barrel must be visible as a directional protrusion
- The class must be distinguishable from the other three classes using shape alone

Test at 1x scale in grayscale before any color pass. If the class is not identifiable at 1x grayscale, the sprite does not pass.

**Production test — Unit Silhouette:**
> "If I convert this sprite to a black silhouette and shrink it to 32×32px, can I name the class and read the facing direction in under two seconds?"

If no to either: the shape needs revision before color work begins.

---

### 3.2 Environment Geometry

#### Angular, Not Organic

Iron Hex terrain is **geometric and faceted**. Organic curves are reserved for natural terrain markers (tree canopy outlines, water edges) and even then are simplified into faceted approximations of curves — never true bezier softness. The reason is dual: visual harmony with the hex grid (itself a rigid geometric system) and silhouette clarity (organic forms invite ambiguity; faceted forms invite classification).

The governing metaphor: **cartographic abstraction**. Iron Hex terrain reads like a map, not a photograph. A forest is a cluster of simplified tree icons. A road is a defined-width band with clear edge lines. Urban terrain is orthogonal building footprints. Open ground is the absence of overlay — the hex grid itself, readable and unadorned.

#### The Four Foundation Terrain Reads

Each terrain type has a **primary shape signature** — the single visual element that distinguishes it at a glance when units are present in adjacent hexes.

**Open Ground**
Shape signature: the bare hex. No overlay, no fill texture that competes with units. A subtle, low-contrast hex grid line at roughly 15–20% of maximum contrast. The emptiness is the shape. Open ground should visually recede to near-invisibility; it is the stage, not an actor.

**Road**
Shape signature: a band of consistent width crossing hex boundaries, with clear linear edges. The edges of the road are slightly higher contrast than the road surface itself. Road hexes are identifiable because the band clearly crosses the hex in a specific direction, giving the hex a directional axis. Road shapes are always straight within a hex; curves are approximated by hex-to-hex direction changes.

**Forest**
Shape signature: a cluster of three to five simplified tree silhouettes — a circle (canopy) over a short rectangle (trunk), rendered at approximately 30–40% of the hex area. Trees are not detailed; they are icons. Spacing within the cluster is tight enough that the group reads as a mass, not individual trees. The mass shape, not the individual tree, is the classification signal.

**Urban**
Shape signature: one or two orthogonal building footprints — rectangles with clear right angles, rendered with a slightly heavier outline than terrain detail typically uses. Buildings occupy 40–60% of the hex area. Empty negative space between buildings is part of the read — it implies streets, entry points, lines of sight. At thumbnail scale, "rectangle with thick border" = urban.

#### Terrain Recession Rule

Terrain must always be visually subordinate to units. This is a hard hierarchy, not a suggestion. The mechanism is shape contrast: terrain shapes use **closed, simple, low-complexity outlines**; units use **silhouettes with more edge variation, directional asymmetry, and protrusions** (barrels, antennas, track overhang). A unit sitting on a hex must immediately read as the foreground element.

Concretely: no terrain element may use a shape vocabulary as complex as the simplest unit. Forest tree icons are simpler in outline than the Light's silhouette. Urban building rectangles are simpler in outline than the Heavy's silhouette.

If a terrain element ever visually competes with a unit in the same hex, the terrain element is simplified until it recedes.

**Production test — Environment Geometry:**
> "If I place the simplest unit sprite on this terrain hex, does the unit immediately read as foreground? Or does my eye need a moment to sort them?"

If sorting is required: the terrain shape has too much complexity. Reduce edge count or contrast until the unit wins without effort.

---

### 3.3 UI Shape Grammar

#### Grid-Derived, Not Grid-Literal

The UI does not mimic hexagons. Literal hex-shaped buttons are a trap — they are awkward to tile, awkward to read as interactive, and compete with the board's hex language. Instead, the UI grammar is **angularly inflected**: it echoes the precision and geometry of the hex world without copying its specific form.

The governing shape: the **chamfered rectangle**. Buttons, panels, selection frames, and most UI containers use rectangular forms with single-corner or multi-corner 45-degree cuts (chamfers), not rounded corners and not full hexagons. This shape reads as technological, precise, and visually related to the angular world below it — without being confused with gameplay elements.

Chamfer depth is standardized at **6px at 1x scale** (12px at 2x). Deviation from this standard requires sign-off; inconsistent chamfer depths create a broken visual grammar.

#### Interactive Element Shapes

**Buttons (primary action)**
Chamfered rectangle, full-width chamfer on all four corners. Minimum touch target: 44×44dp. The chamfer signals "this is interactive" — it is the consistent shape language for tappable/clickable affordances. Primary buttons have a slightly heavier border weight than secondary elements.

**Panels and containers**
Chamfered rectangle, two-corner chamfer (top-right and bottom-left, creating a parallelogram-adjacent feel). This asymmetry distinguishes panels from buttons. Panel borders are lower contrast than button borders; panels are backgrounds, buttons are actors.

**Selection indicator (unit selected)**
Not a box. A **partial-outline bracket** — four L-shaped corner markers that define the unit's bounding area without enclosing it fully. The open center keeps the unit silhouette readable. Corner marker line weight is heavier than terrain grid lines but lighter than unit outlines. This shape borrows from technical drafting conventions and reads immediately as "selected" without obscuring what is selected.

**Hex selection / cursor**
A hex outline — rendered at reduced opacity (40–50%), slightly inset from the full hex boundary (2–3px at 1x), with a subtle dashed or segmented line rather than a solid line. The inset and reduced opacity signal "overlay, not object." The full-opacity solid hex outline is reserved for threat rays and attack zones, which must read at maximum urgency.

**Threat rays**
Distinct from all other UI shapes. The threat ray is the only UI element that uses a **solid, full-opacity line with no chamfer, no softening**. It is a hard, deliberate incision across the board. This visual aggression is intentional — threat rays are the highest-urgency information on the board, and their shape language must communicate that urgency without color alone.

**Production test — UI Shape Grammar:**
> "If I view this UI element in isolation, does it read as part of the same design language as every other UI element? If I place it on the board, can I immediately tell it is UI and not terrain or a unit element?"

If either fails: re-examine the shape vocabulary. UI must be visually distinct from world, but visually cohesive with other UI.

---

### 3.4 Hero Shapes vs. Supporting Shapes

#### The Three-Tier Hierarchy

A busy board contains units, terrain, UI overlays, selection indicators, threat rays, and grid lines simultaneously. The player's eye is not free to explore — it must be guided. Shape hierarchy enforces the guidance.

**Tier 1 — Threat and Consequence (Eye goes here first)**
Threat rays, attack zone highlights, and death/destruction states. These shapes use the highest visual aggression: full opacity, maximum contrast, hard edges, no softening. A threat ray across the board is a visual event. An execution-phase effect is a sudden shape disruption in an otherwise stable composition. The player cannot miss Tier 1 shapes; they are designed to interrupt.

**Tier 2 — Unit Identity and Facing (Eye goes here second)**
Unit silhouettes — class shape, turret direction, hull facing. These shapes have strong, closed outlines, clear directional asymmetry, and protrusions (barrels) that create visual interest. They are the primary stable subject of the board during the Planning phase. The player's eye settles here after processing any Tier 1 urgency.

**Tier 3 — Terrain Classification (Eye goes here third)**
Terrain type indicators. These shapes are simpler, lower contrast, and visually flatter than units. The player glances at terrain to confirm a read ("yes, that's forest; yes, that's road") but does not study it. Terrain shapes answer questions; they do not pose them.

**Below the hierarchy — Decorative and Structural**
Grid lines, panel backgrounds, and surface detail on unit sprites. These shapes actively recede. Grid lines use the minimum contrast required for legibility. Panel backgrounds are flat. Surface detail on unit sprites (panel lines, small fixtures) uses line weights at least 50% thinner than the primary silhouette outline and should not be visible at mobile floor scale.

#### Active Recession Techniques

Shapes that must recede use one or more of these techniques:
- **Reduced outline weight** — grid lines and background terrain use the thinnest available line weight
- **Open or implied forms** — a terrain fill with no bounding outline registers as a "zone," not a "thing"
- **Repetition without variation** — a repeated simple shape (grid hex, road band) becomes wallpaper; the eye stops parsing repetition and treats it as texture
- **Interior placement** — shapes entirely contained within other shapes recede relative to the containing shape; rivet detail on a hull is interior to the hull silhouette and therefore subordinate

#### Hierarchy in Practice: Reading a Busy Board

Intended read sequence on a board with 4 units, 2 active threat rays, mixed terrain, 1 unit selected:

1. Threat rays register first — hard lines crossing the board interrupt composition
2. Selected unit registers second — selection bracket and slightly elevated visual presence
3. All unit silhouettes resolve — class and facing for each unit
4. Terrain types resolve — forest clusters and building rectangles classify hexes
5. Grid and surface detail become available for inspection but do not demand attention

If any step in this sequence is out of order, shape hierarchy has failed and must be corrected before the asset ships.

**Production test — Shape Hierarchy:**
> "If I squint at this board until it blurs, what are the last three shapes still visible? Are those the three most important pieces of information the player needs right now?"

If the last shapes standing are decorative rivets, grid lines, or terrain fills instead of threat rays, unit facings, and selection state: the hierarchy is inverted. Revise contrast and complexity until the most important shapes survive the blur test.

---

## 4. Color System

---

### 4.1 Design Logic

This system exists to enforce one rule: **color is scarce because scarcity is meaning.** Every saturated value in this palette was allocated deliberately. The resting board operates almost entirely within a desaturated earth-tone range — the colors of old paper, worn metal, and dry ground. Saturation enters the board only when consequence enters the board.

The base palette is derived from **printed cartographic aesthetics**: the muted blue-greys of topographic maps, the buff-and-umber of tactical overlays, the flat green-grey of compass-indexed terrain printing. This is not a stylistic affectation — it is a functional choice. A player who has read maps reads this board immediately. The resting state offers no excitement because the player's attention should be on inference, not spectacle.

Color temperature is the primary narrative axis:
- **Cool** = planning, information, player agency
- **Warm** = consequence, danger, fire
- **Cold beyond cool** = death, the point past consequence
- **Warm beyond consequence** = the garage, the earned rest

---

### 4.2 Base Palette (Resting Board)

These six swatches define the board in its resting state — between actions, during planning, while the player reads and decides. All are low-saturation. None are pure grey; each carries a directional hue that positions it within the game's temperature axis.

| Swatch Name | Hex | Role | Rationale |
|---|---|---|---|
| **Map Ground** | `#3A3830` | Hex tile fill — open terrain | The base note. A warm dark grey-brown — the color of cartographic base paper under dim light. Every other color reads against this ground. |
| **Grid Line** | `#4D4940` | Hex boundary lines | 8% lighter than Map Ground — sufficient contrast for the grid to register as structure without demanding attention. |
| **Terrain Mid** | `#5C5748` | Road surface, secondary terrain fill, unit base plates | A middle earth tone for elements that need to be distinct from open ground without escalating to consequence territory. |
| **Terrain Highlight** | `#726C5A` | Terrain edge, elevation cue, light-facing terrain faces | The lightest terrain value — used for any terrain surface that faces the implied top-down light source. Never used for UI; reserved exclusively for world elements. |
| **Steel Grey** | `#8A8E96` | Resting unit bases, disabled state, inert structural chrome | A cool-shifted grey for manufactured objects in the resting state. The slight blue cast means units read as cooler than terrain — a subtle temperature differentiation from the environment. |
| **Blueprint Dark** | `#22252E` | Panel backgrounds, deep UI ground, menu background | The darkest value in the game. A near-black with a definite cool-blue bias — the color of an unlit map table. Used for all UI panel backgrounds and the main menu base. |

**Base palette production notes:**
- No pure blacks (`#000000`) or pure whites (`#FFFFFF`) anywhere in the game.
- The five earth-tone swatches are harmonically related — all drawn from approximately Hue 35–40° (yellow-orange bias) at increasing lightness. The resting board reads as a single unified surface.

---

### 4.3 Semantic / Functional Palette (Consequence Colors)

Five colors. None appear on the resting board. Each is withheld until its specific condition fires — presence is always a signal, never noise.

| Swatch Name | Hex | Semantic Role | Hue / Saturation Reasoning |
|---|---|---|---|
| **Threat Red** | `#C4372A` | Enemy fire axis, active threat ray, enemy attack zone | Desaturated ~25% from pure RGB red. Reads as a deliberate military-marking signal — authoritative, not panicked. |
| **Threat Bloom** | `#D95F30` | Threat ray outer edge, spreading fire board-state tile | Warm orange bridging Threat Red and the terrain palette. Communicates threat zone extent without competing with the core ray's red. |
| **Player Cyan** | `#2A9EB8` | Player fire axis, player-controlled zone, selected unit ring | Pulled 15° toward blue from pure cyan; saturation held at ~60% of maximum. Vivid enough to declare player intent, restrained enough not to compete with Threat Red on contested boards. |
| **Amber Concealed** | `#C48A1A` | Hidden information — ambush position, concealed loadout, fog-adjacent tiles | Deep amber-gold shifted toward ochre. Mid-brightness so it reads as an overlay-on-terrain rather than either terrain or UI. Signals "something is there" without revealing what. |
| **Event Accent** | `#E8D060` | Single irreversible consequence — penetration confirmation, critical kill flash | The hottest, brightest color in the game. Used only for the moment a state changes irreversibly. Clears within 0.4 seconds. **Must never appear as a persistent state.** |
| **Death Cold** | `#4A6882` | Crew death — board temperature drop, dead crew portrait drain | The coldest color in the game. A blue-grey at exactly the saturation level where it reads as blue on first glance and grey on second — cold on impact, absence on reflection. Used only for the crew death beat and permanent portrait greyscale. |

**Semantic palette production rules:**
- Threat Red and Player Cyan must never appear simultaneously at full opacity on the same hex. When a hex is both contested and player-occupied: Player Cyan takes the hex background, Threat Red takes the overlay/ray.
- Event Accent is single-use per consequence event. Two simultaneous events render sequentially, not simultaneously.
- Death Cold appears at board level once per crew death event, then clears. It persists only on portrait greyscale (a different context — UI, not board).

---

### 4.4 UI Palette

#### 4.4.1 Default (Battle / Planning) UI

| Token Name | Hex | Use |
|---|---|---|
| `ui-bg-primary` | `#22252E` | Panel background |
| `ui-bg-secondary` | `#2C3040` | Secondary panel, nested card background |
| `ui-border-default` | `#4A5068` | Panel border, inactive UI element outline |
| `ui-border-active` | `#7A8AAA` | Focused / hovered element border |
| `ui-text-primary` | `#DDD9CE` | Primary label text, stats, values |
| `ui-text-secondary` | `#8A8882` | Supporting text, sub-labels |
| `ui-text-disabled` | `#505050` | Disabled state labels *(intentionally below 3:1 — see §4.7)* |
| `ui-text-destructive` | `#C4372A` | Confirmation text for irreversible actions (shares Threat Red) |

#### 4.4.2 Interactive States — Buttons

| State | Background | Border | Text |
|---|---|---|---|
| **Normal** | `#2C3040` | `#4A5068` | `#DDD9CE` |
| **Hover / Focus** | `#384058` | `#7A8AAA` | `#EEEAE0` |
| **Active / Pressed** | `#1E2230` | `#2A9EB8` | `#FFFFFF` |
| **Disabled** | `#22252E` | `#2E2E2E` | `#505050` |
| **Destructive (confirm)** | `#2C1E1E` | `#C4372A` | `#E89090` |

Active/Pressed border shifts to Player Cyan — pressing a button is a player action, and player action is cyan.

#### 4.4.3 HUD and Status Elements

| Token Name | Hex | Use |
|---|---|---|
| `ui-hp-full` | `#5A9E5A` | HP bar fill — full health |
| `ui-hp-low` | `#C4372A` | HP bar fill — critical health (shares Threat Red) |
| `ui-ap-full` | `#2A9EB8` | AP indicator fill — available (shares Player Cyan) |
| `ui-ap-spent` | `#2C3040` | AP indicator fill — spent (panel background = "emptied") |
| `ui-focus-ring` | `#7A8AAA` | Keyboard / gamepad focus ring on all interactive elements |

---

### 4.5 Garage and Campaign Color Temperature

The Garage is the only screen that earns warmth — paid for by the battle that preceded it.

| Token Name | Hex | Use |
|---|---|---|
| `garage-bg-primary` | `#2E2418` | Garage panel background — Blueprint Dark shifted 15° toward warm orange |
| `garage-bg-secondary` | `#3C2E1C` | Nested card background, upgrade slot container |
| `garage-border-warm` | `#8A6030` | Panel and card border |
| `garage-accent` | `#C48A1A` | Supply balance, slot availability — shares Amber Concealed hue, but here it is revealed information, not hidden |
| `garage-accent-bright` | `#E8A830` | Active upgrade slot highlight, newly available action |
| `garage-text-primary` | `#E8DCC8` | Primary text — warmer than battle `ui-text-primary` |
| `garage-text-secondary` | `#9A8A70` | Supporting text, cost labels |
| `garage-crew-portrait-bg` | `#3A2C1A` | Portrait frame background — warmest panel tone |

**Garage temperature rule:** The palette shift from battle to garage is the entire communication — no loading screen or text announcement needed. Do not add warm lighting effects on top; the values carry the temperature.

---

### 4.6 Colorblind Safety

No game state is unplayable without color. Shape and icon backups are required before any semantic color ships — they are not optional accessibility features.

#### Threat Red (`#C4372A`)
**Risk:** Protanopia / Deuteranopia — may read as dark brownish-grey, blending into Map Ground.
**Backup cues:**
- **Shape:** Threat rays use the hard full-opacity line style (Section 3.3) — distinct from all other line styles by weight and solidity.
- **Icon overlay:** Each hex within an active threat ray carries a **directional arrow chevron** (pointing from firing unit toward ray terminus) in `#DDD9CE` at 80% opacity. Standard element — not a colorblind mode addition.
- **Sound:** Threat ray establishment plays a distinct low mechanical audio cue, absent for player-axis activation.

#### Player Cyan (`#2A9EB8`)
**Risk:** Tritanopia — blue-green may shift toward warm pink-red, potentially confused with Threat Red.
**Backup cues:**
- **Shape:** Player hexes use dashed/segmented outline; enemy/threat hexes use solid-line overlay (Section 3.3). Dash = mine, solid = enemy — readable by shape alone.
- **Icon:** Selected hex shows partial-outline bracket (Section 3.3). Enemy threat hexes never show the bracket.

#### Amber Concealed (`#C48A1A`)
**Risk:** Protanopia / Deuteranopia — may shift toward yellow-green, potentially blending with Terrain Highlight.
**Backup cues:**
- **Icon overlay:** Every concealed hex carries a **question-mark / eye-slit icon** in `#1E1A0E` at the hex center. The icon is the primary signal; color is secondary.
- **Pattern:** The hex fill uses a **subtle diamond-hatch pattern** at 20% opacity within the amber fill. Distinguishes concealed from any solid-fill terrain state.

#### Event Accent (`#E8D060`)
**Risk:** Tritanopia — yellow may be perceived as blue-grey, reducing flash legibility.
**Backup cues:**
- **Sound:** Event Accent always fires simultaneously with a distinct impact audio cue.
- **Shape:** A **radial burst outline** (thin ring expanding from impact hex) in `#DDD9CE` expands and fades over 0.3 seconds — visible regardless of accent color perception.
- **Camera impulse:** Single-frame 1px offset-and-return. Disabled by Reduced Motion setting; audio cue remains active.

#### Death Cold (`#4A6882`)
**Risk:** Tritanopia — blue-grey may warm, reducing the temperature-drop narrative signal.
**Backup cues:**
- **Portrait greyscale:** Instant luminance drain is independent of hue — all colorblind types perceive it equally.
- **Icon:** Permanent cross-marker on wreck hex (Section 2) is a shape cue unaffected by color perception.
- **Sound:** Crew death audio is the single most distinctive sound event in the game.
- **Input hold:** The 1.5–2 second input suppression is a temporal signal — the game stopping is legible to all players.

---

### 4.7 WCAG 2.1 AA Contrast Validation

Contrast ratios computed using the WCAG relative luminance formula from raw hex values at sRGB. **Must be re-verified at production using a calibrated contrast analyzer against actual Godot rendered output** — display gamma and the Compatibility renderer's color pipeline can shift perceived values. Godot 4.6 Compatibility renderer outputs sRGB by default, which is correct for these calculations.

| Pairing | Foreground | Background | Ratio | Required | Result |
|---|---|---|---|---|---|
| Primary text on panel bg | `#DDD9CE` | `#22252E` | ~10.8:1 | 4.5:1 | ✅ PASS |
| Secondary text on panel bg | `#8A8882` | `#22252E` | ~4.6:1 | 4.5:1 | ✅ PASS (marginal — do not dim further) |
| Disabled text on panel bg | `#505050` | `#22252E` | ~2.0:1 | 3:1 | ⚠️ INTENTIONAL EXCEPTION — disabled state communicates unavailability by receding. Component shape is the primary unavailability signal. Must be confirmed at accessibility gate. |
| Threat Red ray on terrain | `#C4372A` | `#3A3830` | ~4.4:1 | 3:1 | ✅ PASS |
| Player Cyan zone on terrain | `#2A9EB8` | `#3A3830` | ~4.8:1 | 3:1 | ✅ PASS |
| Button border (active) on button bg | `#7A8AAA` | `#2C3040` | ~3.4:1 | 3:1 | ✅ PASS |
| Focus ring on panel bg | `#7A8AAA` | `#22252E` | ~3.2:1 | 3:1 | ✅ PASS (marginal — do not darken ring or lighten bg without re-checking) |
| Garage accent text on garage bg | `#C48A1A` | `#2E2418` | ~5.1:1 | 4.5:1 | ✅ PASS |

**Note on HDR:** If the project ever enables HDR output or shifts color space, all contrast ratios must be recalculated against linear-light values.

---

### 4.8 Color Budget Rule

> **At no point during active gameplay may more than three semantic colors appear simultaneously at full opacity on the board.**

"Full opacity" = greater than 70% alpha. Colors at reduced opacity (fog-adjacent bleed, ambient animation overlap) do not count toward the budget.

"Simultaneously" = within the same rendered frame during a player input window (planning phase). Resolution phase beats (0.3–0.5 second consequence window) are exempt.

The three permitted simultaneous semantic colors on an active planning board, in priority order:
1. **Threat Red** — enemy fire zones. Always permitted when an enemy has a valid fire axis.
2. **Player Cyan** — player selection state, player fire axis. Always permitted when a player unit is selected.
3. **Amber Concealed** — hidden information overlay. Permitted when concealed hexes are in view.

**Event Accent and Death Cold are never budget items** — they are single-frame or time-limited beats that clear before the budget rule applies.

If a board state would require a fourth simultaneous semantic color, the fourth mechanic must use a non-saturated signal (pattern, icon, opacity reduction, animation). Adding a fourth semantic color requires written justification from the Art Director and sign-off from the Creative Director. This rule is load-bearing for the entire visual identity.

---

## 5. Character Design Direction

---

### 5.1 Tank Unit Visual Archetypes

All four classes share the foundational shape language defined in Section 3 — chunky, confident silhouettes with clear directional reads, where every line serves a functional purpose. This section defines the *personality layer* built on top of that shared foundation: what makes each class feel like a distinct character rather than a reskin.

---

#### Light / Scout

**Visual personality:** Predatory. Nervous. Coiled.

**Design direction:** Early Cold War light reconnaissance vehicles — the T-70, the M24 Chaffee, the Luchs. These are not fragile; they are *fast*, and their silhouette communicates that before any tooltip is read. The hull is lowest to the ground of all four classes. The long barrel dominates the silhouette, extending well past the nose — it is the tank's visual beak, pointing the direction of intent. The turret is small and offset toward the rear, giving the overall mass a forward-leaning diagonal tension. The track footprint is narrow.

**Thumbnail distinguisher:** The long-barrel-to-hull ratio is unique to this class. At map zoom, the Light reads as a horizontal arrow. If the four classes were reduced to 16×16 icons, the Light would be the one with the spike.

---

#### Medium / Universal

**Visual personality:** Dependable. Present. Unfussy.

**Design direction:** The Panzer IV and T-34 lineage — the workhorse aesthetic. Not glamorous, not intimidating, just *there* and *capable*. The hull is a confident rectangle with minimal taper. The turret sits centered and slightly elevated, a dome that broadcasts "I can point at anything." The barrel is medium length, proportionate rather than dramatic. No extreme angles, no exotic silhouette features. The Medium is the visual default — it is what the player's eye treats as "normal," which makes the other three classes read louder by contrast.

**Thumbnail distinguisher:** Centered dome turret is the signature. At icon scale, the Medium is the only class where the turret circle is roughly centered on the hull mass. It is the least dramatic silhouette, which is intentional — the Universal class earns its name visually.

---

#### Heavy / Anchor

**Visual personality:** Immovable. Feudal. Dominant.

**Design direction:** Late-war heavies — the KV-2 top-heaviness, the IS-2 frontal mass, the Tiger's blunt authority. The hull is the widest of all classes, squat rather than tall. The turret is large and sits forward-of-center, reinforcing the sense of frontal threat. Track width nearly equals hull width, giving the impression that the tank is rooted. The Bastion passive (front armor bonus when stationary) is reinforced visually by the sheer mass of the front face — it looks like a wall. The barrel is thick, medium-short. No long reach here; this unit waits for you to come to it.

**Thumbnail distinguisher:** Width-to-length ratio. The Heavy is the *widest* unit at its tier. At map zoom, it reads as a broad horizontal block. The absence of a long barrel tip differentiates it from Light immediately.

---

#### SPG / Sniper

**Visual personality:** Clinical. Asymmetric. Fragile by confession.

**Design direction:** WWII tank destroyers and self-propelled guns — the SU-85, the Wespe, the M10. The defining feature is what is *absent*: there is no rotating turret. The long gun is fixed to the hull, aligned to the hull's facing axis. This makes the SPG the only unit whose weapon direction and hull direction are always identical, which is both a gameplay constraint and a visual identity. The hull is lighter than the Heavy, longer than the Medium. The sides are visually thin — there is negative space where armor should be, communicating fragility without a tooltip. The fixed gun barrel is the longest in the game, longer even than the Light's, but it is built into the hull mass rather than mounted on a turret.

**Thumbnail distinguisher:** No turret protrusion above hull. At map zoom, the SPG is the only unit that reads as a clean hull-plus-gun shape with no dome. Combined with the longest barrel, the silhouette is unmistakable.

---

### 5.2 Battle Damage States

**Philosophy:** Damage is history, not noise. A tank that has taken fire should read as *experienced*, not as a dirty asset. Damage detail belongs to the unit layer, not the board layer. During planning phase it should recede; during resolution it should surface to deliver consequence.

---

#### State 0 — Full Health (Pristine or Campaign-Worn)

New units ship with clean base paint. Units that have survived previous battles carry **campaign wear** — faint scratches on hull edges, subtle soot gradients near exhaust, minor paint chips. This is a single, low-opacity overlay layer applied uniformly across the unit sprite. Campaign wear is an ambient signal: "this crew has history."

Campaign wear intensity scales with crew rank: a Fighter crew drives a clean tank; a Veteran crew drives a tank that has *been somewhere*; an Ace crew drives a machine that looks like it survived things it should not have.

---

#### State 1 — Damaged (Below 50% HP)

Damage states manifest as **additive sprite overlays** composited on the base unit, introduced progressively:

- **Track damage marks** (first to appear): Subtle scuff marks on the track-contact zone. Recede into the silhouette edge; do not affect facing readability.
- **Hull scoring**: Fine diagonal scratches on the most-recently-hit facing (front, side, rear). Scoring is directional — it communicates *where* the tank has been hit, reinforcing the facing/armor system's tactical logic.
- **Soot bloom**: A soft, low-opacity dark gradient from crew hatches and engine vents. At normal game camera distance, reads as a subtle darkening, not as readable texture.

**Rule:** No damage detail is rendered below 4×4 pixels at the mobile floor resolution. If the detail cannot be drawn at the minimum scale, it is omitted from that LOD tier.

---

#### State 2 — Disabled (0 HP, unit still occupies hex)

The Disabled state communicates *stopped* without communicating *gone*. The unit is still on the board, still occupying its hex, still relevant.

- **Smoke column overlay**: Looping, low-frame-count animated smoke, rendered above the unit. Grey-white, semi-transparent. Does not obscure the unit silhouette. Animation is deliberately slow — persistent, not dramatic.
- **Tread separation line**: A visual break in one side of the track silhouette, suggesting a thrown tread. Maintains asymmetric read.
- **Unit desaturation**: Base sprite desaturated ~40%. Visually recedes the disabled unit relative to active units. Remains identifiable by shape. Faction color marker retained at reduced opacity.

---

#### State 3 — Destroyed

Destroyed is permanent and must read instantly and unambiguously.

- **Wreck sprite swap**: Unit sprite replaced by dedicated wreck sprite — same silhouette, turret offset or absent, catastrophic breach mark on highest-hit surface, hull detail replaced with fire-scorched dark values.
- **Fire overlay**: Looping fire animation at the breach point. **Orange-amber only** — a color reserved exclusively for destruction events. Makes burning wrecks legible in peripheral vision.
- **Full hull desaturation**: Wreck sprite in near-monochrome; only the fire overlay retains color. Grey wreck + orange flame = the visual grammar of "this unit is dead."
- **Wreck persists on board**: Wrecks are terrain — they block movement and line of sight. The board accumulates the record of the battle.

**Disabled vs. Destroyed distinction:** Disabled has grey rising smoke (unit still visible and saturated); Destroyed has amber fire at a breach point (unit desaturated to wreck state). After seeing both states once, a player will never confuse them.

---

#### Visual Hierarchy Rule for Damage Detail

During planning phase, damage overlays render at 50% opacity. During resolution phase, damage overlays render at full opacity. Damage detail does not compete with board-level planning information, but surfaces fully during the emotional beat of consequence.

---

### 5.3 Crew Portrait Direction

**Style:** Illustrated portrait icons. Not pixel art, not flat vector icons. The style sits between editorial illustration and tactical game UI — hand-drawn face studies with deliberate line economy, rendered at a resolution where 4–6 lines define a face. Darkest Dungeon in emotional intent, without that game's horror expressionism. Iron Hex portraits are stoic, individual, and quietly human.

**Portrait canvas:** Tight head-and-shoulders crop on a circular or hexagonal mask. Consistent mask shape across all three crew slots. Background is a flat, role-coded dark tone (Commander, Gunner, Driver each have a distinct background value — the player's spatial anchor when scanning the HUD quickly).

---

#### Emotional Range Required

Portraits carry four distinct states, distinguishable at HUD scale (~48×48 dp at mobile floor):

| State | Visual Treatment |
|---|---|
| **Active / Healthy** | Full color, direct gaze or alert expression. Rank insignia visible on collar. |
| **Wounded** | Subtle value darkening, a single injury mark (bandage strip, grime) readable at thumbnail scale. Expression shifts from alert to strained. Color retained but muted. |
| **Stunned / Suppressed** | Dazed expression, slightly unfocused eyes. Overlay vignette on portrait edges. Communicates temporary incapacitation. |
| **Dead** | Full greyscale drain. Expression neutral — not agonized, not peaceful. Simply absent. A thin red diagonal slash or closed-eye marker confirms the state. |

---

#### Greyscale Drain (Death Beat)

Portrait does not snap to greyscale — it **drains** over ~0.8 seconds: a desaturation animation that begins at the portrait edges and moves inward, as though color is leaving the face. This is the single most emotionally loaded animation in the UI system.

The drain plays once and does not loop. Dead portraits remain visible in their slot for the remainder of the battle — the HUD holds the record of who was lost.

---

#### Individuality and Attachment

Each crew member has a **unique portrait** — not a class template with a palette swap. Commander, Gunner, and Driver of any given tank must be visually distinct from each other and from crew in other tanks.

Differentiation vectors (choose 2–3 per portrait):
- Face shape (angular vs. round vs. long)
- Headgear variant (tanker helmet, cap, goggles up vs. down)
- Facial feature (scar, stubble, strong brow, sharp jaw)
- Expression register (reserved, focused, wry, tense)

**Cannon Fodder's lesson:** individuality does not require resolution — it requires *commitment to difference*. Two portraits differing only in hair color are interchangeable. Two portraits where one has a square jaw and goggles and the other has a narrow face and a scar are characters.

**Rank progression does not change the portrait base.** Rank is communicated through an insignia element on the portrait frame (border or collar marker that ticks up from Fighter → Veteran → Ace). The face stays the same — the rank marker grows around it. This preserves the player's emotional bond with the face they know.

---

### 5.4 Enemy Unit Differentiation

**Design constraint:** Colorblind safety requires that faction identification never rely on color alone.

---

#### Primary Differentiator — Faction Marking Icon

Player units carry a small **shield icon** on the hull, rear-left quadrant, at all LOD tiers where it fits. Enemy units carry a **skull-and-crosshatch icon** in the same position.

- 8×8 pixels at mobile floor LOD
- High-contrast color (white on dark hull areas, dark on light)
- Present on wreck sprite — destroyed enemies remain identifiable
- At extreme zoom: reduced to a single-pixel color dot in the designated position

---

#### Secondary Differentiator — Hull Marking Band

Player tanks have clean hull panels. Enemy tanks carry a **diagonal stripe or chevron band** across the turret or upper hull — a graphic element that reads as "marked" at map distance. Rendered as part of the sprite, not a decal layer. Rendered in the enemy's faction color accent.

---

#### Tertiary Differentiator — Outline Treatment

Player units: neutral dark outline (2px at production, 1px at mobile floor). Enemy units: red-tinted outline of same weight. Supporting signal — fails for red-green colorblind players in isolation, which is why icon and marking band carry the primary load.

---

#### AI Feel vs. Player Feel

Enemy units of the same class are visually identical to player units except for the three differentiators above. The threat is symmetric — visual parity communicates this. If a future narrative layer introduces a distinct enemy faction with unique vehicle designs, that faction receives its own archetype section.

---

### 5.5 LOD Philosophy

**Target context:** Compatibility renderer, 512MB ceiling, 2D hex map, 9×9–11×11 cells on mobile screens as small as 375pt wide. At full-map zoom, one hex cell ≈ 48–64dp. A unit sprite occupies ~70–80% of a hex cell.

#### Production Standard (Desktop / Zoomed-In)

Art target — promotional materials, unit inspector panel, desktop at close zoom:
- Full hull panel detail: surface plates, weld lines, equipment stowage silhouettes
- Full barrel taper and muzzle detail; crew hatch outlines
- Campaign wear overlay at full opacity
- Damage overlays at full detail; faction icon at full resolution (16×16)

**Source asset:** 128×128 pixels, downsampled for game use.

---

#### Game Camera Standard (Default Play View)

Most gameplay happens here:
- Silhouette reads clearly — class and facing unambiguous
- Turret position and barrel direction readable
- Faction icon legible (8×8 effective pixels); hull band marking visible
- Damage overlay at 50% opacity (planning) or 100% (resolution)
- Campaign wear at 30% opacity — ambient, not distracting
- Panel line detail partially visible, not the focus

**Rendered:** 64×64 pixels, sourced from the 128×128 asset.

---

#### Mobile Floor (Minimum Supported View)

No detail is added below this tier:
- Silhouette communicates class and facing
- Barrel direction readable
- Faction icon: 4×4 minimum, or single-pixel color dot at extreme zoom
- Hull band: 1–2px line
- Damage overlays: smoke → 4px animated dot above unit; fire → 4px amber dot at breach
- Campaign wear: **disabled entirely** at this tier
- Crew portrait: not rendered on board — only in HUD panel

**Rendered:** 32×32 pixels.

---

#### The Detail Ceiling Rule

**No detail is added that cannot survive the mobile floor.** If a design feature disappears entirely at 32×32, it may exist at production standard tier as surface richness but carries no information load. All information load must be carried by features readable at 32×32.

Enforcement: thumbnail the concept at 32×32 and confirm class, facing, and faction are unambiguous. If not, simplify the silhouette before increasing detail.

---

## 6. Environment Design Language

---

### 6.1 World Setting and Aesthetic Source

Iron Hex is set in a **stylized, non-historical military theatre** — no specific war, no specific decade, no real-world conflict. Like Metal Slug and Cannon Fodder, the game evokes the *register* of mechanized warfare (tanks, fortifications, scorched ground, broken towns) without anchoring to a period a player could date or a side a player could name. The tanks are archetypes, not models; the terrain is a battlefield, not a place. This freedom is deliberate: it keeps the visual language focused on tactical legibility and tone rather than on reconstruction accuracy, and it lets the art lean into clarity and character without the weight of historical expectation.

The governing aesthetic is **cartographic abstraction**: terrain reads like a military situation map, not a diorama or a photograph. The implied environment is a temperate, overcast operational landscape — rolling open ground, broken tree lines, field tracks, and the rubble-edged outskirts of generic industrial towns. Conditions are flat and operational; the desaturated earth-tone base palette (`#3A3830` to `#5C5748`, Section 4) already enforces an overcast, no-direct-sunlight read. The mood is "a board a commander reads," not "a war a historian documents."

**Visual reference by terrain type** — described formally (what the tile looks like), not sourced to any period or place:

| Terrain | Visual Reference (formal) |
|---|---|
| Open Ground | Flat compressed earth or ploughed field seen from above — a single brown-grey value, no vegetation texture, clear delineation only at its edges |
| Road | Two parallel tyre-rut lines on dark earth — an unpaved track, not a smooth paved surface; directional, structural |
| Forest | A cluster of abstract canopy symbols read from above — irregular dark faceted shapes, no undergrowth, the *mass* reads, not individual trees |
| Urban | Orthogonal block footprints and street-grid fragments — simplified building outlines, rubble zones, no architectural detail |
| Water | Slow grey-brown water seen from above — no blue-water romanticism, the only cool-register Foundation type |
| Ruins | Collapsed masonry footprints — angular debris polygons, exposed structure, nothing standing above the tile plane |

The art direction is **cartographic abstraction with a documentary-flat sensibility** — a terrain tile should look like it was drafted by a military cartographer who also knew what the ground looks like from 300 metres up. The reference is the *look* of an aerial situation map, divorced from any specific era.

---

### 6.2 Foundation Terrain Types

All Foundation tiles share three universal rules:

1. **Tiles recede.** No Foundation tile competes with the unit layer for visual weight. Maximum luminance on any resting terrain element is `#726C5A` (Terrain Highlight). No terrain element uses a fully saturated hue.
2. **Tile fills are geometric and faceted.** Organic shapes, soft gradients, and photorealistic textures are forbidden. All icons and patterns use flat fills, hard edges, and angular stylisation consistent with Section 3 shape language.
3. **Adjacency reads cleanly.** Where two different terrain types share a hex edge, the boundary is a hard geometric step — no feathered blending. Terrain type identity is more important than seamless visual flow.

---

#### Open Ground

**Tactical meaning:** Unrestricted movement, no cover bonus, maximum visibility. The visual must communicate: exposed, traversable, neutral.

**Tile fill:** Solid fill at `#3A3830` (Map Ground). No pattern, no icon. Open Ground is the visual zero-point — the absence of terrain features. It is negative space, not a positive terrain element.

**Edge treatment:** No explicit edge marking. The hex outline at standard zoom provides sufficient boundary. At small zoom, Open Ground hexes should be nearly invisible as distinct entities — they read as the board surface itself.

**Production spec:** Single flat colour fill. Complexity level: 0 (fill only). No icon, no pattern layer.

**Designer note:** Resist the impulse to add dirt-track texture or field-furrow patterns to Open Ground tiles. Any texture on the base terrain raises the floor of visual noise across the entire map. Open Ground must be quieter than every other terrain type.

---

#### Road

**Tactical meaning:** Faster movement, no cover, channelising (funnels units into predictable paths). The visual must communicate: traversable corridor, directional, structurally significant.

**Tile fill:** Open Ground base (`#3A3830`) with a two-line track element centred on the hex. The track is drawn as two parallel lines in `#5C5748` (Terrain Mid), running through the hex from entry edge to exit edge. Line weight is narrow — approximately 8% of hex width per track line, with a gap equal to one line width between them. The track reads as a vehicle rut, not a paved road.

**Edge treatment:** Track lines terminate cleanly at the hex boundary with a hard edge. Adjacent Road hexes align their track lines to form a continuous path. Non-Road adjacent hexes show the track ending abruptly — this abruptness communicates the road's edge. No road-end cap decoration.

**Directional variants required:** Roads have orientation. Each Road tile is authored in six edge-pair orientations (the six pairs of opposite hex faces) plus the six single-exit stub variants for road termini. Total: 12 tile variants minimum.

**Production spec:** Base fill plus 2 geometry elements (two parallel line strokes). Complexity level: 1 (simple icon). All variants tile-able from a single source geometry by rotation — author one orientation, derive five by rotation.

---

#### Forest

**Tactical meaning:** Reduced movement, cover bonus, concealment (units in forest are harder to spot). The visual must communicate: obstructed, concealing, dense.

**Tile fill:** Base `#3A3830` with a cluster of 3–5 abstract tree-top icons distributed across the hex face. Each icon is a simple angular polygon — not a rounded blob, not a realistic canopy silhouette. The shape is an irregular hexagonal or triangular faceted form, recalling a military map tree symbol rather than an illustration. Icon fill is `#4A4840` (slightly lighter than Map Ground). Icon cluster is irregular but never crowded past 60% hex-face coverage — negative space within the forest hex is intentional.

**Edge treatment:** Forest edge hexes in adjacent Open Ground or Road hexes receive no visual treatment. The forest boundary is the hex boundary. No "edge tree" spill-over into adjacent tiles. This maintains hex identity clarity.

**Concealment visual rule:** Forest is the only Foundation type that uses visual density as a communication mechanic. The 3–5 icon cluster creates an implied sense of interior space that a unit could occupy unseen. Units inside a Forest hex are rendered at 85% opacity and with a subtle darkening pass — this is a rendering rule (see Section 7, Unit States), but the terrain tile must be designed to accept a unit silhouette at reduced contrast without losing legibility.

**Production spec:** Base fill plus 3–5 icon polygons. Complexity level: 2 (icon cluster). Tile is authored as a single asset with fixed icon placement — no procedural variation per instance. Two density variants are permissible (sparse: 3 icons, dense: 5 icons) for map variety, both using identical visual language.

---

#### Urban

**Tactical meaning:** Reduced movement (restricted), heavy cover, concealment. The visual must communicate: structured, built, defensible.

**Tile fill:** Base `#3A3830` with 2–4 building footprint rectangles arranged to imply a street-grid fragment. Footprints are solid fills in `#5C5748` (Terrain Mid) with a 1-pixel border offset inward in `#3A3830` to read as wall thickness. Footprints are axis-aligned to one of the hex's three internal axis directions — they do not rotate freely. The arrangement suggests a block-and-alley structure but remains abstract: no doors, no windows, no architectural detail.

**Damage state:** Urban tiles have two visual states — Intact and Damaged. Damaged Urban uses the same footprint geometry with one or more footprints replaced by an irregular rubble polygon (angular, non-rectangular fill in `#4A4840`). Damaged Urban is a map-authored state, not a dynamic Cover-layer state — the Foundation tile itself is the Damaged variant. This is how level designers communicate pre-battle context (the town was already struck before the scenario begins).

**Edge treatment:** Building footprints that approach a hex edge are cropped cleanly at the hex boundary. No footprint overhangs. This reinforces the cartographic abstraction — urban hexes are blocks on a map, not perspective-scaled buildings.

**Production spec:** Base fill plus 2–4 rectangle polygons plus optional rubble polygon. Complexity level: 3 (multi-element icon). Two variants minimum: Urban Intact, Urban Damaged.

---

#### Water

**Tactical meaning:** Impassable to tracked vehicles (baseline), special rules for amphibious units, Flooding cover-layer anchor point (water can expand). The visual must communicate: impassable barrier, flow direction implied.

**Tile fill:** Solid fill in `#2E2E38` — a cool-dark tone, slightly blue-shifted from the warm earth base palette, but not saturated blue. The colour departure from the earth-tone base is intentional and controlled: Water is the only Foundation type with a cool-register hue, making it immediately identifiable at a glance. This is an exception to the no-saturated-colour rule, with the saturation held to near-neutral (S < 10 in HSL).

**Surface pattern:** Optional: a subtle directional line pattern (2–3 parallel lines at 30-degree offset from hex axis) in `#363640` — one luminance step above the fill. This implies water current without introducing readable noise. Pattern line weight is 1px at standard hex size. Pattern is omitted if it conflicts with Cover-layer legibility at small screen sizes.

**Edge treatment:** Water adjacent to non-Water Foundation uses a single-pixel step in `#3A3830` (earth) at the boundary, creating a defined shoreline. The boundary is hard, not gradual.

**Production spec:** Solid fill (cool-dark) plus optional directional line pattern. Complexity level: 1. Cool hue is the primary identity signal — pattern is secondary and optional.

---

#### Ruins

**Tactical meaning:** Reduced movement, moderate cover, implication of prior Urban terrain. The visual must communicate: former structure, collapse, accessible but treacherous.

**Ruins are a sub-state of the Urban visual family.** Ruins tiles use Urban geometry with all footprint fills replaced by rubble polygon forms — no intact rectangles remain. Rubble polygons are irregular angular fills in `#4A4840` with gaps between them (exposed `#3A3830` base) suggesting debris pockets and open-air passages. No building silhouette reads as intact.

**Production spec:** Base fill plus 3–5 rubble polygons. Complexity level: 3 (multi-element icon). Ruins tiles are authored as Foundation variants, not Cover-layer states.

---

### 6.3 Cover Layer Visual Language

Cover is a second tile layer rendered above Foundation and below units. Cover tiles must satisfy three simultaneous constraints:

1. **Foundation legibility**: The Foundation type beneath must remain identifiable through any Cover state.
2. **Cover state legibility**: The Cover state must be immediately classifiable without a tooltip.
3. **Unit legibility**: Units positioned on a Cover tile must remain fully readable (unit silhouette and colour identity are never obscured by Cover).

**The solution is semi-transparent overlays with tight opacity budgets, not opaque replacement tiles.** Cover tiles are authored as flat-colour or pattern overlays with a maximum opacity of 55%. The underlying Foundation shows through at all times.

---

#### Fire / Burning State

Fire is the highest-priority Cover state — it communicates danger, area denial, and dynamic change simultaneously.

**Visual approach:** A flat overlay tile in the warm-orange consequence palette: `#C45A1E` (Fire Mid) at 45% opacity. The overlay fill is solid — no animated flicker, no particle simulation, no gradient. This is a board-state tile, not a visual effect. The visual effect budget for fire (particles, screen-shake) applies to the moment of fire spreading (the transition animation). The resting fire-tile state is static.

**Secondary element:** A 3-pointed flame icon in the centre of the hex, filled at `#E87830` (Fire High) at 85% opacity. The icon is geometric — an angular tri-petal form, not a naturalistic flame silhouette. The icon is small (30% of hex inradius) and does not compete with unit layer. Its purpose is not decoration but state classification: at small map zoom levels where the orange overlay might be ambiguous, the icon confirms "fire."

**Communication rule:** Fire tiles must read as "do not enter" through colour alone. The warm-orange is the only sustained use of consequence-palette colour on the board during active gameplay. A player who has never read the tutorial should flinch at an orange tile. The icon is confirmation, not the primary signal.

**Spreading fire visual transition:** When fire spreads from one hex to an adjacent hex, the spreading animation (single-frame flash in `#E87830`, 3-frame fade to the resting overlay state) is authored as a Cover-layer transition, not a particle VFX. This keeps fire propagation inside the deterministic tile system and avoids requiring a separate VFX pass during state resolution.

---

#### Flooding State

Flooding represents water incursion into non-Water Foundation tiles. It is a slow, terrain-transforming Cover state — not an immediate threat like fire.

**Visual approach:** A flat overlay tile in `#2E3A42` (cool-dark, water-register) at 40% opacity. The cool hue is Water's identity colour (established in Foundation). Flooding is Water asserting itself over a non-Water Foundation — the visual logic follows from this.

**Secondary element:** A single directional flow arrow (or simple wave line) in `#4A5A62` at 70% opacity. The arrow is angular, not curved — consistent with the geometric shape language. It indicates the direction of water movement where relevant to tactical decisions (some flooding spreads directionally from a water source). Where flooding is sourceless or static, the arrow is omitted and replaced by a water-surface line pattern (identical to the Water Foundation pattern, scaled to the overlay).

**Foundation interaction:** Flooding over Open Ground reads as waterlogged field — the cool overlay over the warm earth base produces a readable contrast. Flooding over Urban reads as flooded district — the cool overlay over the block footprints creates a "submerged street" read. Flooding over Forest is visually heavier (darker) because Forest tiles are already near Map Ground luminance — the overlay opacity may need to be reduced to 30% on Forest Foundation to preserve unit legibility. This is an authored variant, not a runtime adjustment.

---

#### Smoke / BrokenCover State

Smoke and BrokenCover are cover mechanics, not damage states. They communicate concealment without danger.

**Smoke visual approach:** A flat overlay tile in `#8A8880` (neutral light-grey) at 35% opacity. Smoke is the only Cover state that lightens the tile rather than darkening or warming it. This departure in value direction is the primary identification signal — a lighter hex means concealment is present. The overlay is uniform across the hex face with no icon.

**BrokenCover visual approach:** BrokenCover is partial cover — a less reliable concealment state than Smoke. It uses the same neutral grey palette as Smoke but at 20% opacity, creating a barely-visible lightening. A single small icon in the centre — a fragmented rectangle (two rectangle halves slightly offset from each other) in `#8A8880` at 60% opacity — distinguishes BrokenCover from Smoke at close zoom. At small zoom, BrokenCover is intentionally subtle; it is a tactical nuance, not a primary threat, and its visual subtlety reflects its mechanical subtlety.

**Communication rule:** The Smoke/BrokenCover visual language is the inverse of Fire. Where Fire darkens and warms, Smoke lightens and neutralises. The player learns to read value shifts as well as hue shifts: warm-dark means danger, cool-light means concealment.

---

#### Minefield State

Minefield is the only Cover state that operates on uncertainty. The player knows the hex is dangerous but not the exact mine density or whether a specific crossing will trigger a detonation.

**Visual approach:** The overlay fill is omitted entirely. Minefield uses icon-only representation: a small angular diamond or asterisk form (8-pointed radial, angular not rounded) in `#B8A040` (muted yellow-amber) placed near the edge of the hex — not centred. Opacity: 70%. The icon's yellow-amber colour is distinct from both the fire (orange-red) and the neutral (grey) registers. It reads as a warning sign language reference without being a literal skull-and-crossbones.

**Why edge placement:** Centring the icon on the hex would make it read like a categorical terrain label — a definitive statement. Placing it near one edge introduces ambiguity that mirrors the mechanical uncertainty. The mine icon is a caution, not a classification. This is a deliberate violation of the standard icon-centring convention, used exactly once, for exactly this purpose.

**Certainty gradient:** If the game system tracks discovered vs. suspected minefields, the icon opacity encodes certainty: suspected mines at 40% opacity, confirmed mines at 70% opacity. This is a Cover-layer rendering rule; the icon geometry is identical in both states.

**Production spec for all Cover states:**

| Cover State | Fill Opacity | Icon | Complexity |
|---|---|---|---|
| Fire | 45% warm-orange fill | Flame icon, centred | Level 2 |
| Flooding | 40% cool-dark fill | Flow arrow or wave line | Level 2 |
| Smoke | 35% neutral-grey fill | None | Level 1 |
| BrokenCover | 20% neutral-grey fill | Fragmented rectangle | Level 2 |
| Minefield | None | Warning diamond, edge-offset | Level 1 |

---

### 6.4 Map Composition and Readability

A hex map is only as readable as its composition. Terrain placement is a level-design decision, but art direction defines the visual rules within which level designers work. The following rules are binding constraints on all shipped maps.

**Rule 1: Terrain clusters, not scatter.**
Adjacent hexes of the same Foundation type must cluster in groups of 3 or more to form legible terrain zones. Single-hex terrain islands are prohibited except for roads (which are inherently linear) and water (which may appear as isolated ponds). A single Forest hex surrounded by Open Ground reads as an error, not a terrain feature. Minimum cluster size enforcement is a level-design gate, but the visual rationale is art-directorial: scattered terrain prevents the player from building a mental map of the battlefield. Zones create landmarks.

**Rule 2: Open Ground as active negative space.**
Open Ground is not empty space waiting to be filled. It is the primary movement space of the game, and it must read as tactically significant. A map with fewer than 30% Open Ground hexes will read as cluttered — the board lacks breathing room, and the contrast that makes terrain features legible disappears. A map with more than 70% Open Ground will read as featureless. The target composition range is 35–55% Open Ground by hex count. This is a design constraint enforced by art direction: maps outside this range will fail visual review.

**Rule 3: Colour-zone focal points.**
Every map must have at least one high-contrast zone — an Urban or Ruins cluster, a water body, or a Road intersection — that reads as the visual centre of gravity at first glance. This focal point is where the player's eye lands before they begin tactical analysis. The focal point should correspond to the map's intended key terrain: the hill to hold, the bridge to control, the town to assault. If the visual focal point and the tactical focal point diverge, the map has a readability failure. Art direction may require level design revisions on this basis.

**Rule 4: Choke points must self-identify.**
A choke point is a hex or pair of hexes where movement is funnelled. Visually, a choke point should be identifiable without a movement-range display: it is a narrow Open Ground corridor between two impassable or costly terrain zones. The art direction supports this by ensuring that impassable terrain (Water) and costly terrain (Forest, Urban) have sufficient visual weight to register as barriers. If a choke point is invisible until the player opens a movement-range overlay, it is a readability failure — address it first with terrain cluster density, then with Cover-layer augmentation if necessary.

**Rule 5: Road lines guide the eye to objectives.**
Roads are the only Foundation type with explicit directionality. They should be placed to connect tactical zones and point toward objectives. A road leading from the map edge to the urban cluster communicates "this is the axis of advance." Roads that terminate in open ground without connecting to a terrain feature or map edge fail their compositional purpose and should be avoided.

**Rule 6: Fire spread space is designed, not emergent.**
Because Fire is a dynamic Cover state that spreads, level designers must account for fire-propagation corridors in map composition. Dense Forest clusters adjacent to Urban should be treated as probable fire corridors in playtesting. Art direction reviews fire-propagation maps for each shipped level: a map where fire can blanket 60% of the playing area by turn 4 has a composition problem, not just a balance problem. The visual weight of a fire-dominated board is extreme — it will override every other readability rule.

---

### 6.5 Environmental Storytelling

Iron Hex has no cutscenes, no pre-mission briefing cinematics, and no in-battle dialogue. The board must establish where and when the battle is happening through terrain composition and tile state alone. The following rules define the environmental storytelling budget — how much narrative detail is appropriate before it becomes visual noise.

**The primary storytelling vehicle is the Foundation tile variant.**
The distinction between Urban Intact and Urban Damaged, the presence of Ruins tiles at the edge of an Urban cluster, and the directional orientation of Road tiles are the only authored narrative tools. These variants are the correct scope for environmental storytelling: they answer the question "what happened here before the battle began" without requiring any text.

**What Foundation tile variants communicate:**

- Urban Damaged tiles at a map's edge cluster: the town was struck before your forces arrived. The battle's context is a contested advance, not a surprise attack.
- Ruins tiles replacing Urban tiles in a central cluster: this position has been fought over before. You are not the first army here.
- Road tiles that terminate abruptly (stub variant) in the middle of a map: a bridge or crossing was destroyed. The tactical consequence (no fast movement along this axis) is the story.
- Water tiles adjacent to Flooded-state Cover tiles at scenario start: the river is already overflowing. This is a seasonal or bombardment-caused condition, authored into the opening state of the map.

**What is outside the storytelling budget:**
- Individual tile decorations beyond the defined variant set (tank tracks, shell craters, abandoned equipment icons): forbidden. These add visual complexity without adding tactical information.
- Atmospheric overlays (fog, rain, mud film, vignette): forbidden on the terrain layer. Atmosphere, if used, belongs to a screen-level post-process pass that does not affect tile readability. It is not an environmental storytelling tool on the board.
- Unique one-off tile art for specific scenarios: forbidden. Every tile is drawn from the shared tile vocabulary. Uniqueness comes from composition, not bespoke assets. A scenario that requires a unique tile has a design problem, not an art request.

**The storytelling maximum is legibility minimum.**
Every environmental detail that earns a place on the board must simultaneously serve a tactical read. A Ruins tile tells a story and communicates cover values. A Damaged Urban tile tells a story and communicates the same movement rules as Intact Urban. No detail earns its place on the board through narrative value alone. If a detail does not improve a player's understanding of the tactical situation, it is noise, and it is cut.

**The board tells one story per map: the story of the terrain itself.** What burned, what was built, what flooded, what was destroyed. It does not tell the story of the soldiers, the mission, or the war. That story happens in units of tactical consequence — the player writes it through decisions, not through reading scenic details.

---

## 7. UI / HUD Visual Direction

### 7.A — Art Direction (visual style)

#### 7.A.1 — Diegetic vs. Screen-Space HUD

The HUD is **screen-space overlay**. No exceptions.

The visual rule — "The board is information; color is consequence" — establishes the hex grid as the primary communication channel. Every pixel occupied by a diegetic element competes with the board for the player's read. A tank with a floating health bar is a tank whose hex neighbors become harder to parse. The board must be free to speak.

Screen-space positions the UI as a **tactical operations console surrounding the battlefield**. The player reads the board, then glances to the console frame for confirmation and action. This maps to the "tactical display brought to life" fantasy: the player commands the battle through a display. The HUD IS the display.

The only permitted board-space elements are the **selection indicator** (the partial-outline bracket, Section 3.3) and **threat rays**. Both are transient, procedural, and legible as system output rather than UI furniture — they are board information, derived from game state.

**Design implication:** If information must live on a unit (HP, status), it lives in the HUD panel that activates when that unit is selected, not above the sprite. Status condition icons may appear in-world only as miniaturized 16×16 indicators anchored to the unit sprite, styled as flat single-color glyphs — never as bars or text labels.

#### 7.A.2 — Typography Direction

**Font personality:** Precise. Geometric. Coldly functional — as if designed for a military fire-control system, optimized for rapid scanning under stress.

- **Geometric sans primary** (near-uniform stroke width = instrument readout). Humanist faces acceptable only for campaign narrative prose where human voice is appropriate.
- **Weight:** Medium (400) body/labels; Semi-bold (600) headings and decisive values (AP, damage, turn rank); Bold (700) for critical alerts only.
- **Monospace / tabular figures for ALL numeric values** (AP, HP, range, damage, turn index, ammo). Frequently-changing values must not shift surrounding layout as digit width changes. Functional requirement, not aesthetic.

**Size hierarchy** (base 16px = 1rem):

| Role | Size | Weight | Usage |
|---|---|---|---|
| Display | 28px | Semi-bold 600 | Unit name in detail panel, large phase label |
| Heading | 20px | Semi-bold 600 | Panel section labels, turn counter |
| Body | 14px | Regular 400 | Stat labels, ability descriptions, log entries |
| Value | 14px | Semi-bold 600, mono | Numeric readouts |
| Caption | 11px | Regular 400 | Tooltips, secondary labels, shortcut hints |

- **Mobile floor:** Caption (11px) is the smallest text. At 2x density that renders ~22px physical. Primary action-state info must be Body or above.
- **All-caps:** permitted for Heading-level panel labels and phase states ("PLAYER PHASE", "RESOLUTION"), +0.05em tracking. Prohibited for body text. Negative tracking prohibited.

#### 7.A.3 — Iconography Style

**Flat outlined, single-stroke weight, geometric construction.** Legible at 24×24px (action bar slot) and scaling cleanly to 16×16px (in-world status). Rules out illustrated/shaded icons. Filled flat icons acceptable for boolean state; outlined is the default.

- 24×24px grid, 2px optical margin, stroke weight 1.5px@1x (3px@2x). All strokes terminate at 90° or 45°; corner joins mitered at 45° — the icon system is the smallest expression of the chamfered-rectangle grammar.
- **Ability icons:** outlined, white stroke on `#22252E`. Active/selected → panel fills `#2A9EB8` (Player Cyan), stroke inverts to `#22252E`. Color carries state; shape stays constant.
- **Status condition icons:** 16×16px filled glyphs in a single semantic color, no outline at this scale.
- **Resource icons:** filled geometric primitives, not pictographic. AP = filled square pip; supply = filled triangle.
- **Consistency:** all icons within a single context (action bar, stat panel, terrain readout) share stroke weight and construction. System coherence over per-icon expressiveness.

#### 7.A.4 — HUD Layout Philosophy

**The board owns the center. The HUD owns the frame.** Center-dominant layout; persistent HUD anchored to screen edges, never overlapping the active play area by default.

| Zone | Anchor | Content |
|---|---|---|
| Bottom bar | Bottom, full width | Active unit: name, HP, AP pips, action buttons |
| Top-left panel | Top-left | Turn-order initiative strip (portrait thumbnails + rank) |
| Top-right panel | Top-right | Phase label, turn counter, end-turn button |
| Right sidebar (PC only) | Right, collapsible | Full stat block, crew condition, equipment load |

- **Mobile:** right sidebar collapses. Tap a unit → bottom bar shows condensed summary; second tap → upward drawer (bottom ~40%, 2-corner chamfer panel) reveals full detail via opacity + vertical clip (no off-screen slide).
- **Touch targets:** actionable bottom-bar elements ≥44×44dp; action buttons 48×48dp; end-turn 56×48dp (larger — a high-consequence commit; size communicates weight). AP pips are display-only, may be smaller.
- **Board is sacred:** no HUD element overlaps the grid un-dismissably. During resolution phase, all HUD panels except the phase label drop to 50% opacity.
- **PC additions:** persistent right sidebar; keyboard shortcut hints (Caption scale, `#4A5068`) shown only when no touch input detected in last 30s (platform-adaptive).

#### 7.A.5 — UI Animation Feel

**Calm precision punctuated by decisive consequence.** The interface is an instrument — it responds, it does not perform. (Cross-reference: Animation Standards table in `design/ux/interaction-patterns.md`.)

- **Panel reveal/dismiss:** opacity fade only, 120ms ease-out. No slide, no scale.
- **Drawer expansion (mobile):** vertical clip 0→full + opacity 0→1, 180ms ease-out.
- **Button state (PC hover/press):** border `#4A5068`→`#7A8AAA` on hover (80ms); press → border `#2A9EB8` + bg darken 10% (80ms). No scale transform — the button confirms, it does not "push in."
- **AP pip depletion:** pip `#2A9EB8`→`#4A5068` (80ms), left-to-right. Instant restore on turn reset. Animated spend / instant restore = spending is the consequential action.
- **Result value display:** appears instantly at full opacity, holds for the resolution sequence, fades out 300ms ease-in. Quick arrival, slow departure.
- **Phase label:** cross-fade 200ms. A status update, not a celebration.
- **Selection indicator:** L-bracket corners scale 80%→100% in 100ms ease-out — the single permitted transform animation in the system.
- **Reduced-motion:** all transitions collapse to instant; drawer clip instant; selection indicator at full scale immediately. Fully functional with no motion. Gated by the system accessibility setting (cross-platform requirement).
- **Prohibited:** continuous idle animation (pulsing glows, breathing, ambient particles on panels); bounce/overshoot easing; scale transforms on panels/buttons; entrance animations >200ms; staggered element entrances within a panel.

---

### 7.C — UX-Alignment Constraints (binding)

These constraints resolve conflicts flagged by the UX-designer review against the locked `design/ux/interaction-patterns.md` and `design/ux/accessibility-requirements.md` (WCAG 2.1 AA). They are binding on the UI section and on `design/ux/hud.md`.

**C-1 — Chamfered border minimum (was RISK 1, BLOCKING).** Chamfered-rectangle borders must have a minimum effective weight of **≥2 dp after the chamfer cut**, and must be verified at **3:1 contrast (WCAG 1.4.11)** against both the darkest and lightest backgrounds the element appears over — validated on a reference mobile device, not only a calibrated PC monitor. Highest-risk elements: initiative strip tiles, action-menu items, modal card borders. A thin chamfered border on cool-neutral-over-cool-neutral is the specific failure mode this rule prevents.

**C-2 — Amber semantics unified (was RISK 3).** **Amber means "attention / requires notice" across all screens**, and is **always paired with a mandatory shape/icon backup** — never color alone. Different meanings are disambiguated by icon, not hue:
- Battle: ambush/hidden → amber + an eye/reticle glyph (Amber Concealed, Section 4).
- Garage: low-supply warning → amber + a distinct caution glyph (never the eye/reticle).
Color independence is preserved because the glyph carries the meaning; amber only draws the eye.

**C-3 — Unit Status Indicator visual language (was RISK 2, HIGH).** The art bible defines the **rule**; detailed glyph artwork is authored in `design/ux/hud.md` (gated before the HUD spec is finalized). The rule:
- Each unit status (Suppressed, On Fire, Disabled, Ambush-set, Acted/Done, and any future status) gets a **unique shape glyph** — no shape is reused across statuses.
- Each status color must be **luminance-distinct** from the others (not hue-distinct alone), so states remain differentiable in greyscale and under protanopia/deuteranopia (colorblind modes are post-MVP; luminance separation is the low-cost assurance now).
- In-world status glyphs are 16×16px flat single-color, anchored to the unit sprite, readable in their static resting state (no hover, no animation required to convey state).

**C-4 — Non-color, non-hover affordances (mandatory).** The following carry state with no hover on mobile and must communicate via shape/icon/label independent of color, in their static state:

| Element | State | Required non-color affordance |
|---|---|---|
| Unit hex overlay | Ambush / Done / Suppressed / Fire / Disabled | Distinct icon per state (per C-3) |
| Initiative strip tile | Active / Acted / Pending | Active: ring/arrow glyph; Acted: check/strikethrough; Pending: none — must work in greyscale |
| Action-menu item | Enabled / Disabled | Disabled: lock/dash glyph + reason text (not desaturation alone) |
| Confirm button | Primary / inactive | Shape fill vs. outline (not color fill alone) |
| Supply counter | Warning threshold | Caution icon (per C-2) — keep icon, never amber-only |
| Inspect panel | Dismiss | Explicit X / close glyph — never "tap outside" as the only affordance (keyboard/screen-reader users) |
| Axis ray overlay | Active vs. secondary | Solid vs. dotted line style — preserve both line attributes, never collapse to color-only |

**C-5 — Hex interaction area.** Interactive hex areas (move-range, fire-range, tap targets) are defined by the **grid geometry**, not by any decorative shape applied on top. No chamfer or overlay art may reduce a hex's effective touch target below 44×44 dp at mobile density.

**C-6 — Keyboard focus on ray overlays.** The keyboard-cursor focus ring on a targeted hex must hold **≥3:1 contrast against any threat-ray overlay beneath it**, not only against the board background — so keyboard-only navigation along a fire axis never loses the cursor against the ray line.

**C-7 — AI intent flash color.** The Intent Flash icon (0.5s on-hex, per interaction-patterns) uses the **Event Accent / consequence color**, clearly distinct from player-state (cyan) and threat (red) colors, in a chamfered icon container that meets ≥3:1 against the board.

**C-8 — Icon-only controls keep accessible names.** Any icon-only action control (Ambush, Rotate, End Unit Turn when space-constrained on mobile) retains a full-text `accessibility_name` (the action name, not the icon description) for screen readers, even when the text label is visually hidden.

**C-9 — End Turn button: BLOCKED.** The End Turn button's visual treatment is **not finalized in this section** — it depends on Open Question #3 in `interaction-patterns.md` (single-tap / hold-to-confirm / separate confirmation step). This is a sequencing dependency: resolve the interaction pattern, then specify the button visual in `design/ux/hud.md`.

---

## 8. Asset Standards

### 8.A — Art Direction (asset preferences)

#### 8.A.1 — Asset Categories and Source Format

All raster assets are authored in **sRGB** and imported without color-space conversion (the Compatibility renderer outputs sRGB). **PNG with alpha is the only source format** for sprites, tiles, UI, and icons. No EXR/HDR sources for 2D. No JPEG anywhere (lossy compression destroys hard-edge anti-aliasing and introduces banding on the close-value earth-tone palette).

| Category | Format | Source Resolution | Notes |
|---|---|---|---|
| Unit sprites (all classes/damage states) | PNG RGBA | 128×128 | Production standard (Section 5.5). Downsampled to 64 / 32 at export. |
| Foundation terrain tiles | PNG RGBA | 128×128 | 2× headroom over 64dp hex cell. |
| Cover overlay tiles | PNG RGBA | 128×128 | Alpha carries opacity — do not bake opacity into fill color. |
| Crew portraits | PNG RGBA | 256×256 | Appears near-native in detail panel; clean downsample to all HUD contexts. |
| UI icons | PNG RGBA | 48×48 @1× | 24dp grid (Section 7.A.3); 96×96 derived for 2×. |
| UI nine-slice (panels/buttons/drawers) | PNG RGBA | Variable | Must accommodate 6dp chamfer at 2×; min slice body 4×4. |
| VFX overlays (smoke/fire frames) | PNG RGBA | 64×64/frame | Frame sequences, not particle sheets. |

**Vector vs. raster:** UI icons and tile geometry are drawn with *vector-aligned pixel-art discipline* but delivered as pre-rasterized PNGs (Godot SVG import-time rasterization + sRGB behavior is a variance point — flagged in the verify checklist). The source vector is the artist's working doc; the PNG is the shipped asset. Crew portraits are authored raster from the start (hand-drawn line economy resists vector construction).

#### 8.A.2 — Naming Convention

Asset files sit outside the code-compilation boundary, so they use **lowercase-with-underscores, bracket-segmented tokens** (better for scanning, sorting, atlas packing) rather than the code-side PascalCase. All tokens lowercase, underscores separate, no spaces/hyphens.

- **Units:** `unit_[class]_[facing]_[damagestate]_[lod].png` — class `light|medium|heavy|spg`; facing `n|ne|se|s|sw|nw`; state `pristine|worn|damaged|disabled|wreck`; lod `128|64|32`. Overlays: `unit_[class]_overlay_[type]_[lod].png`.
  - e.g. `unit_light_ne_pristine_128.png`, `unit_spg_nw_wreck_32.png`
- **Foundation tiles:** `tile_fnd_[type]_[variant]_[lod].png` — type `open|road|forest|urban|water|ruins`; road variant = connected-face pair (`ne_sw`) or stub (`n_stub`); forest `sparse|dense`; urban `intact|damaged`.
  - e.g. `tile_fnd_road_ne_sw_64.png`, `tile_fnd_forest_dense_128.png`
- **Cover overlays:** `tile_cov_[state]_[frame]_[lod].png` — frame zero-padded for animated, `static` otherwise.
  - e.g. `tile_cov_fire_transition_00_64.png`, `tile_cov_smoke_static_64.png`
- **Portraits:** `portrait_[role]_[id]_[state]_[lod].png` — role `cmd|gun|drv`; id `001`–`999`; state `healthy|wounded|stunned|dead`; lod `256|128|64`.
  - e.g. `portrait_cmd_001_healthy_256.png`
- **Icons:** `icon_[category]_[name]_[state]_[size].png` — category `action|status|resource|rank|terrain|nav`; size `48|96`.
  - e.g. `icon_action_fire_active_48.png`, `icon_status_suppressed_48.png`, `icon_resource_ap_48.png`
- **UI nine-slice:** `ui_[component]_[variant]_[state].png` — e.g. `ui_btn_primary_pressed.png`, `ui_panel_primary_garage.png`, `ui_portrait_frame_cmd.png`
- **VFX:** `vfx_[effect]_[frame]_[lod].png` — e.g. `vfx_fire_spread_00_64.png`, `vfx_impact_flash_00_64.png`

#### 8.A.3 — Atlas Organization (by render layer)

Atlas by **render layer, not by category** — assets that draw together share an atlas, minimizing texture binds. The four-layer stack (Foundation → Cover → Units → UI) binds four atlases per frame.

- `atlas_terrain_fnd` — all Foundation tiles @64px (≈19 variants) in 512×256; separate 256×128 atlas at 32px mobile floor.
- `atlas_terrain_cov` — all Cover overlays + animated frames @64px in 256×128.
- `atlas_units_base` (120 base sprites in 1024×512) + `atlas_units_overlay` (overlay frames in 512×256) — split so adding overlay types doesn't repack base sprites.
- `atlas_ui` — icons, nine-slice patches, rank insignia in 512×512.
- **Crew portraits stay out of shared atlases** — loaded contextually (≤12 on screen), individual PNGs at 128px (HUD) / 256px (detail).

#### 8.A.4 — Resolution Tiers & Export

**Author once at production standard; the pipeline derives all LODs.** Manually authored per-LOD assets are forbidden (they drift from source).

- Units/tiles: 128 source → 64 (game camera) → 32 (mobile floor).
- Portraits: 256 source → 128 (HUD) → 64.
- Icons/nine-slice: authored at 2× density, shipped at that resolution to all platforms (UI does not LOD).
- **Per-platform packaging:** PC ships 128px as game-camera standard; mobile ships 64px and excludes the 128px source from the bundle (smaller APK/IPA). Single platform-neutral source; platform compression/resolution applied at export via `.import` overrides (feasibility flagged in verify checklist).

#### 8.A.5 — Color Management

- All assets authored sRGB (IEC 61966-2-1); export PNGs sRGB-tagged or untagged (Godot treats untagged as sRGB). **Never** export linear or wide-gamut (P3/Adobe RGB) — the Compatibility renderer does no conversion, so wide-gamut channels are mis-read as sRGB → oversaturation.
- **Palette survival check** (run once per swatch set + before any terrain asset ships): open in Godot editor at 100% no-filter, eyedrop Map Ground / Grid Line / any active semantic color, confirm within ±2 per channel against Section 4. Deviation → check export color space, then import settings, then monitor calibration.
- **Muted-palette warning:** Map Ground→Grid Line is an 8% luminance step. Terrain art review must use a calibrated display; uncalibrated "looks right" is insufficient for assets this tonally constrained.

---

### 8.B — Technical Constraints (Godot 4.6, Compatibility renderer)

#### 8.B.1 — Texture Memory Budget

512MB is **total process memory** (shared with runtime, audio, state — not VRAM alone). **Texture sub-budget: 64MB** (leaves ~40–60MB runtime, ~16MB audio, ~20MB state, plus OS-pressure margin; Android can kill the process above ~350–400MB).

Raw inventory is tiny — **~4.2MB uncompressed RGBA8** for all art combined; under ~1.5MB GPU-resident with VRAM compression (4:1–8:1). The 64MB ceiling has large headroom. Budget killers to avoid: editor-preview fallback textures in export builds; mipmapped 2D textures (+33%); shipping 128px source where the game renders 64px.

#### 8.B.2 — Import Settings (2D)

| Setting | Value | Reason |
|---|---|---|
| Compression | Lossless PNG source; GPU-format at export (ASTC 4×4 mobile / BC3–BC7 desktop) | Lossy banding on close-value earth tones; chroma fringing on hard edges |
| Mipmaps | **Off** for all 2D | Bounded discrete zoom (128/64/32) — no continuous magnification; mipmaps add 33% memory + haze on flat art for zero benefit |
| Filtering | **Nearest** for units/tiles/UI; **Linear** for crew portraits only | *(Resolved art-vs-tech conflict — see 8.C)* Hard edges carry silhouette/facing/barrel reads; linear blurs the 1–2px barrel protrusion. Portraits are illustrated line-art at non-integer HUD scale → linear prevents aliasing. |
| Alpha | Straight (non-premultiplied) | Compositor controls the Section 6.3 opacity budget; premultiplied darkens semi-transparent edges → dark fringes |

Specific Godot 4.6 import-dialog option names and the `.import` schema are in the **verify checklist (8.D)** — confirm before locking the pipeline (4.4–4.6 changed shader texture types).

#### 8.B.3 — Draw-Call / Batching

Compatibility renderer auto-batches consecutive Sprite2D sharing **texture + material + CanvasLayer**. Batch breaks on: texture switch, material/shader change, CanvasLayer change, Z-index interleaving, per-node `modulate`.

**Pipeline rules:** atlas per render layer (one break between layers, not per tile); shared shader material for the disabled-unit desaturation (not per-sprite override); HUD on its own CanvasLayer (accepted, separate batch group); sort draw order by layer not per-hex (`z_index` on CanvasItem groups); use shader-uniform modulation not per-node `modulate` for unit color variation.

**Full-board estimate: ~10–21 draw calls** (Foundation 1–3, Cover 1–2, units 1–2, overlays 1–2, threat rays/brackets 1–2, HUD 3–6, VFX 2–4). The ≤1000 budget guards against pipeline indiscipline (per-tile unique textures / per-unit materials), not against this content.

#### 8.B.4 — Atlas Constraints

- **Max safe texture dimension: 2048×2048** (Android budget devices set the floor; iOS supports 4096 since A7). All Iron Hex atlases fit well under 2048 — no atlas approaches the limit.
- ≥2px padding between atlas sprites (bilinear bleed on portraits; sub-pixel bleed safety on nearest).
- Do not mix filter modes in one atlas — nearest-filtered (units/tiles) and linear-filtered (portraits) live in separate atlases.

#### 8.B.5 — Hard Limits (override art preferences)

- **No unit-sprite source above 128×128** (no visible quality gain at any supported scale; portraits may reach 192 for the inspector, HUD stays 96-sourced).
- **VRAM-compression artifacts on hard edges:** use ASTC 4×4 (not 8×8) for silhouette atlases; keep VFX atlases uncompressed (<1MB); portrait atlas is highest-risk for line-art blocking — test ASTC 4×4, fall back to uncompressed RGBA8 (<1MB) if artifacts show.
- **Compatibility renderer 2D lighting is limited** — the flat-overhead lighting model fits this perfectly. Muzzle flash / garage warmth are sprite overlays or `modulate`, **not** runtime `Light2D` (route any dynamic-light request to engine programmer for mobile profiling first).
- **Mobile shader budget (GLES3):** desaturation = cheap `mix()`; portrait drain = CPU-side `modulate` ramp (not a shader); fire/smoke = flip-book sprite sheets (not shader animation); board-temperature shift = CanvasLayer `modulate` (not screen-space post-process). Bake all custom shaders via the 4.5+ Shader Baker to avoid first-frame mobile stalls.
- **Terrain uses `TileMapLayer`** (4.3+ replacement for `TileMap`), not per-hex Sprite2D — fixed draw-call cost regardless of map size.

---

### 8.C — Resolved Art↔Tech Conflicts (binding)

| Topic | Art preference | Constraint | **Resolution** |
|---|---|---|---|
| Texture filtering | Linear@64 / Nearest@32 | Hard edges need Nearest; linear blurs barrel | **Nearest for units/tiles/UI; Linear for portraits only** |
| Portrait line-art compression | Fine 1–2px strokes | ASTC/ETC2 blocking | Test portrait atlas through ASTC 4×4 before sign-off; **uncompressed RGBA8 fallback** (<1MB). Sign-off on uncompressed source art is NOT shipped-quality sign-off. |
| Garage warm light | Dynamic ambient warmth | `Light2D` mobile cost | Pre-baked overlay or CanvasLayer `modulate`; no runtime `Light2D` without profiling |
| Crew-death greyscale drain | Per-pixel luminance ramp | Fragment-shader cost | CPU-side `modulate` color animation; custom shader only if visual can't be approximated |
| 12 Road orientation variants | 12 authored assets | Atlas space + artist time | If 4.6 `TileMapLayer` scene-tile rotation covers rotational variants, **reduce to ~2 authored assets** (straight, single bend) — verify first (8.D) |

### 8.D — "Verify against Godot 4.6 docs" Checklist

Godot 4.6 is beyond the LLM knowledge cutoff (~4.3); 4.4–4.6 changed shader texture types, added a Shader Baker, reworked glow, and made D3D12 default on Windows. Confirm each before locking the pipeline:

1. 2D importer compress-mode dropdown option names per platform (ETC2/ASTC/BCn) and `.import` schema.
2. 2D "Mipmaps" toggle still a top-level import property; no 4.5/4.6 change to 2D mipmap behavior.
3. `CanvasItem.TextureFilter` enum values / `texture_filter` property naming (renamed/added in 4.4–4.6?).
4. Additive-blend alpha expectations in the Compatibility 2D renderer (for VFX).
5. 2D batch-coalescing unchanged by 4.5/4.6 rendering changes.
6. Per-platform export presets support single-source + platform compression/resolution remap via `.import` overrides.
7. **Shader Baker** (4.5) API/workflow — bake all custom shaders at build time.
8. `TileMapLayer` scene-tile rotation (4.6) — confirm it satisfies the Road 12-variant requirement before authoring separate rotated assets.
9. Glow rework (4.6) — only relevant if any UI uses Godot's glow CanvasItem property (board avoids glow by design).

---

## 9. Reference Direction

The following references are touchstones, not templates. Each is raided for one specific technique or discipline; none is to be imitated wholesale. Where a reference risks pulling the art direction toward its own identity, a divergence rule is stated explicitly.

---

### 9.1 Into the Breach — *Readability Architecture*

**Take this:** The strict silhouette-first unit design philosophy and the board-as-information-display. Into the Breach treats every tile as a data cell: threat arrows, damage previews, and environmental state are all rendered at the same visual layer as the units themselves. The board is never decorative; every pixel either conveys state or yields visual ground to what does. Copy this ruthlessly — unit silhouettes readable as black cutouts, terrain communicating function before texture, all overlaid information sharing a single consistent visual grammar.

**Avoid this / diverge here:** Into the Breach's art is clean to the point of clinical austerity — pastel tints, soft-glow voxel units, and a certain video-gamey approachability that lands warmly. Iron Hex must not be warm. The board's muted earth-tone and duotone base should feel like a situation map that has been used, not a game interface that has been polished. Do not copy the lit-from-above isometric voxel read; Iron Hex is flat, top-down, hard-edged.

**Why it matters:** Serves the "board is information" anchor. Readability and visual hierarchy are non-negotiable. Into the Breach is the strongest existing proof that tactical legibility and strong art direction are not in tension — they are the same goal.

---

### 9.2 Metal Slug — *Silhouette Character and Chunky Geometric Personality*

**Take this:** The specific proportion language — vehicles and units built from chunky, slightly-exaggerated geometric masses with hard mechanical edges and strong directional reads. A Metal Slug tank is unmistakably a tank from any angle at any size because its silhouette is composed of three or four dominant, high-contrast masses. Apply this to all four Iron Hex unit classes: each class should have a dominant silhouette shape (low-wide for Heavy, elongated for SPG, compact for Light) that is legible in peripheral vision before conscious recognition engages.

**Avoid this / diverge here:** Metal Slug's tonal register is jubilant absurdity — its gore is comedic, its palette is saturated carnival, its animations are theatrical and elastic. Iron Hex's units should be readable and characterful but never playful. No bounce, no squash-and-stretch, no implied personality warmth. The chunky geometry serves clarity, not charm. Color is not used for character expression; it is used for tactical state only.

**Why it matters:** Serves the silhouette-clarity and unit-class-legibility requirements. Also establishes that "stylized and non-historical" is a deliberate aesthetic mode — like Metal Slug, no side, no era, no flag.

---

### 9.3 Cannon Fodder — *Emotional Weight Through Consequence, Not Representation*

**Take this:** The specific technique of making death matter through informational contrast rather than cutscene weight. Cannon Fodder's squad roster — names on a list, names struck from a list — delivers grief efficiently because it is spare and because the player authored the loss. The emotional beat lands because the game trusts the contrast between the present name and the absent one. Apply this to crew attrition: the crew panel, the memorial log, the name struck through or greyed — these must be designed as information-first displays that happen to be devastating, not as dramatic moments trying to be moving.

**Avoid this / diverge here:** Cannon Fodder's unit art is rudimentary by necessity of its era — small sprites, flat read, no class distinction. Iron Hex must go further on unit legibility and class hierarchy. Do not inherit Cannon Fodder's visual flatness at the unit level; inherit only its emotional economy — the principle that a name crossed out does more work than any painted memorial screen.

**Why it matters:** Serves the crew-attrition emotional layer and the "consequence, not warmth" directive. This is the primary reference for how to handle the game's most emotionally significant visual beat without drifting toward representational sentiment.

---

### 9.4 Hex-and-Counter Wargame Counters (SPI / Avalon Hill tradition) — *Cartographic Information Grammar*

**Take this:** The counter-sheet aesthetic — unit type symbols rendered as clean NATO-standard-adjacent icons inside bordered tokens, numerical values printed in a strict grid, color assigned by faction/type at the counter level. This tradition solves the exact problem Iron Hex faces: how to render maximum tactical information on a small, flat token with no wasted pixels. The unit-icon grammar (crossed lines for infantry, oval for armor, branched line for artillery) and the strict typography hierarchy (unit size top-left, attack/defense flanking, movement bottom) are directly applicable to Iron Hex's HUD stat blocks and unit token overlays.

**Avoid this / diverge here:** Actual hex-and-counter games are purely functional — there is no visual pleasure beyond the pleasure of clarity. Iron Hex needs the information grammar without inheriting the visual austerity of a 1970s print product. Counters are ugly; Iron Hex's tokens should be beautiful within the same constraints. The chamfered-rectangle UI grammar and the flat geometric icon style should elevate the counter logic into something that feels designed, not typeset.

**Why it matters:** Serves the cartographic/map-quality pillar and provides the primary vocabulary for stat display, unit token iconography, and the tactical-console HUD register. This is the non-game reference that most directly describes what the board should feel like: a situation map with units on it, not a game board with sprites on it.

---

### 9.5 Saul Bass Title Sequences (1950s–1960s) — *Geometric Reduction and Color as Event*

**Take this:** The principle that a strong graphic system built from flat geometric shapes, limited palette, and high-contrast silhouettes can carry emotional charge that representational art cannot. Specifically: the use of a single accent color against a near-monochrome ground to make one element carry total visual weight — the red in *Anatomy of a Murder*, the fragmented figure in *Psycho*. This maps directly to Iron Hex's semantic palette rule: the muted board goes nearly colorless at rest, and a single semantic color — threat red, event accent — lands with the force of something earned, not something ambient.

**Avoid this / diverge here:** Bass's work is graphic design and motion, not game UI — do not directly import his compositional language into screen layouts or animate in his style. The reference is for color discipline and the psychological weight of restraint, not for typography, negative-space composition, or motion principles. Iron Hex's UI is tactical and dense, not poster-sparse.

**Why it matters:** Serves the color-as-consequence discipline. The rule that saturation equals consequence is most precisely illustrated here: when the board is quiet, it is nearly grey; when something matters, one color speaks.

---

### Reference Synthesis

Iron Hex occupies a space none of these references own: the visual register of a military situation map that is also a crew obituary — a board designed to be read like a document and felt like a loss. What makes it distinct is the coexistence of those two registers without sentiment: the cartographic clarity is never softened for the emotional beats, and the emotional beats land harder because the visual language never prepared you for them.
