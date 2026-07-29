using System.Threading.Tasks;
using Godot;
using IronHex.Foundation;
using IronHex.Presentation.Data;
using IronHex.Presentation.Hex;
using IronHex.Presentation.Units;

namespace IronHex.Presentation.Sandbox
{
    /// <summary>
    /// Manual test harness for <see cref="TankView"/>: two tanks on a flat-top hex grid
    /// with keyboard/mouse control over hull heading, turret aim, firing and death.
    /// Not shipped content — this scene exists to verify the ported renderer.
    /// </summary>
    /// <remarks>
    /// Run directly:
    /// <c>godot --path . res://scenes/sandbox/TankSandbox.tscn</c>.
    /// <para>
    /// Screenshot evidence modes (both write PNGs to <c>user://shots/</c> and quit):
    /// <c>-- --auto-shot</c> plays idle → independent turret → shot → death → wreck;
    /// <c>-- --auto-sheet</c> renders the direction alignment sheet.
    /// </para>
    /// </remarks>
    public partial class TankSandbox : Node2D
    {
        // ── Board layout ──────────────────────────────────────────────────────────
        [Export] private float _hexSize = 92f;
        [Export] private int _boardRadius = 3;

        /// <summary>
        /// Board zoom on top of the config's <c>unit_sprite_scale</c>. Tuned so a tank
        /// reads at roughly 60% of the hex width, matching ma3's on-board proportions.
        /// </summary>
        [Export] private float _unitScaleMultiplier = 7.5f;

        // ── Timing ────────────────────────────────────────────────────────────────
        [Export] private float _hullTurnSeconds = 0.35f;
        [Export] private float _turretTurnSeconds = 0.18f;

        /// <summary>Delay from the shot to the target's death burst (covers the flash salvo).</summary>
        [Export] private float _impactSeconds = 0.55f;

        /// <summary>
        /// An art pack: one visuals config plus the template inside it. Switching packs at
        /// runtime is the quickest way to compare two sprite sets side by side.
        /// </summary>
        private readonly record struct ArtPack(string ConfigPath, string TemplateId, string Label, string ShotSuffix);

        private static readonly ArtPack[] Packs =
        [
            new("res://assets/data/unit-visuals.json", "tank", "ma3 cartoon (12-dir hull / 6-dir turret)", ""),
            new("res://assets/data/unit-visuals-heavytank.json", "heavy_tank", "HeavyTank (32-dir hull + turret)", "heavy-"),
        ];

        // ── Colours ───────────────────────────────────────────────────────────────
        private static readonly Color ColBackground = new(0.13f, 0.15f, 0.17f);
        private static readonly Color ColHexFill = new(0.20f, 0.24f, 0.27f);
        private static readonly Color ColHexEdge = new(0.31f, 0.36f, 0.40f);
        private static readonly Color ColSelected = new(1.00f, 0.84f, 0.20f, 0.95f);
        private static readonly Color ColHullRay = new(0.45f, 0.75f, 1.00f, 0.85f);
        private static readonly Color ColTurretRay = new(1.00f, 0.45f, 0.35f, 0.90f);

        private HexLayout? _layout;
        private UnitVisualsConfig? _config;
        private TankView? _player;
        private TankView? _enemy;
        private TankView? _selected;
        private Label? _hud;
        private HexCoord _playerHex;
        private HexCoord _enemyHex;
        private bool _turretFollowsMouse;
        private bool _drawBoard = true;
        private int _packIndex;

        private ArtPack Pack => Packs[_packIndex];

        /// <inheritdoc/>
        public override void _Ready()
        {
            RenderingServer.SetDefaultClearColor(ColBackground);
            // The grid is painted by this node's own canvas item; pin it below every unit
            // (Z 0), wreck decal (Z -1) and effect (Z 4000), all of which use absolute Z.
            ZAsRelative = false;
            ZIndex = -100;

            for (var i = 0; i < Packs.Length; i++)
            {
                if (HasFlag($"--pack={i}") || HasFlag($"--pack={Packs[i].TemplateId}"))
                    _packIndex = i;
            }

            _config = UnitVisualsLoader.Get(Pack.ConfigPath);
            if (_config == null)
            {
                GD.PushError($"TankSandbox: '{Pack.ConfigPath}' failed to load — nothing to render.");
                return;
            }

            _layout = new HexLayout(_hexSize, GetViewport().GetVisibleRect().Size * 0.5f);
            _playerHex = new HexCoord(-1, 1);
            _enemyHex = new HexCoord(2, -1);

            BuildHud();

            if (HasFlag("--auto-sheet"))
            {
                _ = RunDirectionSheet(_config);
                return;
            }

            SpawnBoard();

            if (HasFlag("--auto-shot"))
                _ = RunAutoShotSequence(_player!, _enemy!);
        }

        /// <inheritdoc/>
        public override void _Process(double delta)
        {
            UpdateHud();
            QueueRedraw();
        }

        /// <inheritdoc/>
        /// <remarks>ADR-0011: input is event-driven — no per-frame polling.</remarks>
        public override void _UnhandledInput(InputEvent @event)
        {
            var tank = _selected;
            if (tank == null || _layout == null)
                return;

            switch (@event)
            {
                case InputEventKey { Pressed: true, Echo: false } key:
                    HandleKey(key.Keycode, tank);
                    break;

                case InputEventMouseButton { Pressed: true } click:
                    HandleClick(click, tank, _layout);
                    break;

                case InputEventMouseMotion motion when _turretFollowsMouse:
                    tank.AimTurretAt(GetGlobalTransform() * motion.Position);
                    break;
            }
        }

        /// <inheritdoc/>
        public override void _Draw()
        {
            if (_layout == null)
                return;

            if (_drawBoard)
            {
                foreach (var hex in HexGrid.Disk(HexCoord.Zero, _boardRadius))
                {
                    var corners = _layout.Corners(hex);
                    DrawColoredPolygon(corners, ColHexFill);
                    DrawPolyline([..corners, corners[0]], ColHexEdge, 2f, true);
                }
            }

            var tank = _selected;
            if (tank == null)
                return;

            var origin = tank.Position;
            DrawArc(origin, _hexSize * 0.62f, 0f, Mathf.Tau, 48, ColSelected, 2.5f);
            DrawLine(origin, origin + Direction(tank.HullAngleDegrees) * _hexSize * 1.1f, ColHullRay, 3f);
            DrawLine(origin, origin + Direction(tank.TurretAimAngleDegrees) * _hexSize * 1.9f, ColTurretRay, 3f);
        }

        // ── Setup helpers ─────────────────────────────────────────────────────────

        private TankView SpawnTank(UnitVisualsConfig config, HexLayout layout, string name, int allianceId,
            HexCoord hex, int facingAxis)
        {
            var tank = new TankView { Name = name, Position = layout.ToPixel(hex) };
            AddChild(tank);
            tank.Setup(config, Pack.TemplateId, allianceId, _unitScaleMultiplier);
            tank.HullAngleDegrees = AxisAngle(layout, facingAxis);
            return tank;
        }

        /// <summary>(Re)spawns both tanks from the active art pack.</summary>
        private void SpawnBoard()
        {
            if (_config == null || _layout == null)
                return;

            _player?.QueueFree();
            _enemy?.QueueFree();
            _player = SpawnTank(_config, _layout, "PlayerTank", allianceId: 1, hex: _playerHex, facingAxis: 0);
            _enemy = SpawnTank(_config, _layout, "EnemyTank", allianceId: 0, hex: _enemyHex, facingAxis: 3);
            _selected = _player;
            QueueRedraw();
        }

        /// <summary>Switches to the next art pack and rebuilds the board with it.</summary>
        private void CyclePack()
        {
            _packIndex = (_packIndex + 1) % Packs.Length;
            var config = UnitVisualsLoader.Get(Pack.ConfigPath);
            if (config == null)
            {
                GD.PushError($"TankSandbox: '{Pack.ConfigPath}' failed to load — keeping the previous pack.");
                _packIndex = (_packIndex + Packs.Length - 1) % Packs.Length;
                return;
            }
            _config = config;
            SpawnBoard();
        }

        private void BuildHud()
        {
            var layer = new CanvasLayer { Name = "Hud" };
            AddChild(layer);

            _hud = new Label
            {
                Name = "Help",
                Position = new Vector2(16f, 12f),
                AutowrapMode = TextServer.AutowrapMode.Off,
            };
            _hud.AddThemeFontSizeOverride("font_size", 15);
            _hud.AddThemeColorOverride("font_color", new Color(0.88f, 0.91f, 0.94f));
            _hud.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.85f));
            _hud.AddThemeConstantOverride("outline_size", 5);
            layer.AddChild(_hud);
        }

        private void UpdateHud()
        {
            var tank = _selected;
            if (_hud == null || tank == null)
                return;

            var which = tank == _player ? "player" : "enemy";
            _hud.Text =
                $"IRON HEX — tank render sandbox   art pack [M]: {Pack.Label}\n" +
                $"selected: {which}   hull {tank.HullAngleDegrees,6:F1}° (frame {tank.HullDirectionFrame()})   " +
                $"turret {tank.TurretAimAngleDegrees,6:F1}°{(tank.HasTurretAim ? " [independent]" : " [follows hull]")}   " +
                $"{(tank.IsDead ? "WRECK" : "alive")}\n" +
                "\n" +
                "Q / E  turn hull (one hex axis)      A / D  turn turret only      F  turret follows mouse: " +
                $"{(_turretFollowsMouse ? "ON" : "off")}\n" +
                "W  drive one hex forward             LMB  aim turret at hex        RMB  turn hull toward hex\n" +
                "SPACE  fire                          X  blow up selected           R  reset       TAB  switch tank\n" +
                "M  next art pack                     P  screenshot to user://shots";
        }

        // ── Input handling ────────────────────────────────────────────────────────

        private void HandleKey(Key keycode, TankView tank)
        {
            switch (keycode)
            {
                case Key.Q:
                    tank.RotateHullTo(tank.HullAngleDegrees - 60f, _hullTurnSeconds);
                    break;
                case Key.E:
                    tank.RotateHullTo(tank.HullAngleDegrees + 60f, _hullTurnSeconds);
                    break;
                case Key.A:
                    tank.RotateTurretTo(tank.TurretAimAngleDegrees - 60f, _turretTurnSeconds);
                    break;
                case Key.D:
                    tank.RotateTurretTo(tank.TurretAimAngleDegrees + 60f, _turretTurnSeconds);
                    break;
                case Key.W:
                    DriveForward(tank);
                    break;
                case Key.F:
                    _turretFollowsMouse = !_turretFollowsMouse;
                    if (!_turretFollowsMouse)
                        tank.ResetTurretAimToHull();
                    break;
                case Key.Space:
                    FireSelected(tank);
                    break;
                case Key.X:
                    _ = tank.PlayDeath();
                    break;
                case Key.R:
                    ResetBoard();
                    break;
                case Key.Tab:
                    _selected = tank == _player ? _enemy : _player;
                    break;
                case Key.M:
                    CyclePack();
                    break;
                case Key.P:
                    _ = CaptureScreenshot("manual");
                    break;
                case Key.Escape:
                    GetTree().Quit();
                    break;
            }
        }

        private void HandleClick(InputEventMouseButton click, TankView tank, HexLayout layout)
        {
            var world = GetGlobalTransform().AffineInverse() * click.Position;
            var target = layout.ToPixel(layout.FromPixel(world));

            if (click.ButtonIndex == MouseButton.Left)
                tank.AimTurretAt(ToGlobal(target));
            else if (click.ButtonIndex == MouseButton.Right)
                tank.RotateHullTo(TankView.AngleFromDirection(target - tank.Position), _hullTurnSeconds);
        }

        // ── Actions ───────────────────────────────────────────────────────────────

        private void FireSelected(TankView shooter)
        {
            if (shooter.IsDead)
                return;

            var victim = ResolveVictim(shooter);
            var aimPoint = victim != null
                ? victim.GlobalPosition
                : shooter.ToGlobal(Direction(shooter.TurretAimAngleDegrees) * _hexSize * 3f);

            shooter.Fire(aimPoint);

            if (victim == null)
                return;

            var timer = GetTree().CreateTimer(_impactSeconds);
            timer.Timeout += () =>
            {
                if (IsInstanceValid(victim))
                    _ = victim.PlayDeath();
            };
        }

        /// <summary>The other tank when it sits roughly along the turret's line of fire.</summary>
        private TankView? ResolveVictim(TankView shooter)
        {
            var other = shooter == _player ? _enemy : _player;
            if (other == null || other.IsDead)
                return null;

            var toOther = (other.Position - shooter.Position).Normalized();
            var aim = Direction(shooter.TurretAimAngleDegrees);
            return toOther.Dot(aim) > 0.86f ? other : null; // within ~30° of the barrel
        }

        private void DriveForward(TankView tank)
        {
            if (tank.IsDead || _layout == null)
                return;

            var isPlayer = tank == _player;
            var hex = isPlayer ? _playerHex : _enemyHex;
            var next = HexGrid.Neighbor(hex, NearestAxis(_layout, tank.HullAngleDegrees));
            if (HexGrid.Distance(next, HexCoord.Zero) > _boardRadius)
                return;

            if (isPlayer)
                _playerHex = next;
            else
                _enemyHex = next;

            CreateTween()
                .TweenProperty(tank, "position", _layout.ToPixel(next), 0.28f)
                .SetEase(Tween.EaseType.InOut);
        }

        private void ResetBoard()
        {
            if (_layout == null)
                return;

            _playerHex = new HexCoord(-1, 1);
            _enemyHex = new HexCoord(2, -1);
            ResetTank(_player, _layout, _playerHex, 0);
            ResetTank(_enemy, _layout, _enemyHex, 3);
            _turretFollowsMouse = false;
            _selected = _player;
        }

        private static void ResetTank(TankView? tank, HexLayout layout, HexCoord hex, int facingAxis)
        {
            if (tank == null)
                return;
            tank.SetDeadVisualState(false);
            tank.Position = layout.ToPixel(hex);
            tank.HullAngleDegrees = AxisAngle(layout, facingAxis);
        }

        // ── Angle helpers ─────────────────────────────────────────────────────────

        /// <summary>Screen-space unit vector for an atlas angle (0 = north, clockwise).</summary>
        private static Vector2 Direction(float atlasAngleDegrees) =>
            Vector2.Right.Rotated(Mathf.DegToRad(atlasAngleDegrees - 90f));

        /// <summary>Atlas angle that points along hex axis <paramref name="axis"/>.</summary>
        private static float AxisAngle(HexLayout layout, int axis) =>
            TankView.AngleFromDirection(layout.AxisDirection(axis));

        /// <summary>Hex axis whose direction is closest to the given atlas angle.</summary>
        private static int NearestAxis(HexLayout layout, float atlasAngleDegrees)
        {
            var wanted = Direction(atlasAngleDegrees);
            var best = 0;
            var bestDot = float.NegativeInfinity;
            for (var axis = 0; axis < 6; axis++)
            {
                var dot = layout.AxisDirection(axis).Dot(wanted);
                if (dot <= bestDot)
                    continue;
                bestDot = dot;
                best = axis;
            }
            return best;
        }

        // ── Screenshot evidence ───────────────────────────────────────────────────

        private static bool HasFlag(string flag)
        {
            foreach (var arg in OS.GetCmdlineUserArgs())
            {
                if (arg == flag)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Scripted sequence for screenshot evidence: independent hull/turret facing,
        /// a shot, and a death. Writes PNGs to <c>user://shots</c> and quits.
        /// </summary>
        private async Task RunAutoShotSequence(TankView player, TankView enemy)
        {
            var layout = _layout!;

            await Wait(0.4f);
            await CaptureScreenshot("1-idle");

            // Hull one way, turret the other — the whole point of the addon split.
            player.HullAngleDegrees = AxisAngle(layout, 1);
            player.AimTurretAtAngle(AxisAngle(layout, 5));
            enemy.HullAngleDegrees = AxisAngle(layout, 4);
            enemy.AimTurretAtAngle(AxisAngle(layout, 3));
            await Wait(0.2f);
            await CaptureScreenshot("2-independent-turret");

            // Aim at the enemy and fire — the flash leaves the barrel, not the hull.
            player.AimTurretAt(enemy.GlobalPosition);
            await Wait(0.15f);
            player.Fire(enemy.GlobalPosition);
            await Wait(0.12f);
            await CaptureScreenshot("3-muzzle-flash");

            await Wait(0.5f);
            _ = enemy.PlayDeath();
            await Wait(0.08f);
            await CaptureScreenshot("4-death-burst");

            await Wait(0.5f);
            await CaptureScreenshot("5-wreck");

            GetTree().Quit();
        }

        /// <summary>
        /// Diagnostic sheet for atlas alignment: every hull direction frame in one row,
        /// then a fixed hull with the turret swept through every aim in the next. A wrong
        /// frame offset or anchor pivot shows up as a break in the progression.
        /// </summary>
        private async Task RunDirectionSheet(UnitVisualsConfig config)
        {
            _drawBoard = false;
            if (_hud != null)
                _hud.Text = $"{Pack.Label}\n" +
                            "rows 1-2: hull sweep, 30° apart (turret follows hull)\n" +
                            "rows 3-4: turret sweep, hull fixed south";

            const int steps = 12;
            const int columns = 6;
            var viewport = GetViewport().GetVisibleRect().Size;
            var spacing = viewport.X / (columns + 1);
            // Fill the row width whatever the pack's authored sprite scale is, so both
            // packs come out equally readable on the sheet.
            var sheetScale = spacing * 0.9f / (256f * Mathf.Max(0.001f, config.UnitSpriteScale));
            float[] rowY = [0.16f, 0.37f, 0.63f, 0.85f];

            for (var i = 0; i < steps; i++)
            {
                var angle = i * 30f;
                var x = spacing * (i % columns + 1);

                var hullSweep = new TankView
                {
                    Name = $"HullSweep{i}",
                    Position = new Vector2(x, viewport.Y * rowY[i / columns]),
                };
                AddChild(hullSweep);
                hullSweep.Setup(config, Pack.TemplateId, 1, sheetScale);
                hullSweep.HullAngleDegrees = angle;

                var turretSweep = new TankView
                {
                    Name = $"TurretSweep{i}",
                    Position = new Vector2(x, viewport.Y * rowY[2 + i / columns]),
                };
                AddChild(turretSweep);
                turretSweep.Setup(config, Pack.TemplateId, 0, sheetScale);
                turretSweep.HullAngleDegrees = 180f;
                turretSweep.AimTurretAtAngle(angle);
            }

            await Wait(0.4f);
            await CaptureScreenshot("6-direction-sheet");
            GetTree().Quit();
        }

        private async Task Wait(float seconds) =>
            await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

        private async Task CaptureScreenshot(string label)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var image = GetViewport().GetTexture().GetImage();
            DirAccess.MakeDirRecursiveAbsolute("user://shots");
            var path = $"user://shots/{Pack.ShotSuffix}{label}.png";
            image.SavePng(path);
            GD.Print($"[sandbox] screenshot → {ProjectSettings.GlobalizePath(path)}");
        }
    }
}
