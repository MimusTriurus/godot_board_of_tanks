# Отчёт кросс-GDD ревью — Iron Hex

> **Дата:** 2026-07-10
> **Проверено:** 9 системных GDD (+ game-concept, systems-index)
> **Повод:** переверка консистентности после IGOUGO-миграции (удаление системы Initiative)
> **Метод:** параллельные проходы — консистентность (Phase 2) + гейм-дизайн-холизм (Phase 3) + сценарный проход (Phase 4)

## Резюме

Сама **IGOUGO-миграция чистая**: все проверки на migration-fallout прошли (нет живых ссылок на удалённую `initiative.md`, re-homes модификаторов согласованы, каденс/тайбрейк Reaction Fire и `first_mover` единообразны во всех доках), связность player-fantasy образцовая.

Блокеры делятся на два класса: **(1)** пре-существующий долг реестра/модели брони, вскрытый тщательным ревью (НЕ следствие миграции), и **(2)** один настоящий миграционный пробел — **D1**: заявленные митигаторы alpha-strike существуют в прозе Design-History, но не стали правилами GDD.

---

## Phase 4 — Сценарный проход (ключевой мульти-системный момент)

**Сценарий: Раунд 1 при `first_mover = player_always`.**
Player Phase → игрок активирует весь сквад → **Phase 1a Reaction Fire у врага не срабатывает** (Ambush объявляется только в свою фазу, а Enemy Phase ещё не наступала) → Enemy Phase.
**Итог:** в раунде 1 alpha-strike игрока не сдержан ни одним из двух заявленных митигаторов — Reaction Fire структурно невозможен, а «дистанция развёртывания» нигде не определена. Подтверждает блокер **D1**.

---

## Проблемы консистентности

### 🔴 Блокирующие (весь этот долг пре-существующий, НЕ от миграции)

- **B1 — armor_facing_enum vs Combat §3.5.** `design/registry/entities.yaml` (`armor_facing_enum`, notes): «Front = 3 hexes ahead; Side = 2 hexes per side; Rear = 1 hex behind» противоречит `design/gdd/combat-system.md` §3.5 (Front = 1 hex; Side = 4 hexes; Rear = 1 hex). Реестр — авторитетный кросс-системный источник и содержит неверную геометрию; любой потребитель, индексирующий по грани (crew-injury, AI hit-location), наследует ошибку.
- **B2 — supply_repair_cost устарел после реворка.** `entities.yaml` (`supply_repair_cost`): `output_range:[0,26]` и `referenced_by … combat-system.md # track/gun repair costs` описывают формулу, которой больше нет (track/gun сток удалён CD-COMBAT-NO-CRIT). `garage-supply.md` даёт `(hp_missing*1)+fire_surcharge_flat`, максимум = 10.
- **B3 — breach_repair_cost не зарегистрирован.** `garage-supply.md` §16 определяет `breach_repair_cost = 2 снабжения/грань`; `combat-system.md` §3.9 ссылается на него — значение пересекает границу систем, но отсутствует в `entities.yaml` (правила реестра требуют регистрации).
- **B4 — неоднозначность модели граней.** Сосуществуют три модели: 3-значный `armor_facing_enum`, 4-гексовый сектор «Side» в combat §3.5, и 4-плитная breach-запись (CD-COMBAT-BREACH-LOCALITY). Crew-injury/AI hit-location требуют одной канонической.

### ⚠️ Предупреждения

- **W1** — `deployment_index` + `first_mover` (новые ноды порядка хода, замена удалённой инициативы) не в реестре. *(От миграции.)*
- **W2** — Crew Sniper/Killer/Ace-Brotherhood: нормативный текст всё ещё описывает D6-крит + висячие якоря §3.1/§3.7 (помечено «pending skills rework», но AC-строки и cross-refs указывают на удалённый контент).
- **W3** — Gunner Destroyer дублирует базовый HE (combat §3.4); crew-AC утверждает эффект как живой, combat §3.8 тоже — расхождение (помечено pending).
- **W5** — Off-road Master: `crew-system.md` — re-home «готов» (снимает AP-штраф движения), `terrain.md` — «pending/orphaned». Односторонне недосинхронизированная правка миграции.
- **W6/W7** — combat §3.8/cross-refs ссылаются на апгрейды `APDS` и `Hunter`, которых нет в `upgrades-synergies.md` (висячие ссылки, пре-существующие).

### ✅ Прошло (migration-fallout — чисто)

Нет живых зависимостей от `initiative.md`; `initiative_score` в реестре корректно `status: removed`; systems-index корректно помечает цикл Initiative↔Combat удалённым. Все re-homes (road→+1 Max Move, hill→line-of-fire, forest→блок HE/HEAT, suppression/disorientation→−1 AP, Fighter Brotherhood→+1 Max Move, Tactician→Overwatch Redirect) переписаны без остаточных живых утверждений старых эффектов. Каденс Reaction Fire (дважды/раунд) и тайбрейк (Light→Medium→Heavy, ascending `deployment_index`) единообразны в turn-structure/crew/ai. Контракт `holds_field`/`is_retreat`/`wreck_in_own_zone`, пороги overkill, supply cap 15 — согласованы.

---

## Проблемы гейм-дизайна

### 🔴 Блокирующие

- **D1 — alpha-strike не сдержан правилами.** `first_mover=player_always` + Reaction Fire дважды/раунд заявлены как компенсация первого хода, но: **(a)** ни один GDD не определяет «дистанцию развёртывания», на которую опирается Design-History note в `turn-structure.md`; **(b)** Reaction Fire структурно не может сработать в раунде 1. Самый решающий раунд не защищён ни одним заявленным механизмом — это подрывает основание PASS от creative-director (митигаторы, на которые он опирался, отсутствуют в правилах).
- **D2 — бюджет внимания.** Свободный порядок 3 танков в свою фазу — новая ось решений поверх 6–8 уже живых по-ходовых систем (AP, Max Move, фейсинг, боеприпас, два пути пробития террейна, статусы, Breach). UI/когнитивные леса нигде не адресованы.

### ⚠️ Предупреждения

- **3a** — нет единой таблицы совмещённого престиж-таймлайна Slot-3 (7 боёв) + Crew-Ace.
- **3e** — тюнинг сложности `ai-system.md` (сверялся 2026-06-17) старше IGOUGO; не переверен под новую асимметрию агентности. *(От миграции.)*
- **3f** — несение пиллара Readability оркестрацией сквада заявлено, но не доказано; re-homes Forest/Hill — узкие однострочные бонусы против прежнего непрерывного темпа инициативы (возможная потеря глубины террейн-решений).

### ✅ Чисто

- **3d** экономика снабжения (источники/стоки сбалансированы; только косметика).
- **3g** связность player-fantasy — образцовая дисциплина подчинения всех систем primary-loop экипажа.

---

## GDD, помеченные к ревизии

| GDD | Причина | Тип | Приоритет |
|---|---|---|---|
| turn-structure.md | D1: митигаторы alpha-strike не определены (дистанция развёртывания; дыра R1 в Reaction Fire) | Дизайн | Блок |
| combat-system.md | B4 модель граней; W6/W7 висячие APDS/Hunter | Консистентность | Блок |
| terrain.md | W5 синк Off-road Master → «resolved» | Консистентность | Предупр. |
| ai-system.md | 3e переверить сложность под IGOUGO | Дизайн | Предупр. |
| crew-system.md | W2/W3 крит/Destroyer заглушки (уже pending rework) | Консистентность | Предупр. |
| *entities.yaml* (реестр) | B1/B2/B3/W1 — нужен `/consistency-check` | Консистентность | Блок |

---

## Вердикт: **FAIL**

Блокеры есть, но из них следствием IGOUGO-миграции является **только D1** (safeguards alpha-strike были в прозе, но не стали правилами). B1–B4 — пре-существующий долг реестра/модели граней, вскрытый ревью. Механическая часть миграции консистентна.

### Нужно до повторного прогона (FAIL → PASS)

1. **D1** — добавить в `turn-structure.md` правило **дистанции развёртывания** (стартовые зоны вне дальности огня → раунд 1 = манёвр), ЛИБО пересмотреть дефолт `first_mover`; явно признать отсутствие Reaction Fire в раунде 1.
2. **B1–B4** — согласовать armor-facing в `entities.yaml`, зарегистрировать `breach_repair_cost`, поправить `supply_repair_cost`, зафиксировать каноническую модель граней (3-face gate vs 4-plate breach).
3. **D2** — абзац про UI-леса оркестрации сквада (или явно отложить с пометкой).

> Большинство блокеров — пре-существующий долг, а не регрессия миграции. Рекомендуемый следующий шаг: `/consistency-check` (перестроить реестр под B1–B4/W1), затем адресовать D1 в `turn-structure.md`, затем повторный `/review-all-gdds`.

---

## Resolution Addendum — тот же день (2026-07-10, после `/consistency-check` + re-review)

Все блокеры закрыты в этой же сессии; проведён повторный параллельный ре-верификационный проход (consistency + design-theory), подтвердивший фиксы дословным чтением файлов.

| ID | Было | Действие | Итог |
|---|---|---|---|
| **D1** | Митигаторы alpha-strike в прозе, не в правилах | turn-structure.md: подсекция «Battle Setup», `min_deployment_separation`=9 (range 6 + Light Move 3), явное «R1 без Reaction Fire by construction», tuning-knob + 2 AC | ✅ CONFIRMED CLOSED (математика 9=6+3 «airtight») |
| **B1** | Реестр `armor_facing_enum` — фабрикация геометрии | Исправлено на combat-system §3.1; source-аннотация | ✅ CONFIRMED FIXED |
| **B2** | `supply_repair_cost` `[0,26]` stale | → `[0,10]`, снята мёртвая track/gun ссылка | ✅ CONFIRMED FIXED |
| **B3** | `breach_repair_cost` не зарегистрирован | Добавлен в constants (2 supply/грань) | ✅ CONFIRMED FIXED |
| **B4** | 3-face vs 4-plate «неоднозначность» | — (ложная тревога: примирено рулингами CD-COMBAT-FACE-MODEL + CD-COMBAT-BREACH-LOCALITY в §3.5) | ✅ NOT A CONFLICT |
| **W1** | `first_mover`/`deployment_index` не в реестре | Добавлены в constants | ✅ CONFIRMED FIXED |
| **W5** | Off-road Master: crew=done, terrain=pending | terrain.md синхронизирован (3 места) | ✅ CONFIRMED FIXED |
| **D2** | Оркестрация сквада без UI-лесов | turn-structure Rule 3: cross-ref на HUD acted-маркеры + phase-баннер + inspect/threat-rays (уже добавлены в миграции), с явным playtest-AC. Механическое правило не меняется | ✅ Адресовано → advisory (валидация на плейтесте) |
| **3e** | ai-system reconciliation старше IGOUGO | Добавлен IGOUGO-штамп «no content change required» | ✅ CONFIRMED (audit-trail закрыт) |
| **3f** | Пиллар Readability — узкие re-homes vs непрерывный темп | — (ратифицированный тредофф; валидация на плейтесте) | ⚠️ Advisory (unchanged) |

**Осталось (advisory, пре-существующий tracked-долг, НЕ от миграции):**
- **W2/W3** — crew-заглушки Sniper/Counter-maneuver/Killer/Ace-Brotherhood, ссылающиеся на удалённый D6-крит (помечены «pending skills rework»).
- **APDS / Hunter** — combat-system.md ссылается на апгрейды, которых нет в upgrades-synergies.md/tank-classes.md (Formula 4.1 `pen_base` «up to 14 with APDS», §3.8/Cross-Refs «Hunter»). Нужно либо переименовать в реальные (Long Barrel), либо добавить записи в upgrades. Отдельный проход.

### Обновлённый вердикт: **CONCERNS** (был FAIL)

Блокеров не осталось. Миграция IGOUGO консистентна и полностью распространена; последний миграционный блокер (D1) закрыт, дизайн-блокер D2 сведён к advisory через уже существующие HUD-леса. Остаточные warnings (3f playtest, W2/W3 skills-rework, APDS/Hunter) — пре-существующий долг, не препятствующий переходу к архитектуре. systems-index: 5 флагнутых GDD возвращены `Needs Revision → In Review`.
