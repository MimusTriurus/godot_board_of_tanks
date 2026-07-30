// VERTICAL SLICE - NOT FOR PRODUCTION
// Map/scenario content schema — the SCENARIO half (units, rules, seed).
// Date: 2026-07-30
//
// A scenario is the disposable half: it names a map and says who is standing on it, in what condition,
// and what ends the battle. The map it points at is shared; everything here is per-battle.

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace IronHex.VS.Core.Content
{
    /// <summary>What ends the battle.</summary>
    public enum VictoryKind
    {
        /// <summary>Wipe out the other side, or the turn limit expires. The default battle.</summary>
        Annihilation = 0,

        /// <summary>The player wins by still having an Active unit after <see cref="VictoryCondition.Rounds"/>.</summary>
        SurviveRounds = 1,

        /// <summary>No win condition — the board runs forever. Bench scenarios use this together with
        /// <see cref="ScenarioDefinition.Sandbox"/>.</summary>
        None = 2,
    }

    /// <summary>The battle's end condition and its parameter.</summary>
    public sealed class VictoryCondition
    {
        [JsonPropertyName("kind")]
        public VictoryKind Kind { get; set; } = VictoryKind.Annihilation;

        /// <summary>Rounds for <see cref="VictoryKind.SurviveRounds"/>, or the draw cutoff for
        /// <see cref="VictoryKind.Annihilation"/>. Null = VsConfig.TurnLimitAnnihilation.</summary>
        [JsonPropertyName("rounds")]
        public int? Rounds { get; set; }
    }

    /// <summary>Armor plate names for <see cref="ScenarioUnit.BreachedPlates"/>. The flanks are split L/R so
    /// a breach never bleeds across to the opposite, intact side (BattleState.BreachedPlatesMask).</summary>
    public enum ArmorPlate { Front = 0, Left = 1, Right = 2, Rear = 3 }

    /// <summary>Per-type round counts. A null field means "the class's full carry" (VsConfig.AmmoCarry*);
    /// an explicit 0 means an empty rack for that type, which is how you author a tank that cannot
    /// produce an Ammo Detonation.</summary>
    public sealed class AmmoLoadout
    {
        [JsonPropertyName("ap")]     public int? Ap { get; set; }
        [JsonPropertyName("heat")]   public int? Heat { get; set; }
        [JsonPropertyName("he")]     public int? He { get; set; }
        [JsonPropertyName("apfsds")] public int? Apfsds { get; set; }
    }

    /// <summary>Starting status effects. Everything defaults to "clean".</summary>
    public sealed class UnitStatus
    {
        /// <summary>Burning turns already elapsed (0 = not on fire; auto-destroys at VsConfig.FireMaxTurns).</summary>
        [JsonPropertyName("fire")]           public int Fire { get; set; }
        /// <summary>−1 MP next turn (floor 0); blocks ambush declaration. Never touches the Action Token.</summary>
        [JsonPropertyName("suppressed")]     public bool Suppressed { get; set; }
        /// <summary>HE side hit: −1 MP next round, floor 0.</summary>
        [JsonPropertyName("track_damaged")]  public bool TrackDamaged { get; set; }
        /// <summary>HE front hit: cannot declare reaction/ambush next turn.</summary>
        [JsonPropertyName("ambush_blocked")] public bool AmbushBlocked { get; set; }
    }

    /// <summary>A pre-declared ambush, so a bench scenario can start with reaction fire already armed.</summary>
    public sealed class AmbushSetup
    {
        /// <summary>Locked fire axis, 0-5.</summary>
        [JsonPropertyName("axis")] public int Axis { get; set; }
        /// <summary>Shell locked at declaration — the reaction fires THIS type, not the default AP.</summary>
        [JsonPropertyName("ammo")] public AmmoType Ammo { get; set; } = AmmoType.Ap;
    }

    /// <summary>
    /// One tank placement.
    ///
    /// NOTE there is deliberately no <c>id</c> field: the unit's Id is its INDEX in
    /// <see cref="ScenarioDefinition.Units"/>. The sim keys units by array index (DetonateChain and the
    /// splash walk both do), and Scenarios.cs carries a hand-written warning that Id must equal the
    /// index. Making the index the only source of that number means a hand-edited file cannot break the
    /// invariant by renumbering.
    /// </summary>
    public sealed class ScenarioUnit
    {
        [JsonPropertyName("class")]
        public TankClass Class { get; set; } = TankClass.Medium;

        [JsonPropertyName("team")]
        public Team Team { get; set; } = Team.Player;

        /// <summary>Hex key <c>"q,r"</c>.</summary>
        [JsonPropertyName("at")]
        public string At { get; set; } = "0,0";

        /// <summary>HULL facing axis 0-5 — this is armor exposure, not a gun arc. The turret traverses
        /// freely, so a shot is never gated on this.</summary>
        [JsonPropertyName("facing")]
        public int Facing { get; set; }

        /// <summary>Null = full HP for the class. 0 = Disabled (capturable), −1 = Destroyed.</summary>
        [JsonPropertyName("hp")]
        public int? Hp { get; set; }

        /// <summary>Null = the class's full MP budget.</summary>
        [JsonPropertyName("mp")]
        public int? Mp { get; set; }

        [JsonPropertyName("ammo")]
        public AmmoLoadout? Ammo { get; set; }

        [JsonPropertyName("status")]
        public UnitStatus? Status { get; set; }

        [JsonPropertyName("ambush")]
        public AmbushSetup? Ambush { get; set; }

        /// <summary>Plates already penetrated — each costs −1 effective armor rank on that plate.</summary>
        [JsonPropertyName("breached_plates")]
        public List<ArmorPlate>? BreachedPlates { get; set; }

        /// <summary>Optional author note shown in the editor inspector (e.g. "firebreak — empty rack").</summary>
        [JsonPropertyName("note")]
        public string? Note { get; set; }
    }

    /// <summary>
    /// One authored battle: a map reference plus the forces and rules laid over it.
    /// </summary>
    public sealed class ScenarioDefinition
    {
        public const int CurrentSchemaVersion = 1;

        [JsonPropertyName("schema_version")]
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>Stable slug; should match the filename stem.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        /// <summary>Id of the <see cref="MapDefinition"/> this battle is fought on. Resolved against the
        /// built-in maps first, then user-authored ones.</summary>
        [JsonPropertyName("map")]
        public string Map { get; set; } = "";

        /// <summary>One line shown on load: what to do and what should happen. On a bench scenario this is
        /// the falsifiable claim; on a campaign battle it is the briefing.</summary>
        [JsonPropertyName("briefing")]
        public string Briefing { get; set; } = "";

        /// <summary>Pinned RNG seed — the battle is then fully reproducible (combat is deterministic; only
        /// AI error rolls consume RNG). Null = a fresh random seed each load.</summary>
        [JsonPropertyName("seed")]
        public ulong? Seed { get; set; }

        /// <summary>Static test bench: enemies never act, the player is not budget-limited, and the board
        /// loops forever. False = the real turn-based game.</summary>
        [JsonPropertyName("sandbox")]
        public bool Sandbox { get; set; }

        [JsonPropertyName("victory")]
        public VictoryCondition Victory { get; set; } = new();

        /// <summary>The forces. ORDER IS SIGNIFICANT — the index is the unit Id (see <see cref="ScenarioUnit"/>).</summary>
        [JsonPropertyName("units")]
        public List<ScenarioUnit> Units { get; set; } = new();

        /// <summary>
        /// Structural validation that needs no map: malformed keys, out-of-range facings, stacked units,
        /// nonsensical HP. Placement checks against the actual footprint happen in ScenarioBuilder, which
        /// is the first point where both documents are in hand.
        /// </summary>
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (SchemaVersion != CurrentSchemaVersion)
                errors.Add($"schema_version {SchemaVersion} is not supported (reader expects {CurrentSchemaVersion}).");
            if (string.IsNullOrWhiteSpace(Id))
                errors.Add("id is required.");
            if (string.IsNullOrWhiteSpace(Map))
                errors.Add("map is required (a scenario must name the map it is fought on).");
            if (Units.Count == 0)
                errors.Add("units is empty — a scenario with no tanks has nothing to resolve.");

            var occupied = new Dictionary<string, int>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                string where = $"units[{i}]";

                if (!HexKey.TryParse(u.At, out var coord))
                {
                    errors.Add($"{where}.at: '{u.At}' is not a 'q,r' hex key.");
                }
                else
                {
                    string norm = HexKey.Format(coord);
                    if (occupied.TryGetValue(norm, out int first))
                        errors.Add($"{where}.at: hex {norm} is already occupied by units[{first}] — two tanks cannot share a hex.");
                    else
                        occupied[norm] = i;
                }

                if (u.Facing < 0 || u.Facing > 5)
                    errors.Add($"{where}.facing: {u.Facing} is out of range (axes are 0-5).");

                if (u.Hp is int hp && hp < VsConfig.HpDestroyed)
                    errors.Add($"{where}.hp: {hp} is below the Destroyed sentinel ({VsConfig.HpDestroyed}).");

                if (u.Mp is int mp && mp < 0)
                    errors.Add($"{where}.mp: {mp} is negative.");

                if (u.Status is { Fire: var fire } && (fire < 0 || fire > VsConfig.FireMaxTurns))
                    errors.Add($"{where}.status.fire: {fire} is out of range (0-{VsConfig.FireMaxTurns}).");

                if (u.Ambush is { Axis: var axis } && (axis < 0 || axis > 5))
                    errors.Add($"{where}.ambush.axis: {axis} is out of range (axes are 0-5).");

                if (u.Ammo != null)
                {
                    void CheckAmmo(int? v, string field)
                    {
                        if (v is int n && n < 0) errors.Add($"{where}.ammo.{field}: {n} is negative.");
                    }
                    CheckAmmo(u.Ammo.Ap, "ap");
                    CheckAmmo(u.Ammo.Heat, "heat");
                    CheckAmmo(u.Ammo.He, "he");
                    CheckAmmo(u.Ammo.Apfsds, "apfsds");
                }
            }

            if (Victory.Kind == VictoryKind.SurviveRounds && Victory.Rounds is not int)
                errors.Add("victory.kind is 'SurviveRounds' but victory.rounds is missing.");
            if (Victory.Rounds is int rounds && rounds <= 0)
                errors.Add($"victory.rounds: {rounds} must be positive.");

            return errors;
        }
    }
}
