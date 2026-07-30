// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: Does axis-locked deterministic combat + AI beam search fit the design?
// Date: 2026-06-01

using System;
using System.Collections.Generic;
using IronHex.Foundation;

namespace IronHex.VS.Core
{
    /// <summary>Tank class index (Light=0, Medium=1, Heavy=2).</summary>
    public enum TankClass { Light = 0, Medium = 1, Heavy = 2 }

    /// <summary>Which team owns this unit.</summary>
    public enum Team { Player = 0, AI = 1 }

    /// <summary>Loaded shell type for a shot.
    /// AP     = the workhorse (side-hit ricochet/bank-shot, overmatch band, no pass-through).
    /// HEAT   = shaped charge: +1 pen, never ricochets (dead stop), SETS FIRE on penetration, no
    ///          pass-through (CD-COMBAT-HEAT-REWORK 2026-07-10). [Deferred: arms/weakens on forest.]
    /// HE     = the CONTROL shell — no direct HP damage; applies a deterministic status by struck face
    ///          (front→ambush block, side→track/−1 MP, rear→fire).
    /// APFSDS = fin-stabilized depleted-uranium kinetic penetrator: +1 pen, never ricochets (dead stop),
    ///          and PUNCHES CLEAN THROUGH into the ONE tank behind on the firing axis — the over-penetration
    ///          role formerly held by HEAT (CD-COMBAT-APFSDS 2026-07-10).</summary>
    public enum AmmoType { Ap = 0, Heat = 1, He = 2, Apfsds = 3 }

    /// <summary>
    /// Mutable per-battle unit state. A struct so DeepClone is a simple array copy.
    /// All fields are value types — no heap allocation per tank state.
    /// </summary>
    public struct TankState
    {
        public int     Id;           // unique per battle (0..N-1)
        public TankClass Class;
        public Team    Team;
        public HexCoord Position;
        public int     Facing;       // axis 0–5 the front is pointing
        public int     Hp;           // 0=Disabled, -1=Destroyed, >0=Active
        public int     MpRemaining;      // movement points left this activation (movement + hull rotation only)
        public int     MpSpentThisTurn;   // gates the difficult-entry guarantee (turn-structure.md rule 6)
        public bool    HasActed;          // already completed Phase 2 this round
        public int     TokenActionsTaken; // Action Tokens spent this activation (VsConfig.ActionTokensPerTurn);
                                          // Shoot | Ambush | Push | Extinguish all draw on it. RF does NOT count.
        public bool    FreeRotationUsed; // Light: first HULL rotation is free; subsequent cost 1 MP
        public bool    AmbushSet;        // committed to Reaction Fire
        public int     AmbushAxis;   // locked fire axis for ambush
        public AmmoType AmbushAmmo;  // shell locked at ambush declaration — the reaction fires THIS type (canon turn-structure.md); not the default AP
        public int     FireTurns;    // 0=not on fire; 1-3 = burning
        public bool    Suppressed;   // -1 MP next turn (floor 0), blocks ambush declaration; never touches the token
        public int     HexesMovedThisTurn; // informational only since 2026-07-30 (the MP budget IS the move cap)
        public int     BreachedPlatesMask; // armor PLATES penetrated (front/left/right/rear bits) — −1 effective armor rank (variant A); L/R split so a breach never bleeds across flanks
        public int     AmmoAp;             // remaining AP rounds
        public int     AmmoHeat;           // remaining HEAT rounds (fire-on-penetration shell — see VsConfig)
        public int     AmmoHe;             // remaining HE rounds (control shell — status by struck face)
        public int     AmmoApfsds;         // remaining APFSDS rounds (kinetic pass-through shell)
        public bool    TrackDamaged;       // HE side hit: -1 MP next round, floor 0 (mobility debuff; token untouched)
        public bool    AmbushBlocked;      // HE front hit → cannot declare reaction/ambush next turn

        // ── Derived read-only helpers ─────────────────────────────────────────
        public readonly bool IsActive    => Hp > VsConfig.HpDisabled;
        public readonly bool IsDisabled  => Hp == VsConfig.HpDisabled;
        public readonly bool IsDestroyed => Hp == VsConfig.HpDestroyed;
        public readonly bool IsAlive     => Hp >= VsConfig.HpDisabled; // Active or Disabled

        /// <summary>True if the ammo rack is empty — no rounds of ANY type remain (combat-system.md §3.10).
        /// An empty rack cannot produce an Ammo Detonation. The VS models AP + HEAT + HE + APFSDS.</summary>
        public readonly bool RackEmpty   => AmmoAp <= 0 && AmmoHeat <= 0 && AmmoHe <= 0 && AmmoApfsds <= 0;

        /// <summary>True if at least one round of the given type remains — the orchestrator gates a shot on
        /// the SELECTED type, not just any ammo.</summary>
        public readonly bool HasAmmo(AmmoType a) => a switch
        {
            AmmoType.Heat   => AmmoHeat   > 0,
            AmmoType.He     => AmmoHe     > 0,
            AmmoType.Apfsds => AmmoApfsds > 0,
            _               => AmmoAp     > 0,
        };

        public readonly int  MaxHp       => VsConfig.MaxHp[(int)Class];
        public readonly int  ArmorFront  => VsConfig.ArmorFront[(int)Class];
        public readonly int  ArmorSide   => VsConfig.ArmorSide[(int)Class];
        public readonly int  ArmorRear   => VsConfig.ArmorRear[(int)Class];
        public readonly int  Penetration => VsConfig.Penetration[(int)Class];
        public readonly int  BaseDamage  => VsConfig.Damage[(int)Class];
        public readonly int  MaxMp       => VsConfig.MaxMp[(int)Class];
        public readonly int  MaxRange    => VsConfig.MaxRange[(int)Class];
        public readonly int  GunRank     => VsConfig.GunRank[(int)Class];
        public readonly int  ArmorRank   => VsConfig.ArmorRank[(int)Class];
        /// <summary>True while this unit still holds an unspent Action Token - i.e. it can still DO something
        /// (shoot / ambush / push / douse) regardless of how much MP it has left. A unit at 0 MP with a token
        /// in hand is still lethal; nothing may treat it as finished.</summary>
        public readonly bool HasActionToken => TokenActionsTaken < VsConfig.ActionTokensPerTurn;

        public readonly int GetArmor(int face) => face switch
        {
            VsConfig.FaceFront => ArmorFront,
            VsConfig.FaceSide  => ArmorSide,
            VsConfig.FaceRear  => ArmorRear,
            _                  => ArmorSide,
        };
    }

    /// <summary>
    /// The complete mutable state of one battle. Cloneable for AI search.
    /// Follow ADR-0007: only CombatResolver writes HP/status; TurnOrchestrator drives phases.
    /// </summary>
    public sealed class BattleState
    {
        /// <summary>All units in this battle (Active and Disabled). Destroyed units remain for the log.</summary>
        public TankState[] Units { get; }

        /// <summary>Static terrain for VS (no dynamic terrain in the spike).</summary>
        public TerrainBoard Terrain { get; }

        /// <summary>Seeded RNG — the single deterministic random stream for this battle.</summary>
        public Pcg32 Rng { get; }

        /// <summary>Current round number (1-based).</summary>
        public int Round { get; set; } = 1;

        /// <summary>IGOUGO side-phase DEFAULT/suggested activation order for the current round (indices
        /// into Units[]): all living units of the first-mover side (ascending Id), then all living units
        /// of the other side (ascending Id). Replaces the former per-unit Initiative order. NOTE: Phase 2
        /// no longer walks this as a fixed cursor — TurnOrchestrator.ActiveSide()/CurrentActiveUnitId()
        /// derive the active unit from each side + HasActed, so the controller may reorder within a side
        /// (turn-structure.md Rule 3 squad orchestration). Kept for display and the AI/runner default.</summary>
        public int[] ActivationOrder { get; set; }

        /// <summary>LEGACY. Was the Phase 2 cursor into ActivationOrder; now vestigial — phase progress
        /// is driven by TankState.HasActed (see TurnOrchestrator.ActiveSide). Retained only so DeepClone
        /// stays a mechanical field copy; not read by the phase pipeline.</summary>
        public int ActiveTurnIndex { get; set; }

        /// <summary>Per-unit trail of hexes each tank MOVED INTO during the current round (indexed by
        /// unit Id). Reset each round in Phase 1; appended on every successful Move. Reaction Fire
        /// (turn-structure.md §Phase 1a) tests whether an enemy ENTERED an ambusher's fire axis by
        /// intersecting this trail with the axis — a tank that never moved has an empty trail and so
        /// never triggers (rule 9 "entered", not merely "present on the axis"). Each side only moves in
        /// its own side-phase, so a single round-start reset suffices for both Phase 1a passes. Fresh and
        /// empty after DeepClone: the AI forward-projection never resolves Reaction Fire.</summary>
        public List<HexCoord>[] MoveTrail { get; set; }

        /// <summary>Battle log for the last N actions (ring buffer for UI/debug).</summary>
        public readonly List<string> Log = new(64);

        public BattleState(TankState[] units, TerrainBoard terrain, Pcg32 rng)
        {
            Units = units ?? throw new ArgumentNullException(nameof(units));
            Terrain = terrain ?? throw new ArgumentNullException(nameof(terrain));
            Rng = rng ?? throw new ArgumentNullException(nameof(rng));
            ActivationOrder = Array.Empty<int>();
            MoveTrail = new List<HexCoord>[Units.Length];
            for (int i = 0; i < MoveTrail.Length; i++) MoveTrail[i] = new List<HexCoord>();
        }

        /// <summary>Deep clone for AI forward projection (ADR-0008: cloned sandbox).</summary>
        public BattleState DeepClone()
        {
            var clonedUnits = (TankState[])Units.Clone(); // struct array — element-wise copy
            // Terrain is static for VS; share the reference (immutable for spike)
            var clonedRng   = Rng.Clone();
            var clone = new BattleState(clonedUnits, Terrain, clonedRng)
            {
                Round            = Round,
                ActiveTurnIndex  = ActiveTurnIndex,
                ActivationOrder  = (int[])ActivationOrder.Clone(),
                // MoveTrail intentionally left at the constructor's fresh-empty state: the AI forward
                // projection never runs Reaction Fire, so a clone needs no movement history (and copying
                // the lists by reference would let a clone's moves corrupt the real trail).
            };
            return clone;
        }

        /// <summary>Count of Active (HP > 0) units on a given team.</summary>
        public int ActiveCount(Team team)
        {
            int n = 0;
            foreach (ref var u in Units.AsSpan())
                if (u.Team == team && u.IsActive) n++;
            return n;
        }
    }

    /// <summary>
    /// Minimal static terrain for the VS — movement costs and LOS blocking only.
    /// No dynamic terrain (fire/flood/smoke) in the spike.
    /// </summary>
    public sealed class TerrainBoard
    {
        private readonly HashSet<HexCoord> _validCells;
        private readonly HashSet<HexCoord> _losBlocking;  // walls/buildings block LOS
        private readonly Dictionary<HexCoord, int> _moveCost; // default 1

        public TerrainBoard(
            IEnumerable<HexCoord> validCells,
            IEnumerable<HexCoord>? losBlockingCells = null,
            Dictionary<HexCoord, int>? moveCosts = null)
        {
            _validCells  = new HashSet<HexCoord>(validCells);
            _losBlocking = losBlockingCells != null
                ? new HashSet<HexCoord>(losBlockingCells)
                : new HashSet<HexCoord>();
            _moveCost    = moveCosts ?? new Dictionary<HexCoord, int>();
        }

        public bool IsValid(HexCoord c)    => _validCells.Contains(c);
        public bool BlocksLos(HexCoord c)  => _losBlocking.Contains(c);
        public int  MoveCost(HexCoord c)   => _moveCost.TryGetValue(c, out int v) ? v : 1;

        /// <summary>True if there is an unobstructed LOS from from→to (neither intermediate hex blocks LOS).</summary>
        public bool HasLos(HexCoord from, HexCoord to)
        {
            var line = HexGrid.Line(from, to);
            // Skip endpoints
            for (int i = 1; i < line.Count - 1; i++)
                if (BlocksLos(line[i])) return false;
            return true;
        }
    }
}
