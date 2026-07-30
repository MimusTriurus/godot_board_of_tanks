// VERTICAL SLICE - NOT FOR PRODUCTION
// Map/scenario content schema — the terrain vocabulary.
// Date: 2026-07-30
//
// These enums are the CANONICAL palette from design/gdd/terrain.md (reconciled 2026-07-12), not the
// subset the VS simulation currently computes. That gap is deliberate: authored map files should
// outlive the prototype sim, so a map may legally carry a Trench or a Minefield long before
// TerrainBoard knows what to do with one. ScenarioBuilder is the single place that decides what a
// given type collapses to today, and it reports every unsimulated cell rather than dropping it
// silently.

namespace IronHex.VS.Core.Content
{
    /// <summary>
    /// Permanent ground layer (terrain.md §Foundation). Set at map creation; only the flood state
    /// machine may alter it at runtime, and only on flood-enabled maps.
    ///
    /// Canon MP cost to ENTER, by class (Light / Medium / Heavy):
    ///   Solid 1/1/1 · Road 1/1/1 (+1 extra MP granted to a Light) · Sand 1/2/2 ·
    ///   ShallowWater 1/2/2 · Hill 1/2/2 · DeepWater impassable to all.
    /// The 2-MP entries are reachable by a 1-MP Heavy only through the difficult-entry guarantee
    /// (turn-structure.md rule 6).
    /// </summary>
    public enum FoundationType
    {
        /// <summary>Baseline ground. 1 MP for every class. Non-flammable.</summary>
        Solid = 0,

        /// <summary>Prepared surface. 1 MP for every class, and a Light gains +1 extra MP. Firebreak.</summary>
        Road = 1,

        /// <summary>Sand / wasteland. Off-road drag: 1 MP for a Light, 2 for Medium/Heavy. Firebreak.</summary>
        Sand = 2,

        /// <summary>Shallow water. Passable to all (1/2/2). Extinguishes fire. Flood converts it to DeepWater.</summary>
        ShallowWater = 3,

        /// <summary>Deep water. IMPASSABLE to every class; a unit whose hex converts to Deep water is destroyed.</summary>
        DeepWater = 4,

        /// <summary>High ground (1/2/2). Never floods — the flood-map refuge — and carries the elevation
        /// line-of-fire rules.</summary>
        Hill = 5,
    }

    /// <summary>
    /// Dynamic object layer (terrain.md §Cover). Exactly one Cover state per hex at all times;
    /// <see cref="None"/> is open ground, not "absent".
    /// </summary>
    public enum CoverType
    {
        /// <summary>Open ground.</summary>
        None = 0,

        /// <summary>Forest. Difficult terrain (−1 MP for the activation, applied AFTER entry so the entry
        /// itself is always affordable). Does NOT block LOS. An HE/HEAT travel screen; kinetic rounds pass.
        /// Flammable — the fuel for the fire wavefront.</summary>
        Forest = 1,

        /// <summary>A Forest hex currently burning. Passable, FULL LOS block, applies the Fire status to a
        /// unit ending its turn on it, and re-ignites adjacent Forest each turn until it becomes Ash.</summary>
        BurningForest = 2,

        /// <summary>Trench. The only armor-granting MVP cover: +1 ArmorRank on all faces (gate only, no
        /// geometry). The occupant is hull-locked, has a 3-direction turret arc along the trench facing,
        /// may be entered only from the trench's open side, and is +1 weight vs push.
        /// DIRECTIONAL — see <see cref="CoverCell.Facing"/>.</summary>
        Trench = 3,

        /// <summary>Anti-tank ditch. Impassable by movement; a unit PUSHED into one is stuck for 2 turns.</summary>
        AntiTankDitch = 4,

        /// <summary>Minefield. Entering deterministically detonates for mine_damage (default 3), then the
        /// hex reverts to open ground.</summary>
        Minefield = 5,

        /// <summary>Smoke screen. Full LOS block, dissipates after two turns. Placed at runtime by the
        /// Light's launcher; on a map file it means "starts the battle already smoked".</summary>
        Smoke = 6,

        /// <summary>Burnt-out forest. Open ground that can never ignite again — a permanent firebreak.</summary>
        Ash = 7,

        /// <summary>DEFERRED POST-MVP (terrain.md §Deferred cover types). Intact building wall: a full LOS
        /// and shot blocker with no destruction state machine yet. Present in the schema because the VS
        /// bench scenarios need a generic LOS blocker and there is no other MVP cover that blocks LOS
        /// permanently — Smoke dissipates and BurningForest turns to Ash. Do not build MVP content that
        /// depends on destroying one.</summary>
        Building = 8,
    }

    /// <summary>
    /// One hex's Cover entry: a type plus, for directional cover, the axis it faces.
    ///
    /// Serializes to the bare type name (<c>"Forest"</c>) when there is no facing, and to an object
    /// (<c>{"type":"Trench","facing":2}</c>) when there is — see <see cref="CoverCellJsonConverter"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(CoverCellJsonConverter))]
    public readonly record struct CoverCell(CoverType Type, int? Facing = null)
    {
        /// <summary>True for cover whose orientation is load-bearing. Only <see cref="CoverType.Trench"/>
        /// today (open side + turret arc); a facing on anything else is meaningless and rejected by
        /// <see cref="MapDefinition.Validate"/>.</summary>
        public static bool IsDirectional(CoverType type) => type == CoverType.Trench;

        public override string ToString() => Facing is int f ? $"{Type}@{f}" : Type.ToString();
    }
}
