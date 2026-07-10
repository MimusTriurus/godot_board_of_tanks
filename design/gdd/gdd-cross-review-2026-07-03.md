# Cross-GDD Review Report

**Date:** 2026-07-03
**GDDs Reviewed:** 10 system GDDs (+ game-concept, systems-index, entity registry baseline)
**Systems Covered:** Turn Structure, Combat, Tank Classes, Terrain, Initiative, Campaign & Operations, Garage & Supply, Crew, Upgrades & Synergies, AI
**Passes:** Consistency (2a–2f) · Design Theory (3a–3g) · Cross-System Scenario Walkthrough (4a–4c)
**Verdict:** **FAIL**

> ### Resolution status (updated 2026-07-03, post re-run)
> **Consistency blockers C1–C5 — ALL RESOLVED** in this session:
> - **C1** ✅ tank-classes.md (AC ×2) + game-concept.md (Content Volume + Advance Wars row) → "3 classes".
> - **C2** ✅ turn-structure.md rule 9 → Track Damaged is −1 AP (combat §3.2), no Max-Move cut.
> - **C3** ✅ campaign-operations.md "No Overkill" → defined against the class overkill threshold (not "exactly 0 HP").
> - **C4** ✅ game-concept.md Key Dynamics → deterministic overkill→detonation chain (crit language removed).
> - **C5** ✅ ai-system.md CONTEST/DEFEND → Active-only (HP>0) qualifier per turn-structure HELD.
>
> ai-system.md and tank-classes.md returned to **In Review** (warnings only).
>
> **Scenario blockers S1–S5 — ALL RESOLVED** (2026-07-03):
> - **S1** ✅ combat-system.md §3.7 → splash is a direct HP-delta that bypasses Steps 1–3, written via the single-writer path (ADR-0007), re-using only the overkill threshold check; survivor case = ordinary HP loss.
> - **S2** ✅ garage-supply.md Edge Cases → a Disabled trophy destroyed by splash before battle end is simply not in the capturable set; no Loss Log entry, no Safety-Net (player-own-tanks only).
> - **S3** ✅ turn-structure.md Phase 4 → end-of-turn effects apply only to tanks Active at Phase 4 start; tanks killed in Phase 2/3 are excluded (no double-resolution).
> - **S4** ✅ (design ruling: deferred) crew-system.md + campaign-operations.md → rank-up condition may complete mid-battle, but the promotion/skill activates uniformly between battles, first usable next battle; never mid-round.
> - **S5** ✅ turn-structure.md → Battle-End Signal Contract emits `holds_field`/`is_retreat`/`wreck_in_own_zone` (incl. dead-tie mapping); crew-system.md lists Turn Structure as the authoritative source.
>
> **Design blockers D1/D2/D4 — ALL RESOLVED** (2026-07-03, user decisions):
> - **D1** ✅ (restore wall destruction) combat-system.md §3.4 → HE — and only HE — destroys walls/obstacles in the vertical slice, giving it an unconditional niche AP/HEAT can't fill. crew Gunner Destroyer flagged redundant (pending skills rework).
> - **D2** ✅ (repair sink) garage-supply.md §16 → Field Maintenance action repairs a Breached face for 2 supply/face; unifies with and replaces the lost Track/Gun repair sink (D-W4). Breach no longer permanent-by-default. combat-system.md §3.9 updated to point at it.
> - **D4** ✅ (subordinate + stagger) upgrades-synergies.md Player Fantasy subordinates upgrades to the crew loop; Signature unlock moved 5→7 battles (all 9 downstream references reconciled) so it no longer collides with Brotherhood's 5-battle milestone.
>
> **VERDICT UPDATED: FAIL → CONCERNS.** All blocking issues (C1–C5, S1–S5, D1/D2/D4) resolved. All 10 systems are
> **In Review**. Only advisory warnings remain: C-W1–C-W6, D-W1–D-W3, D3 (dual-path terrain readability — playtest/UX),
> and S-W1–S-W4. None block architecture. **S-W1 (friendly-fire chain kills own crew) still recommends a creative-director ruling.**

> The no-crit / no-RNG rework (CD-COMBAT-NO-CRIT), the penetration rework, and the HE-control
> rework are **cleanly propagated through the system GDDs** — combat, AI, crew hooks, and terrain
> all reflect determinism. The problems concentrate in three places: (a) the **concept doc and a
> few acceptance criteria lag the rework**, (b) the **HE/HEAT ammo triangle** may have collapsed
> into a dominant strategy, and (c) the recent reworks opened **undefined-behavior gaps at system
> boundaries** (splash, phase ordering, rank-up timing, `holds_field`).

---

## Consistency Issues

### 🔴 Blocking

**C1 — "Four classes / SPG" stale references contradict the confirmed 3-class roster.**
`tank-classes.md` Acceptance Criteria says *"All **four classes** are selectable…"* — un-passable
against a 3-class (Light/Medium/Heavy) implementation, and it contradicts the same file's own stat
block. `game-concept.md` also still says *"4 classes"* (Content Volume + Advance Wars row).

**C2 — Track Damaged double-penalty.** `combat-system.md` §3.2 and `tank-classes.md` Rule 10a define
Track Damaged as a transient **−1 AP** status, *"not a Max-Move reduction."* But `turn-structure.md`
Phase 2 rule 9 still says *"its **Max Move cap is reduced by 1**… a Track Damaged Heavy cannot move
at all."* Two owners say −1 AP; Turn Structure additionally caps movement. Delete the Turn Structure clause.

**C3 — "No Overkill" campaign modifier is unimplementable.** `campaign-operations.md` defines it as
*"the killing shot… must be calculated to deal exactly 0 remaining HP."* Given the overmatch damage
floor (baseDamage ≥ 2) and integer HP, "exactly 0" is frequently impossible (a Heavy firing at any
target with HP < 5 always overshoots). It also mislabels sub-threshold excess as forbidden. Redefine
against the real rule: *no killing shot may meet the class overkill threshold.*

**C4 — Concept doc still lists crit-driven kill chains as a core dynamic.** `game-concept.md` Key
Dynamics: *"side-shot → guaranteed crit → pick Fire … the instant-detonation crit row must still be
earned."* Crit was removed; Fire is now an HE-rear control status. The vision doc contradicts its own
Pillar 1 two sections later.

**C5 — "HELD" objective definition conflicts (Turn Structure vs. AI).** `turn-structure.md` requires
an **ACTIVE (HP>0)** tank to hold a hex; Disabled/Destroyed tanks don't hold. `ai-system.md`'s
CONTEST/DEFEND activation and `garage-supply.md`'s "capture all points: +1 supply" bonus don't carry
the Active-only qualifier, so a Disabled tank on a point could be mis-evaluated.

### ⚠️ Warnings

- **C-W1** Dependency non-reciprocity: Terrain doesn't list its reverse dependency on Combat (HE wall-destruction). *(30-second edit)*
- **C-W2** Dependency non-reciprocity: `tank-classes.md` and `crew-system.md` don't list AI as a dependent, though AI declares dependencies on both. *(brief edit)*
- **C-W3** Fog-of-war has no formal owner — AI assumes Turn Structure enforces it; Turn Structure never claims it.
- **C-W4** Cause-of-death enums differ: campaign Roll of Honor (*"Ammo Detonation"*) vs. garage Loss Log (*"overkill / detonation / water / fire / not evacuated"*). Define one shared enum, owned by garage.
- **C-W5** Dead `track_repair_cost` / `gun_repair_cost` rows retained in garage tables (intentional for traceability) — mark NON-TESTABLE so QA doesn't test a dead sink.
- **C-W6** Deferred crew crit-skill ACs (Counter-maneuver "ignores one Track Damaged **crit**") can't pass against the deterministic −1 AP status; already flagged "pending skills rework."

*Verified clean:* range 6 (no stale "range 4"), removed statuses (Stunned/Turret Locked/Gun Damaged),
SPG-in-AI, all constants (supply cap 15 / Iron Limit 10), and formula range-compatibility
(initiative→order, damage→overkill→capture, penetration→damage, supply income→cost).

---

## Game Design Issues

### 🔴 Blocking

**D1 — HE is near-strictly-dominated by AP/HEAT, collapsing the ammo-triangle "poker" hook.**
Post-rework HE deals **0 direct damage** (`combat-system.md` §3.4); its outcomes are front→Ambush
Blocked, side→Track Damaged (−1 AP transient), rear→Fire. AP disables/destroys, ricochets usefully,
and is most plentiful (carry 5 vs HE 3 vs HEAT 2). HE's wall-destruction utility is deferred out of
the vertical slice, leaving HE with **no unconditional niche** except narrow front-tempo-denial. A
three-way ammo choice where one option is rarely correct undermines both the hook and the
Depth-Without-Complexity pillar. *(Also ⚠️: HEAT approaches dominance — +1 rank gate on every face,
no ricochet, pass-through — with only carry-2 scarcity as a check on compact maps.)*

**D2 — Breached Armor is a source with NO sink and persists across the whole campaign.**
`combat-system.md` §3.9 / `garage-supply.md`: breach is permanent, no in-campaign repair (repair hook
deferred). Over a 14–15 battle campaign, veteran tanks converge toward ArmorRank −1 on all faces — a
one-directional, un-counterable degradation. Worse, it lands hardest on the tanks with the most crew
investment, cutting directly against the stated crew-primary loop and the Anti-Grind pillar's spirit
("you cannot farm your way out of a mistake" inverted into "you can never fix one").

**D3 — Attention budget: ~6 concurrently active decision systems** during a single turn (AP economy,
Combat targeting+ammo, Initiative-via-terrain, Terrain, ammo-rack poker, Ambush) — above the 4-system
comfort threshold even for a mid-core/hardcore audience. The sharpest specific risk is Terrain's
**dual-path armor formula** (geometry-only cover vs. gate-affecting cover): two visually-similar cover
types behave qualitatively differently, threatening Pillar 2 (Readability). *Mitigable by UI
convention rather than a design cut — flagging for playtest + a distinct visual encoding.*

**D4 — Upgrades compete with Crew as a parallel identity-progression loop.** Both use
irreversible/permanent/binary choices as their emotional lever; `upgrades-synergies.md` frames
Signatures with the same "earned, authored identity" weight as crew ranks, and never subordinates
itself to crew (unlike garage, whose Summary self-identifies as a support loop). The Signature unlock
(survive 5 battles) also collides with the Brotherhood threshold (5 shared battles) — two independent
"you did it" beats on the same milestone.

### ⚠️ Warnings

- **D-W1** Enemy Slot 2/3 upgrade equipping at Final Battles / Veteran difficulty is a **numeric-power escalation** (Composite Armor, Long Barrel shift the gate math) — quietly contradicts the "escalate via smarter planning, not bigger numbers" promise. Either reframe the pitch or restrict enemy upgrades to non-gate-affecting options.
- **D-W2** Trophy capture is a soft snowball (win the fight AND gain a tank), well-mitigated by the crew-allocation bottleneck — but the trophy-vs-Brotherhood tension is emergent and undocumented; document it as intended.
- **D-W3** Player-fantasy coherence: Combat/Initiative/Terrain describe player feeling purely as cold geometry; Crew (the *primary* loop) sets an emotional register the serving systems never echo. Cheap one-sentence editorial fix in Combat/Turn Structure fantasy sections.
- **D-W4** The repair-economy sink hole (Track/Gun Damaged repair removed by the no-crit rework) is acknowledged in 3 GDDs but no replacement is proposed — effectively loosens anti-grind pressure until reworked. Resolve **together with D2** as one Garage Economy pass.

*Verified clean:* no hit-roll/environmental RNG anywhere; AI difficulty is planning-not-numbers
(except D-W1); supply economy faucet/sink model is well-balanced; no dominant crew build or
Risk-vs-Safe campaign path.

---

## Cross-System Scenario Issues

Scenarios walked (5): Overkill-Detonation Chain · Kill→Capture→Garage Reconciliation · Reaction Fire
vs. End-of-Turn Fire Tick · Mid-Battle Crew Rank-Up · Campaign End-of-Battle Reconciliation.

### 🔴 Blockers

**S1 — Ammo-Detonation splash on a surviving ally has no defined damage-write-path or Overkill-Rule
scope.** The chain edge case implies splash re-triggers the overkill formula (4.4) but never states
splash bypasses Steps 1–3 of the pipeline (it has no gun/face/penetration), nor confirms it writes HP
via the single-writer path (ADR-0007). Undefined whether 2 splash re-runs the overkill check against
current HP.

**S2 — A Disabled (capturable) tank destroyed by adjacent splash mid-battle has no Garage/Campaign
consequence defined.** Combat's state machine resolves Disabled→Destroyed correctly, but garage
capture-slot math, the Safety-Net rule (does it apply to enemy trophies?), and the Loss Log never
address "a plannable trophy evaporated via someone else's overkill."

**S3 — Phase 4 end-of-turn fire-tick/auto-detonation has no stated exclusion for tanks already
Destroyed in Phase 2/3.** A burning tank killed by Reaction Fire (Phase 3) could be re-processed by
Phase 4's fire loop — risking double splash and double-counted kills (which feed crew-rank and AI
tracking). Fix is trivial (iterate Active tanks only) but unwritten.

**S4 — Crew rank-up timing is contradictory.** `crew-system.md`'s worked example activates skills
*post-battle*; but Ace conditions are explicitly *mid-battle-completable* (*"used all 3 ammo types
AND destroyed a tank in the same battle"*), and `campaign-operations.md` says the check runs only
*"after Step 1 (Battle Outcome) resolves."* So a mid-battle-triggered skill (e.g., Tactician, which
reorders initiative within a round) can never be used until the next battle. The docs don't even
agree on mid-battle vs. next-battle, let alone mid-round.

**S5 — `holds_field` is undefined as an output.** It's the sole gating boolean for the entire
deterministic crew-injury priority table, but `turn-structure.md`'s four win-condition formulas + the
ADR-0006 dead-tie chain never emit a canonical `holds_field`. Crew survival for every tank destroyed
in a dead-tie battle is undefined. Also a bidirectional-dependency omission (crew consumes
`holds_field`/`is_retreat`/`wreck_in_own_zone` from Turn Structure without listing it as a source).

### ⚠️ Warnings

- **S-W1** Friendly-fire chain detonation can instantly kill your own Veteran/Ace crew (S-1, no field-control check) with no warning — in tension with crew-primacy, and not in the concept's Risks section. **Recommend a creative-director ruling** on intended tension vs. mitigation (UI warning / exclude allies from splash).
- **S-W2** Suppression's "cannot Ambush" and HE's new "Ambush Blocked" are two statuses with identical effect but no stacking/interaction rule (the AP-penalty component *does* have a non-stacking cap; the ambush-block component doesn't).
- **S-W3** `upgrades-synergies.md`'s Slot 2+ "survivable window" (burn turns 1–3) predates §3.10's empty-rack indefinite-burn path — stale cross-reference.
- **S-W4** Captured trophy's retained class identity (→ its Overkill Threshold) is implied but never explicitly confirmed.

### ℹ️ Info

- Chain-detonation UI popup timing/queuing across simultaneous detonations is unspecified (pacing only).
- Retreat + trophy capture exception is well cross-referenced across turn-structure/garage/crew — positive pattern.
- Reaction Fire's ammo-lock-at-declaration interacts correctly with the HE control-shell rework.
- Brotherhood's battle-together counter is unaffected by the rank-up timing ambiguity.
- Campaign Victory Screen Rating calculation is unaffected by the rank-up timing ambiguity.

---

## GDDs Flagged for Revision

| GDD | Reason | Type | Priority |
|-----|--------|------|----------|
| game-concept.md | "4 classes" (C1); crit kill-chain dynamic still live (C4) | Consistency | Blocking |
| tank-classes.md | AC "four classes" (C1); reciprocal AI dep (C-W2) | Consistency | Blocking |
| turn-structure.md | Track Damaged move-cap (C2); Phase 4 Active-only exclusion (S3); emit `holds_field` (S5); fog-of-war ownership (C-W3) | Consistency + Scenario | Blocking |
| campaign-operations.md | "No Overkill" unimplementable (C3); rank-up timing (S4); cause-of-death enum (C-W4) | Consistency + Scenario | Blocking |
| ai-system.md | CONTEST/DEFEND Active-only qualifier (C5) | Consistency | Blocking |
| combat-system.md | Splash write-path/overkill scope (S1); Suppression vs Ambush-Blocked stacking (S-W2) | Scenario | Blocking |
| crew-system.md | Rank-up timing (S4); `holds_field` dependency source (S5); reciprocal AI dep (C-W2) | Scenario | Blocking |
| garage-supply.md | **Breach + repair-economy rework (D2/D-W4)**; disabled-tank splash/trophy edge case (S2); shared loss enum (C-W4); mark dead rows NON-TESTABLE (C-W5) | Design + Scenario | Blocking |
| upgrades-synergies.md | **HE dominance / ammo triangle (D1)**; subordinate identity fantasy to crew (D4); stale burn-window (S-W3) | Design | Blocking |
| terrain.md | Reciprocal Combat dep (C-W1); dual-path readability (D3) | Consistency + Design | Warning |

---

## Verdict: **FAIL**

Five consistency contradictions (C1–C5) and five cross-system undefined-behavior gaps (S1–S5) are
hard blockers that architecture would inherit directly. Separately, two design-level blockers
(**D1 HE dominance**, **D2 Breach-no-sink**) need a design decision before the Vertical Slice — they
are not contradictions the reviewer can resolve, but they will shape multiple systems.

### Required before architecture / re-running

1. **Consistency fixes (mechanical, low-risk):** C1 (3 classes), C2 (drop Track Damaged move-cap),
   C3 (redefine "No Overkill"), C4 (rewrite concept dynamic), C5 (Active-only in AI).
2. **Undefined-behavior rulings (write the rule down):** S1 splash write-path, S2 trophy-destroyed-mid-battle,
   S3 Phase-4 Active-only, S4 rank-up timing, S5 `holds_field` contract.
3. **Design decisions (owner: game-designer / creative-director):** D1 give HE an unconditional niche
   (restore wall-destruction, or buff its statuses); D2+D-W4 one Garage Economy rework covering Breach
   repair + the lost repair sink; S-W1 friendly-fire-splash ruling.

---
---

# Отчёт кросс-GDD ревью (перевод на русский)

**Дата:** 2026-07-03
**Проверено GDD:** 10 системных документов (+ game-concept, systems-index, реестр как базовая линия)
**Охваченные системы:** Turn Structure, Combat, Tank Classes, Terrain, Initiative, Campaign & Operations, Garage & Supply, Crew, Upgrades & Synergies, AI
**Проходы:** Консистентность (2a–2f) · Теория дизайна (3a–3g) · Прогон кросс-системных сценариев (4a–4c)
**Вердикт:** **FAIL (не пройдено)**

> Переработки «без критов / без RNG» (CD-COMBAT-NO-CRIT), пробития и HE-контроля **чисто распространены
> по системным GDD** — combat, AI, крюки crew и terrain отражают детерминизм. Проблемы концентрируются
> в трёх местах: (а) **концепт-документ и часть критериев приёмки отстали** от переработки, (б)
> **треугольник боеприпасов HE/HEAT**, возможно, схлопнулся в доминирующую стратегию, (в) недавние
> переработки открыли **зоны неопределённого поведения на границах систем** (осколки, порядок фаз,
> тайминг повышения экипажа, `holds_field`).

---

## Проблемы консистентности

### 🔴 Блокирующие

**C1 — Ссылки на «четыре класса / SPG» противоречат подтверждённому составу из 3 классов.** В
`tank-classes.md` (Критерии приёмки): *«Все **четыре класса** доступны для выбора…»* — непроходимо при
реализации с 3 классами (Лёгкий/Средний/Тяжёлый) и противоречит собственному стат-блоку файла. В
`game-concept.md` тоже осталось *«4 класса»* (Content Volume + строка Advance Wars).

**C2 — Двойной штраф Track Damaged.** `combat-system.md` §3.2 и `tank-classes.md` Правило 10a
определяют Track Damaged как временный статус **−1 AP**, *«не сокращение Max-Move»*. Но
`turn-structure.md` Фаза 2, правило 9 всё ещё гласит: *«его **лимит Max Move снижается на 1**…
Track Damaged Тяжёлый вообще не может двигаться»*. Два владельца говорят −1 AP; Turn Structure
дополнительно режет движение. Удалить пункт в Turn Structure.

**C3 — Модификатор кампании «No Overkill» нереализуем.** `campaign-operations.md` определяет его как
*«убивающий выстрел… должен быть рассчитан так, чтобы оставить ровно 0 HP»*. При нижнем пороге урона
овермэтча (baseDamage ≥ 2) и целочисленном HP «ровно 0» часто невозможно (Тяжёлый по любой цели с
HP < 5 всегда перебивает). Он также ошибочно маркирует подпороговый излишек как запрещённый.
Переопределить через реальное правило: *ни один убивающий выстрел не должен достигать порога оверкилла класса.*

**C4 — Концепт всё ещё называет крит-цепочки убийств ключевой динамикой.** `game-concept.md` (Key
Dynamics): *«боковой выстрел → гарантированный крит → выбор Fire … мгновенно-детонирующая крит-строка
должна быть заслужена»*. Крит удалён; Fire теперь статус контроля от HE в корму. Документ-видение
противоречит собственному Столпу 1 двумя разделами ниже.

**C5 — Определение «HELD» (удержание) конфликтует (Turn Structure vs. AI).** `turn-structure.md`
требует **АКТИВНЫЙ (HP>0)** танк для удержания гекса; Disabled/Destroyed не удерживают. У
`ai-system.md` (активация CONTEST/DEFEND) и бонуса `garage-supply.md` «захватить все точки: +1
снабжения» нет квалификатора «только Активный», поэтому Disabled-танк на точке может быть оценён неверно.

### ⚠️ Предупреждения

- **C-W1** Невзаимная зависимость: Terrain не указывает обратную зависимость от Combat (разрушение стен HE). *(правка на 30 секунд)*
- **C-W2** Невзаимная зависимость: `tank-classes.md` и `crew-system.md` не указывают AI как зависимого, хотя AI объявляет зависимость от обоих. *(короткая правка)*
- **C-W3** У тумана войны нет формального владельца — AI полагает, что его обеспечивает Turn Structure; Turn Structure этого не заявляет.
- **C-W4** Перечни причин смерти различаются: Roll of Honor кампании (*«Ammo Detonation»*) vs. Loss Log гаража (*«overkill / detonation / water / fire / not evacuated»*). Определить один общий enum, владелец — гараж.
- **C-W5** Мёртвые строки `track_repair_cost` / `gun_repair_cost` оставлены в таблицах гаража (намеренно, для трассируемости) — пометить NON-TESTABLE, чтобы QA не тестировал мёртвый сток.
- **C-W6** Отложенные крит-скиллы экипажа (Counter-maneuver «игнорирует один Track Damaged **крит**») не проходят против детерминированного статуса −1 AP; уже помечены «pending skills rework».

*Проверено и чисто:* дальность 6 (нет устаревшей «дальность 4»), удалённые статусы
(Stunned/Turret Locked/Gun Damaged), SPG-в-AI, все константы (лимит снабжения 15 / Iron Limit 10),
совместимость диапазонов формул (инициатива→порядок, урон→оверкилл→захват, пробитие→урон, доход снабжения→затраты).

---

## Проблемы гейм-дизайна

### 🔴 Блокирующие

**D1 — HE почти строго доминируется AP/HEAT, схлопывая «покерный» хук треугольника боеприпасов.**
После переработки HE наносит **0 прямого урона** (`combat-system.md` §3.4); его исходы — фронт→Ambush
Blocked, борт→Track Damaged (−1 AP временно), корма→Fire. AP выводит из строя/уничтожает, полезно
рикошетит и самый доступный (носимо 5 vs HE 3 vs HEAT 2). Полезность HE по разрушению стен вынесена
за пределы вертикального среза, оставляя HE **без безусловной ниши**, кроме узкого отказа темпа в лоб.
Трёхсторонний выбор боеприпаса, где один вариант редко верен, подрывает и хук, и столп «Глубина без
сложности». *(Также ⚠️: HEAT приближается к доминированию — +1 ранг гейта на каждой грани, без
рикошета, сквозное пробитие — при единственном сдерживателе в виде носимого запаса 2 на компактных картах.)*

**D2 — Breached Armor (пробитая броня) — это источник БЕЗ стока, сохраняющийся всю кампанию.**
`combat-system.md` §3.9 / `garage-supply.md`: пробитие постоянно, ремонта в рамках кампании нет
(крюк ремонта отложен). За кампанию из 14–15 боёв ветеранские танки сходятся к ArmorRank −1 по всем
граням — однонаправленная, неотменяемая деградация. Хуже: она сильнее всего бьёт по танкам с
наибольшими вложениями в экипаж, идя вразрез с заявленным первичным крю-циклом и духом столпа
Anti-Grind («нельзя фармом выйти из ошибки», перевёрнутое в «ошибку вообще нельзя исправить»).

**D3 — Бюджет внимания: ~6 одновременно активных систем принятия решений** за один ход (экономика AP,
наведение+боеприпас Combat, инициатива-через-местность, Terrain, покер стойки боекомплекта, засада) —
выше комфортного порога в 4 системы даже для mid-core/hardcore-аудитории. Наиболее острый частный
риск — **двухпутевая формула брони** в Terrain (укрытие «только геометрия» vs. «влияет на гейт»): два
визуально похожих типа укрытия ведут себя качественно по-разному, угрожая Столпу 2 (Читаемость).
*Смягчается UI-соглашением, а не вырезанием дизайна — помечаю для плейтеста + отдельного визуального кодирования.*

**D4 — Upgrades конкурируют с Crew как параллельный цикл прогрессии-идентичности.** Оба используют
необратимый/постоянный/бинарный выбор как эмоциональный рычаг; `upgrades-synergies.md` подаёт
Signatures с тем же весом «заслуженной, авторской идентичности», что и ранги экипажа, и нигде не
подчиняет себя экипажу (в отличие от гаража, чьё Summary самоидентифицируется как поддерживающий
цикл). Разблокировка Signature (пережить 5 боёв) также сталкивается с порогом Brotherhood (5
совместных боёв) — два независимых момента «получилось!» на одной вехе.

### ⚠️ Предупреждения

- **D-W1** Оснащение врагов апгрейдами Slot 2/3 в Финальных боях / на сложности Veteran — это **числовая эскалация мощи** (Composite Armor, Long Barrel сдвигают математику гейта) — тихо противоречит обещанию «эскалация через ум, а не большие числа». Либо переформулировать питч, либо ограничить вражеские апгрейды опциями, не влияющими на гейт.
- **D-W2** Захват трофеев — мягкий снежный ком (выиграл бой И получил танк), хорошо смягчён узким местом распределения экипажа — но напряжение «трофей vs. Brotherhood» эмерджентно и не задокументировано; задокументировать как намеренное.
- **D-W3** Согласованность фантазии игрока: Combat/Initiative/Terrain описывают ощущение игрока чисто как холодную геометрию; Crew (*первичный* цикл) задаёт эмоциональный регистр, который обслуживающие системы не отражают. Дешёвая правка на одно предложение в разделах фантазии Combat/Turn Structure.
- **D-W4** Дыра в стоке экономики ремонта (ремонт Track/Gun Damaged убран переработкой без критов) признана в 3 GDD, но замена не предложена — фактически ослабляет анти-гринд давление до переработки. Решать **вместе с D2** как один проход Garage Economy.

*Проверено и чисто:* нигде нет RNG попадания/окружения; сложность AI — планирование, а не числа
(кроме D-W1); модель кранов/стоков снабжения хорошо сбалансирована; нет доминирующего билда экипажа
или пути кампании Risk-vs-Safe.

---

## Проблемы кросс-системных сценариев

Пройдено сценариев (5): Цепочка Оверкилл-Детонация · Убийство→Захват→Сверка гаража · Reaction Fire vs.
тик огня в конце хода · Повышение экипажа в бою · Сверка конца боя кампании.

### 🔴 Блокеры

**S1 — У осколочного урона детонации по выжившему союзнику нет определённого пути записи HP или
области действия правила оверкилла.** Краевой случай цепочки подразумевает, что осколки повторно
запускают формулу оверкилла (4.4), но нигде не сказано, что осколки минуют Шаги 1–3 конвейера (у них
нет орудия/грани/проверки пробития) и записываются через single-writer путь (ADR-0007). Не определено,
перезапускают ли 2 осколочных урона проверку оверкилла против текущего HP.

**S2 — У Disabled (захватываемого) танка, уничтоженного соседней детонацией в бою, нет определённого
последствия для Garage/Campaign.** Стейт-машина Combat корректно переводит Disabled→Destroyed, но
математика слотов захвата, правило Safety-Net (применяется ли к вражеским трофеям?) и Loss Log нигде
не учитывают «планируемый трофей испарился из-за чужого оверкилла».

**S3 — У тика огня/авто-детонации в Фазе 4 нет объявленного исключения для танков, уже Destroyed в
Фазе 2/3.** Горящий танк, убитый Reaction Fire (Фаза 3), может быть повторно обработан огневым циклом
Фазы 4 — риск двойных осколков и двойного зачёта убийств (питающих трекинг рангов экипажа и AI).
Правка тривиальна (итерировать только Активные танки), но не записана.

**S4 — Тайминг повышения экипажа противоречив.** Рабочий пример в `crew-system.md` активирует скиллы
*после боя*; но условия Ace явно *выполнимы в бою* (*«использовал все 3 типа боеприпасов И уничтожил
танк в том же бою»*), а `campaign-operations.md` говорит, что проверка идёт только *«после того, как
разрешится Шаг 1 (Исход боя)»*. Значит, скилл, сработавший в бою (например, Tactician, переставляющий
инициативу внутри раунда), нельзя использовать до следующего боя. Документы не согласны даже насчёт
«в бою vs. следующий бой», не говоря о «внутри раунда».

**S5 — `holds_field` не определён как выход.** Это единственный булев гейт для всей детерминированной
таблицы приоритетов травм экипажа, но четыре формулы условий победы в `turn-structure.md` + цепочка
мёртвой ничьи ADR-0006 никогда не выдают канонический `holds_field`. Выживание экипажа для каждого
танка, уничтоженного в бою с мёртвой ничьёй, не определено. Также пропуск двунаправленной зависимости
(crew потребляет `holds_field`/`is_retreat`/`wreck_in_own_zone` от Turn Structure, не указывая его источником).

### ⚠️ Предупреждения

- **S-W1** Дружественная цепная детонация может мгновенно убить ваш же экипаж Veteran/Ace (S-1, без проверки контроля поля) без предупреждения — вразрез с приматом экипажа, и этого нет в разделе Risks концепта. **Рекомендую решение creative-director** о намеренном напряжении vs. смягчении (UI-предупреждение / исключить союзников из осколков).
- **S-W2** «Нельзя в засаду» от Suppression и новый «Ambush Blocked» от HE — два статуса с идентичным эффектом, но без правила стакинга/взаимодействия (у AP-компонента *есть* кап без стакинга; у компонента блокировки засады — нет).
- **S-W3** «Окно выживания» Slot 2+ в `upgrades-synergies.md` (горение ходы 1–3) старше пути бесконечного горения при пустом боекомплекте из §3.10 — устаревшая перекрёстная ссылка.
- **S-W4** Сохраняемая классовая идентичность трофея (→ его порог оверкилла) подразумевается, но нигде явно не подтверждена.

### ℹ️ Инфо

- Тайминг/очередь UI-попапов детонации при одновременных детонациях не задан (только вопрос темпа).
- Исключение «отступление + захват трофея» хорошо перекрёстно сослано в turn-structure/garage/crew — положительный паттерн.
- Блокировка боеприпаса Reaction Fire при объявлении корректно взаимодействует с переработкой HE-контроля.
- Счётчик совместных боёв Brotherhood не затронут неоднозначностью тайминга повышения.
- Расчёт рейтинга на экране победы кампании не затронут неоднозначностью тайминга повышения.

---

## GDD, помеченные к ревизии

| GDD | Причина | Тип | Приоритет |
|-----|---------|-----|-----------|
| game-concept.md | «4 класса» (C1); динамика крит-цепочки жива (C4) | Консистентность | Блокирующий |
| tank-classes.md | AC «четыре класса» (C1); взаимная зависимость AI (C-W2) | Консистентность | Блокирующий |
| turn-structure.md | Move-cap у Track Damaged (C2); исключение «только Активные» в Фазе 4 (S3); выдача `holds_field` (S5); владение туманом войны (C-W3) | Консистентность + Сценарий | Блокирующий |
| campaign-operations.md | «No Overkill» нереализуем (C3); тайминг повышения (S4); enum причины смерти (C-W4) | Консистентность + Сценарий | Блокирующий |
| ai-system.md | Квалификатор «только Активный» в CONTEST/DEFEND (C5) | Консистентность | Блокирующий |
| combat-system.md | Путь записи осколков/область оверкилла (S1); стакинг Suppression vs Ambush-Blocked (S-W2) | Сценарий | Блокирующий |
| crew-system.md | Тайминг повышения (S4); источник зависимости `holds_field` (S5); взаимная зависимость AI (C-W2) | Сценарий | Блокирующий |
| garage-supply.md | **Переработка Breach + экономики ремонта (D2/D-W4)**; краевой случай осколков/трофея у Disabled (S2); общий enum потерь (C-W4); пометить мёртвые строки NON-TESTABLE (C-W5) | Дизайн + Сценарий | Блокирующий |
| upgrades-synergies.md | **Доминирование HE / треугольник боеприпасов (D1)**; подчинить фантазию идентичности экипажу (D4); устаревшее окно горения (S-W3) | Дизайн | Блокирующий |
| terrain.md | Взаимная зависимость от Combat (C-W1); читаемость двухпутевой формулы (D3) | Консистентность + Дизайн | Предупреждение |

---

## Вердикт: **FAIL (не пройдено)**

Пять противоречий консистентности (C1–C5) и пять пробелов неопределённого поведения на границах
систем (S1–S5) — жёсткие блокеры, которые архитектура унаследует напрямую. Отдельно два блокера уровня
дизайна (**D1 доминирование HE**, **D2 Breach без стока**) требуют дизайн-решения до вертикального
среза — это не противоречия, которые ревьюер может разрешить сам, но они затронут несколько систем.

### Требуется до архитектуры / повторного прогона

1. **Правки консистентности (механические, малорисковые):** C1 (3 класса), C2 (убрать move-cap у
   Track Damaged), C3 (переопределить «No Overkill»), C4 (переписать динамику в концепте), C5
   (только Активные в AI).
2. **Решения по неопределённому поведению (записать правило):** S1 путь записи осколков, S2 трофей
   уничтожен в бою, S3 только Активные в Фазе 4, S4 тайминг повышения, S5 контракт `holds_field`.
3. **Дизайн-решения (владелец: game-designer / creative-director):** D1 дать HE безусловную нишу
   (вернуть разрушение стен или усилить статусы); D2+D-W4 единый проход Garage Economy (ремонт Breach
   + потерянный сток ремонта); S-W1 решение по дружественным осколкам.
