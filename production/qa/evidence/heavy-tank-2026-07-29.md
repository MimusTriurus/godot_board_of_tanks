# Test Evidence — HeavyTank Art Pack (32-direction hull + turret)

| Field | Value |
|---|---|
| Date | 2026-07-29 |
| Story | none (ad-hoc art integration requested in session) |
| Type | Visual — evidence is screenshots (ADVISORY gate) |
| Scene | `scenes/sandbox/TankSandbox.tscn`, art pack `heavy_tank` |
| Engine | Godot 4.6.2 mono, Compatibility (OpenGL 3.3) renderer |
| Screens | `production/qa/evidence/heavy-tank-2026-07-29/` |

Source art: `tools/asset-pipeline/source/HeavyTank.png` (renderer contact sheet, 1625×1081).
Packed by `tools/asset-pipeline/pack_heavy_tank.gd` into `heavy_tank_hull.png` and
`heavy_tank_turret.png` (2048×1024, 8×4 grid, 256 px cells, 32 directions each).

**Zero renderer code changes were needed for the new frame counts** — `TankView` reads
`frame_count`, grid and offsets from the config. The code that did change is additive:
shader hue rotation for alliance colour and the desaturate dead-state fallback, both
needed because this art ships one colour and no wreck frames.

## Reproduce

```bash
godot --headless --path . --script res://tools/asset-pipeline/pack_heavy_tank.gd
```

```bash
godot --path . res://scenes/sandbox/TankSandbox.tscn -- --auto-shot --pack=heavy_tank
```

```bash
godot --path . res://scenes/sandbox/TankSandbox.tscn -- --auto-sheet --pack=heavy_tank
```

## Results

| Screenshot | What it proves | Verdict |
|---|---|---|
| `heavy-1-idle.png` | Both tanks render from a single green sheet; alliance 1 is repainted red by the shader hue rotation (`alliance_hue_shift: [0.0, 0.67]`) while barrels, tracks and white markings stay neutral. | PASS |
| `heavy-2-independent-turret.png` | Hull frame 16 (south) with the turret held at 60° — HUD reads `[independent]`. Turret seats on the hull deck at both headings. | PASS |
| `heavy-3-muzzle-flash.png` | Flash spawns on the barrel tip from the script-measured `muzzles` table. Aim 79.1° now resolves to a frame ~0.35° off (32 frames = 11.25° steps) versus up to 30° off on the 6-frame ma3 turret. | PASS |
| `heavy-4-death-burst.png` | Reused ma3 explosion strip plays on the target at the new art's scale. | PASS |
| `heavy-5-wreck.png` | No wreck atlas → `dead_fallback` drains the hull to grey-green and darkens it, turret hidden, scorch decal under it. Reads as destroyed. | PASS |
| `heavy-6-direction-sheet.png` | 12 hull headings 30° apart: smooth progression, turret tracks the hull, no offset break. Then hull pinned south with the turret swept: hull identical in all 12, barrels walk around, turret stays seated at every frame. | PASS |
| `7-anchor-calibration.png` | Composite sweep used to author the turret's vertical seat (offsets −4…−20 px at two symmetric headings). Below the chosen value the skirt overhangs the front plate, above it the deck shows through. | reference, not a test |

## Axis alignment fix (same day, after first review)

First pass put the turret off the hull's axis. Two causes, both in the packer:

1. **Grid was eyeballed from the block edges.** Re-measuring it from the art (frames 90°
   apart cancel in x, 180° pairs cancel in y — see the pipeline README) showed the hull cut
   was off by (−2, −1.1) px and the turret cut by **+5.1 px in y**.
2. **Cuts were centred on the cut rectangle**, so wherever the rectangle got clamped at a
   sheet edge the pivot inherited the clamping error. Now the rotation axis is placed on the
   output cell centre and the blit offset is derived from where the axis fell inside the cut.

What remains authored rather than derived: hull and turret were separate render passes, so
each block's origin height above the ground is not recoverable from the sprites. The turret's
vertical seat is authored, picked from the calibration sweep above. The muzzle table is
regenerated after every re-cut, since it is measured off the packed sheet.

## Scale fix (second review round — "at diagonals the axis is still wrong")

The remaining misfit was **not** an axis error at all: the turret was 10% too large.

`TURRET_SCALE` had been derived from the ratio of the two blocks' cell pitch (1.10338), on the
assumption that the turret block was rendered at a smaller scale. It was not — the exporter
simply cropped the canvas tighter around a smaller object, so the correct scale is **1.0**.

This is why the complaint pointed at diagonals: an oversized turret stays symmetric when it
faces N/S/E/W, so the error hides at cardinal aims and only shows as apparent axis drift in
between. Compositing both candidates on the same hull settles it — at 1.0 the skirt sits inside
the deck with the tracks still visible, at 1.103 the roof spills over the hull sides onto the
tracks.

The vertical seat was re-fitted afterwards (the two are coupled): `anchors: [[0.5, 0.4688]]`,
8 px up instead of 13, and the muzzle table was regenerated again.

Regression check on the ma3 pack after the shader edits: `tank-render-2026-07-29/5-wreck.png`
and `6-direction-sheet.png` were regenerated — wreck atlas art, per-alliance colours and
turret alignment all unchanged (hue shift defaults to 0 when the config omits it).

## Notes / follow-ups

- `unit_sprite_scale: 0.11` was fitted so the tank reads at ~70% of a 92 px hex; the
  shipped board will set its own zoom.
- Muzzle table is measured per pixel and can sit a few pixels short on heavily
  foreshortened frames. Overlay to re-check: `user://shots/heavy_tank_muzzle_probe.png`.
- Missing art for this pack, if it becomes the main style: wreck frames, and a second
  hue for a third faction is free but needs a design call on colours.
- Mipmaps are on for both new atlases (`mipmaps/generate=true`).
