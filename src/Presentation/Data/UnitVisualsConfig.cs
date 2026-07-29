using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IronHex.Presentation.Data
{
    /// <summary>
    /// Root of <c>assets/data/unit-visuals.json</c> — the single data source for unit
    /// rendering (atlases, addon layout, muzzle/explosion presets). Ported from the
    /// ma3 (Vendetta) <c>cartoon_units</c> mod schema so its authored numbers
    /// (anchors, pivots, muzzle UVs) transfer verbatim.
    /// </summary>
    /// <remarks>
    /// ADR-0005: no gameplay/visual literals in code — every value here comes from the
    /// JSON. ADR-0004: parsed with System.Text.Json source generation (AOT-safe).
    /// </remarks>
    public sealed class UnitVisualsConfig
    {
        /// <summary>Base sprite scale applied to every unit body (frame px → board px).</summary>
        [JsonPropertyName("unit_sprite_scale")]
        public float UnitSpriteScale { get; set; } = 0.1f;

        /// <summary>Live body atlas per alliance (index 0 and 1).</summary>
        [JsonPropertyName("unit_atlas")]
        public UnitAtlasRecord[] Atlases { get; set; } = [];

        /// <summary>Wreck body atlas per alliance. Same grid + <see cref="AtlasMapping"/> as the live atlas.</summary>
        [JsonPropertyName("wreck_atlas")]
        public UnitAtlasRecord[] WreckAtlases { get; set; } = [];

        /// <summary>
        /// Hue rotation (in turns) applied per alliance to the saturated parts of the art.
        /// Lets a single colour-keyed atlas serve both sides; empty or all-zero means the
        /// art already ships one sheet per alliance.
        /// </summary>
        [JsonPropertyName("alliance_hue_shift")]
        public float[] AllianceHueShift { get; set; } = [];

        /// <summary>templateId → row index in the body atlas grid.</summary>
        [JsonPropertyName("atlas_mapping")]
        public Dictionary<string, int> AtlasMapping { get; set; } = new();

        /// <summary>Body shader (atlas frame selection + alliance/wreck atlas branch).</summary>
        [JsonPropertyName("material")]
        public MaterialRecord Material { get; set; } = new();

        /// <summary>Ground scorch decal drawn under a wreck.</summary>
        [JsonPropertyName("burnt_place")]
        public BurntPlaceRecord BurntPlace { get; set; }

        /// <summary>
        /// How a destroyed unit is drawn when the art ships no wreck atlas.
        /// Ignored entirely once <c>wreck_atlas</c> is present.
        /// </summary>
        [JsonPropertyName("dead_fallback")]
        public DeadFallbackRecord DeadFallback { get; set; } = new();

        /// <summary>Named muzzle-flash presets referenced by <see cref="WeaponRecord.MuzzleFlash"/>.</summary>
        [JsonPropertyName("muzzle_flashes")]
        public Dictionary<string, SpriteEffectRecord> MuzzleFlashes { get; set; } = new();

        /// <summary>Named explosion presets (<c>death_burst</c> is the on-death burst).</summary>
        [JsonPropertyName("explosions")]
        public Dictionary<string, SpriteEffectRecord> Explosions { get; set; } = new();

        /// <summary>templateId → per-unit visual record (addons, weapons, hull policy).</summary>
        [JsonPropertyName("visuals")]
        public Dictionary<string, UnitVisualRecord> Visuals { get; set; } = new();

        /// <summary>Body atlas row for <paramref name="templateId"/>, or 0 when unmapped.</summary>
        public int GetAtlasRow(string templateId) =>
            AtlasMapping.TryGetValue(templateId, out var row) ? row : 0;

        /// <summary>Visual record for <paramref name="templateId"/>, or <c>null</c> when the config ships none.</summary>
        public UnitVisualRecord GetVisual(string templateId) =>
            templateId != null && Visuals.TryGetValue(templateId, out var v) ? v : null;

        /// <summary>Hue rotation for an alliance, or 0 when the config ships none.</summary>
        /// <param name="alliance">Alliance index (0 or 1).</param>
        public float GetAllianceHueShift(int alliance) =>
            AllianceHueShift != null && alliance >= 0 && alliance < AllianceHueShift.Length
                ? AllianceHueShift[alliance]
                : 0f;

        /// <summary>Muzzle-flash preset by name, or <c>null</c>.</summary>
        public SpriteEffectRecord GetMuzzleFlash(string id) =>
            !string.IsNullOrEmpty(id) && MuzzleFlashes.TryGetValue(id, out var e) ? e : null;

        /// <summary>Explosion preset by name, or <c>null</c>.</summary>
        public SpriteEffectRecord GetExplosion(string id) =>
            !string.IsNullOrEmpty(id) && Explosions.TryGetValue(id, out var e) ? e : null;
    }

    /// <summary>One alliance's body atlas: texture, grid, and frame-index arithmetic.</summary>
    public sealed class UnitAtlasRecord
    {
        /// <summary><c>res://</c> path to the atlas texture.</summary>
        [JsonPropertyName("atlas")]
        public string Atlas { get; set; }

        /// <summary>Grid as [columns, rows]. Cell pixel size = texture size / grid.</summary>
        [JsonPropertyName("atlas_size")]
        public int[] AtlasSize { get; set; } = [16, 16];

        /// <summary>Cell index where this alliance's block starts.</summary>
        [JsonPropertyName("offset")]
        public int Offset { get; set; }

        /// <summary>Direction frames per unit (6 or 12).</summary>
        [JsonPropertyName("frame_count")]
        public int FrameCount { get; set; } = 6;

        /// <summary>Frame index that corresponds to hull angle 0 (4 for 6 frames, 8 for 12).</summary>
        [JsonPropertyName("frame_offset")]
        public int FrameOffset { get; set; } = 4;

        /// <summary>Atlas columns.</summary>
        public int Columns => AtlasSize is { Length: >= 2 } ? AtlasSize[0] : 16;

        /// <summary>Atlas rows.</summary>
        public int Rows => AtlasSize is { Length: >= 2 } ? AtlasSize[1] : 16;
    }

    /// <summary>Body material description.</summary>
    public sealed class MaterialRecord
    {
        /// <summary><c>res://</c> path to the body shader.</summary>
        [JsonPropertyName("shader")]
        public string Shader { get; set; }
    }

    /// <summary>
    /// Dead-state look for art without a wreck atlas: drain the paint and darken what is
    /// left, so a destroyed hull reads as destroyed instead of just dimmer.
    /// </summary>
    public sealed class DeadFallbackRecord
    {
        /// <summary>Greyscale blend applied to the body (0 = keep colour, 1 = fully grey).</summary>
        [JsonPropertyName("desaturate")]
        public float Desaturate { get; set; } = 0.85f;

        /// <summary>Brightness multiplier applied on top of the desaturation.</summary>
        [JsonPropertyName("brightness")]
        public float Brightness { get; set; } = 0.5f;
    }

    /// <summary>Ground scorch decal under wrecks.</summary>
    public sealed class BurntPlaceRecord
    {
        /// <summary><c>res://</c> path to the decal texture.</summary>
        [JsonPropertyName("texture")]
        public string Texture { get; set; }

        /// <summary>Uniform sprite scale in board space.</summary>
        [JsonPropertyName("scale")]
        public float Scale { get; set; } = 0.045f;
    }

    /// <summary>
    /// A one-shot horizontal-strip sprite animation (muzzle flash or explosion).
    /// Frames are read left-to-right from the atlas grid.
    /// </summary>
    public sealed class SpriteEffectRecord
    {
        /// <summary><c>res://</c> path to the strip atlas.</summary>
        [JsonPropertyName("atlas")]
        public string Atlas { get; set; }

        /// <summary>Grid as [columns, rows].</summary>
        [JsonPropertyName("atlas_size")]
        public int[] AtlasSize { get; set; } = [8, 1];

        /// <summary>Number of frames played.</summary>
        [JsonPropertyName("frame_count")]
        public int FrameCount { get; set; } = 8;

        /// <summary>Total play time in seconds; frame duration = lifetime / frame_count.</summary>
        [JsonPropertyName("lifetime")]
        public float Lifetime { get; set; } = 0.5f;

        /// <summary>Sprite scale relative to the parent's local space.</summary>
        [JsonPropertyName("scale")]
        public float Scale { get; set; } = 1f;

        /// <summary>
        /// When false the sprite is pivoted at its left edge so it grows away from the
        /// muzzle along the shot direction. Explosions use true (centered).
        /// </summary>
        [JsonPropertyName("centered")]
        public bool Centered { get; set; }

        /// <summary>Seconds between the shot and a projectile impact burst. Unused for muzzle flashes.</summary>
        [JsonPropertyName("impact_delay")]
        public float ImpactDelay { get; set; }

        /// <summary>Atlas columns.</summary>
        public int Columns => AtlasSize is { Length: >= 2 } ? AtlasSize[0] : 8;

        /// <summary>Atlas rows.</summary>
        public int Rows => AtlasSize is { Length: >= 2 } ? AtlasSize[1] : 1;
    }

    /// <summary>Per-template visual record: hull policy, weapons and addon sprites.</summary>
    public sealed class UnitVisualRecord
    {
        /// <summary>False for static-hull units (towers) — only the turret addon turns.</summary>
        [JsonPropertyName("hull_rotates")]
        public bool HullRotates { get; set; } = true;

        /// <summary>Body sprite vertical offset in frame pixels (pseudo-3D lift, e.g. aviation).</summary>
        [JsonPropertyName("y_offset")]
        public float YOffset { get; set; }

        /// <summary>Weapons mounted on the body itself. A tank's gun lives on the turret addon instead.</summary>
        [JsonPropertyName("weapons")]
        public WeaponRecord[] Weapons { get; set; } = [];

        /// <summary>Independently oriented overlay sprites (turret, rotor, dome).</summary>
        [JsonPropertyName("addons")]
        public List<AddonRecord> Addons { get; set; } = [];
    }

    /// <summary>
    /// An overlay sprite anchored to the body but with its own directional atlas —
    /// this is what makes a turret aim independently of the hull.
    /// </summary>
    public sealed class AddonRecord
    {
        /// <summary>Addon kind. Names starting with <c>turret</c> track the aim target.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; }

        /// <summary>Shader id (<c>atlas_frame</c>) or an explicit <c>res://</c> path.</summary>
        [JsonPropertyName("shader")]
        public string Shader { get; set; } = "atlas_frame";

        /// <summary><c>res://</c> path to the addon atlas.</summary>
        [JsonPropertyName("atlas")]
        public string Atlas { get; set; }

        /// <summary>Grid as [columns, rows].</summary>
        [JsonPropertyName("atlas_size")]
        public int[] AtlasSize { get; set; } = [16, 16];

        /// <summary>Direction frames in this addon's block (may differ from the body's).</summary>
        [JsonPropertyName("frame_count")]
        public int FrameCount { get; set; } = 6;

        /// <summary>Cell index where the addon's block starts.</summary>
        [JsonPropertyName("frame_offset")]
        public int FrameOffset { get; set; }

        /// <summary>Extra cell offset applied for alliance 0.</summary>
        [JsonPropertyName("faction_offset")]
        public int FactionOffset { get; set; }

        /// <summary>
        /// Authored mount point inside the addon frame, as [u, v] for all frames or
        /// FrameCount × [u, v] per frame. Compensates for art drawn off-center.
        /// </summary>
        [JsonPropertyName("frame_pivots")]
        public float[] FramePivots { get; set; } = [0.5f, 0.5f];

        /// <summary>
        /// Where the addon sits on the body, as [u, v] in body-frame UV — either one
        /// entry (static) or one per body direction frame.
        /// </summary>
        [JsonPropertyName("anchors")]
        public float[][] Anchors { get; set; } = [];

        /// <summary>True when the addon re-aims at a target instead of following the hull.</summary>
        [JsonPropertyName("updates")]
        public bool Updates { get; set; }

        /// <summary>Addon sprite scale multiplier.</summary>
        [JsonPropertyName("scale")]
        public float Scale { get; set; } = 1f;

        /// <summary>Addon sprite alpha.</summary>
        [JsonPropertyName("alpha")]
        public float Alpha { get; set; } = 1f;

        /// <summary>Animation rate for looping addons (rotor, dome). Unused by turrets.</summary>
        [JsonPropertyName("fps")]
        public float Fps { get; set; } = 30f;

        /// <summary>Weapons mounted on this addon — muzzle UVs are in the addon's frame space.</summary>
        [JsonPropertyName("weapons")]
        public WeaponRecord[] Weapons { get; set; } = [];

        /// <summary>Atlas columns.</summary>
        public int Columns => AtlasSize is { Length: >= 2 } ? AtlasSize[0] : 16;

        /// <summary>Atlas rows.</summary>
        public int Rows => AtlasSize is { Length: >= 2 } ? AtlasSize[1] : 16;

        /// <summary>True when this addon aims independently (type prefix <c>turret</c>).</summary>
        public bool IsTurret => Type != null && Type.StartsWith("turret", System.StringComparison.Ordinal);
    }

    /// <summary>One weapon's firing visuals.</summary>
    public sealed class WeaponRecord
    {
        /// <summary>Muzzle-flash preset name. Empty means this slot does not fire.</summary>
        [JsonPropertyName("muzzle_flash")]
        public string MuzzleFlash { get; set; } = "";

        /// <summary>Impact explosion preset name.</summary>
        [JsonPropertyName("effect")]
        public string Effect { get; set; } = "default";

        /// <summary>Muzzle bursts per shot (2 = the tank's double-tap).</summary>
        [JsonPropertyName("flash_count")]
        public int FlashCount { get; set; } = 1;

        /// <summary>Seconds between consecutive bursts when <see cref="FlashCount"/> &gt; 1.</summary>
        [JsonPropertyName("flash_salvo_delay")]
        public float FlashSalvoDelay { get; set; } = 0.05f;

        /// <summary>
        /// [muzzleIndex][directionFrame] → [u, v] (optionally [u, v, scale]) — the gun
        /// tip inside the owning frame. The shot direction is computed at runtime from
        /// the actual target, not stored here.
        /// </summary>
        [JsonPropertyName("muzzles")]
        public float[][][] Muzzles { get; set; }

        /// <summary>True when this record has both a flash preset and muzzle anchors.</summary>
        public bool Fires => !string.IsNullOrEmpty(MuzzleFlash) && Muzzles is { Length: > 0 };
    }

    /// <summary>Source-generated serializer context for <see cref="UnitVisualsConfig"/> (ADR-0004).</summary>
    [JsonSourceGenerationOptions(
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString)]
    [JsonSerializable(typeof(UnitVisualsConfig))]
    internal partial class UnitVisualsJsonContext : JsonSerializerContext
    {
    }
}
