// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: Does axis-locked deterministic combat + AI beam search fit the design?
// Date: 2026-06-01
// Replaces GameConfig for the vertical slice. In production, all values come from game-config.json.

namespace IronHex.VS.Core
{
	/// <summary>
	/// Balance constants for the VS spike. In production these come from GameConfig (ADR-0005).
	/// Named constants here — never inline magic numbers (control manifest rule).
	/// </summary>
	public static class VsConfig
	{
		// ── Tank stats [class index: 0=Light, 1=Medium, 2=Heavy] ─────────────
		// CANONICAL per design/gdd/tank-classes.md §Base Stat Block (reconciled 2026-06-05,
		// CD ruling CD-COMBAT-OVERMATCH §5). GDD is the source of truth; prototype was drifted.
		public static readonly int[] MaxHp          = { 3,   5,  8 };
		public static readonly int[] ArmorFront      = { 4,   7, 12 };
		public static readonly int[] ArmorSide       = { 2,   4,  7 };
		public static readonly int[] ArmorRear       = { 1,   2,  3 };
		public static readonly int[] Penetration     = { 4,   6,  9 };
		public static readonly int[] Damage          = { 2,   3,  5 };
		// MP replaced the AP budget on 2026-07-30 and ABSORBED the Max Move cap: these values ARE the
		// former MaxMove (3/2/1), so class reach is unchanged while the second constraint is gone.
		public static readonly int[] MaxMp           = { 3,   2,  1 };
		public static readonly int[] MaxRange        = { 6,   6,  6 }; // uniform 6 hexes (bench/feel tuning 2026-06-18)
		public static readonly int[] OverkillThresh  = { 2,   3,  4 };
		public static readonly int[] Weight          = { 1,   2,  3 };
		public static readonly string[] ClassName   = { "Light", "Medium", "Heavy" };

		// ── Categorical penetration model (CD-COMBAT-PENETRATION 2026-06-05) ─────
		// Penetration is RANK-based, not numeric pen-vs-armor. Per CD condition,
		// gun rank and armor rank are STORED INDEPENDENTLY (SPG will break single-rank).
		// For the 3-class VS they coincide with class rank Light=1/Medium=2/Heavy=3.
		public static readonly int[] GunRank    = { 1, 2, 3 };
		public static readonly int[] ArmorRank  = { 1, 2, 3 };

		// AP face-tier bonus (CD-COMBAT-PENETRATION rework 2026-06-17): margin = gunRank + FaceTierBonus[face] − armorRank.
		//   Front −1 → only a strictly-HIGHER gun rank penetrates (a same-class shot ricochets head-on).
		//   Side   0 → an equal-or-higher rank penetrates.
		//   Rear  +1 → a gun at most ONE rank below penetrates. A gun TWO ranks below (Light vs Heavy)
		//             ricochets even off the REAR — UNLESS that rear plate is already breached (−1 → gate 0).
		// Net rule: penetrate face F iff (gunRank − armorRank) ≥ {front +1, side 0, rear −1}.
		// margin < 0 → ricochet; = 0 → base dmg; = 1 → +1; ≥ 2 → +2 (cap).
		// AP only — HE/HEAT have their own resolution (HEAT bypasses this gate). Gate AND band share margin.
		public static readonly int[] FaceTierBonus = { -1, 0, 1 }; // index: Front=0, Side=1, Rear=2
		public const int OvermatchBandCap = 2;
		public static int OvermatchBonus(int margin)
			=> margin <= 0 ? 0 : (margin > OvermatchBandCap ? OvermatchBandCap : margin);

		// ── Shaped-charge & kinetic penetrators (CD-COMBAT-HEAT-REWORK + CD-COMBAT-APFSDS 2026-07-10) ──
		// Both HEAT and APFSDS resolve like AP but with +1 gun rank and NEVER ricochet (a non-penetration is
		// a dead stop). They differ in what a PENETRATION does:
		//   • HEAT (shaped charge): SETS FIRE on the penetrated tank (FireTurns), then STOPS — no
		//     pass-through. [Deferred: HEAT arms/weakens when its line crosses forest; needs a forest
		//     terrain type the VS does not model yet.]
		//   • APFSDS (fin-stabilized DU long-rod): power does NOT decay — having defeated the entry plate the
		//     exit plate is guaranteed, so the round punches clean through and strikes the ONE next tank on
		//     the firing axis at UNCHANGED power (single pass — does not chain past that tank). This is the
		//     over-penetration role formerly held by HEAT. A detonation on the pierced tank does NOT stop it
		//     (the shell exits, the rack cooks off behind it — variant 1).
		// Gate (both): gunRank + penBonus + FaceTierBonus[face] − armorRank_effective ≥ 0.
		// Damage (both): base + overmatch on the AP-margin (WITHOUT the +1 — the pen bonus lifts only the
		//   GATE, not the damage, so AP stays competitive on shots both can make), floored at HeatMinDamage.
		public const int HeatPenBonus   = 1;
		public const int ApfsdsPenBonus = 1;

		// Minimum guaranteed damage on a HEAT/APFSDS PENETRATION (a non-penetration still deals 0 — "урон
		// только если пробил"). A tuning floor: at the current base damages (2/3/5) it never binds, but it
		// caps the downside if base damage is ever lowered. Not applied on a failed gate.
		public const int HeatMinDamage = 1;

		// ── Turn economy: two independent currencies (turn-structure.md, 2026-07-30) ─────
		// MP (MaxMp above) buys hexes of movement and hull rotation, and is the ONLY movement
		// constraint — the old separate Max Move cap was merged into it (same 3/2/1 numbers).
		// The TOKEN buys the turn's single deed: Shoot | Ambush | Push | Extinguish. Neither
		// currency ever converts into the other: MP cannot buy a shot, a token cannot buy a hex.
		// NOTE the turret is deliberately NOT a separate facing here, and does not need to be: the
		// VS never gates a shot on the shooter's Facing (CombatResolver derives the axis purely from
		// shooter->target geometry) and Ambush takes an arbitrary axis argument. That already IS the
		// canon rule "turret traverse is free and unlimited"; Facing means HULL = armor exposure.
		// Hull rotation costs 1 MP per 60° step (NOT flat). This is now the turn's central trade-off:
		// moving auto-turns the hull toward travel, so squaring it back up competes directly with
		// distance. A Heavy (1 MP) can advance OR correct its facing, never both. Light's first step
		// is free. Shooting costs no MP at all — it is a token action.
		public const int RotateStepMpCost = 1;
		// One token action per activation. Renamed + generalised from MaxShotsPerTurn on 2026-07-30: it now
		// gates Shoot AND Ambush AND Push AND Extinguish, which is what kills the IGOUGO alpha-strike and
		// also makes "douse or shoot" and "shove or shoot" genuine decisions. Reaction Fire consumes no
		// FURTHER token (the token was spent at Ambush declaration). Upgrades may add only RESTRICTED bonus
		// tokens (Autoloader/Rapid Fire Shoot-only, Ram Push-only, Fortress Ambush-only); the VS has no
		// upgrade system, so the flat base is enforced here.
		public const int ActionTokensPerTurn = 1;

		// ── Terrain: Foundation entry cost (terrain.md §Foundation, reworked 2026-07-12) ────
		// MP to ENTER a hex, indexed [class][foundation] — class 0=Light 1=Medium 2=Heavy,
		// foundation in FoundationType order (Solid, Road, Sand, ShallowWater, DeepWater, Hill).
		// No class is terrain-BLOCKED except by Deep water; movement identity is the Light-scout
		// discount — the Light pays 1 on every drag foundation where Medium/Heavy pay 2. A 2-MP entry
		// exceeds the Heavy's whole 1-MP budget, so drag ground stays reachable for it only through the
		// difficult-entry guarantee (turn-structure.md rule 6).
		public const int FoundationImpassable = 99;
		public static readonly int[][] FoundationMoveCost =
		{
			//        Solid Road Sand Shallow          Deep  Hill
			new[] { 1, 1, 1, 1, FoundationImpassable, 1 }, // Light
			new[] { 1, 1, 2, 2, FoundationImpassable, 2 }, // Medium
			new[] { 1, 1, 2, 2, FoundationImpassable, 2 }, // Heavy
		};

		// UNRESOLVED — the Light's Road bonus is NOT applied. terrain.md says the Light "gets +1 extra MP
		// on Road", which read literally (a grant on every road hex entered) makes road travel free and
		// unbounded for a Light, in either the "+1 back" or the "cost 0" encoding. That cannot be the
		// intent, and guessing a cap here would bake a balance decision into the prototype. Roads
		// therefore cost 1 for every class until the GDD says what the bonus actually modifies.
		// ScenarioBuilder reports every Road hex on a loaded map so this stays visible.

		// Difficult terrain (Forest): −1 MP for the rest of the activation, applied AFTER the entry is
		// paid, so the entry itself is always affordable. Floors at 0.
		public const int DifficultTerrainMpPenalty = 1;

		// Minefield (terrain.md §Minefield Trigger Resolution): entering DETERMINISTICALLY detonates for
		// this much damage — no roll. If it overkills a non-empty rack it triggers a normal Ammo
		// Detonation (the universal overkill rule), which is why it is routed through
		// CombatResolver.ApplyCollisionDamage rather than written directly. The hex then reverts to open
		// ground (no crater — cold rubble is deferred post-MVP).
		public const int MineDamage = 3;

		// ── Armor face indices (penetration GATE — 3-way fire sector) ──────────
		public const int FaceFront = 0;
		public const int FaceSide  = 1;
		public const int FaceRear  = 2;

		// ── Armor plate indices (damage STATE — flanks split L/R so a breach
		//    does not bleed across to the opposite, intact flank) ──────────────
		public const int PlateFront = 0;
		public const int PlateLeft  = 1;
		public const int PlateRight = 2;
		public const int PlateRear  = 3;

		// ── HP sentinels ───────────────────────────────────────────────────────
		public const int HpDisabled  = 0;
		public const int HpDestroyed = -1;

		// ── AI configuration ──────────────────────────────────────────────────
		// Recruit (Ops 1–2): beam width 2, horizon 1, error rate 20%
		public const int AiBeamWidthRecruit   = 2;
		public const int AiHorizonRecruit     = 1;
		public const float AiErrorRateRecruit = 0.20f;

		// Veteran (max difficulty): beam width 5, horizon 3, error rate 0%
		public const int AiBeamWidthVeteran   = 5;
		public const int AiHorizonVeteran     = 3;
		public const float AiErrorRateVeteran = 0.00f;

		// Personality weights [Attack, Defense, Retreat] for Aggressor personality
		public static readonly float[] PersonalityAggressor = { 0.7f, 0.1f, 0.2f };
		// Balanced personality
		public static readonly float[] PersonalityBalanced  = { 0.5f, 0.3f, 0.2f };

		// ── Turn limits ────────────────────────────────────────────────────────
		public const int TurnLimitAnnihilation = 20;

		// ── IGOUGO side-phase order (turn-structure.md §Core Rules / Tuning Knobs `first_mover`) ──
		// Per-unit Initiative has been removed. `first_mover` selects which side's side-phase
		// resolves first each round. VS only implements the default `player_always` value
		// (Team.Player always acts first) — `attacker` / `alternating` are not modelled here.
		public const bool PlayerFirst = true;

		// No crit table (CD-COMBAT-NO-CRIT): the only special shot outcome is a deterministic Ammo
		// Detonation, fired by CombatResolver when a shot overkills a non-empty-rack target. No D6.

		// ── Status effect values ───────────────────────────────────────────────
		// -1 MP, FLOOR 0 (was -1 AP floor 1). The old floor existed to guarantee the tank could still do
		// something on its turn; the inalienable Action Token guarantees that structurally now, so a fully
		// suppressed Heavy (1 MP) is pinned in place for the round and still shoots.
		public const int SuppressionMpPenalty = 1;
		public const int FireDamagePerturn    = 1;   // HP per turn while burning
		public const int FireMaxTurns         = 3;   // auto-destroys at turn 3
		// "потушить пожар" now costs the ACTION TOKEN (was 1 AP): movement is no longer blocked, but the
		// tank cannot also fire or ambush that activation. Entering shallow water is the only douse that
		// leaves the gun free — not modelled, the VS TerrainBoard has no water.

		// Ammo Detonation splash damage to each adjacent tank (GDD combat-system.md §3.7;
		// tuning knob ammo_detonation_splash_damage = 2). Allies are NOT spared.
		public const int AmmoDetonationSplash = 2;

		// ── Push mechanics (combat-system.md §3.6) ───────────────────────────────
		// Precondition: pusher_weight − target_weight ≥ 1 (Weight[] above) — a tank can only shove a strictly
		// LIGHTER class. Out-pushing an equal/heavier tank (the former "Charge push" +1-weight action) is now
		// the Ram upgrade (Heavy Slot 2B), not a base action; the VS has no upgrade system, so it is unavailable
		// here (see upgrades-synergies.md). Push is not a SHOT (no shell, no axis/range gate) but it IS a token action.
		// Facing is UNCHANGED by a push (pure translation, both tanks). When the target is displaced the PUSHER
		// ADVANCES into the vacated hex (2026-07-12). A push inflicts NO MP debuff (Disoriented removed).
		// VS-modelled back-hex outcomes: free displace, wall/off-board pin (dmg + pusher recoil),
		// occupied-by-lighter chain push, occupied-by-equal/heavier both-pinned. Cliff/deep-water/ditch/
		// minefield/burning-hex outcomes are DEFERRED — the VS TerrainBoard models none of those types.
		// Push spends the ACTION TOKEN (was 1 AP), so push-and-fire in one activation is no longer possible.
		// The Ram upgrade's Push-only bonus token is the canon release valve; not modelled in the VS.
		public const int WallPinDamage    = 2;   // target shoved into a wall/off-board takes this (no move)
		public const int BothPinnedDamage = 2;   // target shoved into an equal/heavier tank takes this (no move)
		public const int PushRecoilDamage = 1;   // pusher's recoil HP loss when the target is wall-pinned

		// ── Ammo carry counts (combat-system.md §3.3/§3.4) ───────────────────────
		// AP is the plentiful workhorse; the specialist rounds are scarce (that dearth is the balance lever
		// for their deeper pen + special effects). HEAT lost pass-through (now fire-on-pen); APFSDS is the
		// new premium kinetic pass-through round.
		public const int AmmoCarryAp     = 5;
		public const int AmmoCarryHe     = 3;
		public const int AmmoCarryHeat   = 2;
		public const int AmmoCarryApfsds = 2;
	}
}
