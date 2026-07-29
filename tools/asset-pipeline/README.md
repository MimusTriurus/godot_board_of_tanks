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
| Hull and turret are two stacked blocks with **different** cell pitch (203.125×141.1875 vs 184.14×128.8) | Cuts each block on its own measured pitch |
| Turret block was rendered at ~90.7% of the hull's scale | Upscales turret cells by 1.10310 (Lanczos) so both share one world scale |
| Non-integer pitch, no uniform grid | Lays both out in integer 256 px cells, POT sheet |

The cut is centred on each source **cell centre**, never on the sprite's bounding box.
Both blocks were rendered about the same model origin, so preserving cell centres is
what lets the turret sit on the hull with a plain `[0.5, 0.5]` anchor and pivot — no
per-frame anchor table needed.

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
