// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: Does axis-locked deterministic combat feel like "I planned that kill"?
// Date: 2026-06-01
// Setup: Project Settings → Application → Run → Main Scene → res://scenes/vs-battle/BattleScene.tscn

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using IronHex.Foundation;
using IronHex.VS.Core;
using IronHex.VS.Core.Content;
using IronHex.VS.Ai;

namespace IronHex.VS.Godot
{
	public partial class BattleScene : Node2D
	{
		// ── Layout ────────────────────────────────────────────────────────────
		private float HexSize   = 44f;         // per-scenario zoom (scaled in InitBattle so any board radius fits)
		private const float OriginX   = 512f;
		private const float OriginY   = 340f;
		private int   _boardRadius   = 3;      // set per scenario (radius-2 was too cramped for the flanking cycle)
		private int   _scenarioIndex = 0;      // current scenario (number keys 0-9 switch); all are live hotseat
		private float _panX          = 0f;     // camera pan (arrow keys); added to the board origin
		private float _panY          = 0f;

		// ── Colors ────────────────────────────────────────────────────────────
		private static readonly Color ColHexDefault  = new(0.22f, 0.25f, 0.30f, 1f);
		private static readonly Color ColHexBorder   = new(0.30f, 0.35f, 0.40f, 1f);
		private static readonly Color ColLosBlocker  = new(0.40f, 0.35f, 0.25f, 1f);
		private static readonly Color ColSelected    = new(0.16f, 0.62f, 0.72f, 0.6f); // player cyan (reachable-hex tint / strip)
		private static readonly Color ColSelectRing  = new(1.00f, 0.84f, 0.20f, 0.98f); // gold reticle — the tank YOU picked
		private static readonly Color ColSelectGlow  = new(1.00f, 0.84f, 0.20f, 0.14f); // faint gold fill under the selected tank
		private static readonly Color ColMovable     = new(0.16f, 0.62f, 0.72f, 0.25f);
		private static readonly Color ColShootable   = new(0.78f, 0.25f, 0.25f, 0.5f); // enemy red
		private static readonly Color ColFfTarget    = new(0.90f, 0.62f, 0.15f, 0.5f); // friendly-fire amber
		private static readonly Color ColAmmoSel     = new(0.98f, 0.90f, 0.45f, 1f);   // selected shell (bright)
		private static readonly Color ColAmmoDim     = new(0.62f, 0.66f, 0.72f, 0.9f);  // loaded but not selected
		private static readonly Color ColAmmoOut     = new(0.80f, 0.32f, 0.30f, 0.85f); // rack empty (red)
		// Color encodes SIDE (player vs enemy). Shape encodes CLASS (see DrawUnits).
		private static readonly Color ColPlayerBody  = new(0.20f, 0.52f, 0.82f, 1f); // blue = ours
		private static readonly Color ColPlayerTrim  = new(0.40f, 0.72f, 1.00f, 1f); // lighter blue accent
		private static readonly Color ColEnemyBody   = new(0.0f, 0.0f, 0.0f, 1f); // black = enemy
		private static readonly Color ColEnemyTrim   = new(1.00f, 0.50f, 0.40f, 1f); // lighter red accent
		private static readonly Color ColDisabled    = new(0.45f, 0.45f, 0.45f, 0.6f);
		private static readonly Color ColHpBar       = new(0.20f, 0.75f, 0.30f, 1f);
		private static readonly Color ColHpLow       = new(0.80f, 0.30f, 0.20f, 1f);

		// ── Battle objects ────────────────────────────────────────────────────
		private BattleState      _state;
		private TurnOrchestrator _orch;
		private CombatResolver   _combat;
		private TerrainBoard     _terrain;
		// The side-phase currently in progress (IGOUGO). When it flips, the side that just finished
		// resolves its Reaction Fire (turn-structure.md §Phase 1a — twice per round). null = round over.
		private Team?            _currentSidePhase;

		// ── Interaction state ─────────────────────────────────────────────────
		private int?             _selectedId;
		// Per-tank loaded shell (T toggles the active unit's own choice; each tank remembers it). Defaults to AP.
		private readonly Dictionary<int, AmmoType> _ammoSel = new();
		private AmmoType SelAmmo(int id) => _ammoSel.TryGetValue(id, out var a) ? a : AmmoType.Ap;
		private int              _pendingFfTarget = -1; // ally awaiting a confirming 2nd click (friendly-fire guard)
		private List<GameAction> _legalActions = new();
		private string           _message      = "Click your active (highlighted) tank to select it. Bright edge = front armor; dark-red edge = weak rear.";
		private bool             _battleOver;

		// ── Label for status ─────────────────────────────────────────────────
		private Label _statusLabel;
		private Label _logLabel;

		// ── Animation / pacing state ──────────────────────────────────────────
		private double  _pulseT;                 // drives active-unit pulse
		private bool    _animating;              // projectile in flight
		private double  _animT;                  // 0..1 projectile progress
		private Vector2 _animFrom, _animTo;
		private ShotResult _animResult;
		private bool    _showImpact;
		private double  _impactT;
		private const double AnimDur    = 0.32;  // projectile flight seconds
		private const double ImpactDur  = 0.25;  // impact flash seconds

		// ── Ricochet bounce animation (reflected round flight, CD-COMBAT-RICOCHET) ─
		private bool    _bounced;        // current shot reflected off the primary target
		private bool    _bounceFlying;   // reflected projectile in flight along the reflection axis
		private double  _bounceFlyT;     // 0..1 reflected-flight progress
		private Vector2 _bounceFrom, _bounceTo;  // reflected-flight endpoints (pixels)
		private bool    _bounceImpact;   // secondary impact flash playing
		private double  _bounceImpactT;
		private bool    _bounceHit;      // reflected round actually struck a tank (vs lost to space/wall)

		// ── Over-penetration through-round animation (CD-COMBAT-OVERPEN) ──────
		private bool    _passThrough;    // current shot punched clean through the primary target
		private bool    _passFlying;     // through-round in flight along the firing axis
		private double  _passFlyT;       // 0..1 through-flight progress
		private Vector2 _passFrom, _passTo; // through-flight endpoints (pixels)
		private bool    _passImpact;     // through-round secondary impact flash
		private double  _passImpactT;
		private bool    _passDone;       // through sequence already played this shot (guard)

		// ── Death sync (keep a destroyed tank on the board until its blast finishes) ─
		// The sim resolves a kill instantly (HP=−1) BEFORE the animation plays, so without this a
		// destroyed tank vanished mid-flight and the explosion played over an empty hex. Units killed
		// by the current shot stay visible (alive until the blow lands, then a fading wreck) and are
		// only removed when the shot's whole visual sequence ends.
		private readonly HashSet<int> _pendingDeaths = new(); // killed by the current shot, still animating
		private readonly HashSet<int> _hiddenDead    = new(); // death animation done → removed from the board

		// ── Ammo Detonation blast (CD-COMBAT-NO-CRIT §3.10) ───────────────────
		private bool      _detonating;            // detonation fireball(s) playing
		private double    _detonT;                // counts DetonDur → 0
		// Every tank this shot detonates gets its own fireball, all played together at the end of the
		// trajectory: the primary target, the over-penetration victim, AND the ricochet bounce target can
		// each cook off in one shot (e.g. a Heavy skewers a Light AND overkills the Light behind it).
		private readonly List<int> _detonUnits = new();
		private const double DetonDur = 0.6;      // detonation blast seconds (longer than a normal impact)

		// ── Movement animation (slide between hexes) ──────────────────────────
		private int     _moveAnimId = -1;       // unit currently sliding, or -1
		private Vector2 _moveFrom, _moveTo;
		private double  _moveT;
		private Queue<HexCoord> _movePath;      // remaining steps for a multi-hex move
		private const double MoveDur = 0.16;    // seconds per hex

		// ── Reaction Fire interrupt (ambush fires the instant a mover crosses the axis) ──────
		// When the sliding unit steps into a hex covered by one or more enemy ambush axes, its remaining
		// path is halted and every covering ambusher fires in turn (each animated via StartShot). The queue
		// chains through FinishShotResolution so the shots play one after another.
		private readonly Queue<int> _reactionQueue = new();
		private int _reactionTargetId = -1;     // the mover being reacted upon (-1 = none pending)
		private int _suspendedMoveId  = -1;     // mover whose remaining path is paused during a reaction volley
												// (drive-through is a risk — it RESUMES if the mover survives)

		// ── Turret aim animation (rotate-to-bear before firing) ───────────────
		private bool    _aiming;                // turret rotating onto target
		private int     _aimId = -1;            // attacker whose turret is aimed (aim+flight+impact)
		private int     _shotAtkId = -1;        // attacker/target of the shot currently animating (for the info panel)
		private int     _shotTgtId = -1;
		private double  _aimT;
		private float   _aimFromAngle, _aimToAngle;
		private Vector2 _shotFrom, _shotTo;     // pending projectile endpoints
		private ShotResult _shotResult;
		private const double AimDur = 0.16;     // turret rotation seconds

		// ── Multi-hex movement (reachable set + path) ─────────────────────────
		private readonly Dictionary<HexCoord, int>      _reachableCost = new();
		private readonly Dictionary<HexCoord, HexCoord> _cameFrom      = new();

		// ── Debug: hex coordinate under the mouse cursor ──────────────────────
		private HexCoord? _hoverHex;

		// ── Ambush aiming (G arms; mouse picks the axis; RMB confirms) ────────
		private bool _ambushArming;      // true after G, awaiting an axis pick + RMB confirm
		private int  _ambushArmUnit = -1; // the unit being aimed
		private int  _ambushAimAxis  = -1; // the axis nearest the cursor (previewed, confirmed on RMB)

		// ── Push arming (V arms; next click on an adjacent enemy shoves it — combat-system.md §3.6) ──
		private bool _pushArming;        // true after V, awaiting a click on an adjacent enemy
		private int  _pushArmUnit = -1;  // the commanded unit that will shove
		private ulong     _battleSeed; // seed of the current battle (shown in HUD; randomized each InitBattle)

		// ── Playtest hand-off from the map editor ─────────────────────────────
		// Static because ChangeSceneToFile gives no way to pass arguments, and the editor hands over the
		// LIVE working documents rather than a path so unsaved edits can be tried. Cleared on return.

		/// <summary>Scenario to run instead of the ScenarioCatalog entry, or null for the bench catalogue.</summary>
		public static ScenarioDefinition? PendingScenario;

		/// <summary>Map the pending scenario is fought on. Must be set whenever PendingScenario is.</summary>
		public static MapDefinition? PendingMap;

		/// <summary>Scene to return to on Escape. Null = launched standalone, Escape does nothing.</summary>
		public static string? ReturnScenePath;

		private ScenarioDefinition? _authored; // non-null while playtesting authored content
		private MapDefinition? _authoredMap;

		public override void _Ready()
		{
			// Take ownership of the hand-off immediately: a restart (R) must re-run the authored scenario,
			// but a later standalone launch must not pick up a stale document.
			_authored    = PendingScenario;
			_authoredMap = PendingMap;
			PendingScenario = null;
			PendingMap = null;

			// HUD labels
			_statusLabel = new Label { Position = new Vector2(8, 8), Size = new Vector2(600, 30) };
			_logLabel    = new Label { Position = new Vector2(8, 36), Size = new Vector2(900, 80) };
			_statusLabel.AddThemeColorOverride("font_color", new Color(0.8f, 0.9f, 1f));
			_logLabel.AddThemeColorOverride("font_color",    new Color(0.6f, 0.7f, 0.8f));
			AddChild(_statusLabel);
			AddChild(_logLabel);

			InitBattle();
		}

		private void InitBattle()
		{
			if (_authored != null && _authoredMap != null) { InitAuthoredBattle(_authored, _authoredMap); return; }

			// Load the selected mechanic-bench scenario (ScenarioCatalog). Scenario 0 is the LIVE free-play
			// 3v3 (random seed, real AI, Reaction Fire active — the only board where Ambush works); 1+ are
			// scripted single-mechanic sandbox benches (Sandbox=true: enemies frozen, RF skipped) with pinned
			// seeds. Number keys 0-9 switch; R restarts the current one. The chosen seed is shown in the HUD.
			var sc = ScenarioCatalog.All[_scenarioIndex];
			ulong SEED          = sc.FixedSeed ?? unchecked((ulong)System.DateTime.UtcNow.Ticks * 0x9E37_79B9_7F4A_7C15UL);
			_battleSeed  = SEED;
			_boardRadius = sc.BoardRadius;
			// Scale the zoom so any board radius fits the fixed window (radius 3 → 44px, larger → smaller).
			HexSize = Mathf.Clamp(44f * 3f / _boardRadius, 14f, 44f);
			_panX = 0f; _panY = 0f; // recenter the camera on (re)load

			_pendingDeaths.Clear();
			_hiddenDead.Clear();

			var validCells  = HexGrid.Disk(HexCoord.Zero, _boardRadius);
			_terrain        = new TerrainBoard(validCells, sc.LosBlockers);

			var units = sc.BuildUnits();

			_combat = new CombatResolver();
			_state  = new BattleState(units, _terrain, new Pcg32(SEED));
			_orch   = new TurnOrchestrator(_state, _combat);

			_orch.RunPhase1SideOrder();
			_currentSidePhase = _orch.ActiveSide(); // first-mover side of round 1
			int lastIdx = ScenarioCatalog.All.Count - 1;
			_message = $"[{_scenarioIndex}] {sc.Name} — {sc.Hypothesis}   (HOTSEAT · 0-{lastIdx}=scenario · R=restart)";
			UpdateMessage();
			QueueRedraw();
		}

		/// <summary>
		/// Playtest path: run an authored scenario/map pair instead of the bench catalogue. Goes through
		/// ScenarioBuilder, so the battle sees exactly the state the editor's validation panel described —
		/// there is no second, divergent way to turn content into a BattleState.
		/// </summary>
		private void InitAuthoredBattle(ScenarioDefinition scenario, MapDefinition map)
		{
			var built = ScenarioBuilder.Build(scenario, map);
			if (!built.Ok)
			{
				// Should be unreachable: the editor refuses to launch a scenario that does not build. If it
				// happens anyway, say so on the HUD rather than crashing into a half-built board.
				_message = $"CANNOT PLAYTEST: {string.Join(" · ", built.Errors)}   (Esc=back to editor)";
				UpdateMessage();
				return;
			}

			_state       = built.State!;
			_terrain     = _state.Terrain;
			_battleSeed  = built.Seed;
			_boardRadius = 1;
			foreach (var cell in _terrain.Cells)
				_boardRadius = Mathf.Max(_boardRadius, HexGrid.Distance(HexCoord.Zero, cell));
			HexSize = Mathf.Clamp(44f * 3f / _boardRadius, 14f, 44f);
			_panX = 0f; _panY = 0f;

			_pendingDeaths.Clear();
			_hiddenDead.Clear();

			_combat = new CombatResolver();
			_orch   = new TurnOrchestrator(_state, _combat);
			_orch.RunPhase1SideOrder();
			_currentSidePhase = _orch.ActiveSide();

			string warn = built.Warnings.Count > 0 ? $"   ⚠ {built.Warnings.Count} unsimulated terrain note(s)" : "";
			_message = $"[playtest] {scenario.Name} — {scenario.Briefing}   (R=restart · Esc=back to editor){warn}";
			UpdateMessage();
			QueueRedraw();
		}

		// ── Input ─────────────────────────────────────────────────────────────

		public override void _UnhandledInput(InputEvent ev)
		{
			// R restarts the scenario at ANY time (even mid-battle or during AI turn).
			if (ev is InputEventKey rkey && rkey.Pressed && !rkey.Echo && rkey.Keycode == Key.R)
			{
				RestartBattle();
				return;
			}

			// Number keys 0-9 switch the mechanic-bench scenario at any time (ScenarioCatalog).
			if (ev is InputEventKey nkey && nkey.Pressed && !nkey.Echo)
			{
				int idx = nkey.Keycode switch
				{
					Key.Key0 => 0, Key.Key1 => 1, Key.Key2 => 2, Key.Key3 => 3, Key.Key4 => 4,
					Key.Key5 => 5, Key.Key6 => 6, Key.Key7 => 7, Key.Key8 => 8, Key.Key9 => 9,
					_ => -1,
				};
				if (idx >= 0 && idx < ScenarioCatalog.All.Count)
				{
					// Switching to a bench scenario abandons the authored playtest — otherwise R would snap
					// back to the editor's board and the number key would look like it did nothing.
					_authored = null;
					_authoredMap = null;
					_scenarioIndex = idx;
					RestartBattle();
					return;
				}
			}

			// Camera: mouse wheel zooms toward the cursor; arrow keys pan. Both work any time (even during
			// animations / AI turn) so you can inspect the board freely.
			if (ev is InputEventMouseButton wheel && wheel.Pressed)
			{
				if (wheel.ButtonIndex == MouseButton.WheelUp)   { ZoomAt(wheel.Position, 1.12f);      return; }
				if (wheel.ButtonIndex == MouseButton.WheelDown) { ZoomAt(wheel.Position, 1f / 1.12f); return; }
			}
			if (ev is InputEventKey ak && ak.Pressed)
			{
				const float pan = 48f; // pixels per press (auto-repeats while held)
				switch (ak.Keycode)
				{
					case Key.Left:  _panX += pan; QueueRedraw(); return;
					case Key.Right: _panX -= pan; QueueRedraw(); return;
					case Key.Up:    _panY += pan; QueueRedraw(); return;
					case Key.Down:  _panY -= pan; QueueRedraw(); return;
				}
			}

			// Debug: track the hex under the cursor (works any time, incl. AI turn).
			if (ev is InputEventMouseMotion mm)
			{
				var h = PixelToHex(mm.Position);
				bool changed = !Equals(h, _hoverHex);
				_hoverHex = h;
				// While arming an ambush, the cursor picks the fire axis: snap to whichever of the 6 axes best
				// points from the aiming tank toward the cursor's hex.
				if (_ambushArming && _ambushArmUnit >= 0 && h is HexCoord ah)
				{
					int aim = NearestAxis(_state.Units[_ambushArmUnit].Position, ah);
					if (aim >= 0 && aim != _ambushAimAxis) { _ambushAimAxis = aim; changed = true; }
				}
				if (changed) QueueRedraw();
				return;
			}

			// During any animation or the AI turn, ignore other player input.
			if (_animating || _showImpact || _bounceFlying || _bounceImpact || _detonating || _passFlying || _passImpact || _aiming || _moveAnimId >= 0) return;

			if (_battleOver)
			{
				if (ev is InputEventMouseButton rb && rb.Pressed) RestartBattle();
				return;
			}

			bool canAct = _orch.ActiveSide().HasValue;           // hotseat: input flows to whichever side is on the clock
			int activeId = ControlledId();                       // the unit the active player is commanding

			if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
			{
				if (!canAct) return;
				if (_ambushArming) { CancelAmbushArming("Ambush aim cancelled."); return; } // LMB aborts aiming
				var clickedHex = PixelToHex(mb.Position);
				if (clickedHex == null) return;
				if (_pushArming) { ResolvePushClick(clickedHex.Value); return; } // pick push target while arming
					HandleHexClick(clickedHex.Value); // LMB = select own unit / move
			}

			if (ev is InputEventMouseButton rmb && rmb.Pressed && rmb.ButtonIndex == MouseButton.Right)
			{
				if (!canAct) return;
				if (_ambushArming) { ConfirmAmbush(); return; } // RMB confirms the aimed ambush axis
				var clickedHex = PixelToHex(rmb.Position);
				if (clickedHex == null) return;
				if (_pushArming) { ResolvePushClick(clickedHex.Value); return; } // pick push target while arming
					HandleFireClick(clickedHex.Value); // RMB = fire at the tank under the cursor (enemy or ally)
			}

			if (ev is InputEventKey key && key.Pressed && !key.Echo)
			{
				if (!canAct) return;
				switch (key.Keycode)
				{
					case Key.Space:
						_orch.SubmitAction(new GameAction { Type = ActionType.EndTurn, ActorId = activeId });
						Deselect();
						break;
					case Key.Q: RotateActiveHull(activeId, -1); break;
					case Key.E: RotateActiveHull(activeId, +1); break;
					case Key.T: // cycle THIS unit's loaded shell AP→HEAT→HE→APFSDS→AP; each tank keeps its own
						_ammoSel[activeId] = SelAmmo(activeId) switch
						{
							AmmoType.Ap   => AmmoType.Heat,
							AmmoType.Heat => AmmoType.He,
							AmmoType.He   => AmmoType.Apfsds,
							_             => AmmoType.Ap,
						};
						if (_selectedId == activeId) SelectUnit(activeId); else UpdateMessage();
						QueueRedraw();
						break;
					case Key.X: ExtinguishActive(activeId); break;
					case Key.G: ToggleAmbushArming(activeId); break;
					case Key.V: TogglePushArming(activeId); break;
						case Key.Escape:
							// Escape unwinds one level at a time: an armed action first, then the playtest.
							if (_ambushArming) CancelAmbushArming("Ambush aim cancelled.");
							else if (_pushArming) CancelPushArming("Push cancelled.");
							else if (ReturnScenePath is string back)
							{
								string target = back;
								ReturnScenePath = null;
								GetTree().ChangeSceneToFile(target);
							}
							break;
				}
			}
		}

		/// <summary>G — arm ambush AIMING for a unit (or cancel if already arming). While armed, the mouse
		/// picks the fire axis (nearest of 6 to the cursor) and RMB confirms (see <see cref="ConfirmAmbush"/>).
		/// Nothing is committed until confirmation, so the player can sweep the axis freely first.</summary>
		private void ToggleAmbushArming(int unitId)
		{
			if (_ambushArming) { CancelAmbushArming("Ambush aim cancelled."); return; }
			if (_pushArming) CancelPushArming(""); // mutually exclusive arming modes
			if (unitId < 0) { _message = "Select one of your tanks first."; QueueRedraw(); return; }
			ref var u = ref _state.Units[unitId];
			// Pre-check the hold-your-shot rule so the player gets feedback before aiming.
			if (!u.HasActionToken)
			{ _message = $"[{unitId}] already acted this turn — ambush holds your shot, so it needs an unspent action."; QueueRedraw(); return; }
			if (u.RackEmpty)
			{ _message = $"[{unitId}] out of ammo — nothing to lock for an ambush."; QueueRedraw(); return; }
			_ambushArming = true;
			_ambushArmUnit = unitId;
			_ambushAimAxis = _hoverHex is HexCoord h ? NearestAxis(u.Position, h) : u.Facing;
			if (_ambushAimAxis < 0) _ambushAimAxis = u.Facing;
			_message = $"[{unitId}] AMBUSH aim ({SelAmmo(unitId)}): move mouse to pick the fire axis, RMB to confirm, LMB/Esc to cancel.";
			QueueRedraw();
		}

		private void CancelAmbushArming(string msg)
		{
			_ambushArming = false; _ambushArmUnit = -1; _ambushAimAxis = -1;
			_message = msg;
			QueueRedraw();
		}

		/// <summary>RMB while aiming — commit the ambush along the previewed axis, locking the selected shell.
		/// Holds this turn's shot as a Reaction Fire interrupt (turn-structure.md) and ends the turn.</summary>
		private void ConfirmAmbush()
		{
			int unitId = _ambushArmUnit;
			if (unitId < 0) { CancelAmbushArming(""); return; }
			int axis = _ambushAimAxis;
			var (res, _) = _orch.SubmitAction(new GameAction
			{
				Type = ActionType.SetAmbush, ActorId = unitId, FacingAxis = axis, Ammo = SelAmmo(unitId),
			});
			_ambushArming = false; _ambushArmUnit = -1; _ambushAimAxis = -1;
			_message = res switch
			{
				ActionResult.Ok             => $"[{unitId}] AMBUSH set on axis {axis}, {SelAmmo(unitId)} locked — fires when an enemy crosses the line.",
				ActionResult.NoActionTokenRemaining => $"[{unitId}] already acted this turn — ambush needs an unspent action token.",
				ActionResult.OutOfAmmo      => $"[{unitId}] no {SelAmmo(unitId)} rounds to lock — press T to switch shell.",
				ActionResult.InvalidAxis    => $"[{unitId}] invalid fire axis.",
				ActionResult.IllegalTarget  => $"[{unitId}] cannot ambush (suppressed or ambush-blocked this round).",
				_                            => $"[{unitId}] cannot set ambush now.",
			};
			Deselect();
			QueueRedraw();
		}

		/// <summary>The hex axis (0–5) that best points from <paramref name="from"/> toward <paramref name="to"/>,
		/// by cube-vector dot product against the 6 unit directions. Returns -1 if <paramref name="to"/> equals
		/// <paramref name="from"/>.</summary>
		private static int NearestAxis(HexCoord from, HexCoord to)
		{
			int dq = to.Q - from.Q, dr = to.R - from.R, ds = to.S - from.S;
			if (dq == 0 && dr == 0 && ds == 0) return -1;
			int best = -1; double bestDot = double.NegativeInfinity;
			for (int a = 0; a < 6; a++)
			{
				HexCoord n = HexGrid.Neighbor(HexCoord.Zero, a);
				double dot = n.Q * dq + n.R * dr + n.S * ds;
				if (dot > bestDot) { bestDot = dot; best = a; }
			}
			return best;
		}

		/// <summary>Rotates the active unit's hull by one axis step (delta = ±1), costing AP per class.</summary>
		private void RotateActiveHull(int unitId, int delta)
		{
			ref var u = ref _state.Units[unitId];
			int newFacing = ((u.Facing + delta) % 6 + 6) % 6;
			var (res, _) = _orch.SubmitAction(new GameAction
			{
				Type = ActionType.Rotate, ActorId = unitId, FacingAxis = newFacing,
			});
			if (res == ActionResult.Ok)
			{
				_message = $"Rotated hull [{unitId}] → facing {newFacing}. MP={u.MpRemaining}";
				SelectUnit(unitId); // refresh legal actions + reachable (rotation can open new shots)
			}
			else if (res == ActionResult.InsufficientMp)
			{
				_message = $"[{unitId}] no MP left to rotate the hull.";
			}
			QueueRedraw();
		}

		/// <summary>"Потушить пожар" (X): spend the Action Token to clear the active unit's fire, if it is
		/// burning. Movement is unaffected — the trade is the shot.</summary>
		private void ExtinguishActive(int unitId)
		{
			ref var u = ref _state.Units[unitId];
			if (u.FireTurns <= 0) { _message = $"[{unitId}] not on fire."; QueueRedraw(); return; }
			var (res, _) = _orch.SubmitAction(new GameAction { Type = ActionType.Extinguish, ActorId = unitId });
			_message = res == ActionResult.Ok
				? $"[{unitId}] fire extinguished (action spent — no shot this turn). MP={u.MpRemaining}"
				: res == ActionResult.NoActionTokenRemaining ? $"[{unitId}] already acted — no action left to extinguish."
				                                            : $"[{unitId}] cannot extinguish.";
			SelectUnit(unitId); // refresh legal actions (the spent action token closes options)
			QueueRedraw();
		}

		/// <summary>V — arm PUSH for a unit (or cancel if already arming). While armed, the next LMB/RMB on
		/// an ADJACENT enemy shoves it one hex along the pusher→target axis (combat-system.md §3.6). Nothing
		/// is committed until the click, so the player can pick which neighbour to shove.</summary>
		private void TogglePushArming(int unitId)
		{
			if (_pushArming) { CancelPushArming("Push cancelled."); return; }
			if (_ambushArming) CancelAmbushArming(""); // mutually exclusive arming modes
			ref var u = ref _state.Units[unitId];
			if (!u.IsActive || !u.HasActionToken)
			{
				_message = $"[{unitId}] cannot push — its action is already spent this turn.";
				QueueRedraw();
				return;
			}
			_pushArming = true;
			_pushArmUnit = unitId;
			_message = $"PUSH [{unitId}]: click an ADJACENT enemy to shove it (Esc cancels).";
			QueueRedraw();
		}

		private void CancelPushArming(string msg)
		{
			_pushArming = false; _pushArmUnit = -1;
			if (msg.Length > 0) _message = msg;
			QueueRedraw();
		}

		/// <summary>Resolve a push while arming: the clicked hex must hold an ADJACENT tank the commanded unit is
		/// strictly heavier than (weight precondition, §3.6). Push resolution — target displacement, pusher
		/// advance into the vacated hex, ambush-break, and push-into-overwatch reaction — happens synchronously
		/// inside the orchestrator; the scene just refreshes. (Out-pushing an equal/heavier tank is gated behind
		/// the Ram upgrade, not modelled in the VS.)</summary>
		private void ResolvePushClick(HexCoord hex)
		{
			int unit = _pushArmUnit;
			CancelPushArming("");
			if (unit < 0) return;
			int tgt = UnitIdAt(hex);
			if (tgt < 0 || tgt == unit) { _message = "No push target there."; QueueRedraw(); return; }
			if (HexGrid.Distance(_state.Units[unit].Position, hex) != 1)
			{
				_message = "Push target must be adjacent."; QueueRedraw(); return;
			}
			if (VsConfig.Weight[(int)_state.Units[unit].Class] - VsConfig.Weight[(int)_state.Units[tgt].Class] < 1)
			{
				_message = $"[{unit}] too light to push [{tgt}] (needs a heavier class)."; QueueRedraw(); return;
			}

			var (res, _) = _orch.SubmitAction(new GameAction { Type = ActionType.Push, ActorId = unit, TargetId = tgt });
			_message = res == ActionResult.Ok
				? $"Pushed [{tgt}] (action spent — no shot this turn). MP={_state.Units[unit].MpRemaining}"
				: $"Push failed: {res}.";
			SelectUnit(unit); // refresh legal actions + reachable after the shove
			QueueRedraw();
		}

		/// <summary>LMB — SELECT / MOVE only. Firing is on RMB (see <see cref="HandleFireClick"/>), so the
		/// player can command any own tank (including one they intend to friendly-fire) without a click
		/// ambiguity between "select this tank" and "shoot this tank".</summary>
		private void HandleHexClick(HexCoord hex)
		{
			if (!_orch.ActiveSide().HasValue) return; // only while a side-phase is in progress (hotseat: either side)

			int activeId = ControlledId();

			// Any LMB click cancels a pending friendly-fire confirmation armed by a prior RMB.
			_pendingFfTarget = -1;

			// 1. Select ANY own PENDING unit (free squad orchestration — turn-structure.md Rule 3):
			//    click its hex → command it.
			int clicked = UnitIdAt(hex);
			if (clicked >= 0 && clicked != activeId)
			{
				ref var cu = ref _state.Units[clicked];
				if (IsActiveSide(cu) && cu.IsActive && !cu.HasActed)
				{
					SelectUnit(clicked);
					string actState = cu.HasActionToken ? "ready" : "spent";
					_message = $"Selected [{clicked}] {VsConfig.ClassName[(int)cu.Class]} — MP {cu.MpRemaining}/{cu.MaxMp}, action {actState}";
					QueueRedraw();
					return;
				}
			}

			// 2. Multi-hex MOVE — click any reachable hex; the commanded unit paths there, spending AP per step.
			if (_selectedId == activeId && _reachableCost.ContainsKey(hex))
			{
				ExecutePath(activeId, hex);
				return;
			}

			// 3. Click the commanded unit's own hex, or empty ground → (re)select the commanded unit.
			SelectUnit(activeId);
		}

		/// <summary>RMB — the commanded unit FIRES at the tank under the cursor (enemy OR ally). An enemy
		/// fires on a single right-click; a friendly target warns on the first right-click and fires on a
		/// confirming second right-click (guards against sacrificing your own tank on a misclick). Friendly
		/// fire is a deliberate gambit — bank-shot ricochets off an ally, or a sacrifice play.</summary>
		private void HandleFireClick(HexCoord hex)
		{
			if (!_orch.ActiveSide().HasValue) return;
			int activeId = ControlledId();
			if (activeId < 0) return;

			// A legal shot at this hex from the commanded unit? (_legalActions is kept in sync with the
			// commanded unit and already includes allies as targets — allowFriendlyFire:true in SelectUnit.)
			var shootAction = _legalActions.FirstOrDefault(a =>
				a.Type == ActionType.Shoot && _state.Units[a.TargetId].Position == hex);
			if (shootAction.Type != ActionType.Shoot)
			{
				_pendingFfTarget = -1;
				_message = "No legal shot there — right-click an enemy or ally on a valid fire axis.";
				QueueRedraw();
				return;
			}

			int tgt = shootAction.TargetId;
			bool friendly = _state.Units[tgt].Team == _state.Units[activeId].Team;
			if (friendly && _pendingFfTarget != tgt)
			{
				// First right-click on an ally → WARN; a confirming second right-click fires.
				_pendingFfTarget = tgt;
				_message = BuildFriendlyFireWarning(activeId, tgt);
				QueueRedraw();
				return;
			}
			_pendingFfTarget = -1;       // enemy, or the confirming second right-click on the ally
			FireShot(activeId, tgt);
		}

		/// <summary>True if <paramref name="u"/> belongs to the side whose phase is in progress. HOTSEAT: both
		/// sides are human, so "own" is relative to whoever is on the clock right now — control and own-intel
		/// (selection reticle, ambush reveal, shell brackets) follow this, not a fixed player team.</summary>
		private bool IsActiveSide(in TankState u) => _orch.ActiveSide() is Team t && u.Team == t;

		/// <summary>
		/// The unit the ACTIVE player is currently COMMANDING during their side-phase (hotseat — either team):
		/// their manual selection if it is a still-pending unit of the active side, otherwise the orchestrator's
		/// default suggestion. Free squad orchestration (turn-structure.md Rule 3) — tanks may be commanded in
		/// any order. Between phases / at battle end this is just the default active unit (or -1).
		/// </summary>
		private int ControlledId()
		{
			if (_selectedId is int sel && sel >= 0 && sel < _state.Units.Length)
			{
				ref var u = ref _state.Units[sel];
				if (IsActiveSide(u) && u.IsActive && !u.HasActed) return sel;
			}
			return _orch.CurrentActiveUnitId();
		}

		/// <summary>Id of the living unit occupying <paramref name="hex"/>, or -1 if none.</summary>
		private int UnitIdAt(HexCoord hex)
		{
			foreach (ref var u in _state.Units.AsSpan())
				if (u.IsAlive && u.Position == hex) return u.Id;
			return -1;
		}

		/// <summary>Selects a unit: caches legal actions + computes the multi-hex reachable set.</summary>
		private void SelectUnit(int unitId)
		{
			_selectedId   = unitId;
			// allowFriendlyFire: the human player may deliberately target allies (bank-shot / sacrifice gambits).
			_legalActions = new List<GameAction>(_orch.EnumerateLegalActions(unitId, allowFriendlyFire: true));
			ComputeReachable(unitId);
			ref var u = ref _state.Units[unitId];
			string shootHint = u.RackEmpty ? "OUT OF AMMO (no shots)" : "Shoot=RMB on a tank";
			var    sa   = SelAmmo(unitId);
			string load = sa switch
			{
				AmmoType.Heat   => $"[HEAT×{u.AmmoHeat}]",
				AmmoType.He     => $"[HE×{u.AmmoHe}]",
				AmmoType.Apfsds => $"[APFSDS×{u.AmmoApfsds}]",
				_               => $"[AP×{u.AmmoAp}]",
			};
			string fireHint = u.FireTurns > 0 ? " | X=douse fire🔥" : "";
			string tokTag = u.HasActionToken ? "[action]" : "[spent]";
			_message = $"[{unitId}] {VsConfig.ClassName[(int)u.Class]} MP={u.MpRemaining} {tokTag} Shell={load} | LMB=select/move | {shootHint} | Q/E=rotate | T=shell(AP/HEAT/HE/APFSDS){fireHint} | V=push adj | Space=end";
			QueueRedraw();
		}

		private void Deselect()
		{
			_selectedId = null;
			_pendingFfTarget = -1;
			_legalActions.Clear();
			_reachableCost.Clear();
			_cameFrom.Clear();
			UpdateMessage();
			QueueRedraw();
		}

		/// <summary>Fires a shot and starts the projectile animation (presentation only — sim already resolved).</summary>
		private void FireShot(int attackerId, int targetId)
		{
			var sel = SelAmmo(attackerId);
			if (!_state.Units[attackerId].HasAmmo(sel))
			{
				_message = $"[{attackerId}] no {sel} rounds — press T to switch shell.";
				QueueRedraw();
				return;
			}
			var (res, shot) = _orch.SubmitAction(new GameAction
			{
				Type = ActionType.Shoot, ActorId = attackerId, TargetId = targetId, Ammo = sel,
			});
			if (res == ActionResult.NoActionTokenRemaining)
			{
				// One shot per activation (turn-structure.md). Space to end this tank's turn / pick another.
				_message = $"[{attackerId}] already fired this turn (1 shot/activation) — Space to end turn.";
				_pendingFfTarget = -1;
				QueueRedraw();
				return;
			}
			if (shot.HasValue) StartShot(attackerId, targetId, shot.Value);
			Deselect();
		}

		/// <summary>Builds the friendly-fire warning shown on the first click of an allied target. Uses
		/// PredictShot (no RNG, no mutation) to tell the player exactly what the shot will do before they
		/// confirm with a second click — a bank-shot ricochet, ally damage, or a possible Ammo Detonation.</summary>
		private string BuildFriendlyFireWarning(int attackerId, int targetId)
		{
			var pred = _combat.PredictShot(_state.Units[attackerId], _state.Units[targetId], _terrain, _state.Units, SelAmmo(attackerId));
			string tail = " — right-click the ally again to FIRE, or left-click elsewhere to cancel.";

			if (pred.Step == TerminalStep.Ricocheted)
			{
				if (pred.Bounced && pred.BounceTargetId >= 0)
				{
					ref var bt = ref _state.Units[pred.BounceTargetId];
					string who = bt.Team == _state.Units[attackerId].Team ? $"ALLY {bt.Id}" : $"enemy {bt.Id}";
					string hit = pred.BounceHit.HasValue && pred.BounceHit.Value.Step == TerminalStep.Penetrated
						? $"penetrates {who} ({pred.BounceHit.Value.DamageDealt} dmg)"
						: $"ricochets off {who}";
					return $"⚠ BANK SHOT off ally {targetId} (ally unharmed) → {hit}{tail}";
				}
				return $"⚠ FRIENDLY FIRE: ricochets off ally {targetId} — ally unharmed, no target on the reflect axis{tail}";
			}

			string deton = pred.Detonated
				? "  ‼ AMMO DETONATION — splashes ALL adjacent tanks (allies too) + chain!"
				: "";
			return $"⚠ FRIENDLY FIRE: this WILL damage ally {targetId} for {pred.DamageDealt}.{deton}{tail}";
		}

		// ── Multi-hex movement ────────────────────────────────────────────────

		/// <summary>BFS over valid/unoccupied hexes within BOTH the AP budget AND the hard Max Move
		/// hex cap (CD-COMBAT-PENETRATION blocking condition); fills _reachableCost + _cameFrom.</summary>
		private void ComputeReachable(int unitId)
		{
			_reachableCost.Clear();
			_cameFrom.Clear();
			ref var u = ref _state.Units[unitId];
			// MP is the ONLY movement constraint since 2026-07-30 — the old separate Max Move step cap was
			// merged into the MP budget, so there is no second `stepBudget` to track.
			int mpBudget = u.MpRemaining;
			// Difficult entry (turn-structure.md rule 6): with no MP spent yet, the FIRST hex is affordable
			// whatever it costs. Mirrored here so the reachable-hex highlight matches what the orchestrator
			// will actually accept — otherwise a 1-MP Heavy sees no legal move onto a 2-MP hex it can enter.
			bool firstHexIsFree = u.MpSpentThisTurn == 0 && mpBudget > 0;
			// Entry cost is per-class on a layered board (the Light-scout discount), so the highlight must
			// be computed for THIS unit's class or it will disagree with what the orchestrator accepts.
			var moverClass = u.Class;

			var start = u.Position;
			_reachableCost[start] = 0;
			var steps = new Dictionary<HexCoord, int> { [start] = 0 };
			var queue = new Queue<HexCoord>();
			queue.Enqueue(start);
			while (queue.Count > 0)
			{
				var h = queue.Dequeue();
				int hc = _reachableCost[h];
				int hs = steps[h];
				for (int axis = 0; axis < 6; axis++)
				{
					var n = HexGrid.Neighbor(h, axis);
					if (!_terrain.IsPassable(n, moverClass) || IsOccupied(n)) continue;
					int nc = hc + _terrain.MoveCost(n, moverClass);
					// The difficult-entry allowance applies only to the very first step of the activation.
					bool allowed = nc <= mpBudget || (firstHexIsFree && hs == 0);
					if (!allowed) continue;
					if (!_reachableCost.TryGetValue(n, out int prev) || nc < prev)
					{
						_reachableCost[n] = nc;
						steps[n]          = hs + 1;
						_cameFrom[n]      = h;
						queue.Enqueue(n);
					}
				}
			}
			_reachableCost.Remove(start); // don't highlight the start hex
		}

		private bool IsOccupied(HexCoord hex)
		{
			foreach (ref var u in _state.Units.AsSpan())
				if (u.IsAlive && u.Position == hex) return true;
			return false;
		}

		/// <summary>Walks the cameFrom chain and submits one Move per step toward dest.</summary>
		private void ExecutePath(int unitId, HexCoord dest)
		{
			var path = new List<HexCoord>();
			var cur  = dest;
			while (_cameFrom.TryGetValue(cur, out var prev))
			{
				path.Add(cur);
				cur = prev;
			}
			path.Reverse(); // start→dest order (excludes start)
			if (path.Count == 0) return;

			_message = $"Moving [{unitId}] → {dest}";
			Deselect();                                  // hide highlights while sliding
			_moveAnimId = unitId;
			_movePath   = new Queue<HexCoord>(path);
			BeginNextMoveStep();
		}

		/// <summary>Applies one queued move step and starts its slide; drains to FinishMove when empty.</summary>
		private void BeginNextMoveStep()
		{
			if (_movePath == null || _movePath.Count == 0) { FinishMove(); return; }
			ref var u = ref _state.Units[_moveAnimId];
			_moveFrom    = HexToPixel(u.Position);
			var step     = _movePath.Dequeue();
			var (res, _) = _orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = _moveAnimId, TargetHex = step });
			if (res != ActionResult.Ok) { _movePath.Clear(); FinishMove(); return; }
			_moveTo = HexToPixel(u.Position); // logical position already advanced to the step
			_moveT  = 0;
		}

		/// <summary>Ends the slide; for the player, re-selects the unit if it can still act.</summary>
		private void FinishMove()
		{
			int id      = _moveAnimId;
			_moveAnimId = -1;
			_movePath   = null;
			if (id >= 0 && IsActiveSide(_state.Units[id])
				&& _state.Units[id].IsActive
				&& (_state.Units[id].MpRemaining > 0 || _state.Units[id].HasActionToken))
				SelectUnit(id);
		}

		/// <summary>Fires the next queued interrupt reaction against the crossing mover, animated via
		/// StartShot. Skips ambushers that died or lost their ambush since queuing, and stops once the target
		/// is destroyed. Returns true if a shot was started (its completion chains back here from
		/// FinishShotResolution); false when the queue is drained.</summary>
		private bool FireNextReaction()
		{
			while (_reactionQueue.Count > 0)
			{
				if (_reactionTargetId < 0 || !_state.Units[_reactionTargetId].IsAlive) break; // target gone
				int ambusherId = _reactionQueue.Dequeue();
				ref var a = ref _state.Units[ambusherId];
				if (!a.IsActive || !a.AmbushSet) continue; // died / already spent
				var shot = _orch.ResolveAmbushReaction(ambusherId, _reactionTargetId);
				_message = $"REACTION FIRE — [{ambusherId}] catches [{_reactionTargetId}] crossing the line!";
				StartShot(ambusherId, _reactionTargetId, shot);
				return true;
			}
			_reactionQueue.Clear();
			_reactionTargetId = -1;
			return false;
		}

		// ── Per-frame driver (game flow + animation) ──────────────────────────

		public override void _Process(double delta)
		{
			_pulseT += delta;

			// 0. Tank sliding between hexes
			if (_moveAnimId >= 0)
			{
				_moveT += delta / MoveDur;
				if (_moveT >= 1.0)
				{
					// The unit has arrived in this hex. Reaction Fire triggers HERE, at the moment of crossing
					// (turn-structure.md crossing rule) — not deferred to the phase boundary. If any enemy
					// ambush axis covers this hex, PAUSE the slide, let the ambushers fire, then RESUME the
					// remaining path if the mover survives — driving through a kill zone is a conscious risk,
					// not an automatic stop.
					int mover = _moveAnimId;
					var covering = _orch.FindCoveringAmbushers(mover);
					if (covering.Count > 0)
					{
						_suspendedMoveId = mover; // _movePath keeps the remaining steps for the resume
						_moveAnimId = -1;         // pause the slide so the reaction shot can animate
						_reactionTargetId = mover;
						_reactionQueue.Clear();
						foreach (int a in covering) _reactionQueue.Enqueue(a);
						FireNextReaction();   // first shot; the rest chain via FinishShotResolution
					}
					else BeginNextMoveStep(); // next step, or FinishMove when drained
				}
				QueueRedraw();
				return;
			}

			// 0b. Turret rotating to bear, then launch the projectile
			if (_aiming)
			{
				_aimT += delta / AimDur;
				if (_aimT >= 1.0)
				{
					_aiming     = false;
					_animating  = true;
					_animT      = 0;
					_animFrom   = _shotFrom;
					_animTo     = _shotTo;
					_animResult = _shotResult;
				}
				QueueRedraw();
				return;
			}

			// 1. Projectile in flight
			if (_animating)
			{
				_animT += delta / AnimDur;
				if (_animT >= 1.0)
				{
					_animating = false;
					// Over-penetration: the shell punches CLEAN THROUGH without lingering — roll straight on
					// into the through-flight instead of dwelling on an impact flash at the primary target.
					if (_passThrough)
					{
						_passFlying = true;
						_passFlyT   = 0;
					}
					else
					{
						_showImpact = true;
						_impactT   = ImpactDur;
					}
				}
				QueueRedraw();
				return;
			}

			// 2. Impact flash after projectile lands
			if (_showImpact)
			{
				_impactT -= delta;
				if (_impactT <= 0)
				{
					_showImpact = false;
					// Play the FULL trajectory first, THEN any ammo detonations. A ricochet launches the
					// deflected round along the reflection axis (a clean over-penetration never lands here —
					// it rolls straight into the through-flight from the primary-flight stage, no dwell).
					// Detonations are deferred to the very end (see StartDetonationOrFinish) so the player
					// reads the whole shot path before racks cook off.
					if (_bounced) { _bounceFlying = true; _bounceFlyT = 0; }
					else          StartDetonationOrFinish();
				}
				QueueRedraw();
				return;
			}

			// 2a. Reflected round in flight along the reflection axis (corner-bounce)
			if (_bounceFlying)
			{
				_bounceFlyT += delta / AnimDur;
				if (_bounceFlyT >= 1.0)
				{
					_bounceFlying = false;
					_bounceImpact = true;
					_bounceImpactT = ImpactDur;
				}
				QueueRedraw();
				return;
			}

			// 2b. Secondary impact where the reflected round lands
			if (_bounceImpact)
			{
				_bounceImpactT -= delta;
				if (_bounceImpactT <= 0)
				{
					_bounceImpact = false;
					// Trajectory complete — now play any deferred detonation (e.g. the bounce target's rack).
					StartDetonationOrFinish();
				}
				QueueRedraw();
				return;
			}

			// 2c. Over-penetration through-round in flight — punches along the firing axis to the next tank.
			// This is part of the TRAJECTORY: it plays out fully before any detonation.
			if (_passFlying)
			{
				_passFlyT += delta / AnimDur;
				if (_passFlyT >= 1.0) { _passFlying = false; _passImpact = true; _passImpactT = ImpactDur; }
				QueueRedraw();
				return;
			}

			// 2d. Through-round secondary impact — the last beat of the trajectory; then any detonation.
			if (_passImpact)
			{
				_passImpactT -= delta;
				if (_passImpactT <= 0)
				{
					_passImpact = false;
					_passDone   = true;
					StartDetonationOrFinish(); // trajectory done — the primary's rack now cooks off (if any)
				}
				QueueRedraw();
				return;
			}

			// 2e. Ammo Detonation blast — plays LAST, after the entire shot trajectory has landed.
			if (_detonating)
			{
				_detonT -= delta;
				if (_detonT <= 0) { _detonating = false; FinishShotResolution(); }
				QueueRedraw();
				return;
			}

			if (_battleOver) return;

			// 3. Phase / turn advancement (HOTSEAT — both sides are human; no AI, no sandbox).
			// IGOUGO Reaction Fire (turn-structure.md §Phase 1a) resolves at EACH side-phase boundary —
			// twice per round. When the active side flips, the side that just finished answers movement
			// with its Reaction Fire before the next player takes the seat.
			Team? active = _orch.ActiveSide();
			if (active != _currentSidePhase)
			{
				// Reaction Fire now happens as an INTERRUPT the moment a mover crosses an axis (see the move
				// branch above), not in a boundary pass. All that remains at the boundary is rule 13: expire
				// the ambushes that never triggered, so overwatch is a one-round commitment.
				if (_currentSidePhase.HasValue) _orch.ExpireAmbushes(_currentSidePhase.Value);
				_currentSidePhase = active;
				Deselect(); // hand the seat over cleanly — the next player picks their own unit
				if (active.HasValue) { QueueRedraw(); return; } // let the next side start on a fresh frame
			}

			int id = _orch.CurrentActiveUnitId();
			if (id < 0)
			{
				// Both side-phases done (each side's Reaction Fire already resolved at its boundary above).
				_orch.RunPhase4EndOfTurn();
				if (_orch.RunPhase5NewRound()) { EndBattle(); return; }
				_currentSidePhase = _orch.ActiveSide(); // first-mover side of the new round
				QueueRedraw();
				return;
			}

			// 4. Active side's turn — always human in hotseat (either team). Ensure a pending unit of the
			// active side is selected. Default to the orchestrator's suggestion, but KEEP the player's manual
			// pick if it is still a valid pending unit (free squad orchestration — turn-structure.md Rule 3).
			{
				// Without this, the selection would reset to the default unit every frame, so a player
				// could never command another of their tanks.
				int keep = ControlledId();
				if (_selectedId != keep) SelectUnit(keep);
			}
		}

		// ── Projectile animation ──────────────────────────────────────────────

		/// <summary>Trajectory tail: once the WHOLE shot path (primary + any through-round / ricochet flight)
		/// has landed, play the Ammo Detonation fireball if this shot triggered one (on the primary OR the
		/// bounce target); otherwise finish. Detonations are deferred to here so the player reads the entire
		/// trajectory before any rack cooks off (the blast geometry was pre-computed in StartShot).</summary>
		private void StartDetonationOrFinish()
		{
			if (_detonUnits.Count > 0) { _detonating = true; _detonT = DetonDur; }
			else                       FinishShotResolution();
		}

		/// <summary>Common tail after a shot's visuals finish: return the turret to rest and refresh player options.</summary>
		private void FinishShotResolution()
		{
			// The death animation is over — units killed by this shot now leave the board for good.
			foreach (int id in _pendingDeaths) _hiddenDead.Add(id);
			_pendingDeaths.Clear();

			_aimId = -1; // turret returns to hull facing

			// If this shot was an ambush reaction, chain to the next covering ambusher (multiple can watch
			// the same crossing hex).
			if (_reactionTargetId >= 0 && FireNextReaction()) return;

			// Reaction volley done — RESUME the paused drive-through if the mover lived (conscious-risk model:
			// you take the hit but keep going). A knocked-out mover (destroyed/disabled) ends its move here.
			if (_suspendedMoveId >= 0)
			{
				int m = _suspendedMoveId;
				_suspendedMoveId  = -1;
				_reactionTargetId = -1;
				_moveAnimId = m;                 // hand the slide machine back the mover
				if (_state.Units[m].IsActive) { BeginNextMoveStep(); return; } // drive on (FinishMove if drained)
				FinishMove();                    // mover went down crossing the line — end the move cleanly
				return;
			}
			_reactionTargetId = -1;

			int aid = ControlledId();
			// A unit is still "live" while it has MP OR an unspent action token — 0 MP does not mean finished.
			if (aid >= 0 && IsActiveSide(_state.Units[aid])
			    && (_state.Units[aid].MpRemaining > 0 || _state.Units[aid].HasActionToken))
				SelectUnit(aid);
		}

		/// <summary>Begins a shot: the turret rotates to bear, then the projectile launches (driven by _Process).</summary>
		private void StartShot(int attackerId, int targetId, ShotResult result)
		{
			var aC = HexToPixel(_state.Units[attackerId].Position);
			var tC = HexToPixel(_state.Units[targetId].Position);
			ref var atk = ref _state.Units[attackerId];
			_aimId        = attackerId;
			_shotAtkId    = attackerId;
			_shotTgtId    = targetId;
			_aiming       = true;
			_aimT         = 0;
			_aimFromAngle = Mathf.Pi / 6f + atk.Facing * Mathf.Pi / 3f; // current hull/gun rest angle
			_aimToAngle   = (tC - aC).Angle();                          // bearing to the target
			_shotFrom     = aC;
			_shotTo       = tC;
			_shotResult   = result;

			// Register every tank this shot just destroyed (direct kill, bounce kill, detonation, chain).
			// The sim has already resolved, so any newly-Destroyed unit not already removed is "dying":
			// it stays on the board through the blast and is hidden in FinishShotResolution.
			foreach (ref readonly var su in _state.Units.AsSpan())
				if (su.IsDestroyed && !_hiddenDead.Contains(su.Id))
					_pendingDeaths.Add(su.Id);

			// Reflected-bounce flight geometry (CD-COMBAT-RICOCHET): the deflected round leaves the
			// struck tank's hex and travels along the reflection axis to the tank it strikes — or, if it
			// reflected into empty space / a wall, a few hexes onward before fading.
			_bounced   = result.Bounced;
			_bounceHit = false;
			if (result.Bounced)
			{
				_bounceFrom = tC;
				if (result.BounceTargetId >= 0)
				{
					_bounceTo  = HexToPixel(_state.Units[result.BounceTargetId].Position);
					_bounceHit = true;
				}
				else
				{
					var endHex = _state.Units[targetId].Position;
					for (int s = 0; s < 3; s++) endHex = HexGrid.Neighbor(endHex, result.ReflectAxis);
					_bounceTo = HexToPixel(endHex);
				}
			}

			// Over-penetration through-round flight (CD-COMBAT-OVERPEN): the round punched through the
			// primary and continues along the FIRING axis to the next tank (or a few hexes into empty space).
			_passThrough = result.PassedThrough;
			_passFlying  = false;
			_passImpact  = false;
			_passDone    = false;
			if (_passThrough)
			{
				_passFrom = tC; // exits the primary target's hex
				if (result.PassThroughTargetId >= 0)
					_passTo = HexToPixel(_state.Units[result.PassThroughTargetId].Position);
				else
				{
					int axis    = HexGrid.AxisBetween(_state.Units[attackerId].Position, _state.Units[targetId].Position) ?? 0;
					var endHex  = _state.Units[targetId].Position;
					for (int s = 0; s < 3; s++) endHex = HexGrid.Neighbor(endHex, axis);
					_passTo = HexToPixel(endHex);
				}
			}

			// Collect EVERY tank this shot detonates — its rack will cook off in the deferred blast phase.
			// A single shot can detonate up to three tanks: the primary target, the over-penetration victim
			// downrange, and the ricochet bounce target. (Blast geometry is recomputed per-frame in
			// DrawDetonation so the fireballs track the camera if it zooms/pans mid-animation.)
			_detonUnits.Clear();
			if (result.Detonated)                               _detonUnits.Add(targetId);
			if ((result.PassThroughHit?.Detonated ?? false)
				&& result.PassThroughTargetId >= 0)             _detonUnits.Add(result.PassThroughTargetId);
			if ((result.BounceHit?.Detonated ?? false)
				&& result.BounceTargetId >= 0)                  _detonUnits.Add(result.BounceTargetId);

			string msg = $"SHOOT → {result.Step} dmg={result.DamageDealt}";
			if (result.Detonated) msg += "  ‼ AMMO DETONATION";
			if (result.Bounced)
			{
				var bh = result.BounceHit;
				msg += bh.HasValue
					? $"  ↳ BOUNCE → {bh.Value.Step} dmg={bh.Value.DamageDealt}"
					: "  ↳ BOUNCE → lost (no target on reflect axis)";
				if (bh?.Detonated ?? false) msg += " ‼ DETONATION";
			}
			_message = msg;
		}

		private void EndBattle()
		{
			_battleOver = true;
			string winner = _orch.Winner.HasValue
				? (_orch.Winner.Value == Team.Player ? "PLAYER 1 (blue) WINS!" : "PLAYER 2 (black) WINS!")
				: "DRAW (turn limit).";
			_message = $"=== BATTLE OVER — {winner} (Round {_state.Round}) === [Click to restart]";
			UpdateMessage();
			QueueRedraw();
		}

		private void RestartBattle()
		{
			_ambushArming = false; _ambushArmUnit = -1; _ambushAimAxis = -1;
			_reactionQueue.Clear(); _reactionTargetId = -1; _suspendedMoveId = -1;
			_battleOver = false;
			_animating  = false;
			_showImpact = false;
			_bounced      = false;
			_bounceFlying = false;
			_bounceImpact = false;
			_detonating = false;
			_detonUnits.Clear();
			_passThrough  = false;
			_passFlying   = false;
			_passImpact   = false;
			_passDone     = false;
			_pendingDeaths.Clear();
			_hiddenDead.Clear();
			_animT      = 0;
			_impactT    = 0;
			_detonT     = 0;
			Deselect();
			InitBattle();
		}

		// ── Drawing ───────────────────────────────────────────────────────────

		public override void _Draw()
		{
			DrawBoard();
			DrawUnits();
			DrawAmbushAim();
			DrawShotPreview();
			DrawProjectile();
			DrawDetonation();
			DrawHoverCoord();
			DrawHud();
			DrawInfoPanel();
		}

		/// <summary>While arming an ambush (G): draw the 6 candidate axes faintly and the currently-aimed axis
		/// as a bright amber ray, so the player sees exactly which line they will lock before RMB confirms.</summary>
		private void DrawAmbushAim()
		{
			if (!_ambushArming || _ambushArmUnit < 0) return;
			ref var u = ref _state.Units[_ambushArmUnit];
			Vector2 center = HexToPixel(u.Position);
			for (int axis = 0; axis < 6; axis++)
			{
				HexCoord end = u.Position;
				for (int s = 0; s < u.MaxRange; s++)
				{
					HexCoord n = HexGrid.Neighbor(end, axis);
					if (!_terrain.IsValid(n)) break;
					end = n;
				}
				bool aimed = axis == _ambushAimAxis;
				var col = aimed ? new Color(1f, 0.6f, 0.1f, 0.95f) : new Color(1f, 0.7f, 0.3f, 0.22f);
				DrawDashedLine(center, HexToPixel(end), col, aimed ? 3f : 1.5f, aimed ? 8f : 5f);
				if (aimed) DrawArc(HexToPixel(end), 8f, 0, Mathf.Tau, 18, col, 2.5f);
			}
		}

		/// <summary>Bottom-left information panel. Two modes share one frame:
		/// (A) while a shot animates → the SHOT OUTCOME (RICOCHET / PENETRATE / CRIT / bounce / detonation),
		///     which used to float over the impact point on the board;
		/// (B) otherwise, hovering a living tank → its info card (HP, armor/gun RANK, ammo, facing, breach,
		///     turn-state) plus the active unit's predicted shot at it. Preview only — no state, no RNG.</summary>
		private void DrawInfoPanel()
		{
			var   font = ThemeDB.FallbackFont;
			bool  shotLive = _animating || _aiming || _showImpact || _bounceFlying || _bounceImpact || _detonating || _passFlying || _passImpact;

			// Resolve hovered tank (only relevant when no shot is animating).
			int hovId = -1;
			if (!shotLive && _hoverHex is HexCoord hh)
				for (int i = 0; i < _state.Units.Length; i++)
					if (_state.Units[i].IsAlive && _state.Units[i].Position == hh) { hovId = i; break; }
			if (!shotLive && hovId < 0) return; // nothing to show

			// Is there a predicted shot to append under the hover card?
			int  activeId = ControlledId();
			bool shooter  = !shotLive && hovId >= 0 && activeId >= 0 && activeId != hovId
						 && IsActiveSide(_state.Units[activeId]) && _state.Units[activeId].IsActive;

			var   size = GetViewportRect().Size;
			float pw   = 364f;
			float ph   = shotLive ? 96f : (shooter ? 156f : 132f);
			float px   = 16f, py = size.Y - ph - 16f;

			var accent = shotLive
				? (_shotAtkId >= 0 && _state.Units[_shotAtkId].Team == Team.Player ? ColPlayerTrim : ColEnemyTrim)
				: (_state.Units[hovId].Team == Team.Player ? ColPlayerTrim : ColEnemyTrim);

			DrawRect(new Rect2(px, py, pw, ph), new Color(0.04f, 0.05f, 0.07f, 0.94f));
			DrawRect(new Rect2(px, py, pw, 3f), accent);                              // team-tinted top bar
			DrawRect(new Rect2(px, py, 2f, ph), new Color(accent.R, accent.G, accent.B, 0.4f));

			if (shotLive) { DrawShotOutcomeSection(font, px, py); return; }
			float y = DrawTankCard(font, px, py, accent, hovId);

			if (shooter)
			{
				ref var hovu = ref _state.Units[hovId];
				var  pred     = _combat.PredictShot(_state.Units[activeId], hovu, _terrain, _state.Units, SelAmmo(activeId));
				bool friendly = hovu.Team == _state.Units[activeId].Team;
				PredictedOutcomeColor(pred, friendly, out Color pcol, out _);
				DrawString(font, new Vector2(px + 14f, y),
					$"#{activeId} → #{hovId}:  {PredictedOutcomeText(pred, friendly)}",
					HorizontalAlignment.Left, -1, 12, pcol);
			}
		}

		/// <summary>Live shot result (mode A). Reads <see cref="_shotResult"/>, which is set the instant the
		/// shot is fired and stays valid through aim → flight → impact → bounce → detonation.</summary>
		private void DrawShotOutcomeSection(Font font, float px, float py)
		{
			float x = px + 14f, y = py + 24f;
			string title = (_shotAtkId >= 0 && _shotTgtId >= 0) ? $"SHOT   #{_shotAtkId} → #{_shotTgtId}" : "SHOT";
			DrawString(font, new Vector2(x, y), title, HorizontalAlignment.Left, -1, 16, new Color(0.92f, 0.86f, 0.55f));
			y += 26f;
			DrawString(font, new Vector2(x, y), ResolvedOutcomeText(_shotResult), HorizontalAlignment.Left, -1, 14, Colors.White);
			y += 22f;
			if (_detonating)
				DrawString(font, new Vector2(x, y), "AMMO DETONATION!   +2 splash to every adjacent tank",
					HorizontalAlignment.Left, -1, 13, new Color(1f, 0.7f, 0.3f));
		}

		/// <summary>Draws the hover tank card (mode B) starting at the panel top; returns the y for the next line.</summary>
		private float DrawTankCard(Font font, float px, float py, Color accent, int id)
		{
			ref var u = ref _state.Units[id];
			float x = px + 14f, y = py + 24f;
			string status = u.IsDisabled ? "DISABLED" : "Active";
			DrawString(font, new Vector2(x, y),
				$"#{u.Id}  {VsConfig.ClassName[(int)u.Class]} · {u.Team} · {status}",
				HorizontalAlignment.Left, -1, 16, accent);
			y += 24f;

			// Combat line: HP + the RANKS that drive the gate, then raw armor geometry as a dim hint.
			DrawString(font, new Vector2(x, y),
				$"HP {System.Math.Max(u.Hp, 0)}/{u.MaxHp}    ARM rank {u.ArmorRank}    GUN rank {u.GunRank}",
				HorizontalAlignment.Left, -1, 13, Colors.White);
			y += 20f;
			// Ammo: all four racks; the SELECTED shell is brightened only for the ACTIVE side's own tanks
			// (hotseat — the current player's intel; the opponent's shell pick stays dim).
			bool showSel = IsActiveSide(u);
			var  selT    = SelAmmo(u.Id);
			var  dim     = new Color(0.55f, 0.52f, 0.42f);
			var  hot     = new Color(0.95f, 0.88f, 0.5f);
			DrawString(font, new Vector2(x, y), $"AP×{u.AmmoAp}",
				HorizontalAlignment.Left, -1, 13, (showSel && selT == AmmoType.Ap) ? hot : dim);
			DrawString(font, new Vector2(x + 46f, y), $"HEAT×{u.AmmoHeat}",
				HorizontalAlignment.Left, -1, 13, (showSel && selT == AmmoType.Heat) ? hot : dim);
			DrawString(font, new Vector2(x + 104f, y), $"HE×{u.AmmoHe}",
				HorizontalAlignment.Left, -1, 13, (showSel && selT == AmmoType.He) ? hot : dim);
			DrawString(font, new Vector2(x + 148f, y), $"APFSDS×{u.AmmoApfsds}",
				HorizontalAlignment.Left, -1, 13, (showSel && selT == AmmoType.Apfsds) ? hot : dim);
			y += 20f;
			DrawString(font, new Vector2(x, y),
				$"armor F{VsConfig.ArmorFront[(int)u.Class]}/S{VsConfig.ArmorSide[(int)u.Class]}/R{VsConfig.ArmorRear[(int)u.Class]}",
				HorizontalAlignment.Left, -1, 12, new Color(0.58f, 0.63f, 0.70f));
			y += 22f;

			// Facing: label + a little drawn arrow pointing the front direction + breached faces.
			DrawString(font, new Vector2(x, y), "Facing", HorizontalAlignment.Left, -1, 13, new Color(0.8f, 0.83f, 0.88f));
			float fa   = Mathf.Pi / 6f + u.Facing * Mathf.Pi / 3f;
			var   fdir = new Vector2(Mathf.Cos(fa), Mathf.Sin(fa));
			var   fc   = new Vector2(x + 66f, y - 4f);
			DrawArc(fc, 11f, 0, Mathf.Tau, 16, new Color(0.45f, 0.5f, 0.56f), 1f);
			var   tip  = fc + fdir * 11f;
			var   perp = new Vector2(-fdir.Y, fdir.X);
			DrawLine(fc - fdir * 7f, tip, accent, 2.5f);
			DrawLine(tip, tip - fdir * 6f + perp * 4f, accent, 2.5f);
			DrawLine(tip, tip - fdir * 6f - perp * 4f, accent, 2.5f);

			var br = new System.Collections.Generic.List<string>();
			if ((u.BreachedPlatesMask & (1 << VsConfig.PlateFront)) != 0) br.Add("front");
			if ((u.BreachedPlatesMask & (1 << VsConfig.PlateLeft))  != 0) br.Add("L-flank");
			if ((u.BreachedPlatesMask & (1 << VsConfig.PlateRight)) != 0) br.Add("R-flank");
			if ((u.BreachedPlatesMask & (1 << VsConfig.PlateRear))  != 0) br.Add("rear");
			DrawString(font, new Vector2(x + 92f, y), "Breached:", HorizontalAlignment.Left, -1, 13, new Color(0.8f, 0.83f, 0.88f));
			DrawString(font, new Vector2(x + 162f, y), br.Count == 0 ? "none" : string.Join("+", br),
				HorizontalAlignment.Left, -1, 13, br.Count == 0 ? new Color(0.55f, 0.6f, 0.65f) : new Color(0.95f, 0.6f, 0.3f));
			y += 22f;

			// Turn-state: AP, movement budget, and status flags (can it still act / react this round?).
			var flags = new System.Collections.Generic.List<string>();
			if (u.HasActed)      flags.Add("acted");
			// Ambush posture is hidden intel from the OTHER side (fog-of-intent) — reveal only the active
			// player's own overwatch (hotseat: shown for whoever is on the clock).
			if (u.AmbushSet && IsActiveSide(u)) flags.Add("AMBUSH");
			if (u.Suppressed)    flags.Add("suppressed");
			if (u.FireTurns > 0) flags.Add($"burning {u.FireTurns}");
			string flagTxt = flags.Count > 0 ? "    " + string.Join(" · ", flags) : "";
			// The action token is reported separately from MP on purpose: "MP 0 / action READY" must read as
			// "pinned but still dangerous", never as "finished" (turn-structure.md 2026-07-30).
			string tokWord = u.HasActionToken ? "READY" : "spent";
			DrawString(font, new Vector2(x, y),
				$"MP {u.MpRemaining}/{u.MaxMp}    moved {u.HexesMovedThisTurn}    action {tokWord}{flagTxt}",
				HorizontalAlignment.Left, -1, 12, new Color(0.72f, 0.78f, 0.85f));
			y += 22f;
			// Mode line: for the active side's own ambushers, spell out the overwatch — its locked fire axis
			// and the shell it fires when an enemy crosses. The other side's ambush is never shown (fog).
			if (u.AmbushSet && IsActiveSide(u))
				DrawString(font, new Vector2(x, y),
					$"MODE: OVERWATCH — fire axis {u.AmbushAxis}, {u.AmbushAmmo} locked (fires on enemy crossing)",
					HorizontalAlignment.Left, -1, 12, new Color(1f, 0.72f, 0.3f));
			else
				DrawString(font, new Vector2(x, y),
					u.IsDisabled ? "MODE: DISABLED" : "MODE: Active",
					HorizontalAlignment.Left, -1, 12, new Color(0.66f, 0.72f, 0.8f));
			return y + 22f;
		}

		/// <summary>Debug overlay: highlights the hovered hex and prints its cube coords (q,r,s).</summary>
		private void DrawHoverCoord()
		{
			if (_hoverHex is not HexCoord h) return;
			var center = HexToPixel(h);
			DrawHexOutline(h, new Color(1f, 0.95f, 0.3f)); // yellow ring on the hovered hex
			string txt = $"({h.Q},{h.R},{h.S})";
			// small dark plate behind the text for legibility over tanks/terrain
			DrawRect(new Rect2(center + new Vector2(-30, -10), new Vector2(60, 20)),
				new Color(0f, 0f, 0f, 0.55f));
			DrawString(ThemeDB.FallbackFont, center + new Vector2(-27, 5), txt,
				HorizontalAlignment.Left, -1, 13, new Color(1f, 1f, 0.5f));
		}

		private void DrawProjectile()
		{
			if (_animating)
			{
				// Tracer line + traveling shell
				float t   = (float)_animT;
				var   pos = _animFrom.Lerp(_animTo, t);
				DrawLine(_animFrom, pos, new Color(1f, 0.85f, 0.4f, 0.5f), 2f);
				DrawCircle(pos, 6f, new Color(1f, 0.9f, 0.5f));
				DrawCircle(pos, 3f, Colors.White);
			}
			else if (_showImpact)
			{
				// Impact burst — color depends on outcome
				float k = (float)(_impactT / ImpactDur); // 1→0
				bool penetrated = _animResult.Step == TerminalStep.Penetrated;
				var col = penetrated
					? new Color(1f, 0.5f, 0.2f, k)            // orange = hit
					: new Color(0.6f, 0.7f, 0.9f, k);         // blue spark = ricochet
				float radius = 10f + (1f - k) * 22f;
				DrawArc(_animTo, radius, 0, Mathf.Tau, 24, col, 3f);
				// Outcome TEXT (RICOCHET / CRIT / …) is shown in the bottom-left info panel, not on the board.
			}

			// ── Reflected round (ricochet corner-bounce) ─────────────────────────
			// Faint dashed guide along the reflection axis, shown from the primary ricochet flash
			// through the whole reflected flight so the player can read the trajectory.
			if (_bounced && (_showImpact || _bounceFlying || _bounceImpact))
				DrawDashedLine(_bounceFrom, _bounceTo, new Color(0.6f, 0.75f, 1f, 0.35f), 1.5f, 6f);

			if (_bounceFlying)
			{
				// Bluish tracer + shell travelling the reflection axis (a deflected, lower-energy round).
				float t    = (float)_bounceFlyT;
				var   pos  = _bounceFrom.Lerp(_bounceTo, t);
				var   tail = _bounceFrom.Lerp(_bounceTo, Mathf.Max(0f, t - 0.18f));
				DrawLine(tail, pos, new Color(0.72f, 0.84f, 1f, 0.7f), 2f);
				DrawCircle(pos, 5f, new Color(0.80f, 0.88f, 1f));
				DrawCircle(pos, 2.5f, Colors.White);
			}
			else if (_bounceImpact)
			{
				float k  = (float)(_bounceImpactT / ImpactDur);
				var   bh = _animResult.BounceHit;
				bool  bpen = bh.HasValue && bh.Value.Step == TerminalStep.Penetrated;
				var   col = bpen ? new Color(1f, 0.5f, 0.2f, k) : new Color(0.6f, 0.7f, 0.9f, k);
				DrawArc(_bounceTo, 8f + (1f - k) * 18f, 0, Mathf.Tau, 22, col, 3f);
				// Bounce outcome text is shown in the bottom-left info panel, not on the board.
			}

			// ── Over-penetration through-round (CD-COMBAT-OVERPEN) ───────────────
			// Magenta dashed guide along the firing axis once the round has punched through, through the
			// whole through-flight so the player can read where the round continued.
			if (_passThrough && (_detonating || _passFlying || _passImpact))
				DrawDashedLine(_passFrom, _passTo, new Color(0.95f, 0.45f, 0.95f, 0.35f), 1.5f, 6f);

			if (_passFlying)
			{
				// Magenta tracer + shell punching onward (a spent, lower-energy round).
				float t    = (float)_passFlyT;
				var   pos  = _passFrom.Lerp(_passTo, t);
				var   tail = _passFrom.Lerp(_passTo, Mathf.Max(0f, t - 0.18f));
				DrawLine(tail, pos, new Color(0.95f, 0.6f, 0.95f, 0.75f), 2f);
				DrawCircle(pos, 5f, new Color(0.98f, 0.7f, 0.98f));
				DrawCircle(pos, 2.5f, Colors.White);
			}
			else if (_passImpact)
			{
				float k  = (float)(_passImpactT / ImpactDur);
				var   ph = _animResult.PassThroughHit;
				bool  ppen = ph.HasValue && ph.Value.Step == TerminalStep.Penetrated;
				// orange = the spent round still penetrated; dim purple = ricochet (carried rank too low).
				var   col = ppen ? new Color(1f, 0.5f, 0.2f, k) : new Color(0.85f, 0.55f, 0.9f, k);
				DrawArc(_passTo, 8f + (1f - k) * 18f, 0, Mathf.Tau, 22, col, 3f);
			}
		}

		/// <summary>Ammo Detonation blast: a growing fireball + shockwave at the tank, with splash bursts
		/// on the six adjacent hexes (the cells that took 2 splash damage). Purely cosmetic.</summary>
		private void DrawDetonation()
		{
			if (!_detonating) return;
			float p    = 1f - (float)(_detonT / DetonDur); // 0 → 1 over the blast
			float fade = 1f - p;

			// One fireball per detonating tank (primary / over-penetration victim / bounce target), all on
			// the shared blast timeline. Geometry is recomputed here so the bursts track the camera.
			foreach (int id in _detonUnits)
			{
				var th     = _state.Units[id].Position;
				var center = HexToPixel(th);

				// Splash bursts on the 6 neighbours first (under the central fireball).
				float sp = 16f + p * 12f;
				var   sc = new Color(1f, 0.45f, 0.15f, 0.75f * fade);
				for (int a = 0; a < 6; a++)
				{
					var n = HexToPixel(HexGrid.Neighbor(th, a));
					DrawArc(n, sp, 0, Mathf.Tau, 20, sc, 3f);
					DrawCircle(n, 5f, new Color(1f, 0.7f, 0.3f, 0.6f * fade));
				}

				// Expanding shockwave ring.
				float ring = 12f + p * 78f;
				DrawArc(center, ring, 0, Mathf.Tau, 36, new Color(1f, 0.8f, 0.3f, fade), 4f);

				// Central fireball: orange halo + white-hot core, both growing and fading.
				float core = 16f + p * 30f;
				DrawCircle(center, core * 1.6f, new Color(1f, 0.45f, 0.1f, 0.7f * fade)); // orange
				DrawCircle(center, core,        new Color(1f, 0.95f, 0.6f, fade));        // white-hot
			}
			// "AMMO DETONATION!" text is shown in the bottom-left info panel, not on the board.
		}

		/// <summary>
		/// Hover targeting aid (preview only — no state, no RNG):
		/// (1) when the mouse is over a living tank, draws the active player unit's shot trajectory to it,
		///     colour-coded by predicted outcome (penetrate / crit / ricochet / blocked), dashed for a
		///     non-landing shot, with the reflected segment drawn for a side-ricochet bank shot;
		/// (2) draws the radius-1 splash footprint that would be hit if that tank's ammo rack detonates
		///     (§3.10: an empty rack has no footprint), intensified when the previewed shot could actually
		///     trigger a detonation, with markers on tanks caught in the blast (amber = ally / friendly fire).
		/// </summary>
		private void DrawShotPreview()
		{
			if (_animating || _aiming || _showImpact || _bounceFlying || _bounceImpact
				|| _detonating || _passFlying || _passImpact || _moveAnimId >= 0 || _battleOver) return;
			if (_hoverHex is not HexCoord hovHex) return;

			int hovId = -1;
			for (int i = 0; i < _state.Units.Length; i++)
				if (_state.Units[i].IsAlive && _state.Units[i].Position == hovHex) { hovId = i; break; }
			if (hovId < 0) return;
			ref var hov = ref _state.Units[hovId];

			int  activeId = ControlledId();
			bool shooter  = activeId >= 0 && activeId != hovId
						 && IsActiveSide(_state.Units[activeId]) && _state.Units[activeId].IsActive;

			ShotResult pred = default;
			if (shooter) pred = _combat.PredictShot(_state.Units[activeId], hov, _terrain, _state.Units, SelAmmo(activeId));

			// (2) RED splash footprint — shown ONLY when the active unit has a crit-eligible shot that can
			// detonate this tank: a DIRECT crit, OR a bank-shot bounce that crit-penetrates it. Requires a
			// non-empty rack (§3.10). No detonation-capable shot → no footprint (e.g. a side hit penetrates
			// but never crits, so it cannot detonate — and shows no zone).
			if (shooter && !hov.RackEmpty)
			{
				bool canDeton = pred.Detonated;                              // direct detonation on the hovered tank
				for (int p = 0; p < _state.Units.Length && !canDeton; p++)   // or a bank shot that detonates it
				{
					if (p == activeId || p == hovId || !_state.Units[p].IsAlive) continue;
					var pp = _combat.PredictShot(_state.Units[activeId], _state.Units[p], _terrain, _state.Units);
					if (pp.Bounced && pp.BounceTargetId == hovId && pp.BounceHit.HasValue
						&& pp.BounceHit.Value.Detonated)
						canDeton = true;
				}
				if (canDeton) DrawSplashFootprint(hov.Position);
			}

			// Also: if the shot AT the hovered tank is a bank-shot bounce that DETONATES a downrange
			// tank, show the splash zone around THAT bounce target — so aiming at the tank you ricochet off
			// (e.g. firing at id5 to bounce into id4) surfaces the detonation victim's blast zone.
			if (shooter && pred.Bounced && pred.BounceTargetId >= 0 && pred.BounceHit.HasValue
				&& pred.BounceHit.Value.Detonated)
				DrawSplashFootprint(_state.Units[pred.BounceTargetId].Position);

			// (1) Trajectory from the active player unit to the hovered tank.
			if (shooter)
				DrawTrajectory(HexToPixel(_state.Units[activeId].Position), HexToPixel(hov.Position),
					pred, hov.Team == _state.Units[activeId].Team);
		}

		/// <summary>The 6 RED hexes that take splash if the tank at <paramref name="center"/> detonates.
		/// Only drawn when a crit-eligible (detonation-capable) shot at it exists — see DrawShotPreview.</summary>
		private void DrawSplashFootprint(HexCoord center)
		{
			var fill = new Color(0.90f, 0.15f, 0.12f, 0.34f); // red splash zone
			var ring = new Color(1.00f, 0.25f, 0.20f, 0.85f);
			foreach (var cell in HexGrid.Ring(center, 1))
			{
				if (!_terrain.IsValid(cell)) continue;
				DrawHexFilled(cell, fill);
				DrawHexOutline(cell, ring);
				// Amber marks a FRIENDLY tank caught in the blast (friendly-fire warning); enemies in the
				// red zone simply take the splash.
				for (int i = 0; i < _state.Units.Length; i++)
					if (_state.Units[i].IsAlive && _state.Units[i].Position == cell
						&& IsActiveSide(_state.Units[i]))
						DrawCircle(HexToPixel(cell) + new Vector2(0, -HexSize * 0.30f), 5f, new Color(0.95f, 0.70f, 0.20f));
			}
		}

		/// <summary>Colour-coded firing line from the shooter to the hovered target. The outcome TEXT is no
		/// longer drawn on the board — it appears in the bottom-left info panel (see PredictedOutcomeText).</summary>
		private void DrawTrajectory(Vector2 from, Vector2 to, ShotResult pred, bool friendly)
		{
			PredictedOutcomeColor(pred, friendly, out Color col, out bool dashed);
			if (pred.Step == TerminalStep.NotOnAxis) return; // no valid firing line to draw

			if (dashed) DrawDashedLine(from, to, col, 2.5f, 7f);
			else        DrawLine(from, to, col, 2.5f);
			DrawCircle(from, 4f, col);
			DrawArc(to, HexSize * 0.5f, 0, Mathf.Tau, 24, col, 2f);

			// Side-ricochet bank shot: draw the reflected segment to the bounce target.
			if (pred.Step == TerminalStep.Ricocheted && pred.Bounced && pred.BounceTargetId >= 0)
			{
				var bC = HexToPixel(_state.Units[pred.BounceTargetId].Position);
				bool bpen = pred.BounceHit.HasValue && pred.BounceHit.Value.Step == TerminalStep.Penetrated;
				var bcol = bpen ? new Color(0.40f, 0.90f, 0.50f) : new Color(0.60f, 0.75f, 1f);
				DrawDashedLine(to, bC, bcol, 2f, 6f);
				DrawArc(bC, HexSize * 0.45f, 0, Mathf.Tau, 22, bcol, 2f);
			}

			// Over-penetration: the round punches through and continues to the next tank on the axis
			// (CD-COMBAT-OVERPEN). Magenta = the through-round's onward segment / impact.
			if (pred.Step == TerminalStep.Penetrated && pred.PassedThrough && pred.PassThroughTargetId >= 0)
			{
				var pC = HexToPixel(_state.Units[pred.PassThroughTargetId].Position);
				bool ppen = pred.PassThroughHit.HasValue && pred.PassThroughHit.Value.Step == TerminalStep.Penetrated;
				var pcol = ppen ? new Color(0.95f, 0.45f, 0.95f) : new Color(0.70f, 0.55f, 0.80f);
				DrawDashedLine(to, pC, pcol, 2f, 6f);
				DrawArc(pC, HexSize * 0.45f, 0, Mathf.Tau, 22, pcol, 2f);
			}
		}

		/// <summary>Colour + dash style for a predicted shot outcome (shared by the board line and the panel).</summary>
		/// <summary>Human-readable HE control effect (chosen by struck face).</summary>
		private static string HeText(HeEffect e) => e switch
		{
			HeEffect.AmbushBlocked => "AMBUSH BLOCK (front)",
			HeEffect.TrackDamaged  => "TRACK −1 AP (side)",
			HeEffect.Fire          => "FIRE (rear)",
			_                      => "impact",
		};

		private static void PredictedOutcomeColor(ShotResult pred, bool friendly, out Color col, out bool dashed)
		{
			switch (pred.Step)
			{
				case TerminalStep.Penetrated:
					col = friendly ? new Color(0.95f, 0.60f, 0.20f) : new Color(0.35f, 0.90f, 0.45f); dashed = false; break;
				case TerminalStep.HeImpact:
					col = new Color(0.85f, 0.55f, 0.95f); dashed = false; break; // HE = violet (control)
				case TerminalStep.Ricocheted:
					col = new Color(0.60f, 0.75f, 1f); dashed = true; break;
				case TerminalStep.BlockedByUnit:
				case TerminalStep.BlockedByLos:
					col = new Color(0.70f, 0.70f, 0.70f); dashed = true; break;
				case TerminalStep.OutOfRange:
					col = new Color(0.55f, 0.55f, 0.60f); dashed = true; break;
				default:
					col = Colors.White; dashed = true; break; // NotOnAxis
			}
		}

		/// <summary>Predicted-outcome text for the info panel (preview; no RNG). A penetration that would
		/// OVERKILL a non-empty-rack target is flagged as a deterministic Ammo Detonation (CD-COMBAT-NO-CRIT).</summary>
		private string PredictedOutcomeText(ShotResult pred, bool friendly)
		{
			string fp = friendly ? "FF " : "";
			string label = pred.Step switch
			{
				TerminalStep.Penetrated     => fp + $"PENETRATE  {pred.DamageDealt} dmg",
				TerminalStep.HeImpact       => fp + "HE ▸ " + HeText(pred.HeEffect),
				TerminalStep.Ricocheted     => "RICOCHET",
				TerminalStep.BlockedByUnit  => "BLOCKED (tank)",
				TerminalStep.BlockedByLos   => "BLOCKED (LOS)",
				TerminalStep.OutOfRange     => "OUT OF RANGE",
				_                           => "no shot (off-axis)",
			};

			if (pred.Step == TerminalStep.Ricocheted && pred.Bounced && pred.BounceTargetId >= 0 && pred.BounceHit.HasValue)
			{
				var bh = pred.BounceHit.Value;
				label += bh.Step != TerminalStep.Penetrated ? $" → bounce → #{pred.BounceTargetId} ricochet"
					   : bh.Detonated
						   ? $" → bounce → #{pred.BounceTargetId} pen {bh.DamageDealt} ‼ DETONATES"
						   : $" → bounce → #{pred.BounceTargetId} pen {bh.DamageDealt}";
			}
			if (pred.Step == TerminalStep.Penetrated && pred.PassedThrough && pred.PassThroughTargetId >= 0 && pred.PassThroughHit.HasValue)
			{
				var ph = pred.PassThroughHit.Value;
				label += ph.Step != TerminalStep.Penetrated ? $" ⇒ through ⇒ #{pred.PassThroughTargetId} stopped"
					   : ph.Detonated
						   ? $" ⇒ through ⇒ #{pred.PassThroughTargetId} pen {ph.DamageDealt} ‼ DETONATES"
						   : $" ⇒ through ⇒ #{pred.PassThroughTargetId} pen {ph.DamageDealt}";
			}
			if (pred.SetsFire)  label += " +fire🔥"; // HEAT penetration ignites the target
			if (pred.Detonated) label += "  ‼ DETONATES (overkill + live rack)";
			return label;
		}

		/// <summary>Actual-result text for the info panel while a shot animates (the roll is known here).</summary>
		private string ResolvedOutcomeText(in ShotResult r)
		{
			string label = r.Step switch
			{
				TerminalStep.Penetrated     => $"PENETRATE  {r.DamageDealt} dmg",
				TerminalStep.HeImpact       => "HE ▸ " + HeText(r.HeEffect),
				TerminalStep.Ricocheted     => "RICOCHET",
				TerminalStep.BlockedByUnit  => "BLOCKED (tank)",
				TerminalStep.BlockedByLos   => "BLOCKED (LOS)",
				TerminalStep.OutOfRange     => "OUT OF RANGE",
				_                           => "—",
			};
			if (r.Detonated) label += "  ‼ AMMO DETONATION";
			if (r.SetsFire)  label += " +fire🔥"; // HEAT penetration ignited the target
			if (r.Bounced && r.BounceTargetId >= 0 && r.BounceHit.HasValue)
			{
				var bh = r.BounceHit.Value;
				label += bh.Step == TerminalStep.Penetrated
					? (bh.Detonated ? $" → bounce → #{r.BounceTargetId} pen {bh.DamageDealt} ‼ DETONATION"
									: $" → bounce → #{r.BounceTargetId} pen {bh.DamageDealt}")
					: $" → bounce → #{r.BounceTargetId} ricochet";
			}
			if (r.PassedThrough && r.PassThroughTargetId >= 0 && r.PassThroughHit.HasValue)
			{
				var ph = r.PassThroughHit.Value;
				label += ph.Step == TerminalStep.Penetrated
					? (ph.Detonated ? $" ⇒ through ⇒ #{r.PassThroughTargetId} pen {ph.DamageDealt} ‼ DETONATION"
									: $" ⇒ through ⇒ #{r.PassThroughTargetId} pen {ph.DamageDealt}")
					: $" ⇒ through ⇒ #{r.PassThroughTargetId} stopped";
			}
			return label;
		}

		private void DrawBoard()
		{
			// Draw all valid hexes
			foreach (var cell in HexGrid.Disk(HexCoord.Zero, _boardRadius))
			{
				// An authored map may be a cut-out shape rather than a full disk, so the disk walk has to
				// skip hexes the board does not actually contain.
				if (!_terrain.IsValid(cell)) continue;
				bool isBlocker = _terrain.BlocksLos(cell);
				var fill   = isBlocker ? ColLosBlocker : ColHexDefault;
				DrawHexFilled(cell, fill);
				DrawHexOutline(cell, ColHexBorder);
			}

			// Gold glow under the tank the player has picked — drawn here (beneath the units) so the
			// selected tank sits on an unmistakable, distinct-from-cyan footprint even before its ring.
			if (_selectedId is int selHex && selHex >= 0 && selHex < _state.Units.Length
				&& _state.Units[selHex].IsAlive)
			{
				DrawHexFilled(_state.Units[selHex].Position, ColSelectGlow);
				DrawHexOutline(_state.Units[selHex].Position, ColSelectRing);
			}

			// Draw multi-hex reachable move highlights (brighter = cheaper/closer)
			foreach (var kv in _reachableCost)
			{
				DrawHexFilled(kv.Key, ColMovable);
				DrawHexOutline(kv.Key, ColSelected);
			}

			// Draw shoot highlights — enemy targets red, allied (friendly-fire) targets amber.
			int activeNow = ControlledId();
			foreach (var act in _legalActions)
			{
				if (act.Type != ActionType.Shoot) continue;
				ref var tgt = ref _state.Units[act.TargetId];
				bool friendly = activeNow >= 0 && tgt.Team == _state.Units[activeNow].Team;
				var fill    = friendly ? ColFfTarget : ColShootable;
				var outline = friendly ? new Color(0.95f, 0.7f, 0.2f) : new Color(0.9f, 0.3f, 0.3f);
				DrawHexFilled(tgt.Position, fill);
				DrawHexOutline(tgt.Position, outline);
				// The ally awaiting a confirming second click gets a bold pulsing ring (FF armed).
				if (act.TargetId == _pendingFfTarget)
				{
					float k = 0.5f + 0.5f * Mathf.Sin((float)_pulseT * 6f);
					DrawHexOutline(tgt.Position, new Color(1f, 0.55f, 0.1f, 0.6f + 0.4f * k));
				}
			}

			// Draw side-phase activation-order strip at bottom (default/suggested order; the player may
			// still pick any pending own unit — turn-structure.md Rule 3 squad orchestration).
			float stripX = 8f;
			float stripY = 680f;
			for (int i = 0; i < _state.ActivationOrder.Length; i++)
			{
				int uid = _state.ActivationOrder[i];
				ref var u = ref _state.Units[uid];
				var col = u.IsDestroyed ? new Color(0.2f, 0.2f, 0.2f)
						: u.IsDisabled ? ColDisabled
						: u.Team == Team.Player ? GetUnitColor(ref u)
						: GetUnitColor(ref u);
				bool isActive = uid == ControlledId();
				float bw = isActive ? 52f : 44f;
				float bh = isActive ? 52f : 44f;
				DrawRect(new Rect2(stripX + i * 54f - (bw - 44f) / 2f, stripY - (bh - 44f) / 2f, bw, bh), col);
				DrawRect(new Rect2(stripX + i * 54f - (bw - 44f) / 2f, stripY - (bh - 44f) / 2f, bw, bh),
					isActive ? ColSelected : ColHexBorder, false, 2f);
				// Rank number
				var center2D = new Vector2(stripX + i * 54f + 22f, stripY + 22f);
				DrawString(ThemeDB.FallbackFont, center2D - new Vector2(8, 8), $"{uid}", HorizontalAlignment.Left, -1, 16, Colors.White);
			}
		}

		private static readonly Color ColArmorFront = new(0.95f, 0.95f, 1.00f, 1f); // white  = front (thickest)
		private static readonly Color ColArmorSide  = new(0.95f, 0.75f, 0.30f, 1f); // amber  = side
		private static readonly Color ColArmorRear  = new(0.85f, 0.30f, 0.30f, 1f); // red    = rear (weakest)
		private static readonly Color ColTurret      = new(0.12f, 0.13f, 0.16f, 1f);
		private static readonly Color ColBarrel      = new(0.90f, 0.90f, 0.95f, 1f);

		/// <summary>Draws one armor-face edge: solid normally, DASHED once that face has been breached.</summary>
		private void DrawArmorEdge(Vector2 a, Vector2 b, Color col, bool breached, float width)
		{
			if (breached) DrawDashedLine(a, b, col, width, 5f);
			else          DrawLine(a, b, col, width);
		}

		/// <summary>A bright "hole punched here" marker at a breached plate's midpoint — readable even on a
		/// greyed-out Disabled hull (the dashed edge alone is easy to miss there).</summary>
		private void DrawBreachMark(Vector2 mid)
		{
			DrawCircle(mid, 5f, new Color(0.05f, 0.02f, 0.02f, 0.92f)); // dark rim
			DrawCircle(mid, 3f, new Color(1f, 0.40f, 0.20f, 0.95f));    // glowing breach
		}

		/// <summary>
		/// Visibility/fade of a tank dying in the current shot. Returns the wreck alpha (1→0) once the
		/// killing blow has visually landed, or −1 to mean "draw it alive — the blow hasn't landed yet".
		/// A penetrating kill and a ricochet are mutually exclusive, so at most one ordinary kill happens
		/// per shot; detonations consume every doomed tank together as the fireball plays.
		/// </summary>
		private float DeathFade(int unitId)
		{
			// The downrange over-penetration victim that does NOT detonate stays ALIVE until the through-round
			// reaches it, then fades on the through-impact (the last beat of the trajectory). If it DOES
			// detonate, it falls through to the blast path below and cooks off with the deferred fireball.
			if (_passThrough && unitId == _animResult.PassThroughTargetId && !_detonUnits.Contains(unitId))
			{
				if (_passFlying)  return -1f;                            // round still inbound
				if (_passImpact)  return (float)(_passImpactT / ImpactDur);
				if (_detonating)  return 0f;                             // through landed; a late blast plays
				return -1f;                                             // before the through-round launches
			}
			// Any shot that ends in an Ammo Detonation: every other doomed tank stays on the board for the
			// WHOLE trajectory (primary + through / bounce flight) and is consumed only when the deferred
			// fireball(s) finally play at the very end.
			if (_detonUnits.Count > 0)
				return _detonating ? (float)(_detonT / DetonDur) : -1f;
			// Ordinary kill (no detonation) — fade over the flash that actually lands the killing blow.
			if (_bounced)     return _bounceImpact ? (float)(_bounceImpactT / ImpactDur) : -1f;
			// A non-detonating through-shot: there is no dwell on the primary, so dissolve the doomed hull as
			// the shell punches onward (fades 1→0 across the through-flight) rather than popping out instantly.
			if (_passThrough) return _passFlying ? Mathf.Max(0f, 1f - (float)_passFlyT) : 0f;
			return _showImpact ? (float)(_impactT / ImpactDur) : -1f;
		}

		/// <summary>A charred, smoking hull silhouette for a tank currently being destroyed; fades with the blast.</summary>
		private void DrawWreck(ref TankState u, float fade)
		{
			float al     = Mathf.Clamp(fade, 0f, 1f);
			var   center = HexToPixel(u.Position);
			float r      = HexSize * 0.42f;
			float a      = Mathf.Pi / 6f + u.Facing * Mathf.Pi / 3f;
			var   fwd    = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
			var   side   = new Vector2(-fwd.Y, fwd.X);
			float hl = r * 1.05f, hw = r * 0.70f;
			var   p0 = center + fwd * hl + side * hw;
			var   p1 = center + fwd * hl - side * hw;
			var   p2 = center - fwd * hl - side * hw;
			var   p3 = center - fwd * hl + side * hw;

			DrawColoredPolygon(new[] { p0, p1, p2, p3 }, new Color(0.13f, 0.11f, 0.10f, 0.85f * al)); // charred hull
			DrawCircle(center, r * 0.5f, new Color(0.20f, 0.17f, 0.14f, 0.85f * al));                 // blown turret ring
			// A faint smoke puff drifting up as the wreck fades.
			DrawCircle(center + new Vector2(0f, -r * 0.45f), r * (0.5f + (1f - al) * 0.5f),
				new Color(0.32f, 0.31f, 0.30f, 0.30f * al));
		}

		private void DrawUnits()
		{
			foreach (ref var u in _state.Units.AsSpan())
			{
				if (u.IsDestroyed)
				{
					// Removed for good (death animation finished, or died outside a shot e.g. fire).
					if (!_pendingDeaths.Contains(u.Id)) continue;
					// Dying this shot: a fading wreck once the killing blow lands; drawn ALIVE until then.
					float df = DeathFade(u.Id);
					if (df >= 0f) { DrawWreck(ref u, df); continue; }
					// df < 0 → the blow has not visually landed yet → fall through and draw it alive.
				}

				var   center  = (u.Id == _moveAnimId)
					? _moveFrom.Lerp(_moveTo, (float)_moveT)   // slide between hexes
					: HexToPixel(u.Position);
				float r       = HexSize * 0.42f;
				var   bodyCol = u.IsDisabled ? ColDisabled : GetUnitColor(ref u);
				var   trimCol = u.IsDisabled ? ColHexBorder : GetTrimColor(ref u);

				// ── Orientation ───────────────────────────────────────────────────
				// Flat-top hex: neighbour for axis i lies across the EDGE midpoint, at
				// pixel angle (30° + 60°·i). Front points at the adjacent hex, not a vertex.
				float a    = Mathf.Pi / 6f + u.Facing * Mathf.Pi / 3f;
				var   fwd  = new Vector2(Mathf.Cos(a), Mathf.Sin(a));   // toward hull front
				var   side = new Vector2(-fwd.Y, fwd.X);                // perpendicular (left)

				// ── Per-class hull dimensions + silhouette ────────────────────────
				// COLOR = side; SHAPE = class.
				float hl, hw, turretR, barrelW;
				switch (u.Class)
				{
					case TankClass.Light:  hl = r * 1.30f; hw = r * 0.52f; turretR = r * 0.36f; barrelW = 2.5f; break;
					case TankClass.Medium: hl = r * 1.12f; hw = r * 0.80f; turretR = r * 0.52f; barrelW = 3.0f; break;
					default:               hl = r * 1.02f; hw = r * 1.00f; turretR = r * 0.64f; barrelW = 4.5f; break; // Heavy
				}

				var frontL = center + fwd * hl + side * hw;
				var frontR = center + fwd * hl - side * hw;
				var rearL  = center - fwd * hl + side * hw;
				var rearR  = center - fwd * hl - side * hw;

				// Breached PLATES (variant A) → drawn as DASHED armor edges. Left/right flanks are
				// tracked separately, so a cracked left flank dashes ONLY the left edge (the +side edges
				// are the Left plate, −side edges the Right plate — see HexGrid.ArmorPlate).
				bool brFront = (u.BreachedPlatesMask & (1 << VsConfig.PlateFront)) != 0;
				bool brLeft  = (u.BreachedPlatesMask & (1 << VsConfig.PlateLeft))  != 0;
				bool brRight = (u.BreachedPlatesMask & (1 << VsConfig.PlateRight)) != 0;
				bool brRear  = (u.BreachedPlatesMask & (1 << VsConfig.PlateRear))  != 0;

				if (u.Class == TankClass.Light)
				{
					// Sleek pointed hull — a 5-sided "arrow" nose.
					var nose = center + fwd * (hl * 1.18f);
					var shL  = center + fwd * (hl * 0.45f) + side * hw;
					var shR  = center + fwd * (hl * 0.45f) - side * hw;
					DrawColoredPolygon(new[] { nose, shR, rearR, rearL, shL }, bodyCol);
					DrawArmorEdge(shL, nose,   ColArmorFront, brFront, 4f); // front = two nose edges
					DrawArmorEdge(nose, shR,   ColArmorFront, brFront, 4f);
					DrawArmorEdge(shL, rearL,  ColArmorSide,  brLeft,  3f); // left flank
					DrawArmorEdge(shR, rearR,  ColArmorSide,  brRight, 3f); // right flank
					DrawArmorEdge(rearL, rearR, ColArmorRear, brRear,  3f); // rear
					if (brFront) DrawBreachMark(nose);
					if (brLeft)  DrawBreachMark((shL + rearL) * 0.5f);
					if (brRight) DrawBreachMark((shR + rearR) * 0.5f);
					if (brRear)  DrawBreachMark((rearL + rearR) * 0.5f);
				}
				else
				{
					// Rectangular hull (Medium / Heavy).
					DrawColoredPolygon(new[] { frontL, frontR, rearR, rearL }, bodyCol);

					if (u.Class == TankClass.Heavy)
					{
						// Armor skirt — a darker oversized outline + side track guards.
						var oL = center + fwd * hl       + side * (hw + 4f);
						var oR = center + fwd * hl       - side * (hw + 4f);
						var oRL = center - fwd * hl      + side * (hw + 4f);
						var oRR = center - fwd * hl      - side * (hw + 4f);
						DrawLine(oL, oRL, trimCol, 3f);   // left track guard
						DrawLine(oR, oRR, trimCol, 3f);   // right track guard
					}

					DrawArmorEdge(frontL, frontR, ColArmorFront, brFront, u.Class == TankClass.Heavy ? 6f : 5f);
					DrawArmorEdge(frontL, rearL,  ColArmorSide,  brLeft,  3f); // left flank
					DrawArmorEdge(frontR, rearR,  ColArmorSide,  brRight, 3f); // right flank
					DrawArmorEdge(rearL, rearR,   ColArmorRear,  brRear,  3f);
					if (brFront) DrawBreachMark((frontL + frontR) * 0.5f);
					if (brLeft)  DrawBreachMark((frontL + rearL) * 0.5f);
					if (brRight) DrawBreachMark((frontR + rearR) * 0.5f);
					if (brRear)  DrawBreachMark((rearL + rearR) * 0.5f);
				}

				// ── Turret (size scales with class) + barrel ──────────────────────
				DrawCircle(center, turretR, u.IsDisabled ? ColDisabled : ColTurret);
				DrawArc(center, turretR, 0, Mathf.Tau, 20, trimCol, 1.5f);
				// Barrel: rests along the hull front; while THIS unit fires, the turret rotates
				// to bear on the target (hull/armor facing is unchanged — VS merges hull+gun).
				// While in Ambush, the turret traverses to the LOCKED fire axis and stays there for the turn
				// (the hull armor facing is unchanged — you can watch a flank while the front covers a threat).
				float barrelAngle = a;
				if (u.Id == _aimId)
					barrelAngle = _aiming
						? Mathf.LerpAngle(_aimFromAngle, _aimToAngle, (float)_aimT)
						: _aimToAngle;
				else if (u.AmbushSet)
					barrelAngle = Mathf.Pi / 6f + u.AmbushAxis * Mathf.Pi / 3f;
				var barrelDir = new Vector2(Mathf.Cos(barrelAngle), Mathf.Sin(barrelAngle));
				var barrelEnd = center + barrelDir * (hl + r * 0.55f);
				DrawLine(center, barrelEnd, ColBarrel, barrelW);

				// Facing marker — a small pale chevron riding the hull front so EVERY tank's
				// orientation reads at a glance (front = thickest armor; the faceTier an attacker
				// catches depends entirely on this). Greyed out while Disabled.
				{
					var ftip   = center + fwd * (hl + r * 0.34f);
					var fbaseL = center + fwd * (hl - r * 0.02f) + side * (r * 0.20f);
					var fbaseR = center + fwd * (hl - r * 0.02f) - side * (r * 0.20f);
					var fcol   = u.IsDisabled ? ColDisabled : new Color(1f, 0.95f, 0.55f, 0.92f);
					DrawColoredPolygon(new[] { ftip, fbaseL, fbaseR }, fcol);
				}

				// HP as text "<current>/<max>" above the tank (burning marker appended).
				int    hpCur  = System.Math.Max(u.Hp, 0);
				float  hpFrac = u.IsDisabled ? 0f : (float)u.Hp / u.MaxHp;
				var    hpCol  = u.IsDisabled ? ColDisabled : (hpFrac > 0.5f ? ColHpBar : ColHpLow);
				string hpText = $"{hpCur}/{u.MaxHp}" + (u.FireTurns > 0 ? " 🔥" : "");
				DrawString(ThemeDB.FallbackFont, new Vector2(center.X - r, center.Y - r - 12f), hpText,
					HorizontalAlignment.Center, r * 2f, 14, hpCol);

				// Under the tank: its id (centered), colored by side — the at-a-glance handle the player
				// references ("fire 0 into 5").
				DrawString(ThemeDB.FallbackFont, new Vector2(center.X - r, center.Y + r + 8f), $"{u.Id}",
					HorizontalAlignment.Center, r * 2f, 15, u.IsDisabled ? ColDisabled : GetTrimColor(ref u));

				// Ammo loadout line under the id: AP<n> HE<n>. On the player's own tanks the currently
				// SELECTED shell (per-tank, toggled with T) is [bracketed] + brightened; a depleted rack is
				// dimmed red. AI tanks always fire AP, so no selection marker is shown for them.
				if (!u.IsDestroyed)
				{
					// Four racks under the id: AP / HT(=HEAT) / HE / AF(=APFSDS). On the player's own tanks the
					// SELECTED shell (per-tank, T-cycled) is [bracketed] + bright; a depleted rack is dimmed
					// red. AI tanks always fire AP, so no selection marker is shown for them.
					bool     player  = IsActiveSide(u); // brighten the selected shell only for the active side's own tanks
					AmmoType sel     = SelAmmo(u.Id);
					var      bigFont = ThemeDB.FallbackFont;
					float    ammoY   = center.Y + r + 24f;
					(string lbl, int cnt, AmmoType t)[] racks =
					{
						("AP", u.AmmoAp,     AmmoType.Ap),
						("HT", u.AmmoHeat,   AmmoType.Heat),
						("HE", u.AmmoHe,     AmmoType.He),
						("AF", u.AmmoApfsds, AmmoType.Apfsds),
					};
					const float gap = 5f;
					var  strs = new string[racks.Length];
					var  cols = new Color[racks.Length];
					var  wids = new float[racks.Length];
					float total = 0f;
					for (int k = 0; k < racks.Length; k++)
					{
						bool selHere = player && sel == racks[k].t;
						strs[k] = selHere ? $"[{racks[k].lbl}{racks[k].cnt}]" : $"{racks[k].lbl}{racks[k].cnt}";
						cols[k] = u.IsDisabled ? ColDisabled
								: racks[k].cnt > 0 ? (selHere ? ColAmmoSel : ColAmmoDim) : ColAmmoOut;
						wids[k] = bigFont.GetStringSize(strs[k], HorizontalAlignment.Left, -1, 10).X;
						total  += wids[k] + (k > 0 ? gap : 0f);
					}
					float ax = center.X - total * 0.5f;
					for (int k = 0; k < racks.Length; k++)
					{
						DrawString(bigFont, new Vector2(ax, ammoY), strs[k], HorizontalAlignment.Left, -1, 10, cols[k]);
						ax += wids[k] + gap;
					}
				}

				// Locked ambush axis — the "denial line" the enemy dares not cross. Drawn only for the ACTIVE
				// side's OWN ambushes: the other side's ambush posture stays hidden (fog-of-intent, hotseat).
				// Amber dashed ray from the tank along the locked axis out to weapon range (or the board edge).
				if (u.AmbushSet && IsActiveSide(u) && !_battleOver && !u.IsDisabled)
				{
					HexCoord end = u.Position;
					for (int s = 0; s < u.MaxRange; s++)
					{
						HexCoord n = HexGrid.Neighbor(end, u.AmbushAxis);
						if (!_terrain.IsValid(n)) break;
						end = n;
					}
					DrawDashedLine(center, HexToPixel(end), new Color(1f, 0.55f, 0.1f, 0.85f), 2.5f, 7f);
					DrawArc(HexToPixel(end), 6f, 0, Mathf.Tau, 16, new Color(1f, 0.55f, 0.1f, 0.85f), 2f);
				}

				// Active-unit marker — pulsing ring + chevron above (whose turn it is)
				if (u.Id == ControlledId() && !_battleOver)
				{
					float pulse = 0.5f + 0.5f * Mathf.Sin((float)_pulseT * 5f);
					var   ringCol = u.Team == Team.Player
						? new Color(0.16f, 0.62f, 0.72f, 0.4f + 0.5f * pulse)
						: new Color(0.85f, 0.30f, 0.25f, 0.4f + 0.5f * pulse);
					DrawArc(center, r + 10f + pulse * 4f, 0, Mathf.Tau, 32, ringCol, 3f);
					// downward chevron above the unit
					var tip = center + new Vector2(0, -r - 24f - pulse * 4f);
					DrawColoredPolygon(new[]
					{
						tip,
						tip + new Vector2(-8, -10),
						tip + new Vector2( 8, -10),
					}, ringCol);
				}

				// Selection highlight (player-picked unit) — a bold GOLD reticle: an outer ring plus four
				// corner brackets. Deliberately gold + static, so it never blends with the pulsing cyan/red
				// "whose turn" ring (they routinely land on the same tank during the player's phase).
				if (_selectedId == u.Id)
				{
					float sr = r + 15f;
					DrawArc(center, sr, 0, Mathf.Tau, 40, ColSelectRing, 3f);
					// Four corner brackets at the ring's diagonals for an unmistakable "targeted" frame.
					const float arm = 0.35f; // bracket half-length in radians
					float[] mids = { Mathf.Pi * 0.25f, Mathf.Pi * 0.75f, Mathf.Pi * 1.25f, Mathf.Pi * 1.75f };
					foreach (float m in mids)
						DrawArc(center, sr + 4f, m - arm, m + arm, 8, ColSelectRing, 3.5f);
				}
			}
		}

		private void DrawHud()
		{
			// Round counter & phase label (top-right)
			string phase = _orch.ActiveSide() == Team.AI ? "PLAYER 2 (black)" : "PLAYER 1 (blue)";
			if (_battleOver) phase = "BATTLE OVER";

			string header = $"Round {_state.Round}   {phase} to move   P1: {_state.ActiveCount(Team.Player)} | P2: {_state.ActiveCount(Team.AI)}";
			DrawString(ThemeDB.FallbackFont, new Vector2(700f, 24f), header,
				HorizontalAlignment.Left, -1, 20, ColSelected);
			DrawString(ThemeDB.FallbackFont, new Vector2(700f, 42f), $"seed {_battleSeed:X16}  (R = new fight)",
				HorizontalAlignment.Left, -1, 11, new Color(0.5f, 0.55f, 0.6f));

			// Last 4 log entries
			var logLines = _state.Log.TakeLast(4).ToList();
			for (int i = 0; i < logLines.Count; i++)
				DrawString(ThemeDB.FallbackFont, new Vector2(700f, 50f + i * 20f),
					logLines[i], HorizontalAlignment.Left, -1, 14, new Color(0.6f, 0.7f, 0.8f));

			// Legend (bottom-right)
			float lx = 760f, ly = 556f;
			DrawString(ThemeDB.FallbackFont, new Vector2(lx, ly), "ARMOR (color = face):", HorizontalAlignment.Left, -1, 13, Colors.White);
			DrawLine(new Vector2(lx + 4, ly + 18), new Vector2(lx + 34, ly + 18), ColArmorFront, 5f);
			DrawString(ThemeDB.FallbackFont, new Vector2(lx + 40, ly + 22), "front", HorizontalAlignment.Left, -1, 12, new Color(0.85f,0.88f,0.92f));
			DrawLine(new Vector2(lx + 96, ly + 18), new Vector2(lx + 126, ly + 18), ColArmorSide, 4f);
			DrawString(ThemeDB.FallbackFont, new Vector2(lx + 132, ly + 22), "side", HorizontalAlignment.Left, -1, 12, new Color(0.9f,0.78f,0.45f));
			DrawLine(new Vector2(lx + 184, ly + 18), new Vector2(lx + 214, ly + 18), ColArmorRear, 3f);
			DrawString(ThemeDB.FallbackFont, new Vector2(lx + 220, ly + 22), "rear", HorizontalAlignment.Left, -1, 12, new Color(0.9f,0.6f,0.6f));
			DrawDashedLine(new Vector2(lx + 4, ly + 38), new Vector2(lx + 34, ly + 38), ColArmorRear, 3f, 5f);
			DrawString(ThemeDB.FallbackFont, new Vector2(lx + 40, ly + 42), "dashed = breached (−1 armor on that face)", HorizontalAlignment.Left, -1, 12, new Color(0.82f,0.76f,0.70f));
			// Sides + shapes + controls
			DrawRect(new Rect2(lx, ly + 56, 14, 14), ColPlayerBody);
			DrawString(ThemeDB.FallbackFont, new Vector2(lx + 20, ly + 68), "Player 1", HorizontalAlignment.Left, -1, 12, ColPlayerTrim);
			DrawRect(new Rect2(lx + 78, ly + 56, 14, 14), ColEnemyBody);
			DrawString(ThemeDB.FallbackFont, new Vector2(lx + 98, ly + 68), "Player 2", HorizontalAlignment.Left, -1, 12, ColEnemyTrim);
			DrawString(ThemeDB.FallbackFont, new Vector2(lx + 170, ly + 68), "shape = class", HorizontalAlignment.Left, -1, 11, new Color(0.7f,0.75f,0.8f));
			// Marker key: gold reticle = your selected tank; pulsing ring = whose turn it is.
			DrawArc(new Vector2(lx + 8, ly + 84), 7f, 0, Mathf.Tau, 24, ColSelectRing, 3f);
			DrawString(ThemeDB.FallbackFont, new Vector2(lx + 20, ly + 88), "gold = selected", HorizontalAlignment.Left, -1, 12, new Color(1f,0.86f,0.35f));
			DrawArc(new Vector2(lx + 132, ly + 84), 7f, 0, Mathf.Tau, 24, new Color(0.16f,0.62f,0.72f,0.9f), 3f);
			DrawString(ThemeDB.FallbackFont, new Vector2(lx + 144, ly + 88), "pulsing = whose turn", HorizontalAlignment.Left, -1, 12, new Color(0.55f,0.82f,0.9f));
			DrawString(ThemeDB.FallbackFont, new Vector2(lx, ly + 106), "LMB select/move · RMB fire · G ambush→aim mouse→RMB · V push→click adj enemy · Space end · Q/E rotate · T shell · X douse · R restart · wheel · pan", HorizontalAlignment.Left, -1, 12, new Color(0.7f,0.75f,0.85f));
		}

		private void UpdateMessage()
		{
			int activeId = ControlledId();
			string statusTok = activeId >= 0 && _state.Units[activeId].HasActionToken ? "[action]" : "[spent]";
			string statusStr = _battleOver ? _message : activeId >= 0
				? $"[{activeId}] {VsConfig.ClassName[(int)_state.Units[activeId].Class]} " +
				  $"{_state.Units[activeId].Team} MP={_state.Units[activeId].MpRemaining} "
				+ $"{statusTok} Ammo={_state.Units[activeId].AmmoAp}  | {_message}"
				: _message;
			_statusLabel.Text = statusStr;
			_logLabel.Text = string.Join("\n", _state.Log.TakeLast(3));
			QueueRedraw();
		}

		// ── Camera ────────────────────────────────────────────────────────────

		/// <summary>Zooms by <paramref name="factor"/> while keeping the world point under
		/// <paramref name="screen"/> fixed (zoom-toward-cursor). Adjusts pan to compensate.</summary>
		private void ZoomAt(Vector2 screen, float factor)
		{
			float old  = HexSize;
			float next = Mathf.Clamp(old * factor, 8f, 160f);
			if (Mathf.IsEqualApprox(next, old)) return;
			// World coords (in hex units) under the cursor before the zoom.
			float worldFx = (screen.X - OriginX - _panX) / old;
			float worldFy = (screen.Y - OriginY - _panY) / old;
			HexSize = next;
			// Re-solve pan so the same world point still maps to the cursor.
			_panX = screen.X - OriginX - next * worldFx;
			_panY = screen.Y - OriginY - next * worldFy;
			QueueRedraw();
		}

		// ── Hex math helpers ──────────────────────────────────────────────────

		private Vector2 HexToPixel(HexCoord c)
		{
			float x = HexSize * (3f / 2f * c.Q);
			float y = HexSize * (Mathf.Sqrt(3f) / 2f * c.Q + Mathf.Sqrt(3f) * c.R);
			return new Vector2(OriginX + _panX + x, OriginY + _panY + y);
		}

		private HexCoord? PixelToHex(Vector2 p)
		{
			float px = (p.X - OriginX - _panX) / HexSize;
			float py = (p.Y - OriginY - _panY) / HexSize;
			float q  = (2f / 3f) * px;
			float r  = (-1f / 3f) * px + (Mathf.Sqrt(3f) / 3f) * py;
			var   coord = RoundCube(q, r, -q - r);
			return _terrain.IsValid(coord) ? coord : null;
		}

		private static HexCoord RoundCube(float fq, float fr, float fs)
		{
			int q = (int)Mathf.Round(fq), r = (int)Mathf.Round(fr), s = (int)Mathf.Round(fs);
			float dq = Mathf.Abs(q - fq), dr = Mathf.Abs(r - fr), ds = Mathf.Abs(s - fs);
			if (dq > dr && dq > ds) q = -r - s;
			else if (dr > ds)       r = -q - s;
			else                    s = -q - r;
			return new HexCoord(q, r, s);
		}

		private void DrawHexFilled(HexCoord c, Color col)
		{
			var pts = HexCorners(c);
			DrawPolygon(pts, new[] { col });
		}

		private void DrawHexOutline(HexCoord c, Color col)
		{
			var pts = HexCorners(c);
			for (int i = 0; i < 6; i++)
				DrawLine(pts[i], pts[(i + 1) % 6], col, 1f);
		}

		private Vector2[] HexCorners(HexCoord c)
		{
			var center = HexToPixel(c);
			var corners = new Vector2[6];
			for (int i = 0; i < 6; i++)
			{
				// Flat-top hex: corner angles are 0°, 60°, 120°, ...
				float angle = Mathf.Pi / 180f * (60f * i);
				corners[i] = center + new Vector2(HexSize * Mathf.Cos(angle), HexSize * Mathf.Sin(angle));
			}
			return corners;
		}

		/// <summary>Body color encodes the SIDE only (player = blue, enemy = red).</summary>
		private static Color GetUnitColor(ref TankState u)
			=> u.Team == Team.Player ? ColPlayerBody : ColEnemyBody;

		private static Color GetTrimColor(ref TankState u)
			=> u.Team == Team.Player ? ColPlayerTrim : ColEnemyTrim;
	}
}
