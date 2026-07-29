using Godot;
using IronHex.Presentation.Data;

namespace IronHex.Presentation.Effects
{
    /// <summary>
    /// One-shot sprite-strip animation (muzzle flash, explosion). Steps
    /// <see cref="Sprite2D.RegionRect"/> across the atlas with a tween, then frees itself.
    /// </summary>
    /// <remarks>
    /// Ported from ma3 <c>OneShotEffect</c> / <c>WeaponEffect</c>. Effects are pinned above
    /// every body and turret so a shot fired "downward" is not occluded by the target
    /// sprite. ADR-0015: presentation-only — nothing here writes simulation state.
    /// </remarks>
    public partial class StripEffect : Sprite2D
    {
        /// <summary>Z index for transient effects — above bodies (0…2048) and turret addons.</summary>
        public const int EffectZIndex = 4000;

        private float _frameWidth;
        private float _frameHeight;

        /// <summary>
        /// Spawns a centred effect (explosion) at a global position.
        /// </summary>
        /// <param name="parent">Node the effect is parented to; its scale applies.</param>
        /// <param name="globalPos">World position of the burst.</param>
        /// <param name="effect">Preset from the visuals config.</param>
        /// <param name="scaleMultiplier">Extra scale on top of the preset.</param>
        /// <returns>The spawned node, or <c>null</c> when the preset or atlas is missing.</returns>
        public static StripEffect SpawnAtGlobal(Node2D parent, Vector2 globalPos, SpriteEffectRecord effect,
            float scaleMultiplier = 1f)
        {
            var node = Create(parent, effect, scaleMultiplier);
            if (node == null)
                return null;

            node.GlobalPosition = globalPos;
            node.Play(effect);
            return node;
        }

        /// <summary>
        /// Spawns a directional effect (muzzle flash) at a parent-local position, rotated
        /// toward <paramref name="targetGlobalPos"/>.
        /// </summary>
        /// <param name="parent">Node the effect is parented to; its scale applies.</param>
        /// <param name="localPos">Position in the parent's local space (the gun tip).</param>
        /// <param name="targetGlobalPos">World position the flash should point at.</param>
        /// <param name="effect">Preset from the visuals config.</param>
        /// <param name="scaleMultiplier">Extra scale on top of the preset (per-muzzle scale).</param>
        /// <returns>The spawned node, or <c>null</c> when the preset or atlas is missing.</returns>
        public static StripEffect SpawnDirectional(Node2D parent, Vector2 localPos, Vector2 targetGlobalPos,
            SpriteEffectRecord effect, float scaleMultiplier = 1f)
        {
            var node = Create(parent, effect, scaleMultiplier);
            if (node == null)
                return null;

            node.Position = localPos;
            // Non-centred presets pivot at the left edge so the flash grows away from the barrel.
            node.Offset = effect.Centered ? Vector2.Zero : new Vector2(node._frameWidth / 2f, 0f);

            var toTarget = targetGlobalPos - node.GlobalPosition;
            node.Rotation = toTarget.LengthSquared() > 0.0001f ? toTarget.Angle() : 0f;

            node.Play(effect);
            return node;
        }

        private static StripEffect Create(Node2D parent, SpriteEffectRecord effect, float scaleMultiplier)
        {
            if (parent == null || effect == null || string.IsNullOrEmpty(effect.Atlas))
                return null;

            var atlas = GD.Load<Texture2D>(effect.Atlas);
            if (atlas == null)
            {
                GD.PushError($"StripEffect: atlas not found '{effect.Atlas}'");
                return null;
            }

            var frameWidth = atlas.GetWidth() / (float)Mathf.Max(1, effect.Columns);
            var frameHeight = atlas.GetHeight() / (float)Mathf.Max(1, effect.Rows);

            var node = new StripEffect
            {
                Texture = atlas,
                RegionEnabled = true,
                RegionRect = new Rect2(0f, 0f, frameWidth, frameHeight),
                Scale = Vector2.One * effect.Scale * scaleMultiplier,
                _frameWidth = frameWidth,
                _frameHeight = frameHeight,
            };
            parent.AddChild(node);
            node.ZAsRelative = false;
            node.ZIndex = EffectZIndex;
            return node;
        }

        private void Play(SpriteEffectRecord effect)
        {
            var frameCount = Mathf.Max(1, effect.FrameCount);
            var frameDuration = effect.Lifetime / frameCount;
            var columns = Mathf.Max(1, effect.Columns);

            var tween = CreateTween();
            for (var f = 0; f < frameCount; f++)
            {
                var index = f;
                tween.TweenCallback(Callable.From(() => RegionRect = new Rect2(
                    index % columns * _frameWidth,
                    index / columns * _frameHeight,
                    _frameWidth,
                    _frameHeight)));
                tween.TweenInterval(frameDuration);
            }
            tween.TweenCallback(Callable.From(QueueFree));
        }
    }
}
