# Asset Pipeline

Offline tools that turn source art into engine-ready atlases. Each script is a Godot
`SceneTree` script — no editor, no C# build needed:

```bash
godot --headless --path . --script res://tools/asset-pipeline/<script>.gd
```

`source/` holds the raw art and carries a `.gdignore`, so Godot never imports those
files as game resources. Keep sources here: the outputs under `assets/` are derived and
must stay reproducible from them.

After running a packer, re-import so Godot picks up the new textures, and check
`IronHex.csproj` afterwards — the 4.6.2 editor rewrites its SDK line:

```bash
godot --headless --path . --import
```

## pack_heavy_tank.gd

`source/HeavyTank.png` → `assets/art/units/heavy_tank_hull.png` + `heavy_tank_turret.png`
(both 2048×1024, 8×4 grid of 256 px cells, 32 directions each).

The source is a renderer contact sheet, not an atlas. What the script has to fix:

| Problem in the source | What the script does |
|---|---|
| Hull and turret are two stacked blocks with **different** cell pitch (203.18×140.78 vs 184.15×128.56) | Cuts each block on its own measured pitch |
| Non-integer pitch, no uniform grid | Lays both out in integer 256 px cells, POT sheet |

**The turret is not rescaled**, and this is the trap: the smaller turret pitch is the exporter
cropping its canvas tighter around a smaller object, *not* a scale difference. Deriving a scale
from the pitch ratio (1.10338) inflates the turret by 10%, which reads as "fine at cardinal
aims, axis drifts at diagonals" — an oversized turret stays symmetric facing N/S/E/W and slides
visibly off everywhere else. Verified by compositing both candidates on the same hull: at 1.0 the
skirt sits inside the deck with the tracks visible, at 1.103 the roof spills over onto the tracks.

The cut is centred on each frame's **rotation axis**, never on the sprite's bounding box
and never on the cut rectangle: at the sheet edges the cut comes back a pixel or two
short, and centring *that* would leak the clamping error straight into the pivot.

### Recovering the grid (do not eyeball it)

The block pitches are measured from the art, not read off the block edges. Two estimators,
neither of which needs to know anything about the model:

- frames 90° apart share a column and sit on the same projected ellipse, so their centroid
  offsets cancel — the mean of a column's four centroids **is** that column's cell centre.
  A line fit over the eight columns gives `cw` and `x0`.
- frames `i` and `i+16` are 180° apart and cancel pairwise, so comparing the two row groups
  gives `ch` and `y0`.

This matters: eyeballing the block edges put the hull off by (−2, −1.1) px and the turret
off by **+5.1 px in y**, which showed up in game as the turret riding off the hull's axis.
`_calibrate_grid()` re-measures on every run and prints a warning when the constants drift
by more than half a pixel — re-run it after any change to the source sheet.

### The one number that cannot be derived

Hull and turret were **separate render passes**, so the height of each block's origin above
the ground is not recoverable from the sprites. Only the horizontal axis and the per-frame
wobble are exact; the turret's vertical seat is authored in the config as
`anchors: [[0.5, 0.4688]]` (8 px up in the 256 px cell). It was picked from a zoomed
composite sweep at four headings: below that the skirt sinks into the deck, above it the
deck shows through under the turret. ma3's own art needed the same kind of authored value
(`0.40994`). Re-fit it if `TURRET_SCALE` ever changes — the two are coupled.

It also measures the **muzzle anchors** off the art: for each of the 32 turret frames it
walks the aim ray and takes the farthest dark-grey pixel on each side of the axis (grey
excludes the green hull, the luminance cap excludes the white antennae, which would
otherwise win on north-facing frames). The printed `"muzzles"` block goes straight into
`assets/data/unit-visuals-heavytank.json`. A magenta-dotted overlay lands in
`user://shots/heavy_tank_muzzle_probe.png` so the hits can be eyeballed.

Frame order, verified against that overlay: **frame 0 faces north and the index runs
counter-clockwise** (8 = west, 16 = south, 24 = east), which is exactly `TankView`'s
quantisation with `frame_offset = 0`.

The run is deterministic — same input, byte-identical output.

### Known gaps in this art

- **One colour only.** Alliance colour comes from the shader hue rotation
  (`alliance_hue_shift` in the config); greys and whites are left alone.
- **No wreck frames.** The dead state uses the `dead_fallback` desaturate + darken path.
- Muzzle detection is per-pixel and can land a few pixels short on heavily foreshortened
  frames. A 0.5 s flash hides it; re-run and check the overlay if the art changes.
