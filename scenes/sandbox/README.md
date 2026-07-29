# Tank Render Sandbox

Test scene for the ported unit renderer (`src/Presentation/Units/TankView.cs`).
Not shipped content — it exists to drive and verify the renderer by hand.

## Run

```bash
godot --path . res://scenes/sandbox/TankSandbox.tscn
```

Screenshot modes (write PNGs to `user://shots/`, then quit):

```bash
godot --path . res://scenes/sandbox/TankSandbox.tscn -- --auto-shot
```

```bash
godot --path . res://scenes/sandbox/TankSandbox.tscn -- --auto-sheet
```

`--auto-shot` plays idle → independent turret → shot → death → wreck.
`--auto-sheet` renders the direction alignment sheet (all 12 hull frames, then a
fixed hull with the turret swept). Current output is kept in
`production/qa/evidence/tank-render-2026-07-29/`.

## Controls

| Input | Effect |
|---|---|
| `Q` / `E` | Turn the hull one hex axis (tweened; clears the turret aim) |
| `A` / `D` | Turn the turret only, ±60° |
| `F` | Toggle turret-follows-mouse |
| `LMB` | Aim the turret at the hex under the cursor |
| `RMB` | Turn the hull toward the hex under the cursor |
| `W` | Drive one hex forward along the hull heading |
| `SPACE` | Fire (double-tap salvo; kills the other tank if it is in the barrel's cone) |
| `X` | Blow up the selected tank |
| `R` | Reset both tanks |
| `TAB` | Switch the controlled tank |
| `P` | Screenshot to `user://shots` |

## How the rendering works

The sprite **never rotates**. A world angle is quantised into an atlas frame, so the
hand-drawn perspective of the art stays correct at every heading:

- **Hull** — one `Sprite2D` per unit, `Hframes/Vframes` = the atlas grid (16×16, 256 px
  cells). `assets/shaders/unit_frame.gdshader` offsets UV to the chosen cell and picks
  between the live/wreck and alliance-0/alliance-1 atlases. Frame =
  `atlasRow * frameCount + directionFrame`; the tank owns cells 240…251.
- **Turret** — a child `Sprite2D` whose quad spans the whole `tower_guns_atlas.png`;
  `assets/shaders/sprite_atlas_frame.gdshader` remaps UV to one cell chosen per instance.
  It computes its frame from the *aim* angle while the hull uses the *hull* angle — that
  is the entire mechanism behind independent hull/turret facing. Mount point comes from
  the per-direction `anchors` plus the per-frame `frame_pivots` in the config.
- **Firing** — `muzzles[direction]` gives the gun tip in the turret frame's UV space; the
  flash sprite is placed there and rotated toward the actual target, so the shot line is
  exact even though the turret art is quantised to 60°.
- **Death** — explosion strip → 0.15 s beat → `unit_state = 2` swaps the body to the wreck
  atlas, hides addons, and drops a scorch decal on the ground plane.

One `ShaderMaterial` is shared per shader; everything per-unit (frame, alliance, state,
tint) is an *instance* uniform, which keeps all bodies in a single 2D draw call
(ADR-0015 forbids per-node material overrides for exactly this reason).

## Where it came from

Ported from `D:\Projects\Godot\ma3` (Vendetta), mod `cartoon_units`:

| Ours | ma3 source |
|---|---|
| `src/Presentation/Units/TankView.cs` | `src/Vendetta/prefabs/unit/Unit.cs` |
| `src/Presentation/Units/TankView.Addons.cs` | `src/Vendetta/scripts/Units/Unit.AddOns.cs` |
| `src/Presentation/Effects/StripEffect.cs` | `scripts/Units/OneShotEffect.cs` + `WeaponEffect.cs` |
| `src/Presentation/Data/UnitVisualsConfig.cs` | `scripts/ClientData/DataModel/UnitAddonRecord.cs` |
| `assets/data/unit-visuals.json` | `src/mods/cartoon_units/data/unit_visuals.json` (tank entry only) |
| `assets/shaders/*.gdshader` | `assets/shaders/unit_frame.gdshader`, `shaders/sprite_animation/sprite_atlas_frame.gdshader` |
| `assets/art/units/*`, `assets/vfx/units/*` | `mods/cartoon_units/assets/units/**` |

Deliberately **not** ported: camera counter-rotation and the Y-squeezed board frame,
the shared `AddonLayer` batching layer, walk-cycle atlases, projectile flight, transports,
world tags/HP labels, audio. Turret aim is stored as an angle (not a target hex) so it can
be tweened; ma3 stores the target hex.

The authored numbers (anchors, pivots, muzzle UVs, frame offsets) are unchanged, which is
why the ported art lines up: ma3's board and ours are both flat-top hex, so the six axes
land on the same screen angles the atlases were drawn for.
