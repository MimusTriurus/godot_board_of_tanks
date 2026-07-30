// VERTICAL SLICE - NOT FOR PRODUCTION
// Map / scenario editor. Runtime scene (not an EditorPlugin) so it reuses the game's hex layout, works
// with touch input, and can eventually ship to players.
// Date: 2026-07-30
//
// Two modes over one document pair: MAP (footprint + the two terrain layers + deploy zones) and
// SCENARIO (units + rules). They are separate files by design — ten battles on the same ground share
// one map. The board is always edited as a SET of hexes; the shape is normalised back to a radius on
// save when the set happens to be a full disk, so the common case stays a two-line file.
//
// Validation is live: every edit re-runs ScenarioBuilder and the panel shows what would block a battle
// (errors) and which painted terrain the simulation does not implement yet (warnings). That warning
// list is the whole reason an author may safely paint the full canon palette.

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IronHex.Foundation;
using IronHex.Presentation.Content;
using IronHex.Presentation.Hex;
using IronHex.VS.Core;
using IronHex.VS.Core.Content;

namespace IronHex.Editor
{
    public partial class MapEditor : Node2D
    {
        private enum Mode { Map, Scenario }

        /// <summary>What a left-click on the board does.</summary>
        private enum Tool
        {
            Foundation,   // paint the permanent ground layer
            Cover,        // paint the dynamic object layer
            Footprint,    // cut a hex out of the board / restore it
            DeployPlayer, // toggle a hex in the Player deploy zone
            DeployAi,     // toggle a hex in the AI deploy zone
            Unit,         // place / select a tank
        }

        // ── Layout ────────────────────────────────────────────────────────────
        private const int LeftPanelWidth = 250;
        private const int RightPanelWidth = 300;
        private const int TopBarHeight = 44;
        private const int BottomPanelHeight = 150;
        private const float BoardMargin = 24f;

        // ── Camera ────────────────────────────────────────────────────────────
        // The board is drawn in screen space (no Camera2D) because the UI is a CanvasLayer sitting on top
        // of it — a Camera2D would move the board out from under a fixed HUD in ways that are fiddlier to
        // reason about than one origin + one scale.
        private const float MinHexSize = 5f;
        private const float MaxHexSize = 140f;
        private const float ZoomStep = 1.12f;   // per wheel notch; ~6 notches doubles the size
        private const float KeyPanStep = 48f;
        private const float GesturePanScale = 24f;

        // ── Documents ─────────────────────────────────────────────────────────
        private MapDefinition _map = null!;
        private ScenarioDefinition _scenario = null!;
        private HashSet<HexCoord> _cells = new();
        private string? _mapPath;       // null = never saved
        private string? _scenarioPath;

        // ── Editing state ─────────────────────────────────────────────────────
        private Mode _mode = Mode.Map;
        private Tool _tool = Tool.Foundation;
        private FoundationType _foundationBrush = FoundationType.Solid;
        private CoverType _coverBrush = CoverType.Forest;
        private int _trenchFacing;
        private TankClass _unitClass = TankClass.Medium;
        private Team _unitTeam = Team.Player;
        private int _selectedUnit = -1;
        private HexCoord? _hover;
        private Vector2 _pan;      // offset from the centre of the free area, in pixels
        private float _hexSize = 32f;
        private bool _painting;
        private bool _panning;     // middle mouse button held

        // ── UI ────────────────────────────────────────────────────────────────
        private VBoxContainer _palette = null!;
        private VBoxContainer _inspector = null!;
        private RichTextLabel _validation = null!;
        private Label _titleLabel = null!;
        private ItemList _browser = null!;
        private Window _browserWindow = null!;
        private bool _browserForMaps = true;
        private List<ContentEntry> _browserEntries = new();
        private AcceptDialog _dialog = null!;

        private Label _zoomLabel = null!;

        private HexLayout Layout => new(_hexSize, BoardCentre() + _pan);

        /// <summary>Centre of the area not covered by the panels. Recomputed per use so the board stays
        /// framed when the window is resized, without any resize bookkeeping.</summary>
        private Vector2 BoardCentre()
        {
            var view = GetViewportRect().Size;
            float left = LeftPanelWidth;
            float right = Mathf.Max(left + 1f, view.X - RightPanelWidth);
            float top = TopBarHeight;
            float bottom = Mathf.Max(top + 1f, view.Y - BottomPanelHeight);
            return new Vector2((left + right) * 0.5f, (top + bottom) * 0.5f);
        }

        // ══ Lifecycle ════════════════════════════════════════════════════════

        public override void _Ready()
        {
            BuildUi();

            if (ContentFiles.HasDraft() && TryLoadDraft())
                Toast("Recovered the autosaved draft from the previous session.");
            else
                NewMap(silent: true);

            RebuildPalette();
            RefreshInspector();
            Revalidate();
            FitToBoard();
        }

        private bool TryLoadDraft()
        {
            var map = ContentFiles.LoadMap(ContentFiles.DraftMap, out _);
            var scenario = ContentFiles.LoadScenario(ContentFiles.DraftScenario, out _);
            if (map == null || scenario == null) return false;

            _map = map;
            _scenario = scenario;
            _cells = map.TryEnumerateCells(new List<string>()) ?? new HashSet<HexCoord>();
            _mapPath = _scenarioPath = null; // a draft is not "the file it came from" — Save asks for a name
            return true;
        }

        // ══ Documents ════════════════════════════════════════════════════════

        private void NewMap(bool silent = false)
        {
            _map = new MapDefinition { Id = "untitled-map", Name = "Untitled map", Shape = new MapShape { Kind = MapShapeKind.Radius, Radius = 4 } };
            _cells = _map.TryEnumerateCells(new List<string>())!;
            _scenario = new ScenarioDefinition { Id = "untitled-scenario", Name = "Untitled scenario", Map = _map.Id };
            _mapPath = _scenarioPath = null;
            _selectedUnit = -1;
            if (!silent) Toast("New map and scenario.");
            AfterEdit();
            FitToBoard();
        }

        /// <summary>
        /// Writes the working cell set back into the document. A full disk is stored as a radius (two
        /// lines) and anything else as an explicit cell list — so cutting one hex out of a board is the
        /// only thing that makes a file verbose.
        /// </summary>
        private void NormalizeShape()
        {
            int radius = 0;
            foreach (var c in _cells) radius = Math.Max(radius, HexGrid.Distance(HexCoord.Zero, c));

            var fullDisk = HexGrid.Disk(HexCoord.Zero, radius);
            bool isFullDisk = fullDisk.Count == _cells.Count && fullDisk.All(_cells.Contains);

            _map.Shape = isFullDisk
                ? new MapShape { Kind = MapShapeKind.Radius, Radius = radius }
                : new MapShape { Kind = MapShapeKind.Cells, Cells = _cells.Select(HexKey.Format).OrderBy(s => s, StringComparer.Ordinal).ToList() };
        }

        /// <summary>Drops terrain, zones and units that a footprint change stranded off the board. Without
        /// this, shrinking the radius leaves invisible entries that fail validation with no way to click them.</summary>
        private void PruneOffBoard()
        {
            bool OnBoard(string key) => HexKey.TryParse(key, out var c) && _cells.Contains(c);

            foreach (string key in _map.Foundation.Keys.Where(k => !OnBoard(k)).ToList()) _map.Foundation.Remove(key);
            foreach (string key in _map.Cover.Keys.Where(k => !OnBoard(k)).ToList()) _map.Cover.Remove(key);
            foreach (var kv in _map.DeployZones) kv.Value.RemoveAll(k => !OnBoard(k));
            _map.Objects.RemoveAll(o => !OnBoard(o.At));

            int removed = _scenario.Units.RemoveAll(u => !OnBoard(u.At));
            if (removed > 0)
            {
                _selectedUnit = -1;
                Toast($"Removed {removed} unit(s) left off the board.");
            }
        }

        /// <summary>Every mutation funnels through here: normalise, autosave the draft, re-validate, redraw.</summary>
        private void AfterEdit()
        {
            NormalizeShape();
            _scenario.Map = _map.Id; // the scenario always points at the map being edited beside it
            ContentFiles.SaveDraft(_map, _scenario);
            RefreshInspector();
            Revalidate();
            QueueRedraw();
        }

        // ══ Validation ═══════════════════════════════════════════════════════

        private void Revalidate()
        {
            var result = ScenarioBuilder.Build(_scenario, _map);
            var sb = new System.Text.StringBuilder();

            if (result.Errors.Count == 0)
                sb.Append("[color=#7fd67f]Builds cleanly[/color] — ")
                  .Append(_cells.Count).Append(" hexes, ").Append(_scenario.Units.Count).Append(" units.\n");

            foreach (string e in result.Errors)
                sb.Append("[color=#ff7b6b]ERROR[/color]  ").Append(Escape(e)).Append('\n');

            foreach (string w in result.Warnings)
                sb.Append("[color=#e8c15a]not simulated[/color]  ").Append(Escape(w)).Append('\n');

            _validation.Text = sb.ToString();
            // Saved state is per document, because they are saved per document.
            _titleLabel.Text = $"{_map.Name}{(_mapPath == null ? "*" : "")}"
                             + $"  /  {_scenario.Name}{(_scenarioPath == null ? "*" : "")}"
                             + "     (* = not written to disk yet)";
        }

        private static string Escape(string s) => s.Replace("[", "[lb]");

        // ══ Board rendering ══════════════════════════════════════════════════

        // ══ Camera ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Frames the whole board in the free area and recentres it. This is the ONLY thing that changes
        /// the zoom implicitly — it fires on load and on a footprint change, never while the author is
        /// working, because a view that re-frames itself under an in-progress brush stroke is maddening.
        /// </summary>
        private void FitToBoard()
        {
            int radius = CurrentRadius();
            var view = GetViewportRect().Size;
            float free = Mathf.Max(160f, view.X - LeftPanelWidth - RightPanelWidth - BoardMargin * 2f);
            float freeY = Mathf.Max(160f, view.Y - TopBarHeight - BottomPanelHeight - BoardMargin * 2f);

            // Flat-top disk of radius R spans (3R+2)·size across and √3·(2R+1)·size down.
            float byWidth = free / (3f * radius + 2f);
            float byHeight = freeY / (Mathf.Sqrt(3f) * (2f * radius + 1f));

            _hexSize = Mathf.Clamp(Mathf.Min(byWidth, byHeight), MinHexSize, MaxHexSize);
            _pan = Vector2.Zero;
            UpdateZoomLabel();
            QueueRedraw();
        }

        /// <summary>
        /// Scales about a screen point, keeping whatever is under it pinned. Anchoring on the cursor is
        /// what makes wheel-zoom usable for detail work — centre-anchored zoom walks the hex you are
        /// aiming at off the screen.
        /// </summary>
        private void ZoomAt(Vector2 anchor, float factor)
        {
            float previous = _hexSize;
            float next = Mathf.Clamp(previous * factor, MinHexSize, MaxHexSize);
            if (Mathf.IsEqualApprox(next, previous)) return; // already at a limit

            var origin = BoardCentre() + _pan;
            var scaledOrigin = anchor + (origin - anchor) * (next / previous);

            _hexSize = next;
            _pan = scaledOrigin - BoardCentre();
            UpdateZoomLabel();
            QueueRedraw();
        }

        private void PanBy(Vector2 delta)
        {
            _pan += delta;
            QueueRedraw();
        }

        private void UpdateZoomLabel()
        {
            if (_zoomLabel != null) _zoomLabel.Text = $"{_hexSize:0} px/hex";
        }

        private static Color FoundationColor(FoundationType f) => f switch
        {
            FoundationType.Solid        => new Color(0.30f, 0.32f, 0.34f),
            FoundationType.Road         => new Color(0.52f, 0.47f, 0.38f),
            FoundationType.Sand         => new Color(0.62f, 0.56f, 0.34f),
            FoundationType.ShallowWater => new Color(0.24f, 0.45f, 0.58f),
            FoundationType.DeepWater    => new Color(0.10f, 0.20f, 0.38f),
            FoundationType.Hill         => new Color(0.36f, 0.44f, 0.28f),
            _                           => new Color(0.30f, 0.32f, 0.34f),
        };

        /// <summary>Three-letter tag drawn on a hex. Text beats invented iconography here: an author must
        /// be able to tell a minefield from an anti-tank ditch at a glance, and both are rare enough that
        /// legibility matters more than prettiness.</summary>
        private static string CoverTag(CoverType c) => c switch
        {
            CoverType.Forest        => "FOR",
            CoverType.BurningForest => "BRN",
            CoverType.Trench        => "TRN",
            CoverType.AntiTankDitch => "DTC",
            CoverType.Minefield     => "MIN",
            CoverType.Smoke         => "SMK",
            CoverType.Ash           => "ASH",
            CoverType.Building      => "BLD",
            _                       => "",
        };

        private static Color CoverColor(CoverType c) => c switch
        {
            CoverType.Forest        => new Color(0.30f, 0.62f, 0.32f),
            CoverType.BurningForest => new Color(0.92f, 0.48f, 0.16f),
            CoverType.Trench        => new Color(0.78f, 0.72f, 0.52f),
            CoverType.AntiTankDitch => new Color(0.12f, 0.12f, 0.14f),
            CoverType.Minefield     => new Color(0.86f, 0.24f, 0.22f),
            CoverType.Smoke         => new Color(0.78f, 0.80f, 0.84f),
            CoverType.Ash           => new Color(0.42f, 0.40f, 0.40f),
            CoverType.Building      => new Color(0.58f, 0.42f, 0.30f),
            _                       => Colors.White,
        };

        public override void _Draw()
        {
            var layout = Layout;
            var font = ThemeDB.FallbackFont;
            int tagSize = Mathf.Max(9, (int)(layout.Size * 0.36f));

            foreach (var cell in _cells)
            {
                var corners = layout.Corners(cell);
                DrawColoredPolygon(corners, FoundationColor(_map.FoundationAt(cell)));
                DrawPolyline(Close(corners), new Color(0.10f, 0.11f, 0.12f, 0.8f), 1.5f);
            }

            // Deploy zones as a tinted rim, drawn under the cover tags so they never hide terrain.
            DrawDeployZone("Player", new Color(0.25f, 0.70f, 0.95f, 0.85f), layout);
            DrawDeployZone("AI", new Color(0.95f, 0.42f, 0.35f, 0.85f), layout);

            foreach (var kv in _map.Cover)
            {
                if (!HexKey.TryParse(kv.Key, out var cell) || !_cells.Contains(cell)) continue;
                var center = layout.ToPixel(cell);
                var color = CoverColor(kv.Value.Type);

                DrawCircle(center, layout.Size * 0.52f, new Color(color, 0.30f));
                DrawArc(center, layout.Size * 0.52f, 0f, Mathf.Tau, 18, color, 2f);

                string tag = CoverTag(kv.Value.Type);
                var textSize = font.GetStringSize(tag, HorizontalAlignment.Center, -1, tagSize);
                DrawString(font, center + new Vector2(-textSize.X * 0.5f, tagSize * 0.35f), tag,
                           HorizontalAlignment.Left, -1, tagSize, color);

                // A trench's open side and turret arc depend on its facing, so the facing must be visible
                // on the board — not buried in the inspector.
                if (kv.Value.Facing is int facing)
                {
                    var dir = layout.AxisDirection(facing);
                    DrawLine(center, center + dir * layout.Size * 0.85f, color, 3f);
                }
            }

            foreach (var obj in _map.Objects)
            {
                if (!HexKey.TryParse(obj.At, out var cell) || !_cells.Contains(cell)) continue;
                var center = layout.ToPixel(cell);
                DrawRect(new Rect2(center - new Vector2(layout.Size * 0.4f, layout.Size * 0.18f),
                                   new Vector2(layout.Size * 0.8f, layout.Size * 0.36f)),
                         new Color(0.85f, 0.80f, 0.35f), false, 3f);
            }

            DrawUnits(layout, font);

            if (_hover is HexCoord h && _cells.Contains(h))
                DrawPolyline(Close(layout.Corners(h)), new Color(1f, 0.85f, 0.25f, 0.95f), 2.5f);
        }

        private void DrawDeployZone(string team, Color color, HexLayout layout)
        {
            if (!_map.DeployZones.TryGetValue(team, out var zone)) return;
            foreach (string key in zone)
            {
                if (!HexKey.TryParse(key, out var cell) || !_cells.Contains(cell)) continue;
                DrawPolyline(Close(layout.Corners(cell)), color, 3f);
            }
        }

        private void DrawUnits(HexLayout layout, Font font)
        {
            for (int i = 0; i < _scenario.Units.Count; i++)
            {
                var u = _scenario.Units[i];
                if (!HexKey.TryParse(u.At, out var cell)) continue;

                var center = layout.ToPixel(cell);
                float r = layout.Size * 0.42f;
                // Colour encodes SIDE and shape encodes CLASS — the same convention BattleScene uses, so
                // an author reads the editor board the way they will read the battle.
                var color = u.Team == Team.Player ? new Color(0.30f, 0.72f, 0.95f) : new Color(0.20f, 0.20f, 0.22f);
                var edge = u.Team == Team.Player ? new Color(0.65f, 0.90f, 1f) : new Color(0.75f, 0.70f, 0.70f);

                switch (u.Class)
                {
                    case TankClass.Light:
                        DrawCircle(center, r * 0.75f, color);
                        DrawArc(center, r * 0.75f, 0f, Mathf.Tau, 16, edge, 2f);
                        break;
                    case TankClass.Medium:
                        DrawRect(new Rect2(center - new Vector2(r * 0.7f, r * 0.7f), new Vector2(r * 1.4f, r * 1.4f)), color);
                        DrawRect(new Rect2(center - new Vector2(r * 0.7f, r * 0.7f), new Vector2(r * 1.4f, r * 1.4f)), edge, false, 2f);
                        break;
                    default:
                        var hexPts = new Vector2[6];
                        for (int k = 0; k < 6; k++)
                        {
                            float a = Mathf.Tau * k / 6f;
                            hexPts[k] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        }
                        DrawColoredPolygon(hexPts, color);
                        DrawPolyline(Close(hexPts), edge, 2f);
                        break;
                }

                // Hull facing = armor exposure. Always drawn: getting it wrong silently changes which plate
                // a scripted shot lands on.
                DrawLine(center, center + layout.AxisDirection(u.Facing) * r * 1.5f, edge, 3f);

                if (i == _selectedUnit)
                    DrawArc(center, r * 1.5f, 0f, Mathf.Tau, 24, new Color(1f, 0.85f, 0.25f), 2.5f);

                string label = i.ToString();
                var size = font.GetStringSize(label, HorizontalAlignment.Center, -1, 12);
                DrawString(font, center + new Vector2(-size.X * 0.5f, -r * 1.1f), label,
                           HorizontalAlignment.Left, -1, 12, new Color(1f, 1f, 1f, 0.85f));
            }
        }

        private static Vector2[] Close(Vector2[] pts)
        {
            var closed = new Vector2[pts.Length + 1];
            Array.Copy(pts, closed, pts.Length);
            closed[^1] = pts[0];
            return closed;
        }

        // ══ Input ════════════════════════════════════════════════════════════

        // Board input arrives through _UnhandledInput, so a click that lands on a UI panel is consumed by
        // the Control and never paints the hex behind it (ADR-0011).
        public override void _UnhandledInput(InputEvent ev)
        {
            // Trackpad gestures, where the platform reports them (macOS, some Windows precision pads).
            if (ev is InputEventMagnifyGesture magnify) { ZoomAt(magnify.Position, magnify.Factor); return; }
            if (ev is InputEventPanGesture gesture) { PanBy(-gesture.Delta * GesturePanScale); return; }

            if (ev is InputEventMouseMotion motion)
            {
                if (_panning) { PanBy(motion.Relative); return; }
                _hover = HexAt(motion.Position);
                if (_painting && _hover is HexCoord dragCell) ApplyTool(dragCell, drag: true);
                QueueRedraw();
                return;
            }

            if (ev is InputEventMouseButton mb)
            {
                // Wheel zoom is checked before anything else: a notch must never also count as a paint.
                if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelUp)   { ZoomAt(mb.Position, ZoomStep); return; }
                if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelDown) { ZoomAt(mb.Position, 1f / ZoomStep); return; }

                // Middle-drag pans. Deliberately NOT the right button — that is the eraser, and a pan that
                // also wipes the hex it started on would be the worst kind of surprise.
                if (mb.ButtonIndex == MouseButton.Middle)
                {
                    _panning = mb.Pressed;
                    return;
                }

                if (mb.ButtonIndex == MouseButton.Left)
                {
                    _painting = mb.Pressed;
                    if (mb.Pressed && HexAt(mb.Position) is HexCoord cell) ApplyTool(cell, drag: false);
                    return;
                }
                if (mb.ButtonIndex == MouseButton.Right && mb.Pressed && HexAt(mb.Position) is HexCoord erase)
                {
                    EraseAt(erase);
                    return;
                }
            }

            if (ev is InputEventKey key && key.Pressed && !key.Echo)
            {
                switch (key.Keycode)
                {
                    case Key.Left:  PanBy(new Vector2( KeyPanStep, 0f)); break;
                    case Key.Right: PanBy(new Vector2(-KeyPanStep, 0f)); break;
                    case Key.Up:    PanBy(new Vector2(0f,  KeyPanStep)); break;
                    case Key.Down:  PanBy(new Vector2(0f, -KeyPanStep)); break;

                    // Zoom from the keyboard anchors on the viewport centre — there is no cursor intent to
                    // honour, and the centre is what the author is looking at.
                    case Key.Equal or Key.Plus or Key.KpAdd:       ZoomAt(BoardCentre(), ZoomStep); break;
                    case Key.Minus or Key.KpSubtract:              ZoomAt(BoardCentre(), 1f / ZoomStep); break;
                    case Key.F or Key.Home:                        FitToBoard(); break;

                    case Key.Delete when _selectedUnit >= 0:
                        _scenario.Units.RemoveAt(_selectedUnit);
                        _selectedUnit = -1;
                        AfterEdit();
                        break;
                    // 1-6 rotate the selected unit's HULL — the fastest way to set armor exposure.
                    case >= Key.Key1 and <= Key.Key6 when _selectedUnit >= 0:
                        _scenario.Units[_selectedUnit].Facing = (int)(key.Keycode - Key.Key1);
                        AfterEdit();
                        break;
                }
            }
        }

        private HexCoord? HexAt(Vector2 screen)
        {
            var cell = Layout.FromPixel(screen);
            return _cells.Contains(cell) || _tool == Tool.Footprint ? cell : null;
        }

        private void ApplyTool(HexCoord cell, bool drag)
        {
            switch (_tool)
            {
                case Tool.Foundation:
                    SetFoundation(cell, _foundationBrush);
                    break;

                case Tool.Cover:
                    SetCover(cell, _coverBrush);
                    break;

                case Tool.Footprint:
                    // A drag must not flip the same hex back and forth, so dragging only ADDS.
                    if (drag) _cells.Add(cell);
                    else if (!_cells.Add(cell)) { _cells.Remove(cell); PruneOffBoard(); }
                    break;

                case Tool.DeployPlayer: ToggleDeploy("Player", cell, drag); break;
                case Tool.DeployAi:     ToggleDeploy("AI", cell, drag); break;

                case Tool.Unit:
                    if (drag) return; // placing tanks by dragging would scatter them
                    PlaceOrSelectUnit(cell);
                    break;
            }
            AfterEdit();
        }

        private void SetFoundation(HexCoord cell, FoundationType f)
        {
            string key = HexKey.Format(cell);
            if (f == _map.DefaultFoundation) _map.Foundation.Remove(key); // keep the file sparse
            else _map.Foundation[key] = f;
        }

        private void SetCover(HexCoord cell, CoverType c)
        {
            string key = HexKey.Format(cell);
            if (c == CoverType.None) _map.Cover.Remove(key);
            else _map.Cover[key] = new CoverCell(c, CoverCell.IsDirectional(c) ? _trenchFacing : null);
        }

        private void ToggleDeploy(string team, HexCoord cell, bool drag)
        {
            if (!_map.DeployZones.TryGetValue(team, out var zone))
                _map.DeployZones[team] = zone = new List<string>();

            string key = HexKey.Format(cell);
            if (zone.Contains(key)) { if (!drag) zone.Remove(key); }
            else zone.Add(key);
        }

        private void PlaceOrSelectUnit(HexCoord cell)
        {
            string key = HexKey.Format(cell);
            int existing = _scenario.Units.FindIndex(u => u.At == key);
            if (existing >= 0) { _selectedUnit = existing; return; }

            _scenario.Units.Add(new ScenarioUnit
            {
                Class = _unitClass,
                Team = _unitTeam,
                At = key,
                Facing = 0,
            });
            _selectedUnit = _scenario.Units.Count - 1;
        }

        private void EraseAt(HexCoord cell)
        {
            string key = HexKey.Format(cell);
            int unit = _scenario.Units.FindIndex(u => u.At == key);
            if (unit >= 0)
            {
                _scenario.Units.RemoveAt(unit);
                if (_selectedUnit == unit) _selectedUnit = -1;
                else if (_selectedUnit > unit) _selectedUnit--;
            }
            else if (_map.Cover.ContainsKey(key)) _map.Cover.Remove(key);
            else _map.Foundation.Remove(key);

            AfterEdit();
        }

        // ══ File commands ════════════════════════════════════════════════════

        // The two documents are independent files and save independently. A map edit must not be forced to
        // write a scenario it never touched (and vice versa), and — more importantly — an error in one
        // document must not hold the other hostage: they are validated separately here, not as a pair.

        /// <summary>Writes the map only. Blocked by map errors alone.</summary>
        private void SaveMapDocument()
        {
            _map.Id = ContentFiles.Sanitize(_map.Id);
            _scenario.Map = _map.Id; // keep the open pair consistent even when only one half is written
            NormalizeShape();

            var errors = _map.Validate();
            if (errors.Count > 0)
            {
                // Refusing to write an invalid document is deliberate: a file that cannot be loaded back is
                // worse than no file, and the validation panel already says exactly what is wrong.
                Toast($"Cannot save the map — {errors[0]}");
                return;
            }

            _mapPath = ContentFiles.SaveMap(_map);
            Toast(_mapPath != null ? $"Saved map → {_mapPath}" : "Map save FAILED — see the Godot output log.");
            Revalidate();
        }

        /// <summary>Writes the scenario only. Blocked by scenario errors alone; a missing map on disk is a
        /// warning, not a block, because the reference may well point at a map you have not saved yet.</summary>
        private void SaveScenarioDocument()
        {
            _scenario.Id = ContentFiles.Sanitize(_scenario.Id);

            var errors = _scenario.Validate();
            if (errors.Count > 0)
            {
                Toast($"Cannot save the scenario — {errors[0]}");
                return;
            }

            _scenarioPath = ContentFiles.SaveScenario(_scenario);
            if (_scenarioPath == null) { Toast("Scenario save FAILED — see the Godot output log."); return; }

            bool mapOnDisk = ContentFiles.ListMaps().Any(m => m.Id == _scenario.Map);
            Toast(mapOnDisk
                ? $"Saved scenario → {_scenarioPath}"
                : $"Saved scenario → {_scenarioPath}\n\nWARNING: it references map '{_scenario.Map}', which is not "
                  + "on disk yet. Save the map too, or the scenario will not load.");
            Revalidate();
        }

        private void OpenBrowser(bool maps)
        {
            _browserForMaps = maps;
            _browserEntries = maps ? ContentFiles.ListMaps() : ContentFiles.ListScenarios();
            _browser.Clear();
            foreach (var entry in _browserEntries) _browser.AddItem(entry.ToString());
            _browserWindow.Title = maps ? "Open map" : "Open scenario";
            _browserWindow.PopupCentered(new Vector2I(520, 420));
        }

        private void OpenSelectedFromBrowser()
        {
            var selected = _browser.GetSelectedItems();
            if (selected.Length == 0) return;
            var entry = _browserEntries[selected[0]];

            if (_browserForMaps)
            {
                var map = ContentFiles.LoadMap(entry.Path, out var errors);
                if (map == null) { Toast($"Cannot open: {string.Join("; ", errors)}"); return; }

                _map = map;
                _cells = map.TryEnumerateCells(new List<string>()) ?? new HashSet<HexCoord>();
                // A built-in map is read-only: keep the document but forget the path, so Save writes a
                // user copy instead of pretending it can overwrite the PCK.
                _mapPath = entry.IsWritable ? entry.Path : null;
                _scenario.Map = _map.Id;
                PruneOffBoard();
            }
            else
            {
                var scenario = ContentFiles.LoadScenario(entry.Path, out var errors);
                if (scenario == null) { Toast($"Cannot open: {string.Join("; ", errors)}"); return; }

                var map = ContentFiles.LoadMapById(scenario.Map, out var mapErrors);
                if (map == null) { Toast($"Scenario loaded but its map is missing: {string.Join("; ", mapErrors)}"); return; }

                _scenario = scenario;
                _map = map;
                _cells = map.TryEnumerateCells(new List<string>()) ?? new HashSet<HexCoord>();
                _scenarioPath = entry.IsWritable ? entry.Path : null;
                // The map came from a real file too — remember its path when it is a writable one, so the
                // title bar does not claim an untouched map is unsaved.
                var mapEntry = ContentFiles.ListMaps().FirstOrDefault(m => m.Id == map.Id);
                _mapPath = mapEntry is { IsWritable: true } ? mapEntry.Path : null;
            }

            _selectedUnit = -1;
            _browserWindow.Hide();
            Toast($"Opened {entry.Name}.");
            AfterEdit();
            FitToBoard();
        }

        private void DeleteSelectedFromBrowser()
        {
            var selected = _browser.GetSelectedItems();
            if (selected.Length == 0) return;
            var entry = _browserEntries[selected[0]];

            if (!entry.IsWritable) { Toast("Built-in content cannot be deleted."); return; }
            if (!ContentFiles.Delete(entry.Path)) { Toast("Delete failed."); return; }

            Toast($"Deleted {entry.Name}.");
            OpenBrowser(_browserForMaps);
        }

        /// <summary>Duplicates whichever document the current mode is about, so "make a variant of this
        /// scenario on the same map" does not also fork the map.</summary>
        private void Duplicate()
        {
            if (_mode == Mode.Map)
            {
                _map.Id += "-copy";
                _map.Name += " (copy)";
                _mapPath = null;
                _scenario.Map = _map.Id;
                Toast($"Map duplicated as '{_map.Id}'. The open scenario now points at the copy; "
                    + "'Save map' writes it as a new file.");
            }
            else
            {
                _scenario.Id += "-copy";
                _scenario.Name += " (copy)";
                _scenarioPath = null;
                Toast($"Scenario duplicated as '{_scenario.Id}' on the same map. "
                    + "'Save scenario' writes it as a new file.");
            }
            RebuildPalette();
            AfterEdit();
        }

        private void Playtest()
        {
            NormalizeShape();
            var result = ScenarioBuilder.Build(_scenario, _map);
            if (!result.Ok)
            {
                Toast($"Cannot playtest: {string.Join("; ", result.Errors)}");
                return;
            }

            // Hand over the working documents, NOT a file path — the point of playtest-from-editor is to
            // try unsaved edits. The draft is already on disk, so a crash in the battle loses nothing.
            IronHex.VS.Godot.BattleScene.PendingMap = _map;
            IronHex.VS.Godot.BattleScene.PendingScenario = _scenario;
            IronHex.VS.Godot.BattleScene.ReturnScenePath = SceneFilePath;
            GetTree().ChangeSceneToFile("res://scenes/vs-battle/BattleScene.tscn");
        }

        // ══ UI construction ══════════════════════════════════════════════════

        private void BuildUi()
        {
            var ui = new CanvasLayer { Name = "UI" };
            AddChild(ui);

            ui.AddChild(BuildTopBar());
            ui.AddChild(BuildLeftPanel());
            ui.AddChild(BuildRightPanel());
            ui.AddChild(BuildBottomPanel());

            _dialog = new AcceptDialog { Title = "Map editor", Unresizable = false };
            ui.AddChild(_dialog);

            BuildBrowserWindow(ui);
        }

        private Control BuildTopBar()
        {
            var panel = new PanelContainer
            {
                AnchorRight = 1f,
                OffsetBottom = TopBarHeight,
                MouseFilter = Control.MouseFilterEnum.Stop,
            };

            var row = new HBoxContainer();
            panel.AddChild(row);

            var mapTab = new Button { Text = "Map", ToggleMode = true, ButtonPressed = true };
            var scenarioTab = new Button { Text = "Scenario", ToggleMode = true };
            mapTab.Pressed += () =>
            {
                _mode = Mode.Map; mapTab.ButtonPressed = true; scenarioTab.ButtonPressed = false;
                _tool = Tool.Foundation; RebuildPalette(); RefreshInspector(); QueueRedraw();
            };
            scenarioTab.Pressed += () =>
            {
                _mode = Mode.Scenario; scenarioTab.ButtonPressed = true; mapTab.ButtonPressed = false;
                _tool = Tool.Unit; RebuildPalette(); RefreshInspector(); QueueRedraw();
            };
            row.AddChild(mapTab);
            row.AddChild(scenarioTab);
            row.AddChild(new VSeparator());

            row.AddChild(MakeButton("New", () => NewMap()));
            row.AddChild(MakeButton("Open map", () => OpenBrowser(true)));
            row.AddChild(MakeButton("Open scenario", () => OpenBrowser(false)));
            row.AddChild(MakeButton("Save map", SaveMapDocument));
            row.AddChild(MakeButton("Save scenario", SaveScenarioDocument));
            row.AddChild(MakeButton("Duplicate", Duplicate));
            row.AddChild(new VSeparator());
            row.AddChild(MakeButton("▶ Playtest", Playtest));
            row.AddChild(new VSeparator());

            row.AddChild(MakeButton("−", () => ZoomAt(BoardCentre(), 1f / ZoomStep)));
            row.AddChild(MakeButton("+", () => ZoomAt(BoardCentre(), ZoomStep)));
            row.AddChild(MakeButton("Fit", FitToBoard));
            _zoomLabel = new Label { Text = "", VerticalAlignment = VerticalAlignment.Center };
            row.AddChild(_zoomLabel);
            row.AddChild(new VSeparator());

            _titleLabel = new Label { Text = "", VerticalAlignment = VerticalAlignment.Center };
            row.AddChild(_titleLabel);

            return panel;
        }

        private Control BuildLeftPanel()
        {
            var panel = new PanelContainer
            {
                OffsetTop = TopBarHeight,
                OffsetRight = LeftPanelWidth,
                AnchorBottom = 1f,
                OffsetBottom = -BottomPanelHeight,
                MouseFilter = Control.MouseFilterEnum.Stop,
            };

            var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            panel.AddChild(scroll);

            _palette = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            scroll.AddChild(_palette);
            return panel;
        }

        private Control BuildRightPanel()
        {
            var panel = new PanelContainer
            {
                AnchorLeft = 1f, AnchorRight = 1f, AnchorBottom = 1f,
                OffsetLeft = -RightPanelWidth,
                OffsetTop = TopBarHeight,
                OffsetBottom = -BottomPanelHeight,
                MouseFilter = Control.MouseFilterEnum.Stop,
            };

            var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            panel.AddChild(scroll);

            _inspector = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            scroll.AddChild(_inspector);
            return panel;
        }

        private Control BuildBottomPanel()
        {
            var panel = new PanelContainer
            {
                AnchorTop = 1f, AnchorRight = 1f, AnchorBottom = 1f,
                OffsetTop = -BottomPanelHeight,
                MouseFilter = Control.MouseFilterEnum.Stop,
            };

            _validation = new RichTextLabel { BbcodeEnabled = true, ScrollFollowing = false, FitContent = false };
            panel.AddChild(_validation);
            return panel;
        }

        private void BuildBrowserWindow(CanvasLayer ui)
        {
            _browserWindow = new Window { Title = "Open", Visible = false, Unresizable = false };
            _browserWindow.CloseRequested += () => _browserWindow.Hide();
            ui.AddChild(_browserWindow);

            var box = new VBoxContainer { AnchorRight = 1f, AnchorBottom = 1f };
            _browserWindow.AddChild(box);

            _browser = new ItemList { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            _browser.ItemActivated += _ => OpenSelectedFromBrowser();
            box.AddChild(_browser);

            var row = new HBoxContainer();
            row.AddChild(MakeButton("Open", OpenSelectedFromBrowser));
            row.AddChild(MakeButton("Delete", DeleteSelectedFromBrowser));
            row.AddChild(MakeButton("Cancel", () => _browserWindow.Hide()));
            box.AddChild(row);
        }

        private static Button MakeButton(string text, Action onPressed)
        {
            var b = new Button { Text = text };
            b.Pressed += onPressed;
            return b;
        }

        private void Toast(string message)
        {
            _dialog.DialogText = message;
            _dialog.PopupCentered();
        }

        // ══ Palette ══════════════════════════════════════════════════════════

        private void RebuildPalette()
        {
            foreach (var child in _palette.GetChildren()) child.QueueFree();

            if (_mode == Mode.Map) BuildMapPalette();
            else BuildScenarioPalette();
        }

        private void BuildMapPalette()
        {
            _palette.AddChild(Header("Board"));

            var radiusRow = new HBoxContainer();
            radiusRow.AddChild(new Label { Text = "Radius" });
            var radius = new SpinBox { MinValue = 1, MaxValue = 12, Value = CurrentRadius(), Step = 1 };
            radius.ValueChanged += v =>
            {
                _cells = new HashSet<HexCoord>(HexGrid.Disk(HexCoord.Zero, (int)v));
                PruneOffBoard();
                AfterEdit();
                FitToBoard(); // a deliberate size change should reframe; brush strokes should not
            };
            radiusRow.AddChild(radius);
            _palette.AddChild(radiusRow);

            _palette.AddChild(ToolButton("Cut / restore hex", Tool.Footprint));

            _palette.AddChild(Header("Foundation"));
            var defaultRow = new HBoxContainer();
            defaultRow.AddChild(new Label { Text = "Default" });
            var defaultPick = EnumPicker<FoundationType>((int)_map.DefaultFoundation, v =>
            {
                _map.DefaultFoundation = (FoundationType)v;
                AfterEdit();
            });
            defaultRow.AddChild(defaultPick);
            _palette.AddChild(defaultRow);

            foreach (FoundationType f in Enum.GetValues<FoundationType>())
            {
                var local = f;
                _palette.AddChild(BrushButton(f.ToString(), FoundationColor(f), () =>
                {
                    _tool = Tool.Foundation; _foundationBrush = local; RefreshInspector();
                }));
            }

            _palette.AddChild(Header("Cover"));
            foreach (CoverType c in Enum.GetValues<CoverType>())
            {
                var local = c;
                string label = c == CoverType.None ? "None (clear)" : $"{c} [{CoverTag(c)}]";
                _palette.AddChild(BrushButton(label, CoverColor(c), () =>
                {
                    _tool = Tool.Cover; _coverBrush = local; RefreshInspector();
                }));
            }

            var facingRow = new HBoxContainer();
            facingRow.AddChild(new Label { Text = "Trench facing" });
            var facing = new SpinBox { MinValue = 0, MaxValue = 5, Value = _trenchFacing, Step = 1 };
            facing.ValueChanged += v => _trenchFacing = (int)v;
            facingRow.AddChild(facing);
            _palette.AddChild(facingRow);

            _palette.AddChild(Header("Deploy zones"));
            _palette.AddChild(ToolButton("Player zone", Tool.DeployPlayer));
            _palette.AddChild(ToolButton("AI zone", Tool.DeployAi));

            _palette.AddChild(Hint("Left-click paints, right-click clears the hex, drag paints a stroke."));
            _palette.AddChild(Hint(CameraHint));
        }

        private void BuildScenarioPalette()
        {
            _palette.AddChild(Header("Place unit"));

            var classRow = new HBoxContainer();
            classRow.AddChild(new Label { Text = "Class" });
            classRow.AddChild(EnumPicker<TankClass>((int)_unitClass, v => _unitClass = (TankClass)v));
            _palette.AddChild(classRow);

            var teamRow = new HBoxContainer();
            teamRow.AddChild(new Label { Text = "Team" });
            teamRow.AddChild(EnumPicker<Team>((int)_unitTeam, v => _unitTeam = (Team)v));
            _palette.AddChild(teamRow);

            _palette.AddChild(ToolButton("Place / select", Tool.Unit));

            _palette.AddChild(Header("Battle"));
            _palette.AddChild(TextField("Scenario name", _scenario.Name, t => { _scenario.Name = t; Revalidate(); }));
            _palette.AddChild(TextField("Scenario id", _scenario.Id, t => { _scenario.Id = t; Revalidate(); }));
            _palette.AddChild(TextField("Briefing", _scenario.Briefing, t => _scenario.Briefing = t));

            var sandbox = new CheckBox { Text = "Sandbox bench", ButtonPressed = _scenario.Sandbox };
            sandbox.Toggled += on => { _scenario.Sandbox = on; AfterEdit(); };
            _palette.AddChild(sandbox);

            var pinned = new CheckBox { Text = "Pin the RNG seed", ButtonPressed = _scenario.Seed.HasValue };
            var seedField = new SpinBox
            {
                MinValue = 0, MaxValue = 9_007_199_254_740_991d, Step = 1,
                Value = _scenario.Seed ?? 0UL, Editable = _scenario.Seed.HasValue,
            };
            pinned.Toggled += on =>
            {
                seedField.Editable = on;
                _scenario.Seed = on ? (ulong)seedField.Value : null;
                AfterEdit();
            };
            seedField.ValueChanged += v => { if (pinned.ButtonPressed) { _scenario.Seed = (ulong)v; AfterEdit(); } };
            _palette.AddChild(pinned);
            _palette.AddChild(seedField);

            var victoryRow = new HBoxContainer();
            victoryRow.AddChild(new Label { Text = "Victory" });
            victoryRow.AddChild(EnumPicker<VictoryKind>((int)_scenario.Victory.Kind, v =>
            {
                _scenario.Victory.Kind = (VictoryKind)v;
                AfterEdit();
            }));
            _palette.AddChild(victoryRow);

            _palette.AddChild(Hint("Click a hex to place, click a tank to select. 1-6 rotates the hull, "
                                 + "Delete removes, right-click erases."));
            _palette.AddChild(Hint(CameraHint));
        }

        // ══ Inspector ════════════════════════════════════════════════════════

        private void RefreshInspector()
        {
            foreach (var child in _inspector.GetChildren()) child.QueueFree();

            _inspector.AddChild(Header("Map"));
            _inspector.AddChild(TextField("Map name", _map.Name, t => { _map.Name = t; Revalidate(); }));
            _inspector.AddChild(TextField("Map id", _map.Id, t => { _map.Id = t; _scenario.Map = t; Revalidate(); }));
            _inspector.AddChild(new Label { Text = $"{_cells.Count} hexes · {_map.Foundation.Count} foundation · {_map.Cover.Count} cover" });

            if (_mode == Mode.Scenario && _selectedUnit >= 0 && _selectedUnit < _scenario.Units.Count)
                BuildUnitInspector(_scenario.Units[_selectedUnit], _selectedUnit);
            else if (_mode == Mode.Scenario)
                _inspector.AddChild(Hint("Select a tank on the board to edit its condition."));
        }

        private void BuildUnitInspector(ScenarioUnit unit, int index)
        {
            _inspector.AddChild(Header($"Unit {index}  ({unit.Class} {unit.Team})"));
            _inspector.AddChild(new Label { Text = $"at {unit.At} · hull facing {unit.Facing}" });
            _inspector.AddChild(Hint("Id is the list index — the sim keys units by it, so it is not editable."));

            var facingRow = new HBoxContainer();
            facingRow.AddChild(new Label { Text = "Facing" });
            var facing = new SpinBox { MinValue = 0, MaxValue = 5, Value = unit.Facing, Step = 1 };
            facing.ValueChanged += v => { unit.Facing = (int)v; AfterEdit(); };
            facingRow.AddChild(facing);
            _inspector.AddChild(facingRow);

            // HP uses the sentinel convention: -1 Destroyed, 0 Disabled, >0 Active. "Default" means the
            // class maximum, which is why the override is opt-in rather than a plain number field.
            _inspector.AddChild(NullableIntField("HP override", unit.Hp, VsConfig.MaxHp[(int)unit.Class],
                                                 -1, 99, v => { unit.Hp = v; AfterEdit(); }));
            _inspector.AddChild(NullableIntField("MP override", unit.Mp, VsConfig.MaxMp[(int)unit.Class],
                                                 0, 99, v => { unit.Mp = v; AfterEdit(); }));

            _inspector.AddChild(Header("Ammo"));
            var emptyRack = new CheckBox
            {
                Text = "Empty rack (all types 0)",
                ButtonPressed = unit.Ammo is { Ap: 0, Heat: 0, He: 0, Apfsds: 0 },
            };
            emptyRack.Toggled += on =>
            {
                // An empty rack cannot produce an Ammo Detonation — the firebreak in the chain bench. It is
                // the only ammo edit common enough to deserve a one-click control.
                unit.Ammo = on ? new AmmoLoadout { Ap = 0, Heat = 0, He = 0, Apfsds = 0 } : null;
                AfterEdit();
            };
            _inspector.AddChild(emptyRack);

            _inspector.AddChild(Header("Starting status"));
            var status = unit.Status ??= new UnitStatus();
            _inspector.AddChild(Toggle("Suppressed", status.Suppressed, on => { status.Suppressed = on; AfterEdit(); }));
            _inspector.AddChild(Toggle("Track damaged", status.TrackDamaged, on => { status.TrackDamaged = on; AfterEdit(); }));
            _inspector.AddChild(Toggle("Ambush blocked", status.AmbushBlocked, on => { status.AmbushBlocked = on; AfterEdit(); }));

            var fireRow = new HBoxContainer();
            fireRow.AddChild(new Label { Text = "Fire turns" });
            var fire = new SpinBox { MinValue = 0, MaxValue = VsConfig.FireMaxTurns, Value = status.Fire, Step = 1 };
            fire.ValueChanged += v => { status.Fire = (int)v; AfterEdit(); };
            fireRow.AddChild(fire);
            _inspector.AddChild(fireRow);

            _inspector.AddChild(Header("Breached plates"));
            foreach (ArmorPlate plate in Enum.GetValues<ArmorPlate>())
            {
                var local = plate;
                bool on = unit.BreachedPlates?.Contains(plate) ?? false;
                _inspector.AddChild(Toggle(plate.ToString(), on, isOn =>
                {
                    unit.BreachedPlates ??= new List<ArmorPlate>();
                    if (isOn) { if (!unit.BreachedPlates.Contains(local)) unit.BreachedPlates.Add(local); }
                    else unit.BreachedPlates.Remove(local);
                    if (unit.BreachedPlates.Count == 0) unit.BreachedPlates = null;
                    AfterEdit();
                }));
            }

            _inspector.AddChild(MakeButton("Delete unit", () =>
            {
                _scenario.Units.RemoveAt(index);
                _selectedUnit = -1;
                AfterEdit();
            }));
        }

        // ══ Small widget helpers ═════════════════════════════════════════════

        private int CurrentRadius()
        {
            int radius = 1;
            foreach (var c in _cells) radius = Math.Max(radius, HexGrid.Distance(HexCoord.Zero, c));
            return radius;
        }

        private const string CameraHint =
            "Camera: wheel zooms at the cursor, middle-drag or arrow keys pan, +/- zoom, F or Home refits the board.";

        private static Label Header(string text)
            => new() { Text = text.ToUpperInvariant(), Modulate = new Color(0.75f, 0.82f, 0.92f) };

        private static Label Hint(string text)
            => new() { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(0.65f, 0.67f, 0.70f) };

        private Button ToolButton(string text, Tool tool)
            => MakeButton(text, () => { _tool = tool; RefreshInspector(); });

        private static Button BrushButton(string text, Color swatch, Action onPressed)
        {
            var b = MakeButton(text, onPressed);
            b.Modulate = swatch.Lightened(0.35f);
            return b;
        }

        private static OptionButton EnumPicker<T>(int selected, Action<int> onChanged) where T : struct, Enum
        {
            var picker = new OptionButton();
            var values = Enum.GetValues<T>();
            foreach (var v in values) picker.AddItem(v.ToString(), Convert.ToInt32(v));
            picker.Select(Array.IndexOf(values, (T)Enum.ToObject(typeof(T), selected)));
            picker.ItemSelected += idx => onChanged(picker.GetItemId((int)idx));
            return picker;
        }

        private static Control TextField(string label, string value, Action<string> onChanged)
        {
            var box = new VBoxContainer();
            box.AddChild(new Label { Text = label });
            var edit = new LineEdit { Text = value };
            edit.TextChanged += t => onChanged(t);
            box.AddChild(edit);
            return box;
        }

        private static CheckBox Toggle(string label, bool value, Action<bool> onChanged)
        {
            var cb = new CheckBox { Text = label, ButtonPressed = value };
            cb.Toggled += on => onChanged(on);
            return cb;
        }

        /// <summary>A checkbox that opts into an override plus the value itself. Off means "use the class
        /// default", which is a genuinely different thing from "the default value typed out" — the file
        /// stays free of numbers that would silently stop tracking a balance change.</summary>
        private static Control NullableIntField(string label, int? value, int fallback, int min, int max, Action<int?> onChanged)
        {
            var box = new VBoxContainer();
            var toggle = new CheckBox { Text = label, ButtonPressed = value.HasValue };
            var spin = new SpinBox { MinValue = min, MaxValue = max, Step = 1, Value = value ?? fallback, Editable = value.HasValue };

            toggle.Toggled += on =>
            {
                spin.Editable = on;
                onChanged(on ? (int)spin.Value : null);
            };
            spin.ValueChanged += v => { if (toggle.ButtonPressed) onChanged((int)v); };

            box.AddChild(toggle);
            box.AddChild(spin);
            return box;
        }
    }
}
