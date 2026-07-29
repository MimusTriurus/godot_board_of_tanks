using System.Collections.Generic;
using Godot;
using IronHex.Presentation.Data;

namespace IronHex.Presentation.Units
{
    /// <summary>
    /// Addon (turret / rotor / dome) half of <see cref="TankView"/>.
    /// </summary>
    /// <remarks>
    /// Ported from ma3 <c>Unit.AddOns</c>. An addon is a child <see cref="Sprite2D"/> whose
    /// quad spans its whole atlas; a shader remaps UV to the chosen cell, so the cell is
    /// picked per instance with <c>frame_index</c> instead of by moving the node. Because
    /// the addon computes that index from the turret aim while the body computes its own
    /// from the hull heading, the two are decoupled by construction.
    /// </remarks>
    public partial class TankView
    {
        /// <summary>Addon Z index relative to the body — turrets draw over the hull.</summary>
        private const int AddonZIndex = BodyZIndex + 1;

        private static readonly Dictionary<string, ShaderMaterial> SharedAddonMaterials = new();

        private readonly List<Sprite2D> _addonSprites = [];
        private readonly List<AddonRecord> _addonRecords = [];
        private readonly List<int> _turretAddonIndices = [];

        /// <summary>Number of independently aiming turret addons on this template.</summary>
        public int TurretAddonCount => _turretAddonIndices.Count;

        private void ConfigureAddons()
        {
            foreach (var sprite in _addonSprites)
            {
                if (IsInstanceValid(sprite))
                    sprite.QueueFree();
            }
            _addonSprites.Clear();
            _addonRecords.Clear();
            _turretAddonIndices.Clear();

            if (_visual == null)
                return;

            foreach (var addon in _visual.Addons)
            {
                var atlas = GD.Load<Texture2D>(addon.Atlas);
                if (atlas == null)
                {
                    GD.PushWarning($"TankView: addon atlas missing for '{addon.Type}' on '{TemplateId}': {addon.Atlas}");
                    continue;
                }

                var anchorCount = addon.Anchors?.Length ?? 0;
                if (anchorCount != 1 && anchorCount != _frameCount)
                {
                    GD.PushWarning($"TankView: addon '{addon.Type}' on '{TemplateId}' has {anchorCount} anchors — " +
                                   $"expected 1 (static) or {_frameCount} (per body direction).");
                    continue;
                }

                var pivotFloats = addon.FramePivots?.Length ?? 0;
                if (pivotFloats != 2 && pivotFloats != addon.FrameCount * 2)
                {
                    GD.PushWarning($"TankView: addon '{addon.Type}' on '{TemplateId}' has {pivotFloats} frame_pivot " +
                                   $"floats — expected 2 (static) or {addon.FrameCount * 2} (per frame).");
                    continue;
                }

                _addonSprites.Add(CreateAddonSprite(addon, atlas));
                _addonRecords.Add(addon);
                if (addon.IsTurret)
                    _turretAddonIndices.Add(_addonSprites.Count - 1);
            }
        }

        private Sprite2D CreateAddonSprite(AddonRecord addon, Texture2D atlas)
        {
            var sprite = new Sprite2D
            {
                Name = addon.Type ?? "addon",
                Centered = true,
                TextureFilter = TextureFilterEnum.LinearWithMipmaps,
                ZAsRelative = true,
                ZIndex = AddonZIndex,
                // The quad spans the full atlas, so shrink it by the grid to get one cell
                // at body-frame size; the parent body scale then applies on top.
                Scale = new Vector2(addon.Scale / addon.Columns, addon.Scale / addon.Rows),
            };
            AddChild(sprite);

            // Material must be assigned before SetInstanceShaderParameter — instance
            // params are keyed off the assigned material's uniform list.
            sprite.SetMaterial(GetOrCreateSharedAddonMaterial(addon.Shader));
            sprite.SetTexture(atlas);

            sprite.SetInstanceShaderParameter("frame_count", addon.FrameCount);
            // Atlas convention: alliance 1's block first, alliance 0 shifted by faction_offset.
            var factionOffset = _allianceId == 0 ? addon.FactionOffset : 0;
            sprite.SetInstanceShaderParameter("frame_offset", addon.FrameOffset + factionOffset);
            sprite.SetInstanceShaderParameter("alpha", addon.Alpha);
            sprite.SetInstanceShaderParameter("rgb_modulate", Vector3.One);
            sprite.SetInstanceShaderParameter("atlas_frames", new Vector2I(addon.Columns, addon.Rows));
            // Match the body's alliance repaint so a turret from a colour-keyed sheet
            // does not stay the base colour on top of a recoloured hull.
            sprite.SetInstanceShaderParameter("hue_shift", _hueShift);
            if (addon.Fps > 0f)
                sprite.SetInstanceShaderParameter("fps", addon.Fps);

            return sprite;
        }

        /// <summary>
        /// Re-places every addon for the current body direction and re-picks its own
        /// direction frame (turrets from the aim angle, everything else from the hull).
        /// </summary>
        /// <param name="bodyFrame">Current body direction frame.</param>
        private void UpdateAddonsForDirection(int bodyFrame)
        {
            for (var i = 0; i < _addonSprites.Count; i++)
            {
                var addon = _addonRecords[i];
                var sprite = _addonSprites[i];

                sprite.Position = ComputeAnchorOffset(addon, bodyFrame);

                var angle = _turretAimAngle.HasValue && addon.IsTurret ? _turretAimAngle.Value : _hullAngle;
                var frameIndex = ComputeAddonFrameIndex(addon.FrameCount, angle);
                sprite.SetInstanceShaderParameter("frame_index", frameIndex);

                // Per-frame pivot compensates for art whose mount point is off-centre.
                sprite.Offset = ResolveFramePivotOffset(sprite, addon, frameIndex);
            }
        }

        /// <summary>Current direction frame of addon <paramref name="addonIndex"/> (used by muzzle lookup).</summary>
        private int AddonDirectionFrame(int addonIndex)
        {
            if (addonIndex < 0 || addonIndex >= _addonRecords.Count)
                return HullDirectionFrame();

            var addon = _addonRecords[addonIndex];
            var angle = _turretAimAngle.HasValue && addon.IsTurret ? _turretAimAngle.Value : _hullAngle;
            return ComputeAddonFrameIndex(addon.FrameCount, angle);
        }

        /// <summary>
        /// Maps a world angle to an addon's atlas frame, mirroring the body quantisation but
        /// parameterised by the addon's own frame count (6-frame turret over a 12-frame hull).
        /// </summary>
        private int ComputeAddonFrameIndex(int addonFrameCount, float angleDegrees)
        {
            if (addonFrameCount <= 0)
                return 0;
            var degreesPerFrame = 360f / addonFrameCount;
            var indexOffset = addonFrameCount * _frameIndexOffset / (float)_frameCount;
            var raw = Mathf.RoundToInt(-angleDegrees / degreesPerFrame + indexOffset);
            return (raw % addonFrameCount + addonFrameCount) % addonFrameCount;
        }

        /// <summary>Addon mount point in body-local pixels for a body direction.</summary>
        private Vector2 ComputeAnchorOffset(AddonRecord addon, int bodyFrame)
        {
            var framePx = FramePixelSize();
            var anchors = addon.Anchors;
            if (anchors == null || anchors.Length == 0)
                return Vector2.Zero;

            var anchor = anchors[Mathf.Clamp(bodyFrame, 0, anchors.Length - 1)];
            if (anchor.Length < 2)
                return Vector2.Zero;

            return new Vector2((anchor[0] - 0.5f) * framePx.X, (anchor[1] - 0.5f) * framePx.Y);
        }

        /// <summary>
        /// Texture-local offset that brings the addon frame's authored pivot onto the anchor.
        /// </summary>
        /// <remarks>
        /// The addon quad spans the <em>whole</em> atlas (the shader does the cell remap), so
        /// the shift must be expressed in full-atlas pixels — dividing by the grid here would
        /// under-shift by 1/columns on X and 1/rows on Y.
        /// </remarks>
        private static Vector2 ResolveFramePivotOffset(Sprite2D sprite, AddonRecord addon, int frameIndex)
        {
            var pivots = addon.FramePivots;
            var perFrame = pivots.Length == addon.FrameCount * 2;
            var baseIndex = perFrame ? Mathf.Clamp(frameIndex, 0, addon.FrameCount - 1) * 2 : 0;
            var pivotX = pivots[baseIndex];
            var pivotY = pivots[baseIndex + 1];

            var atlasPx = sprite.Texture.GetSize();
            return new Vector2((0.5f - pivotX) * atlasPx.X, (0.5f - pivotY) * atlasPx.Y);
        }

        private void ApplyAddonTint(Color tint)
        {
            var rgb = new Vector3(tint.R, tint.G, tint.B);
            foreach (var sprite in _addonSprites)
                sprite.SetInstanceShaderParameter("rgb_modulate", rgb);
        }

        private void SetAddonsVisible(bool visible)
        {
            foreach (var sprite in _addonSprites)
                sprite.Visible = visible;
        }

        private static ShaderMaterial GetOrCreateSharedAddonMaterial(string shaderId)
        {
            var path = ResolveAddonShaderPath(shaderId);
            if (SharedAddonMaterials.TryGetValue(path, out var existing) && IsInstanceValid(existing))
                return existing;

            var material = new ShaderMaterial { Shader = GD.Load<Shader>(path) };
            SharedAddonMaterials[path] = material;
            return material;
        }

        private static string ResolveAddonShaderPath(string shaderId) =>
            string.IsNullOrEmpty(shaderId) || shaderId.StartsWith("res://", System.StringComparison.Ordinal)
                ? shaderId
                : shaderId switch
                {
                    "atlas_frame" => "res://assets/shaders/sprite_atlas_frame.gdshader",
                    _ => "res://assets/shaders/sprite_atlas_frame.gdshader",
                };
    }
}
