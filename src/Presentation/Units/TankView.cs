using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using IronHex.Presentation.Data;
using IronHex.Presentation.Effects;

namespace IronHex.Presentation.Units
{
    /// <summary>
    /// Sprite-atlas unit view: a directional body ("hull") with independently aimed
    /// addon sprites ("turret"), muzzle-flash firing, and a wreck/explosion death state.
    /// Despite the name it renders any template present in the visuals config.
    /// </summary>
    /// <remarks>
    /// Ported from ma3 (Vendetta) <c>Unit</c> / <c>Unit.AddOns</c>. The design in one line:
    /// the sprite never rotates — a world angle is quantised into an atlas frame, so the
    /// hand-drawn perspective of the art stays correct. The hull picks its frame from
    /// <see cref="HullAngleDegrees"/>; a turret addon picks its own from
    /// <see cref="TurretAimAngleDegrees"/>, which is why the two turn independently.
    /// <para>
    /// ADR-0015: consumes data + explicit calls and never writes simulation state; one
    /// <see cref="ShaderMaterial"/> is shared per shader (per-unit values are instance
    /// uniforms) so the 2D batcher keeps every body in one draw call.
    /// </para>
    /// </remarks>
    public partial class TankView : Sprite2D
    {
        /// <summary>Body Z index. Turret addons sit one above, transient effects far above.</summary>
        public const int BodyZIndex = 0;

        /// <summary>Beat between the death burst and the wreck swap, so the explosion "produces" the wreck.</summary>
        private const float DeathWreckBeatSeconds = 0.15f;

        // One material per shader path, shared by every view (see class remarks).
        private static readonly Dictionary<string, ShaderMaterial> SharedMaterials = new();

        private UnitVisualsConfig _config;
        private UnitVisualRecord _visual;
        private UnitAtlasRecord _atlas;

        private int _allianceId;
        private int _frameCount = 6;
        private int _frameIndexOffset = 4;
        private int _frameZeroIndex;
        private int _lastFrame = -1;

        private float _boardScale = 1f;
        private float _hueShift;
        private float _hullAngle;
        private float? _turretAimAngle;
        private bool _isDead;
        private Sprite2D _burntDecal;

        /// <summary>Template id this view renders (e.g. <c>tank</c>).</summary>
        public string TemplateId { get; private set; }

        /// <summary>Alliance index (0 or 1) — selects the atlas branch in the body shader.</summary>
        public int AllianceId => _allianceId;

        /// <summary>True while the view shows the wreck state.</summary>
        public bool IsDead => _isDead;

        /// <summary>Degrees per body direction frame (30° for a 12-frame atlas).</summary>
        public float DegreesPerFrame => 360f / _frameCount;

        /// <summary>
        /// Hull heading in atlas-angle degrees: 0 = north, increasing clockwise on screen.
        /// Equivalent to <c>screenAngle + 90</c>; use <see cref="AngleFromDirection"/> to convert.
        /// </summary>
        /// <remarks>
        /// Assigning this clears any turret aim — a hull that turns takes its turret with it,
        /// matching ma3. Call <see cref="AimTurretAtAngle"/> afterwards to re-aim.
        /// </remarks>
        public float HullAngleDegrees
        {
            get => _hullAngle;
            set
            {
                if (_visual is { HullRotates: false })
                    return;
                _hullAngle = value;
                _turretAimAngle = null;
                RecomputeDirectionalFrame();
            }
        }

        /// <summary>
        /// Turret heading in the same units as <see cref="HullAngleDegrees"/>, or the hull
        /// angle when the turret is not independently aimed.
        /// </summary>
        public float TurretAimAngleDegrees => _turretAimAngle ?? _hullAngle;

        /// <summary>True when the turret currently holds an aim of its own.</summary>
        public bool HasTurretAim => _turretAimAngle.HasValue;

        /// <summary>True when this template ships at least one turret addon.</summary>
        public bool HasTurret => TurretAddonCount > 0;

        /// <summary>Converts a screen-space direction into the atlas-angle convention.</summary>
        /// <param name="direction">Direction vector in screen space (Y down).</param>
        /// <returns>Angle in degrees where 0 = north, increasing clockwise.</returns>
        public static float AngleFromDirection(Vector2 direction) =>
            Mathf.RadToDeg(direction.Angle()) + 90f;

        /// <summary>
        /// Binds atlases, shader, addons and scale for a template. Must run before any
        /// angle / fire / death call.
        /// </summary>
        /// <param name="config">Parsed visuals config.</param>
        /// <param name="templateId">Template id present in <c>atlas_mapping</c>.</param>
        /// <param name="allianceId">0 or 1 — which alliance atlas to sample.</param>
        /// <param name="scaleMultiplier">Board zoom on top of the config's <c>unit_sprite_scale</c>.</param>
        public void Setup(UnitVisualsConfig config, string templateId, int allianceId, float scaleMultiplier = 1f)
        {
            _config = config;
            TemplateId = templateId;
            _allianceId = Mathf.Clamp(allianceId, 0, 1);
            _visual = config?.GetVisual(templateId);

            if (_config == null || _config.Atlases.Length <= _allianceId)
            {
                GD.PushError($"TankView.Setup: no atlas for alliance {_allianceId} ('{templateId}')");
                return;
            }

            _atlas = _config.Atlases[_allianceId];
            _boardScale = scaleMultiplier;
            _frameCount = Mathf.Max(1, _atlas.FrameCount);
            _frameIndexOffset = _atlas.FrameOffset;
            _frameZeroIndex = _atlas.Offset + _frameCount * _config.GetAtlasRow(templateId);

            Centered = true;
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            ZAsRelative = false;
            ZIndex = BodyZIndex;
            Scale = Vector2.One * _config.UnitSpriteScale * scaleMultiplier;

            BindBodyMaterialAndAtlases();

            Hframes = _atlas.Columns;
            Vframes = _atlas.Rows;
            Frame = 0;

            SetInstanceShaderParameter("atlas_frames", new Vector2I(_atlas.Columns, _atlas.Rows));
            // Cast to float: integer instance uniforms take a non-batched path in Godot's 2D renderer.
            SetInstanceShaderParameter("alliance_id", (float)_allianceId);
            SetInstanceShaderParameter("unit_state", 0f);
            // Colour-keyed art (one sheet, both alliances) gets its side colour here;
            // art that ships a sheet per alliance leaves this at 0.
            _hueShift = _config.GetAllianceHueShift(_allianceId);
            SetInstanceShaderParameter("hue_shift", _hueShift);
            ApplyTint(Colors.White);

            if (_visual != null && !Mathf.IsZeroApprox(_visual.YOffset))
                Offset = new Vector2(Offset.X, _visual.YOffset);

            ConfigureAddons();

            _lastFrame = -1;
            RecomputeDirectionalFrame();
        }

        /// <summary>Points the hull at a world position (clearing any turret aim).</summary>
        /// <param name="globalTarget">World position to face.</param>
        public void LookAt(Vector2 globalTarget)
        {
            var direction = globalTarget - GlobalPosition;
            if (direction.LengthSquared() > 0.0001f)
                HullAngleDegrees = AngleFromDirection(direction);
        }

        /// <summary>
        /// Rotates the hull to an angle over time along the shortest arc.
        /// </summary>
        /// <param name="targetAngleDegrees">Target hull angle.</param>
        /// <param name="duration">Seconds for the full turn.</param>
        /// <returns>The driving tween, or <c>null</c> for a static-hull template.</returns>
        public Tween RotateHullTo(float targetAngleDegrees, float duration)
        {
            if (_visual is { HullRotates: false })
                return null;

            var from = _hullAngle;
            var to = from + ShortestDelta(from, targetAngleDegrees);
            var tween = CreateTween();
            tween.TweenMethod(Callable.From<float>(value => HullAngleDegrees = value), from, to,
                Mathf.Max(0.01f, duration));
            return tween;
        }

        /// <summary>
        /// Aims every turret addon at a world angle, independently of the hull.
        /// Falls back to turning the hull when the template has no turret.
        /// </summary>
        /// <param name="angleDegrees">Target angle in the <see cref="HullAngleDegrees"/> convention.</param>
        public void AimTurretAtAngle(float angleDegrees)
        {
            if (!HasTurret)
            {
                HullAngleDegrees = angleDegrees;
                return;
            }
            _turretAimAngle = angleDegrees;
            UpdateAddonsForDirection(HullDirectionFrame());
        }

        /// <summary>Aims the turret at a world position.</summary>
        /// <param name="globalTarget">World position to aim at.</param>
        public void AimTurretAt(Vector2 globalTarget)
        {
            var direction = globalTarget - GlobalPosition;
            if (direction.LengthSquared() > 0.0001f)
                AimTurretAtAngle(AngleFromDirection(direction));
        }

        /// <summary>
        /// Rotates the turret aim over time along the shortest arc. The turret art is
        /// quantised to its own frame count, so the turn reads as discrete steps.
        /// </summary>
        /// <param name="targetAngleDegrees">Target aim angle.</param>
        /// <param name="duration">Seconds for the full turn.</param>
        /// <returns>The driving tween, or <c>null</c> when the template has no turret.</returns>
        public Tween RotateTurretTo(float targetAngleDegrees, float duration)
        {
            if (!HasTurret)
                return null;

            var from = TurretAimAngleDegrees;
            var to = from + ShortestDelta(from, targetAngleDegrees);
            var tween = CreateTween();
            tween.TweenMethod(Callable.From<float>(AimTurretAtAngle), from, to, Mathf.Max(0.01f, duration));
            return tween;
        }

        /// <summary>Drops the independent turret aim so the turret follows the hull again.</summary>
        public void ResetTurretAimToHull()
        {
            if (!_turretAimAngle.HasValue)
                return;
            _turretAimAngle = null;
            UpdateAddonsForDirection(HullDirectionFrame());
        }

        /// <summary>
        /// Plays the firing visuals for a weapon: one muzzle flash per authored muzzle,
        /// repeated <c>flash_count</c> times with <c>flash_salvo_delay</c> between bursts.
        /// Muzzle anchors are read from the frame of whichever part owns the gun, so a
        /// turret shot leaves the barrel even when the hull faces elsewhere.
        /// </summary>
        /// <param name="targetGlobalPos">World position the shot points at.</param>
        /// <param name="weaponId">Weapon slot index.</param>
        public void Fire(Vector2 targetGlobalPos, int weaponId = 0)
        {
            if (_config == null || _visual == null || _isDead)
                return;

            var weapon = ResolveFiringWeapon(weaponId, out var addonIndex);
            if (weapon == null)
                return;

            var flashCount = Mathf.Max(1, weapon.FlashCount);
            SpawnMuzzleBurst(weapon, addonIndex, targetGlobalPos);

            if (flashCount <= 1)
                return;

            var tween = CreateTween();
            for (var i = 1; i < flashCount; i++)
            {
                tween.TweenInterval(weapon.FlashSalvoDelay);
                tween.TweenCallback(Callable.From(() =>
                {
                    if (IsInstanceValid(this) && !_isDead)
                        SpawnMuzzleBurst(weapon, addonIndex, targetGlobalPos);
                }));
            }
        }

        /// <summary>
        /// Death choreography: burst → short beat → wreck sprite + ground scorch.
        /// </summary>
        /// <returns>A task that completes once the wreck is on screen.</returns>
        public async Task PlayDeath()
        {
            if (_isDead)
                return;

            SpawnExplosion("death_burst");

            if (IsInsideTree())
                await ToSignal(GetTree().CreateTimer(DeathWreckBeatSeconds), SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this))
                return;

            SetDeadVisualState(true, playBurst: false);
        }

        /// <summary>
        /// Switches between the live and wreck atlas. Idempotent.
        /// </summary>
        /// <param name="dead">True for the wreck state.</param>
        /// <param name="playBurst">Whether to spawn the death explosion (false when already played).</param>
        public void SetDeadVisualState(bool dead, bool playBurst = true)
        {
            if (_isDead == dead)
                return;

            _isDead = dead;
            var hasWreckArt = HasWreckAtlas(0) || HasWreckAtlas(1);
            SetInstanceShaderParameter("unit_state", dead && hasWreckArt ? 2f : 0f);

            // With wreck art the atlas swap carries the dead read and only a mild grey is
            // wanted. Without it, the body has to be drained and darkened in-shader.
            var fallback = _config?.DeadFallback ?? new DeadFallbackRecord();
            var useFallback = dead && !hasWreckArt;
            SetInstanceShaderParameter("desaturate", useFallback ? fallback.Desaturate : 0f);
            if (useFallback)
            {
                var b = fallback.Brightness;
                ApplyTint(new Color(b, b, b));
            }
            else
            {
                ApplyTint(dead ? Colors.Gray : Colors.White);
            }

            if (dead)
            {
                ShowBurntDecal();
                if (playBurst)
                    SpawnExplosion("death_burst");
            }
            else
            {
                HideBurntDecal();
            }

            SetAddonsVisible(!dead);
        }

        /// <summary>Spawns a configured explosion preset centred on this unit.</summary>
        /// <param name="explosionId">Preset name from the config's <c>explosions</c> table.</param>
        /// <returns>The spawned effect, or <c>null</c> when the preset is absent.</returns>
        public StripEffect SpawnExplosion(string explosionId)
        {
            var effect = _config?.GetExplosion(explosionId);
            return effect == null ? null : StripEffect.SpawnAtGlobal(this, GlobalPosition, effect);
        }

        /// <summary>Body frame pixel size (one atlas cell), used for anchor / muzzle UV math.</summary>
        public Vector2 FramePixelSize()
        {
            if (Texture == null)
                return new Vector2(256f, 256f);
            var size = Texture.GetSize();
            return new Vector2(size.X / Mathf.Max(1, Hframes), size.Y / Mathf.Max(1, Vframes));
        }

        /// <summary>
        /// Current body direction frame (0…frame_count-1) for the hull angle.
        /// </summary>
        /// <remarks>Same quantisation as ma3: <c>round(-angle / degreesPerFrame + frameOffset)</c>.</remarks>
        public int HullDirectionFrame()
        {
            var raw = Mathf.RoundToInt(-_hullAngle / DegreesPerFrame + _frameIndexOffset);
            return (raw % _frameCount + _frameCount) % _frameCount;
        }

        private void RecomputeDirectionalFrame()
        {
            var localFrame = HullDirectionFrame();
            UpdateAddonsForDirection(localFrame);

            var frame = _frameZeroIndex + localFrame;
            if (frame == _lastFrame)
                return;
            _lastFrame = frame;
            SetInstanceShaderParameter("frame_index", frame);
        }

        private void ApplyTint(Color tint)
        {
            var current = GetInstanceShaderParameter("custom_modulate");
            var alpha = current.VariantType == Variant.Type.Color ? ((Color)current).A : 1f;
            SetInstanceShaderParameter("custom_modulate", new Color(tint.R, tint.G, tint.B, alpha));
            ApplyAddonTint(tint);
        }

        private void BindBodyMaterialAndAtlases()
        {
            var shaderPath = _config.Material?.Shader;
            if (string.IsNullOrEmpty(shaderPath))
            {
                GD.PushError("TankView: config has no material.shader");
                return;
            }

            // Alliance 0's atlas is always the node Texture so every body shares one
            // TEXTURE binding; the shader picks TEXTURE vs atlas_alt per instance.
            var primary = GD.Load<Texture2D>(_config.Atlases[0].Atlas);
            SetTexture(primary);
            SetMaterial(GetOrCreateSharedMaterial(shaderPath));

            if (Material is not ShaderMaterial material)
                return;

            var altPath = _config.Atlases.Length > 1 ? _config.Atlases[1].Atlas : _config.Atlases[0].Atlas;
            var alt = altPath == _config.Atlases[0].Atlas ? primary : GD.Load<Texture2D>(altPath);
            material.SetShaderParameter("atlas_alt", alt);

            // Wreck atlases are optional; fall back to the live art so the dead branch
            // still samples something valid.
            var wreckPrimary = HasWreckAtlas(0) ? GD.Load<Texture2D>(_config.WreckAtlases[0].Atlas) : primary;
            var wreckAlt = HasWreckAtlas(1) ? GD.Load<Texture2D>(_config.WreckAtlases[1].Atlas) : alt;
            material.SetShaderParameter("atlas_dead_primary", wreckPrimary);
            material.SetShaderParameter("atlas_dead_alt", wreckAlt);
        }

        private bool HasWreckAtlas(int alliance) =>
            _config?.WreckAtlases != null
            && alliance >= 0
            && alliance < _config.WreckAtlases.Length
            && !string.IsNullOrWhiteSpace(_config.WreckAtlases[alliance].Atlas);

        private void ShowBurntDecal()
        {
            var decal = _config?.BurntPlace;
            if (decal == null || string.IsNullOrEmpty(decal.Texture))
                return;
            if (_burntDecal != null && IsInstanceValid(_burntDecal))
                return;

            var texture = GD.Load<Texture2D>(decal.Texture);
            if (texture == null)
                return;

            // Parented to the board, not to this sprite: the scorch belongs to the ground
            // plane and must not inherit the body's scale or vertical offset.
            var parent = GetParent<Node2D>();
            if (parent == null)
                return;

            _burntDecal = new Sprite2D
            {
                Name = $"Burnt_{Name}",
                Texture = texture,
                // Config scale is authored in board space, so it takes the board zoom
                // (not the body's frame-pixel scale).
                Scale = Vector2.One * decal.Scale * _boardScale,
                Position = Position,
                TextureFilter = TextureFilterEnum.LinearWithMipmaps,
                ZAsRelative = false,
                ZIndex = BodyZIndex - 1,
            };
            parent.AddChild(_burntDecal);
        }

        private void HideBurntDecal()
        {
            if (_burntDecal != null && IsInstanceValid(_burntDecal))
                _burntDecal.QueueFree();
            _burntDecal = null;
        }

        private WeaponRecord ResolveFiringWeapon(int weaponId, out int addonIndex)
        {
            addonIndex = -1;
            if (_visual == null)
                return null;

            if (weaponId >= 0 && weaponId < _visual.Weapons.Length && _visual.Weapons[weaponId].Fires)
                return _visual.Weapons[weaponId];

            for (var i = 0; i < _visual.Addons.Count; i++)
            {
                var weapons = _visual.Addons[i].Weapons;
                if (weapons == null || weaponId < 0 || weaponId >= weapons.Length || !weapons[weaponId].Fires)
                    continue;
                addonIndex = i;
                return weapons[weaponId];
            }
            return null;
        }

        private void SpawnMuzzleBurst(WeaponRecord weapon, int addonIndex, Vector2 targetGlobalPos)
        {
            var effect = _config.GetMuzzleFlash(weapon.MuzzleFlash);
            if (effect == null)
            {
                GD.PushError($"TankView.Fire: unknown muzzle_flash '{weapon.MuzzleFlash}' on '{TemplateId}'");
                return;
            }

            // Muzzle UVs are authored against the frame of the part that carries the gun.
            var frame = addonIndex >= 0 ? AddonDirectionFrame(addonIndex) : HullDirectionFrame();
            var framePx = FramePixelSize();

            foreach (var perDirection in weapon.Muzzles)
            {
                if (perDirection == null || perDirection.Length == 0)
                    continue;
                var muzzle = perDirection[Mathf.Clamp(frame, 0, perDirection.Length - 1)];
                if (muzzle.Length < 2)
                    continue;

                var localPos = new Vector2((muzzle[0] - 0.5f) * framePx.X, (muzzle[1] - 0.5f) * framePx.Y);
                var muzzleScale = muzzle.Length >= 3 ? muzzle[2] : 1f;
                StripEffect.SpawnDirectional(this, localPos, targetGlobalPos, effect, muzzleScale);
            }
        }

        private static ShaderMaterial GetOrCreateSharedMaterial(string shaderPath)
        {
            if (SharedMaterials.TryGetValue(shaderPath, out var existing) && GodotObject.IsInstanceValid(existing))
                return existing;

            var material = new ShaderMaterial { Shader = GD.Load<Shader>(shaderPath) };
            SharedMaterials[shaderPath] = material;
            return material;
        }

        /// <summary>Signed shortest rotation from <paramref name="from"/> to <paramref name="to"/> in (-180, 180].</summary>
        private static float ShortestDelta(float from, float to)
        {
            var delta = Mathf.PosMod(to - from, 360f);
            return delta > 180f ? delta - 360f : delta;
        }
    }
}
