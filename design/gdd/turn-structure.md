# Turn Structure, Movement Points & the Action Token

> **Status**: Draft
> **Author**: game-designer
> **Last Updated**: 2026-07-30
> **Last Verified**: 2026-07-30
> **Implements Pillar**: Readability

## Summary

Turn Structure defines how each round of Iron Hex resolves: each side activates all its tanks once per round (Player Phase and Enemy Phase, ordered by `first_mover`), each tank spending **Movement Points (MP)** on movement and hull rotation and a single **Action Token** on exactly one of shoot / overwatch / push / extinguish / field repair; Reaction Fire resolves as an interrupt the moment an enemy crosses an armed axis, followed by end-of-turn effects. The two currencies are **independent**: driving never costs you your shot, and shooting never costs you ground. Tactical depth comes from *where you end up and which armor face you present* — the hull auto-turns to face the direction you drove, and straightening it out costs MP you may not have — plus the shoot-now-or-hold-for-overwatch commitment. Psychological pressure comes from hidden intentions (loaded shell, unspent token, ambush posture) rather than hidden positions.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Combat, Tank Classes`

---

## Overview

Each round of Iron Hex proceeds through four sequential phases. In Phase 1 the two sides take their side-phases in an order set by `first_mover` (default: player first): the active side activates all its living tanks, one at a time in any order the controller chooses. Each activation draws on **two independent budgets**: a class-determined **MP** pool (Light 3 / Medium 2 / Heavy 1) that buys hexes of movement and hull rotation, and exactly **one Action Token** that buys one of shoot, overwatch (Ambush), push, extinguish, or field repair. Turret traverse is free and unlimited. A tank may end its turn by spending its token on Ambush instead of firing, holding the shot as a reaction. Reaction Fire is an interrupt (Phase 1a): an ambusher fires the instant an enemy crosses its locked axis, mid-movement. End-of-turn effects then resolve (fire, smoke, objective checks), and a new round begins with MP and the token restored. The design deliberately withholds enemy intent (unspent token, loaded ammo, ambush posture) while keeping all positions, classes, and HP visible, producing a poker-like inference layer on top of deterministic hex movement.

> **Design change 2026-07-30 — Action Points split into MP + Action Token.** The former unified AP budget (Light 3 / Medium 2 / Heavy 2) is **removed**. It did double duty as a movement currency and an action currency on top of two constraints that already governed the turn independently — the Max Move cap (3/2/1) and the one-shot-per-activation cap — so it was a third layer of bookkeeping that mostly re-derived the other two. MP absorbs the Max Move cap (they are now the same number), and the Action Token absorbs the shot cap. Consequences and re-homed rules are listed in Design History at the end of Core Rules.

---

## Player Fantasy

The player should feel like a field commander making timed, committed decisions under fog of incomplete information. Every MP spent is a small bet: drive one more hex and you arrive with your front pointing where you *drove*, not where the enemy is — and the MP that would have squared your hull up is gone. Every turn also asks one clean question of the Action Token: take the shot you can see now, or hold it as a denial line across ground the enemy still has to cross. When an ambush fires at exactly the right moment it should feel like a read — a reward for anticipating enemy behavior. When a carefully loaded HEAT round fires at a light tank that wandered into axis, it should sting as a lesson in commitment cost. Turn limits transform the endgame into a ticking countdown that forces aggression and prevents analysis-paralysis. The dominant MDA aesthetics served are **Challenge** (tight MP-versus-angle trade-offs and one-token commitment), **Fantasy** (commanding steel behemoths), and **Discovery** (learning opponent behavior through inference).

---

## Detailed Design

### Core Rules — The Four Round Phases

The following four phases resolve in strict sequential order. No phase begins until the previous phase is fully resolved. There is no per-round initiative computation and no turn-order strip: the per-unit Initiative system has been removed in favor of side-based IGOUGO activation (see Design History note below).

**Phase 1 — Side Phases (Player Phase and Enemy Phase)**

1. Each round has two side-phases: a Player Phase (the player's squad) and an Enemy Phase (the AI squad). Which side resolves first is set by the data-driven parameter `first_mover` (see Tuning Knobs). The other side's phase follows immediately after.
2. At the start of a side's phase, every living tank on that side is Idle, holds its full class **MP budget** (Light: 3 MP with a free first hull rotation, Medium: 2 MP with a free ammo switch, Heavy: 1 MP — see `design/gdd/tank-classes.md` for authoritative class values) and holds its **unspent Action Token**.
3. **Squad orchestration.** The controller of the active side (the player, or the AI planner for the enemy side) chooses the activation order of its own tanks freely. There is no fixed or computed order: any living, not-yet-acted tank on the active side may be activated next, in any sequence the controller prefers.
   - **UX scaffolding for the ordering decision.** Because ordering is a free per-side-phase decision, the HUD must make "who still has an action" and "what each candidate can do" legible at a glance so the choice never requires hidden-state recall: the **acted-marker** readout (per-unit acted / not-yet-acted state) and the **Phase banner** are owned by `design/ux/hud.md`; per-candidate evaluation is supported by the existing inspect panel, targeting/penetration preview, and threat-ray overlay (`design/ux/hud.md`, `design/ux/interaction-patterns.md`). The mechanical rule (free ordering) is small combinatorially (≤3! per side) but each choice reads several per-tank inputs (MP, token spent/unspent, facing, ammo, terrain, status, Breach); the scaffolding above exists to keep that per-decision load legible. Whether it succeeds is a **playtest acceptance check** (see Experiential Criteria), not a rule.
4. Each tank acts exactly once per round. Once a tank ends its turn (any Turn-End Option — see States and Transitions), it cannot be reactivated later in the same side-phase.
5. Within a single tank's activation, the tank may spend MP on movement and hull rotation in any order, and may spend its Action Token on exactly one token action, in any order relative to its MP spending (move-then-shoot, shoot-then-move, and move-shoot-move are all legal). Each action is resolved immediately and deterministically when declared — there is no queuing. The activation ends when the controller ends the turn; unspent MP and an unspent token are simply forfeited.
6. **MP budget (absorbs the former Max Move cap).** MP is the single movement constraint: a tank may move and rotate its hull until MP runs out. Class MP budgets (canonical source: `design/gdd/tank-classes.md`): **Light 3, Medium 2, Heavy 1**. Movement costs are owned by `terrain.md` (Foundation table): flat ground 1 MP per hex, and some foundations cost 2 MP (Light pays 1 — the scout discount). A tank that begins its activation on a Road tile gains **+1 MP** for that activation (Light +2); entering Forest applies **−1 MP**, deducted **after** the entry resolves so the forest hex is always affordable (`terrain.md`). **Difficult entry never blocks the first hex:** a tank that has spent no MP yet this activation may enter any *passable* adjacent hex regardless of its cost, spending its entire MP budget to do so. Without this rule a Heavy (1 MP) could never enter a 2-MP foundation, silently re-introducing the class terrain barrier that `terrain.md` deliberately removed on 2026-07-12. Deep water remains impassable to all classes — "passable" is unchanged. Status effects that reduce MP (Suppression, Track Damaged — owned by `combat-system.md` §3.2) subtract from the budget with a **floor of 0**: a tank can be pinned in place for a round, but never loses its Action Token, so it always still gets to act.
6a. **Action Token (absorbs the former shot cap).** A tank holds exactly `action_tokens_per_turn` token per activation — base **1** (see Tuning Knobs) — and spends it on exactly one of: **Shoot**, **Ambush** (overwatch), **Push**, **Extinguish fire**, or **Field repair**. Once the token is spent no second token action may be declared, no matter how much MP remains; MP can never buy a token action, and the token can never buy movement. This is the primary alpha-strike safeguard: without it a Light could erase two or three enemy tanks in a single unanswered activation under `first_mover = player_always`. **Reaction Fire spends the held token, not a bonus shot** — declaring Ambush *is* the token spend, and it reserves the shot for the enemy phase (see Phase 1a, rule 13a): a tank therefore either fires on its own turn OR holds the shot for a reaction, not both. The **Autoloader** upgrade (`design/gdd/upgrades-synergies.md`) grants a **second token that may only be spent on Shoot** — the sole way to fire twice in one activation, and the sole way to fire *and* ambush. A shot that resolves off-axis or out of range does not spend the token (nothing was fired). **HE interaction:** because HE (a control shell — 0 direct HP) consumes the single token, the "apply status then destroy" combo is a *squad* play — one tank applies the HE status, an ally destroys the marked target in the same side-phase via free squad ordering (Rule 3) — not a same-tank two-shot combo (see `combat-system.md` §3.4).
7. A side's phase ends when every living tank on that side has acted (reached Turn-Ended, Ambush, or Retreat-Pending state).

**Phase 1a — Reaction Fire (interrupt: fires the moment an enemy crosses an armed axis)**

8. **Reaction Fire is an INTERRUPT — it fires the instant an enemy crosses an armed axis, not in a batched end-of-phase pass (timing revised 2026-07-12).** During a side's phase, whenever one of its tanks moves into a hex on an OTHER-side ambusher's locked fire axis (in weapon range, line-of-sight clear), that ambusher fires **immediately, mid-movement**, before the moving tank takes its next step. Because each side moves only in its own phase, an ambush declared by one side is only ever triggered during the *other* side's phase (so, across a full round, reaction fire can occur in either side-phase — driven by crossings, not by a fixed twice-per-round schedule).
9. **Crossing trigger — the ambush fires at the moment an enemy passes through the axis, and the enemy keeps moving.** When an ENEMY tank moves into a hex on the ambushing tank's locked fire axis (within weapon range, line-of-sight clear), the ambush fires at that **crossing hex**. Driving *through* the kill zone does **not** escape — the reaction fires the moment the enemy enters the axis, so it need not still be on the axis afterward. **The moving tank is NOT halted: it takes the reaction shot where it crossed and, if it survives, continues its remaining movement (driving through a kill zone is a conscious risk, not an automatic stop).** The shot resolves against the **actual geometry of the crossing** — the struck face is determined by the target's facing as it drove into the crossing hex (crossing perpendicular exposes a flank; driving along the axis presents front/rear). Only enemy movement triggers and only enemies are hit — an allied tank crossing the axis never triggers Reaction Fire and is never hit by it (automatic fire must not friendly-fire; deliberate friendly fire is a manual own-turn action only). A stationary tank that never moved cannot cross and does not trigger.
10. If several ambushers cover the same crossing hex, they fire in the fixed class order: Light → Medium → Heavy. Within the same class, resolve by ascending `deployment_index` — the fixed board-setup order assigned to each tank at deployment; the lowest index fires first. (Per-unit initiative no longer exists; `deployment_index` is the deterministic tiebreak, and it is player-chosen and visible on the roster panel before battle.) Each ambusher fires at most once; a shot that destroys the mover ends the volley.
11. Each Reaction Fire shot is resolved using the same rules as a normal shot (see `design/gdd/combat-system.md`).
12. Turret rotation during Reaction Fire is free (the cost is bundled with the shot).
13. **One-round commitment.** An ambush that fires is spent the moment it fires (returns to Idle immediately). An ambush that is never crossed expires at the **end of the opposing side's phase** — reaction is a single-round commitment, re-declared each turn; it does not carry over as standing overwatch.
13a. **Reaction Fire spends the held token (Ambush = defer your shot).** Declaring Ambush is only legal with an **unspent Action Token** (rule 6a); the declaration spends the token and *reserves* the shot. The reaction shot on the enemy phase **is** that reserved shot, fired at most once per ambush per side-phase. Consequences: (a) a tank cannot both fire on its own turn and set an ambush in the same activation unless the Autoloader granted it a second (Shoot-only) token; (b) the reaction has **no MP cost and no further token cost** — the token was already paid at declaration; (c) the shell is the one locked at declaration (Ambush State Detail). Because the reaction *is* the tank's own action rather than a bonus, no shot is created "for free" — the token economy (rule 6a) holds across both phases.

**Phase 2 — End-of-Turn Effects** *(renumbered from the former Phase 4; sub-rules unchanged)*

14. Fire effects tick: each tank on fire takes damage (value defined in combat-system.md). **All Phase 2 end-of-turn effects (fire tick, fire spread, auto-detonation evaluation) apply only to tanks that are Active (HP > 0) at the start of Phase 2.** A tank Destroyed or Disabled earlier this round — in a side-phase (a tank's own turn) or in Phase 1a (Reaction Fire) — is excluded from all end-of-turn effect evaluation: its fire status does not tick and its auto-detonation is never re-evaluated (the detonation, if any, already resolved at the moment of destruction). This prevents double-resolution (re-applying splash or re-counting a kill for crew-rank / AI tracking) against a tank that no longer exists.
15. Fire spread: **deterministic** (no roll). At the end of a burning hex's burn turn 1, fire spreads to every adjacent Flammable hex (each enters Burning turn 0); a hex spreads exactly once. See `terrain.md` Fire Spread.
16. Decrement all smoke counters by 1; remove smoke tokens that reach 0.
17. *(**VOID 2026-07-29** — burning rubble was deferred post-MVP in the `terrain.md` Cover trim, so there is no counter to decrement and `burning_rubble_duration` is a removed knob. The rule number is retained so rules 18–19 keep their IDs; other documents cite Phase-2 rules by number. The Phase-2 pipeline is otherwise **incomplete** and pending a full rewrite — see `design/gdd/gdd-cross-review-2026-07-29.md` root fix #2.)*
18. Victory check: evaluate all active win conditions (see Win Conditions table below).
19. If a win condition is met, the battle ends before Phase 3.

**Phase 3 — New Round** *(renumbered from the former Phase 5)*

20. Increment the round counter by 1.
21. Check the hard turn limit for the active game mode; if round counter exceeds limit, resolve turn-limit loss (see Formulas).
22. Restore all surviving tanks to their full class MP budget and return their Action Token (plus the Autoloader's second Shoot-only token, if installed).
23. Return to Phase 1. There is no initiative to recompute. If `first_mover = alternating`, the side that acts first flips at the start of this round; otherwise the first-mover side is unchanged.

> **Design History:** The per-unit Initiative system (formerly `design/gdd/initiative.md`) was removed in favor of parameterized IGOUGO. This document inherits the **Readability** pillar carriership from the deleted initiative system (ratified by creative-director: pillar survives because it is anchored in axis-locked combat and legible threat rays, not in the turn-order strip). The former initiative modifiers were re-homed: road → +1 MP (above); downhill/hill and forest → combat line-of-fire rules (combat-system.md); suppression → −1 MP (combat-system.md; the push disorientation −1 AP was dropped 2026-07-12); the ambush +2 initiative bonus was deleted (its value is now the interrupt Reaction Fire itself).

> **Design History — AP → MP + Action Token (2026-07-30):** the unified Action Point budget was removed. Re-homed rules: **Max Move cap** → merged into the MP budget (one number instead of two constraints); **shot cap** → the Action Token; **turret traverse** → free and unlimited (it was 1 AP aim-only / 0 AP bundled with a shot); **hull rotation** → 1 MP, which is where the turn's central trade-off now lives (driving auto-turns the hull toward the direction of travel, and squaring it back up competes with distance); **Retreat** → 0 cost, a pure Turn-End Option (was 1 AP); **ammo switch** → 1 MP, Medium free (was +1 AP); **Push / Extinguish / Field repair** → the Action Token (were 1 / 1 / 2 AP); **Suppression and Track Damaged** → −1 MP with a floor of 0 (were −1 AP with a floor of 1 — the floor existed to guarantee a tank could still act, which the inalienable Action Token now guarantees structurally). Net lethality effect is small: under the old economy every class could already shoot every turn if it accepted one hex less movement (Heavy could do both outright), so the change buys a shooting tank **+1 hex of reach**, not extra shots. The measurable knock-on is threat range (`MP + weapon_range`): Medium 7→8, Light 8→9, Heavy 7→7, i.e. contact lands roughly one round earlier inside a 6–8 round limit. `min_deployment_separation` is unchanged at 9 because its formula (`weapon_range + max class MP` = 6 + 3) is unchanged; it is the designated compensation knob if playtest shows battles resolving too fast.

### Battle Setup — Deployment & the First Round

These two rules close the alpha-strike safeguard that the creative-director's `first_mover` ruling (2026-07-10) relies on. Without them, `first_mover = player_always` would let the player's whole squad fire an unanswered opening volley in Round 1.

**Deployment separation (alpha-strike safeguard).** At battle setup each side is placed in its own deployment zone, separated so that **no tank starts within weapon range + one turn's MP of any enemy tank**. Formally the minimum start separation is `min_deployment_separation = weapon_range (6, see combat-system.md) + max_class_mp (3, Light)` = 9 hexes (data-driven — see Tuning Knobs). Consequence: **Round 1 cannot produce a shot** — first contact requires at least one side to close distance first. The first-mover advantage under `player_always` is therefore a *positioning* advantage (you commit your approach first, in full view of a reacting enemy), not a free opening volley. Map deployment zones (owned by level design) must honor this minimum separation.

**Round 1 has no Reaction Fire (by construction).** Ambush is declared during a tank's activation, and Phase 1a evaluates the *other* side's ambushes against movement in the side-phase that just concluded. In Round 1 the first-mover side acts before any enemy has had a phase to declare Ambush, so its Phase 1a check finds no eligible ambushers — Round 1 Reaction Fire is structurally empty. This is acceptable precisely because deployment separation makes Round 1 a maneuver round with no shots to react to. From Round 2 onward both sides have standing ambushes and Reaction Fire resolves normally after each side-phase.

---

### Action Cost Table

Two currencies, never interchangeable: **MP** buys ground and hull angle; the **Action Token** buys the one thing the tank *does* this turn.

| Action | Cost | Notes |
|--------|------|-------|
| Move 1 hex | 1 MP | Hull auto-rotates to face the new hex; strafing is not possible. Foundation costs of 2 MP apply per `terrain.md` (Light pays 1). **Forest: entering forest applies −1 MP for the activation** (`terrain.md`; the negative mirror of Road's +1). A tank with 0 MP spent may always enter one passable hex regardless of cost (rule 6, difficult entry). |
| Rotate hull 60° | 1 MP | Changes armor exposure facing. Competes directly with distance — this is the turn's core trade-off. **Light: first hull rotation each activation is free** (`tank-classes.md`). **Illegal while occupying a Trench** — a trenched tank is hull-locked to the trench facing (`terrain.md`); it must leave the trench to re-orient. |
| Rotate turret 60° | **0** | Free and unlimited, with or without a shot. Turret facing sets the fire axis without changing hull armor exposure. **In a Trench the turret may aim only within the 3 hex-directions of the trench facing** (front ±60°); it cannot traverse to the other three directions (`terrain.md`). |
| Switch ammo type | 1 MP | **Medium: free** (`tank-classes.md` Rule 15). For a Heavy (1 MP) switching a shell therefore means standing still this turn. |
| Shoot | **Token** | One token = one shot; see rule 6a. MP cannot buy a second shot. Autoloader grants a second, Shoot-only token. |
| Ambush mode (overwatch) | **Token** | Ends the active turn; holds the shot as the reaction (rule 13a); locks fire axis + shell. The reaction itself costs nothing further — the token was paid here. May be declared with any amount of MP left (leftover MP is forfeited). |
| Push (frontal) | **Token** | Requires weight class ≥ target +1; pushes adjacent target along view axis. Because it spends the token it is now **mutually exclusive with firing and with ambush** in the same activation (change 2026-07-30 — under AP a tank could push and fire). |
| Extinguish fire | **Token** | Movement is **no longer blocked** — the token is the whole cost, so a tank may drive and douse in the same activation. Mutually exclusive with firing (change 2026-07-30 — under AP a Medium/Heavy could douse and still shoot by forgoing movement; see Open Questions). |
| Enter shallow water | 1–2 MP | Light 1 MP / Medium & Heavy 2 MP (Light-scout discount, `terrain.md` Foundation table); immediately extinguishes any fire on the tank — no token needed. A Heavy enters via the difficult-entry rule (rule 6), spending its whole budget. Ford removed 2026-07-12; all classes may enter shallow water. |
| Field repair (Medium only, upgrade required) | **Token** | Restores +2 HP; tank cannot move this turn (the movement block is retained here deliberately — repair is the strongest token action). |
| Declare retreat | **0** | A Turn-End Option, not an action: costs no MP and no token (was 1 AP). Flags the battle for end-next-round resolution. |

---

### Win Conditions

| Mode | Win Condition | Hard Turn Limit |
|------|--------------|----------------|
| King of the Hill | Hold the center hex for N consecutive turns | 8 rounds |
| Breakthrough | Move at least 1 tank past the enemy deployment line | 7 rounds |
| Supply Lines | Capture 3 of 5 capture points | 6 rounds |
| Annihilation | Destroy all enemy tanks | 8 rounds |

Hard turn limits create pressure and prevent stalling. When the turn limit is reached without a winner, the player who is behind on the win condition loses.

**"HELD" Definition (King of the Hill and Supply Lines):** A hex is HELD by a side only if an ACTIVE (HP > 0) friendly tank occupies it at the moment of the Phase 2 victory check. Disabled (HP = 0) and Destroyed tanks do NOT hold an objective — a tank that is disabled or destroyed (including by a fire tick) on a given turn breaks the hold, and the consecutive-hold counter resets. The hold counter increments only on turns where the victory check finds an Active friendly tank on the hex. The same Active-only rule applies to Supply Lines capture point ownership: a capture point is held only when an Active friendly tank occupies it at the Phase 2 victory check; a Disabled tank on a capture point does not retain or transfer ownership.

---

### States and Transitions

A tank's turn-level state tracks how it is participating in the current round.

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| Idle | Start of round (MP and token restored) | Tank begins its active turn | Waiting for activation in its side-phase; not yet acted |
| Active | Controller activates the tank during its side-phase | Turn ends (any end-turn option) | Can spend MP on movement/hull rotation and its token on one token action |
| Turn-Ended | Player exhausts MP and token, or explicitly ends turn | Start of next round | No further actions this round; Reaction Fire ineligible |
| Ambush | Player spends the Action Token on Ambush while Active | Fires (and is spent) the instant an enemy crosses the axis; otherwise expires at the end of the opposing side's phase | Holds this activation's shot as the reaction; locks fire axis + shell; ineligible for further activation actions |
| Retreat-Pending | Player declares retreat (free) | Battle ends one round later | Tank is marked; guaranteed garage return if HP > 0 |
| Disabled | HP reaches 0 at any point | Battle end or capture | Cannot act; recovered on retreat only if inside the player's own deployment zone at the moment retreat resolves, otherwise lost; capturable if inside owner's deployment zone |

**Turn-End Options (while Active):**

- **Spend remaining MP**: Keep moving or rotating the hull until MP is exhausted, then state → Turn-Ended.
- **End turn early**: Declare end-of-turn voluntarily; remaining MP and an unspent token are lost; state → Turn-Ended.
- **Enter Ambush mode**: Spend the Action Token on Ambush — legal only with the token unspent; you may move/rotate first, then commit; state → Ambush (any leftover MP is simply forfeited — the reaction needs none).
- **Declare retreat (free)**: Costs no MP and no token; flags the battle for end-next-round resolution; state → Retreat-Pending, then → Turn-Ended. Because it is free, a retreating tank may still fire or ambush on the way out.

**Ambush State Detail:**

- **Declaration requires an unspent Action Token (Ambush = defer your shot, rule 13a).** You may move and rotate first; then, if the token is unspent, declare Ambush to hold the shot as a reaction. A tank that already fired, pushed, doused, or repaired cannot ambush (unless the Autoloader granted a second, Shoot-only token).
- **The fire axis is the turret facing at the moment of declaration** and is fixed until the ambush resolves or expires (the turret auto-bears onto the crossing target when the reaction fires, but that does not re-open the trigger — see Fire Axis Definition). Orienting the axis is how Ambush "cuts" the board: it is a **denial line** the enemy cannot safely cross.
- **Ammo type is locked at the moment ambush is declared** and cannot be changed during Reaction Fire; the reaction fires exactly this shell (a wasted HEAT on a Light is deliberate — a commitment cost).
- **The reaction costs nothing further**: the token spent at declaration is the whole cost. Leftover MP at declaration is irrelevant to whether the reaction fires.
- **Forced crossings count.** A crossing caused by a forced displacement — an enemy pushed across the axis (combat §3.6) — triggers the held shot exactly like a self-moved crossing (enemy-only). A pushed ambusher, by contrast, loses its own held shot on displacement and does not fire from being shoved (combat §3.6).
- If no enemy crosses the fire axis before the opposing side's phase ends, the held shot is wasted and the state exits (one-round commitment — re-declare next turn).
- **No initiative bonus (design change):** The former +2 initiative bonus for being in Ambush state has been removed along with the Initiative system. The value of Ambush is now the interrupt Reaction Fire shot itself — the denial line it projects across the board — not a turn-order reward.

**Tactician Ability (Commander Veteran — see crew-system.md) — "Overwatch Redirect":** Once per battle, when the Tactician's tank finishes its own activation, its controller may immediately re-trigger the Reaction Fire check of ONE allied tank within radius 3 that is currently in Ambush state — evaluating that ally's fire axis as it stands now, rather than waiting for the scheduled Phase 1a check. If the trigger condition is met, the ally fires immediately using its currently-locked ammo type; if not, nothing happens and the once-per-battle charge is still spent (this is a read, not a guarantee). Under IGOUGO the controller already orders its own tanks freely, so the former queue-reorder ability would be a no-op; Overwatch Redirect preserves the ability's identity as a *timing* tool. The full ability wording is owned by `crew-system.md`; this cross-reference exists because the ability touches Reaction Fire timing (Phase 1a).

---

### Interactions with Other Systems

| System | Interaction |
|--------|-------------|
| Side-phase order (`first_mover`, self-owned) | Turn Structure owns side-phase ordering: `first_mover` (data-driven) sets which side acts first each round, and `deployment_index` is the deterministic intra-class Reaction Fire tiebreak. No external Initiative system is consumed. |
| Combat System (`design/gdd/combat-system.md`) | Shot resolution (Shoot action and Reaction Fire) delegates to Combat. Turn Structure passes: shooter, target, ammo type, turret facing. Combat returns: hit/miss, damage dealt, status effects applied. End-of-turn fire and spread are defined in Combat and triggered by Turn Structure in Phase 2. Push-induced crossings are a valid Reaction Fire trigger (interrupt), owned by Combat §3.6. |
| Tank Classes (`design/gdd/tank-classes.md`) | Defines per-class MP budget, weight class, and class-specific cost waivers (Light free first hull rotation, Medium free ammo switch, Medium field repair upgrade). Turn Structure reads class data at round start. |
| AI System (`design/gdd/ai-system.md`) | AI opponents execute their Enemy Phase under the identical activation rules. MP budget, action costs, the single Action Token, and ambush commitment are not special-cased for AI. Fog-of-war restrictions (hidden ammo, hidden ambush posture, hidden token state) apply equally. |
| Garage & Supply (`design/gdd/garage-supply.md`) | Retreat and Disabled outcomes (trophy rights, deployment-zone-based recovery) feed into the post-battle garage phase. Turn Structure flags Retreat-Pending and Disabled states; Garage resolves the economic consequences. |

---

## Formulas

### MP Accounting

```
mp_available = max(0, mp_budget + road_bonus - status_penalty)
mp_remaining = max(0, mp_available - sum(mp_cost_of_each_move_or_hull_rotation) - forest_penalty)
```
`forest_penalty` sits in the second line, not the first, because it is deducted **after** the forest entry resolves — that is what makes the forest hex always affordable without a special floor rule (`terrain.md` Forest).

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| mp_budget | int | 1–3 | tank-classes.md | Class MP budget restored at Phase 3 (Light 3 / Medium 2 / Heavy 1) |
| road_bonus | int | 0–1 | terrain.md | +1 if the tank begins its activation on a Road tile |
| forest_penalty | int | 0–1 | terrain.md | −1 once the tank enters Forest, deducted after that entry resolves (so the entry is always affordable). Light 3 MP → 1 left; Medium 2 → 0; Heavy 1 → 0 |
| status_penalty | int | 0–1 | combat-system.md §3.2 | −1 from Suppression or Track Damaged; the two do not stack (caps at −1 total) |
| mp_cost_of_each_move_or_hull_rotation | int | 1–2 per step | Action Cost Table / terrain.md Foundation table | Hull rotation 1 (Light's first is 0); movement 1, or 2 on a difficult foundation (Light 1); ammo switch 1 (Medium 0) |
| mp_remaining | int | 0–4 | calculated | MP available for further movement; cannot go negative |

**Constraints**:
- `mp_available >= 0` — the status floor is **0**, not 1. A tank may be reduced to zero movement for a round; it still holds its Action Token, so it can still act.
- `mp_remaining >= 0` at all times. A move or hull rotation may only be declared if its cost `<= mp_remaining`, and is otherwise rejected with the turn state unchanged.
- **Difficult-entry exception (rule 6):** if `mp_spent_this_activation == 0`, a move into a passable adjacent hex is legal regardless of its cost and sets `mp_remaining = 0`. This is the only case where a cost may exceed the remaining budget.

**Action Token constraint** (fully independent of MP — rule 6a):
```
token_actions_taken <= action_tokens_per_turn + autoloader_bonus_token
```
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| action_tokens_per_turn | int | 1 | Tuning Knobs | Base tokens a tank holds per activation |
| autoloader_bonus_token | int | 0–1 | upgrades-synergies.md | +1 if the Autoloader upgrade is installed, else 0. **Spendable only on Shoot** |
| token_actions_taken | int | 0–2 | calculated | Token actions declared this activation; reset at Phase 3. A resolved Reaction Fire does not increment it (the token was spent at Ambush declaration — rule 13a) |

A token action is rejected (turn state unchanged) if no token remains, no matter how much MP is left. Off-axis / out-of-range shot attempts do not spend the token. **MP and tokens never convert in either direction.**

**Reaction Fire costs nothing at fire time.** Declaring Ambush spends the token; the reaction shot itself spends neither MP nor a further token — the cost was paid at declaration (rule 13a). A tank in Ambush fires the instant an enemy crosses, regardless of how much MP it had left, and turret rotation onto the crossing target is free (turret traverse is always free).

---

### Reaction Fire Trigger Condition

```
reaction_fires = (enemy_enters_axis_hex == true) AND (tank_state == Ambush) AND (held_shot == true)   -- held_shot was paid for with the Action Token at declaration
resolve_when   = the step the enemy MOVES INTO an on-axis hex (in range + LOS)   ← interrupt, not phase-end
resolve_at     = that crossing hex (target's position + facing at that step)
struck_face    = face(target_facing_while_crossing, shot_direction)
after_shot     = mover continues its remaining movement if still Active (drive-through is a risk, not a stop)
```

| Variable | Type | Values | Source | Description |
|----------|------|--------|--------|-------------|
| enemy_crossed_fire_axis | bool | true/false | side-phase movement log (per-enemy trail) | True if an ENEMY tank moved into a hex on the ambusher's locked axis this side-phase — a moved-into hex, not merely standing there. Allies never count |
| crossing_hex | HexCoord | on-axis hex | movement trail | First on-axis hex the enemy entered, within weapon range and LOS. The reaction resolves here even if the enemy drove on and left the axis |
| target_facing_while_crossing | axis 0–5 | direction | movement trail | The direction the enemy drove into the crossing hex (trail step), used to pick the struck face — the real geometry of the crossing |
| tank_state | enum | Ambush / other | turn state machine | Tank must be in Ambush state |
| held_shot | bool | true/false | shot reserved at declaration | Ambush spent the activation's Action Token to reserve this shot (rule 13a); the reaction fires it. No MP and no further token is required or spent |

**Fire Axis Definition**: The set of hexes in a straight line extending from the ambushing tank's turret facing direction. The axis extends to the edge of the map or until blocked by impassable terrain. The axis is fixed at the moment ambush is declared (turret facing at declaration time). This is the ambush's **denial line** — orienting it is how the player restricts where the enemy can safely move.

**Crossing resolution**: The reaction resolves at the crossing hex with the target's facing as it drove in, so the struck face reflects how the enemy crossed — a tank cutting **perpendicular** across the axis exposes its **flank**; a tank driving **along** the axis (toward or away from the ambusher) presents **front/rear**. Damage/status applies to the target wherever it now stands (the entity is hit; only wreckage placement uses its final hex).

**Interrupt timing (revised 2026-07-12)**: The reaction resolves **the moment** the enemy steps onto a covered on-axis hex, mid-movement — not in a deferred end-of-phase pass. After the shot resolves, a surviving mover **continues its remaining path** (and may cross a *different* ambusher's axis on a later step, triggering another interrupt). A destroyed or disabled mover stops where it fell.

---

### Turn Limit and Win Condition Check

```
turn_limit_exceeded = (round_counter > turn_limit_for_mode)
```

| Variable | Type | Values | Source | Description |
|----------|------|--------|--------|-------------|
| round_counter | int | 1–N | incremented each Phase 3 | Current round number |
| turn_limit_for_mode | int | 6, 7, or 8 | Win Conditions Table / assets/data/ | Hard limit for the active game mode |

Evaluated in Phase 2 end-of-turn effects (after effect resolution, before Phase 3). If `turn_limit_exceeded == true` and no win condition has been met, resolve by win-condition PROGRESS:

- **King of the Hill** → higher consecutive-hold count wins
- **Supply Lines** → more capture points currently held wins
- **Breakthrough** → tank furthest past the enemy deployment line wins
- **Annihilation** → more enemy tanks destroyed wins

If progress is exactly TIED on the primary win-condition metric, the battle is resolved by a **deterministic secondary-metric chain** (ADR-0006 §6), so that the outcome always traces to in-battle performance rather than an arbitrary default:

1. **Greater total enemy HP destroyed** wins.
2. Else **greater cumulative damage dealt** wins.
3. Else (all metrics exactly equal) the **defender (AI) holds the field** — the documented final fallback.

The loser earns no victory rewards and no trophies, and tanks evacuate as in a retreat (Active tanks guaranteed home; Disabled tanks recovered only if inside the player's own deployment zone, else lost). The metric ordering is data-driven (`turn_limit` / `DeadTieMetricOrder` in `assets/data/`). This supersedes the earlier "dead tie = player loss" ruling.

> **RESOLVED (ADR-0006, 2026-05-30):** dead-tie now resolves by deterministic secondary metric (enemy HP destroyed → cumulative damage dealt → defender fallback), not a flat player loss — addresses the "every loss is traceable to a decision" pillar.

**Win condition checks (Phase 2 end-of-turn):**

```
-- King of the Hill
koth_win = (center_hex_held_by_player AND consecutive_hold_turns >= koth_n_turns)

-- Breakthrough
breakthrough_win = (any_player_tank_in_hp > 0 AND tank_hex_y > enemy_deployment_line_y)

-- Supply Lines
supply_win = (player_controlled_capture_points >= 3)

-- Annihilation
annihilation_win = (enemy_tanks_with_hp_gt_0 == 0)
```

All four checks are evaluated every Phase 2 (end-of-turn). The first condition that evaluates to true ends the battle in that player's favor.

#### Battle-End Signal Contract (consumed by Crew & Garage)

When the battle ends, Turn Structure emits a canonical battle-end signal that downstream systems read. It is the **authoritative source** of the following booleans (Crew System's injury table and Garage's economy consume them — see `crew-system.md` Formulas):

| Output | Definition |
|--------|------------|
| `battle_end_type` | `VICTORY` / `DEFEAT` / `RETREAT` |
| `holds_field` | `true` iff the resolved winner is the player. **Includes the dead-tie chain:** if the turn limit is reached, the ADR-0006 secondary-metric resolution (enemy HP destroyed → cumulative damage → defender fallback) picks the winner, and `holds_field` follows that resolution — a dead-tie loss (incl. the defender-fallback branch resolving against the player) is `holds_field = false`, i.e. bucketed as a conventional DEFEAT for crew-injury purposes. |
| `is_retreat` | `true` iff `battle_end_type == RETREAT` (neither victory nor conventional defeat). |
| `wreck_in_own_zone` (per destroyed tank) | The destroyed tank's final hex ∈ player deployment zone. Consumed by Crew **only** on retreat. |

`holds_field` and `is_retreat` are mutually consistent: a RETREAT is neither `holds_field=true` nor a conventional defeat; VICTORY ⟺ `holds_field=true`; conventional DEFEAT ⟺ `holds_field=false AND is_retreat=false`.

---

### Retreat Resolution

```
recovered = (disabled_tank.hex in player_deployment_zone)
  true  → tank recovered (returns to garage)
  false → tank lost (removed from garage roster)
```

Active (HP > 0) tanks are always recovered on retreat; their fate is not contingent on position.

| Variable | Type | Values | Description |
|----------|------|--------|-------------|
| disabled_tank.hex | hex coordinate | any board hex | The hex the disabled tank occupies at the moment retreat resolves |
| player_deployment_zone | set of hex coordinates | varies by map | The set of hexes defined as the retreating player's deployment zone for this battle |
| recovered | bool | true/false | Deterministic outcome; no die roll |

Trophy rights: the opponent controls the field at battle end and claims any disabled tank (HP = 0) not inside the retreating player's own deployment zone at the moment retreat resolves. Exception: a disabled enemy tank inside the retreating player's deployment zone is capturable by the retreating player.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| Tank attempts Ambush after already firing this turn | Rejected; state unchanged. Ambush *is* a token action, so it needs the token unspent (rule 13a). Move/rotate-then-ambush is fine; shoot-then-ambush is not (without Autoloader) | Enforces the one-token economy across both phases |
| Tank attempts Ambush after pushing / dousing / repairing this turn | Rejected; state unchanged — all four are token actions and only one token exists | The token, not the shot specifically, is the scarce resource |
| Tank enters Ambush with 0 remaining MP | Fully legal and fully effective — the reaction needs no MP, so a 0-MP ambush still fires on a crossing | MP and the token are independent; only the token gates the reaction |
| Heavy (1 MP) tries to enter a 2-MP foundation as its first move | Legal: difficult entry (rule 6) lets a tank that has spent no MP enter any passable hex, setting `mp_remaining = 0`. It still holds its token and may shoot from the new hex | Prevents the MP split from silently re-imposing the class terrain barrier that `terrain.md` removed on 2026-07-12 |
| Heavy (1 MP) tries to enter a 2-MP foundation *after* rotating its hull | Rejected — `mp_spent_this_activation > 0`, so the exception no longer applies and the cost exceeds `mp_remaining` | Keeps the exception to a genuine "at least one hex per turn" guarantee rather than a general discount |
| Tank is Suppressed and is a Heavy (1 MP) | `mp_available = max(0, 1 − 1) = 0` — the Heavy cannot move or rotate its hull this round, but still fires or ambushes normally | The old −1 AP floor of 1 existed only to guarantee the tank could still act; the inalienable Action Token guarantees that structurally, so MP may floor at 0 |
| Tank spends its token on Extinguish while an enemy is in its sights | It cannot also fire this activation (change 2026-07-30). It may still move freely — the token is the whole cost | Deliberate consequence of routing utility through the token; flagged as a fire-balance Open Question |
| Ambush declared but no enemy crosses the fire axis | The ambush expires at the end of the opposing side's phase without firing; the held shot is wasted; tank returns to Idle | Core design intent: commitment cost of ambush |
| Ambush declared with HEAT loaded; only a Light tank crosses the axis | Reaction Fire fires (crossing met); the LOCKED HEAT resolves against the Light per combat rules | Wasted ammo is a deliberate poker element; no override — the shell is locked at declaration |
| Enemy drives THROUGH the fire axis and ends off-axis | Reaction Fire fires at the **crossing hex** the instant the enemy enters it (in range + LOS); the enemy need not still be on the axis. **If it survives, it continues its remaining movement** (drive-through is a conscious risk, not a stop); damage/wreckage apply at its final position | Ambush punishes crossing the kill zone; the mover trades a hit for passage, it is not blocked |
| Enemy crosses the axis perpendicular vs. drives along it | Struck face is the actual geometry at the crossing hex: perpendicular crossing exposes a **flank** (side); moving along the axis presents **front/rear** | Rewards orienting the axis so the crossing angle strips armor |
| Multiple ambushers cover the same crossing; first shot disables the crossing tank | Remaining ambushers still evaluate their own crossing. If a later ambusher's target is already Disabled when its Reaction Fire resolves, the shot applies as a FINISHING SHOT (combat-system.md Disabled→Destroyed), Destroying it with wreckage matching the ambush-locked ammo. If the target was already Destroyed (removed), that ambusher's crossing target no longer exists and it does not fire. Resolution order (Light → Medium → Heavy) determines which ambusher lands the Disabled→Destroyed transition | Distinguishing Disabled from Destroyed matters for wreckage and trophy resolution |
| Two ambushers on the same side cover the same crossing hex (same class) | Ascending `deployment_index` within class is the tiebreaker; the lower index fires first | Deterministic without per-unit initiative; consistent with the crossing-resolution ordering; no true simultaneous resolution |
| Retreat declared on last surviving tank | Retreat-Pending is flagged; battle does not end immediately; plays one more round per normal rules; disabled tank recovery is determined by deployment zone position at battle end | Prevents exploit: opponent cannot farm trophies by killing retreating tanks and then triggering end-condition |
| Retreat declared; a disabled enemy tank is inside the retreating player's deployment zone | Retreating player captures that tank; it does not go to the opponent | Exception clause prevents the farm-by-retreat exploit from both directions |
| Player attempts a move or hull rotation that would bring `mp_remaining` below 0 | Action is rejected; MP and state are unchanged; player must choose a different action or end their turn. (The sole exception is difficult entry with 0 MP spent — rule 6) | MP cannot go negative under any circumstances |
| Deterministic fire spread resolves on the same hex as a tank attempting to Extinguish fire | Extinguish is a Phase 1 (activation) action; fire spread is a Phase 2 (end-of-turn) effect. A tank that successfully extinguished fire during its activation is no longer on fire when Phase 2 resolves. Fire spread to an adjacent hex is independent and may still occur | Phase ordering resolves the ambiguity; no simultaneity |
| Field repair (Medium) used; tank already at max HP | Repair resolves; HP is clamped to max HP; the token is spent with no net benefit | No special blocking rule needed; waste is the player's problem |
| Tank drives its full MP and wants to shoot behind itself | Fully legal — turret traverse is free, so the shot is available in any direction. What the tank *cannot* fix is its hull: the auto-rotation left its front pointing along the direction of travel and there is no MP left to square up, so it presents a flank or rear to whatever it just drove past | This is the trade-off that replaced the old "move or shoot" AP tension: speed costs armor angle, not firepower |
| Tank is in Retreat-Pending state when destroyed by Reaction Fire | Tank transitions to Disabled; recovery determined by deployment zone position at battle end; no guaranteed return | Retreat guarantee (unconditional recovery) applies only to Active (HP > 0) tanks at battle end |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| `design/gdd/combat-system.md` | This depends on Combat | Delegates all shot resolution and fire/smoke effect rules to Combat; receives damage and status effect results |
| `design/gdd/tank-classes.md` | This depends on Tank Classes | Reads per-class MP budget, weight class for push eligibility, class cost waivers (Light free first hull rotation, Medium free ammo switch), and class-specific action unlocks at round start |
| `design/gdd/ai-system.md` | AI depends on this | AI executes its Enemy Phase through the same activation rules; Turn Structure is the authority; AI is a consumer |
| `design/gdd/garage-supply.md` | Garage depends on this | Receives Retreat-Pending flags and Disabled tank records to resolve post-battle economy |
| `design/gdd/terrain.md` | Turn Structure depends on Terrain | Terrain tick effects (fire spread, smoke counter decrement, flood advance) resolve in Phase 2 end-of-turn effects; Turn Structure owns the phase ordering, Terrain owns the per-effect rules — State trigger |

---

## Tuning Knobs

All values listed here must live in `assets/data/turn-structure.json` (or equivalent data file). No value in this table may be hardcoded in implementation.

| Parameter | Category | Current Value | Safe Range | Effect of Increase | Effect of Decrease |
|-----------|----------|--------------|------------|-------------------|--------------------|
| `mp_budget_light` | Curve | 3 | 2–4 | Wider flanking reach and more spare MP for hull angle; harder to pin down. Also widens Light threat range (`MP + 6`), which feeds `min_deployment_separation` | Light loses its speed identity; blurs into Medium |
| `mp_budget_medium` | Curve | 2 | 1–3 | Medium can reposition and still square its hull; class identity blurs toward Light | At 1 MP Medium becomes a slow gun platform, indistinct from Heavy |
| `mp_budget_heavy` | Curve | 1 | 1–2 | At 2 MP the Heavy can move *and* correct its facing, which substantially softens the "must be pre-positioned / must be flanked" identity | Below 1 the Heavy cannot move at all (invalid) |
| `turn_limit_koth` | Gate | 8 | 5–12 | More time; positional games; slower pressure | Faster decisive action; more desperate early rushes |
| `turn_limit_breakthrough` | Gate | 7 | 4–10 | More time to execute flanks | Forces immediate aggression |
| `turn_limit_supply` | Gate | 6 | 4–9 | More time to contest capture points | Very fast games; first mover advantage increases |
| `turn_limit_annihilation` | Gate | 8 | 5–15 | Longer attritional battles | Hard limit rarely reached in balanced fights; mostly safety valve |
| `koth_hold_turns_n` | Gate | TBD (design/gdd/combat-system.md) | 1–5 | Harder to win by capping; promotes contesting | Single-turn hold wins; reduces need to defend |
| `reaction_fire_order` | Feel | Light → Medium → Heavy | Fixed (ordering only) | N/A — this is a sequence, not a scalar | N/A |
| `first_mover` | Gate | `player_always` | `player_always` / `attacker` / `alternating` | Enum, not scalar — `attacker`/`alternating` hand more tempo to the enemy side | Enum, not scalar — `player_always` maximizes player-first readability |
| `action_tokens_per_turn` | Gate | 1 | 1–2 | 2 restores alpha-strike burst (a single tank can double-tap, or push *and* fire, or douse *and* fire); base progression via the Autoloader upgrade instead | Below 1 disables all token actions (invalid); 1 is the alpha-strike-safe floor and the intended base |
| `hull_rotation_mp_cost` | Feel | 1 | 0–1 | At 1 MP, distance and armor angle genuinely compete — this is the turn's core trade-off after the AP removal | At 0 the trade-off collapses: every tank arrives perfectly angled and the MP/token split becomes pure convenience with no decision in it. **Do not ship 0** |
| `min_deployment_separation` | Gate | 9 (= weapon_range 6 + Light MP 3) | 7–12 | Larger no-contact buffer; Round 1 (and possibly R2) guaranteed shot-free; slower openings, alpha-strike fully defanged. **This is the designated compensation knob** for the ~1-round-earlier contact caused by the +1 threat range of the MP split | Smaller buffer; first blood possible sooner — below `weapon_range` it re-enables a Round-1 opening volley (alpha-strike returns). Must stay ≥ `weapon_range` to preserve the safeguard |

---

## Acceptance Criteria

### Functional Criteria

- [ ] All five round phases resolve in the correct sequential order with no phase executing before the previous completes.
- [ ] MP budget per class matches `tank-classes.md` authoritative values (Light 3 / Medium 2 / Heavy 1); no hardcoded MP values exist in turn-structure implementation files. No `AP`/`ActionPoints` concept remains anywhere in the turn implementation.
- [ ] `mp_remaining` never goes below 0; any move or hull rotation that would cause a negative remainder is rejected without side effects.
- [ ] `mp_available` floors at 0 under status penalties; a tank reduced to 0 MP still holds and may spend its Action Token.
- [ ] MP can never be converted into a token action and a token can never be converted into movement, in either direction, under any upgrade or status.
- [ ] A tank with 0 MP spent may enter any passable adjacent hex regardless of its MP cost, ending with `mp_remaining = 0`; the same attempt after any MP has been spent is rejected. Deep water is still refused as impassable.
- [ ] Turret rotation is always free and unlimited, with or without a shot, and never touches MP or the token; the Trench arc restriction still applies.
- [ ] Hull rotation costs 1 MP (Light's first each activation costs 0) and is rejected while the tank occupies a Trench.
- [ ] Exactly one token action (Shoot / Ambush / Push / Extinguish / Field repair) may be declared per activation; a second is rejected without side effects even with MP remaining.
- [ ] Ambush state locks the ammo type + fire axis at the declaration frame and reserves the held shot; declaring it spends the Action Token and the reaction spends nothing further.
- [ ] Ambush may only be declared with the token unspent; a shoot-then-ambush, push-then-ambush, extinguish-then-ambush, or repair-then-ambush attempt in one activation is rejected without side effects; move/rotate-then-ambush is allowed.
- [ ] Reaction Fire fires only when an ENEMY tank moves into (crosses) the ambusher's locked axis, with `tank_state == Ambush AND held_shot`. No MP and no second token is required. An ally crossing the axis never triggers it and is never hit.
- [ ] The reaction fires as an INTERRUPT the instant the enemy enters a covered on-axis hex (not deferred to a phase boundary); the mover, if it survives, continues its remaining movement afterward; a stationary tank already on the axis that never moved does not trigger.
- [ ] The reaction shot uses the shell locked at declaration (not a default), and the struck face reflects the target's facing while crossing (perpendicular crossing → flank).
- [ ] An ambush that fires is spent immediately; an ambush never crossed expires at the end of the opposing side's phase (one-round commitment, no standing overwatch). When several ambushers cover one crossing hex they fire Light → Medium → Heavy, ties by ascending `deployment_index`.
- [ ] `first_mover` correctly determines which side takes its side-phase first each round; `alternating` flips the first side each round; `player_always` (default) never flips.
- [ ] At battle setup no tank starts within `min_deployment_separation` (default 9 = weapon_range + Light MP) of any enemy tank; no legal shot exists in Round 1 (deployment-separation alpha-strike safeguard).
- [ ] Round 1 resolves with zero eligible ambushers (the first-mover side has no enemy ambushes to answer, and vice-versa); Reaction Fire begins functioning from Round 2.
- [ ] All four win conditions evaluate every Phase 2 after effects resolve; first satisfied condition ends the battle immediately.
- [ ] Hard turn limits per mode match the Win Conditions table; `turn_limit_exceeded` is checked in Phase 2 before Phase 3.
- [ ] Retreat mechanic costs no MP and no token, flags Retreat-Pending state, and defers battle-end by exactly one round; a retreating tank may still spend its token that activation.
- [ ] On retreat, each disabled (HP = 0) tank is recovered if and only if its hex is inside the player's own deployment zone at the moment retreat resolves; otherwise it is lost. Active (HP > 0) tanks are always recovered. Outcomes are deterministic (no die roll) and fed to the Garage system.
- [ ] Enemy disabled tank inside retreating player's deployment zone is correctly flagged as capturable by the retreating player, not the opponent.
- [ ] A tank may fire at most once in its own activation (base `action_tokens_per_turn` = 1); a second Shoot action is rejected without side effects even when MP remains. Off-axis / out-of-range attempts do not consume the token.
- [ ] A resolved Reaction Fire shot does not increment `token_actions_taken`; the ambusher holds a full token on its next own activation.
- [ ] `token_actions_taken` resets to 0 for every surviving tank at Phase 3 (new round).
- [ ] With the Autoloader upgrade installed the tank may fire exactly twice per activation and no more, and may fire-then-ambush; the bonus token is refused for Push, Extinguish, and Field repair. Without it, exactly one token action.
- [ ] AI tanks execute their Enemy Phase using identical activation rules with no special-casing.
- [ ] All tuning knob values load from `assets/data/` at runtime; changing the data file without recompiling produces correct changed behavior.

### Experiential Criteria (Playtest Validation)

- [ ] Players can correctly infer what actions an opponent took from observable state changes (position, facing, HP) without needing hidden information — the "Readability" pillar is satisfied.
- [ ] Players report that the MP trade-off feels meaningful: in post-session interviews, at least 50% of players mention a specific turn where they had to choose between one more hex of ground and a better hull angle. **This criterion is the acceptance test for the AP removal** — if players do not perceive a decision here, the split has flattened the turn and `hull_rotation_mp_cost` / MP budgets need revisiting (or the shot must be re-coupled to movement).
- [ ] Players report that the Action Token choice feels meaningful: at least one remembered turn per session where holding the token for overwatch beat firing it (or vice-versa, painfully).
- [ ] Ambush commits produce memorable moments (unexpected shots or wasted HEAT) that players discuss after the session.
- [ ] Turn limit pressure is felt by both players: at least one player per session acknowledges the turn counter influenced their strategy in the final 2 rounds.
- [ ] No player session results in a stalemate caused by both players turtling past the turn limit without being forced into decisive action — if this occurs, reduce the relevant turn limit.
- [ ] Retreat decisions feel weighty: players report uncertainty about whether to retreat or press on, indicating that disabled tanks outside the deployment zone will be lost — a real positional cost.

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| What is the exact value of `koth_hold_turns_n`? | game-designer | Before Vertical Slice | Depends on map size and typical tank speed; prototype playtesting required |
| Should simultaneous tie within the same class in Reaction Fire use deployment order or a coin flip? | game-designer | Before MVP | ✅ RESOLVED: ascending `deployment_index` within class (lower index fires first) — deterministic, player-visible, no per-unit initiative required |
| Fire spread timing — which burn turn spreads? | combat-system / terrain | Resolved | Deterministic: spreads at burn turn 1 (no roll). `fire_spread_delay` knob in terrain.md. |
| Can a tank in Retreat-Pending state declare Ambush on the final round? | game-designer | Before MVP | Logically valid under current rules (retreat is free, so the token is still available); confirm no exploit vector |
| Does routing Extinguish through the Action Token make Fire too strong? Under AP a Medium/Heavy could douse *and* shoot by giving up movement; now dousing costs the shot. Fire is −1 HP/turn with auto-detonation on turn 3, so the counter-play got strictly more expensive. | game-designer | Before Vertical Slice | Open — decided against splitting Extinguish back out to an MP cost because "utility spends the token" is the rule that makes the turn legible. Candidate fixes if it over-tunes: make Extinguish free-but-blocks-movement (its old shape), or drop fire tick to every other round. Owner note: fire values live in `combat-system.md` §3.2 |
| Does routing Push through the Action Token over-nerf the Heavy? Push-and-fire in one activation is now impossible (it was legal under AP). | game-designer | Before Vertical Slice | Open — the Ram upgrade (`upgrades-synergies.md`) is the likely release valve: it could grant a Push-only bonus token in the same shape as the Autoloader's Shoot-only token |
| Is Light's identity still distinct enough? Without the 3-AP edge it is Medium +1 MP, +1 free hull rotation, and pass-through. | game-designer | Before Vertical Slice | Open — watch in playtest. Cheapest lever if not: `mp_budget_light` 3 → 4, which also widens Light threat range to 10 and would push `min_deployment_separation` to 10 |
| Dead tie at turn limit: should it favor the defender (current ruling: player loses) or produce a true draw with partial rewards? | game-designer | Before MVP | ✅ RESOLVED (ADR-0006): deterministic secondary-metric chain — enemy HP destroyed → cumulative damage dealt → defender fallback. No `Draw` outcome introduced. |
| Tactician queue move: is "early activation, not additional" the correct interpretation, or does it grant a bonus activation? | game-designer | Before Vertical Slice | ✅ RESOLVED (ADR-0006): early activation, not additional. Single once-per-battle in-round queue reorder; moved ally acts exactly once. |

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| Shot resolution (Shoot action, Reaction Fire) | `design/gdd/combat-system.md` | Shot resolution rules, damage output | Rule dependency |
| Fire tick damage and deterministic spread | `design/gdd/combat-system.md` | End-of-turn fire effect values | Data dependency |
| Per-class MP budget | `design/gdd/tank-classes.md` | `mp_budget` per class | Data dependency |
| Light free first hull rotation | `design/gdd/tank-classes.md` | Light class rotation cost exception (Rule 12) | Rule dependency |
| Medium free ammo switch | `design/gdd/tank-classes.md` | Medium class ammo-switch cost exception (Rule 15) | Rule dependency |
| Suppression / Track Damaged MP penalty | `design/gdd/combat-system.md` | −1 MP, floor 0, non-stacking | Data dependency |
| Medium field repair upgrade | `design/gdd/tank-classes.md` | Field repair action availability | Rule dependency |
| Weight class for push eligibility | `design/gdd/tank-classes.md` | Weight class values | Rule dependency |
| AI turn execution | `design/gdd/ai-system.md` | AI consumes side-phase activation rules unchanged | State trigger |
| Post-battle trophy and deployment-zone recovery | `design/gdd/garage-supply.md` | Disabled/Retreat-Pending state flags and hex positions consumed | Ownership handoff |
| Phase 2 terrain tick effects | `design/gdd/terrain.md` | Fire spread, smoke counter decrement, flood advance — all resolve in Phase 2 | State trigger |
