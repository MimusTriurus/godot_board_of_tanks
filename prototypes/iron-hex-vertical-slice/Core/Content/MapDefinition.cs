// VERTICAL SLICE - NOT FOR PRODUCTION
// Map/scenario content schema — the MAP half (board geometry + terrain).
// Date: 2026-07-30
//
// A map is the reusable half: geometry and terrain, no units, no victory condition, no seed. Ten
// campaign battles fought over the same ground share one map file; the ten scenario files that
// reference it hold what differs. See ScenarioDefinition for the other half.

using System.Collections.Generic;
using System.Text.Json.Serialization;
using IronHex.Foundation;

namespace IronHex.VS.Core.Content
{
    /// <summary>How the set of playable hexes is described.</summary>
    public enum MapShapeKind
    {
        /// <summary>Every hex within <see cref="MapShape.Radius"/> of the origin. The classic bench board.</summary>
        Radius = 0,

        /// <summary>An explicit list of hex keys — irregular coastlines, valleys, corridors.</summary>
        Cells = 1,
    }

    /// <summary>The playable footprint. Exactly one of <see cref="Radius"/> / <see cref="Cells"/> is
    /// meaningful, selected by <see cref="Kind"/>; the other is ignored (and dropped on save).</summary>
    public sealed class MapShape
    {
        [JsonPropertyName("kind")]
        public MapShapeKind Kind { get; set; } = MapShapeKind.Radius;

        /// <summary>Rings around the origin, inclusive. 0 = a single hex. Used when <see cref="Kind"/> is
        /// <see cref="MapShapeKind.Radius"/>.</summary>
        [JsonPropertyName("radius")]
        public int? Radius { get; set; }

        /// <summary>Explicit <c>"q,r"</c> keys. Used when <see cref="Kind"/> is <see cref="MapShapeKind.Cells"/>.</summary>
        [JsonPropertyName("cells")]
        public List<string>? Cells { get; set; }
    }

    /// <summary>A placed map feature that is not a per-hex terrain state.</summary>
    public enum MapObjectKind
    {
        /// <summary>Dam. Two direct HE hits (or one adjacent ammo detonation) burst it and start the flood
        /// front. NOT SIMULATED by the VS — see ScenarioBuilder's unsimulated report.</summary>
        Dam = 0,
    }

    /// <summary>A map feature occupying a hex, with an optional affected area.</summary>
    public sealed class MapObject
    {
        [JsonPropertyName("kind")]
        public MapObjectKind Kind { get; set; }

        /// <summary>Hex key the object sits on.</summary>
        [JsonPropertyName("at")]
        public string At { get; set; } = "0,0";

        /// <summary>Optional area the object governs — for a Dam, the low ground the flood front converts.
        /// Empty/null means "the whole board below the Hills".</summary>
        [JsonPropertyName("cells")]
        public List<string>? Cells { get; set; }
    }

    /// <summary>
    /// One authored battlefield: footprint plus the two terrain layers.
    ///
    /// Both terrain layers are SPARSE — a hex absent from the dictionary carries
    /// <see cref="DefaultFoundation"/> / <see cref="CoverType.None"/>. On a typical map the overwhelming
    /// majority of hexes are default, so the file stays short and a git diff shows exactly the hexes the
    /// author touched instead of a wall of unchanged rows.
    /// </summary>
    public sealed class MapDefinition
    {
        /// <summary>Bumped whenever a loaded file would be misread by an older reader. Readers reject a
        /// version they do not know rather than guessing.</summary>
        public const int CurrentSchemaVersion = 1;

        [JsonPropertyName("schema_version")]
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>Stable slug — this is what a scenario's <c>map</c> field references. Should match the
        /// filename stem; the loader keys its index on the id, not the path.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        /// <summary>Human-readable name for the map browser.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        /// <summary>Optional author note — what this ground is for tactically.</summary>
        [JsonPropertyName("notes")]
        public string? Notes { get; set; }

        [JsonPropertyName("shape")]
        public MapShape Shape { get; set; } = new();

        /// <summary>Foundation for every hex not listed in <see cref="Foundation"/>.</summary>
        [JsonPropertyName("default_foundation")]
        public FoundationType DefaultFoundation { get; set; } = FoundationType.Solid;

        /// <summary>Sparse Foundation overrides, keyed <c>"q,r"</c>.</summary>
        [JsonPropertyName("foundation")]
        public Dictionary<string, FoundationType> Foundation { get; set; } = new();

        /// <summary>Sparse Cover overrides, keyed <c>"q,r"</c>. Absent = <see cref="CoverType.None"/>.</summary>
        [JsonPropertyName("cover")]
        public Dictionary<string, CoverCell> Cover { get; set; } = new();

        /// <summary>Named deployment areas, keyed by team name ("Player" / "AI"). A scenario may place a
        /// unit anywhere, but the editor warns when a placement falls outside its side's zone. Empty means
        /// "no zones authored — place freely".</summary>
        [JsonPropertyName("deploy_zones")]
        public Dictionary<string, List<string>> DeployZones { get; set; } = new();

        [JsonPropertyName("objects")]
        public List<MapObject> Objects { get; set; } = new();

        /// <summary>
        /// Structural validation only — malformed keys, contradictory fields, off-board references. Says
        /// nothing about whether the VS sim can simulate the terrain that is here; that is
        /// ScenarioBuilder's job. Returns an empty list for a clean document.
        /// </summary>
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (SchemaVersion != CurrentSchemaVersion)
                errors.Add($"schema_version {SchemaVersion} is not supported (reader expects {CurrentSchemaVersion}).");
            if (string.IsNullOrWhiteSpace(Id))
                errors.Add("id is required (a scenario references a map by id).");

            var cells = TryEnumerateCells(errors);

            void CheckKey(string key, string where)
            {
                if (!HexKey.TryParse(key, out var c))
                    errors.Add($"{where}: '{key}' is not a 'q,r' hex key.");
                else if (cells != null && !cells.Contains(c))
                    errors.Add($"{where}: {key} is outside the map footprint.");
            }

            foreach (var kv in Foundation) CheckKey(kv.Key, "foundation");

            foreach (var kv in Cover)
            {
                CheckKey(kv.Key, "cover");
                var cell = kv.Value;
                if (cell.Facing is int f)
                {
                    if (!CoverCell.IsDirectional(cell.Type))
                        errors.Add($"cover {kv.Key}: {cell.Type} has no facing (only Trench is directional).");
                    else if (f < 0 || f > 5)
                        errors.Add($"cover {kv.Key}: facing {f} is out of range (axes are 0-5).");
                }
                else if (CoverCell.IsDirectional(cell.Type))
                {
                    errors.Add($"cover {kv.Key}: {cell.Type} requires a facing (0-5) — its open side and turret arc depend on it.");
                }
            }

            foreach (var kv in DeployZones)
                foreach (string key in kv.Value)
                    CheckKey(key, $"deploy_zones.{kv.Key}");

            foreach (var obj in Objects)
            {
                CheckKey(obj.At, $"objects.{obj.Kind}.at");
                if (obj.Cells != null)
                    foreach (string key in obj.Cells) CheckKey(key, $"objects.{obj.Kind}.cells");
            }

            return errors;
        }

        /// <summary>The playable hexes, or null if <see cref="Shape"/> is malformed (the reason is appended
        /// to <paramref name="errors"/> and the footprint check is then skipped rather than cascading).</summary>
        public HashSet<HexCoord>? TryEnumerateCells(List<string> errors)
        {
            switch (Shape.Kind)
            {
                case MapShapeKind.Radius:
                {
                    if (Shape.Radius is not int radius)
                    {
                        errors.Add("shape.kind is 'Radius' but shape.radius is missing.");
                        return null;
                    }
                    if (radius < 0)
                    {
                        errors.Add($"shape.radius {radius} is negative.");
                        return null;
                    }
                    var set = new HashSet<HexCoord>();
                    for (int q = -radius; q <= radius; q++)
                    {
                        int rLo = System.Math.Max(-radius, -q - radius);
                        int rHi = System.Math.Min(radius, -q + radius);
                        for (int r = rLo; r <= rHi; r++) set.Add(new HexCoord(q, r));
                    }
                    return set;
                }

                case MapShapeKind.Cells:
                {
                    if (Shape.Cells == null || Shape.Cells.Count == 0)
                    {
                        errors.Add("shape.kind is 'Cells' but shape.cells is empty.");
                        return null;
                    }
                    var set = new HashSet<HexCoord>();
                    bool ok = true;
                    foreach (string key in Shape.Cells)
                    {
                        if (HexKey.TryParse(key, out var c)) set.Add(c);
                        else { errors.Add($"shape.cells: '{key}' is not a 'q,r' hex key."); ok = false; }
                    }
                    return ok ? set : null;
                }

                default:
                    errors.Add($"shape.kind '{Shape.Kind}' is not recognised.");
                    return null;
            }
        }

        /// <summary>Foundation at a hex, resolving the sparse default.</summary>
        public FoundationType FoundationAt(HexCoord c)
            => Foundation.TryGetValue(HexKey.Format(c), out var f) ? f : DefaultFoundation;

        /// <summary>Cover at a hex, resolving the sparse default.</summary>
        public CoverCell CoverAt(HexCoord c)
            => Cover.TryGetValue(HexKey.Format(c), out var cover) ? cover : new CoverCell(CoverType.None);
    }
}
