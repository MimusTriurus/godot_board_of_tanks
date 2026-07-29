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
| `heavy-2-independent-turret.png` | Hull frame 16 (south) with the turret held at 60° — HUD reads `[independent]`. Turret seats on the hull ring from a single `[0.5, 0.5]` anchor + pivot, which is what preserving the source cell centres buys. | PASS |
| `heavy-3-muzzle-flash.png` | Flash spawns on the barrel tip from the script-measured `muzzles` table. Aim 79.1° now resolves to a frame ~0.35° off (32 frames = 11.25° steps) versus up to 30° off on the 6-frame ma3 turret. | PASS |
| `heavy-4-death-burst.png` | Reused ma3 explosion strip plays on the target at the new art's scale. | PASS |
| `heavy-5-wreck.png` | No wreck atlas → `dead_fallback` drains the hull to grey-green and darkens it, turret hidden, scorch decal under it. Reads as destroyed. | PASS |
| `heavy-6-direction-sheet.png` | 12 hull headings 30° apart: smooth progression, turret tracks the hull, no offset break. Then hull pinned south with the turret swept: hull identical in all 12, barrels walk around, turret stays seated at every frame — anchor/pivot assumption holds across the whole sheet. | PASS |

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
