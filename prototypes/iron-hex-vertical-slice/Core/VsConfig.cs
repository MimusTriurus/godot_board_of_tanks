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
		public static readonly int[] MaxAp           = { 3,   2,  2 };
		public static readonly int[] MoveApCost      = { 1,   1,  1 };
		public static readonly int[] RotateApCost    = { 0,   1,  1 }; // Light: free first rotation
		public static readonly int[] MaxRange        = { 4,   4,  4 }; // SPG-6 not in VS scope
		public static readonly int[] InitiativeBase  = { 5,   3,  1 };
		public static readonly int[] InitiativeCap   = { 10,  8,  6 }; // prototype-only; no GDD stat-block equivalent
		public static readonly int[] OverkillThresh  = { 2,   3,  4 };
		public static readonly int[] Weight          = { 1,   2,  3 };
		public static readonly string[] ClassName   = { "Light", "Medium", "Heavy" };

		// ── Categorical penetration model (CD-COMBAT-PENETRATION 2026-06-05) ─────
		// Penetration is RANK-based, not numeric pen-vs-armor. Per CD condition,
		// gun rank and armor rank are STORED INDEPENDENTLY (SPG will break single-rank).
		// For the 3-class VS they coincide with class rank Light=1/Medium=2/Heavy=3.
		public static readonly int[] GunRank    = { 1, 2, 3 };
		public static readonly int[] ArmorRank  = { 1, 2, 3 };

		// margin = gunRank + faceTier − armorRank   (faceTier: front=0, side=1, rear=2)
		//   margin < 0 → ricochet; = 0 → base dmg; = 1 → +1; ≥ 2 → +2 (cap).
		// The SAME margin is both the penetration gate AND the banded-overmatch band.
		public const int OvermatchBandCap = 2;
		public static int OvermatchBonus(int margin)
			=> margin <= 0 ? 0 : (margin > OvermatchBandCap ? OvermatchBandCap : margin);

		// Repeated-face crit (GDD combat-system.md §3.1 trigger + §4.5 modifier): striking a target's
		// already-struck armor face triggers a crit roll AND adds +1 to that roll.
		public const int RepeatedFaceCritModifier = 1;

		// ── Turn economy (AP kept; rotation is the facing-scarcity lever) ────────
		// Max Move is a HARD per-turn hex cap, SEPARATE from AP (CD blocking condition):
		// the RPS cycle relies on Heavy (move 1) being unable to keep pace with Light (move 3).
		public static readonly int[] MaxMove   = { 3, 2, 1 };
		// Hull rotation costs 1 AP per 60° step (NOT flat) → Heavy's 180° = 3 AP > its 2 AP
		// budget, so it cannot face a rear flanker in one turn. Light's first step is free.
		public const int RotateStepApCost = 1;
		public const int ShootApCost      = 1;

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

		// ── Crit table D6 (index = roll-1) ────────────────────────────────────
		public static readonly string[] CritNames =
		{
			"Track Damaged",       // 1
			"Gun Damaged",         // 2
			"Turret Locked",       // 3
			"Engine Damaged",      // 4
			"Commander Wounded",   // 5
			"Ammo Detonation",     // 6+ — instant-destroy + adjacent splash (GDD §3.7)
		};
		// Rows 1–5 deal no bonus damage in the VS (status effects not modelled in the spike).
		// Row 6 (Ammo Detonation) is NOT a damage bonus — it instant-destroys the tank and
		// splashes neighbours; handled explicitly in CombatResolver, not via this table.
		public static readonly int[] CritDamageBonus = { 0, 0, 0, 0, 0, 0 };

		// ── Status effect values ───────────────────────────────────────────────
		public const int SuppressionApPenalty = 1;   // -1 AP, floor 1
		public const int FireDamagePerturn    = 1;   // HP per turn while burning
		public const int FireMaxTurns         = 3;   // auto-destroys at turn 3

		// Ammo Detonation splash damage to each adjacent tank (GDD combat-system.md §3.7;
		// tuning knob ammo_detonation_splash_damage = 2). Allies are NOT spared.
		public const int AmmoDetonationSplash = 2;

		// ── Ammo carry counts (combat-system.md §3.3/§3.4) ───────────────────────
		// Uniform across classes; depletion asymmetry is behavioural (Light fires more).
		// The VS models ONLY AP — HE/HEAT carried counts exist as stubs but their shot
		// resolution (Concussion / guaranteed-Fire) is out of slice scope.
		public const int AmmoCarryAp   = 5;
		public const int AmmoCarryHe   = 3; // stub — not tracked in VS
		public const int AmmoCarryHeat = 2; // stub — not tracked in VS
	}
}
