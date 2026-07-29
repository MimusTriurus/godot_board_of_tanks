# Test Evidence — Tank Renderer Port (ma3 → Iron Hex)

| Field | Value |
|---|---|
| Date | 2026-07-29 |
| Story | none (ad-hoc port requested in session) |
| Type | Visual / UI — evidence is screenshots + manual walkthrough (ADVISORY gate) |
| Scene | `scenes/sandbox/TankSandbox.tscn` |
| Engine | Godot 4.6.2 mono, Compatibility (OpenGL 3.3) renderer |
| Screens | `production/qa/evidence/tank-render-2026-07-29/` |

Automated tests: none. `tests/IronHex.Tests.csproj` is deliberately Godot-free (it links only
`src/Foundation` + the VS sim), and every code path here needs `Sprite2D` / shader instance
uniforms. Per the project's test matrix, visual work is gated on screenshots, not unit tests.

## Reproduce

```bash
godot --path . res://scenes/sandbox/TankSandbox.tscn -- --auto-shot
```

```bash
godot --path . res://scenes/sandbox/TankSandbox.tscn -- --auto-sheet
```

Both write to `user://shots/`; the files below were copied from there unmodified.

## Results

| Screenshot | What it proves | Verdict |
|---|---|---|
| `1-idle.png` | Two tanks on a flat-top hex grid; alliance 0 (yellow, `units_atlas_pl`) and alliance 1 (blue, `units_atlas_fn`) render from one shared material via the `alliance_id` instance uniform. Hull heading matches hex axis 0 (`120°` → frame 4). | PASS |
| `2-independent-turret.png` | Hull faces south (`180°`, frame 2) while the turret holds `60°` — HUD reads `[independent]`. Both tanks show hull and barrel pointing different ways. | PASS |
| `3-muzzle-flash.png` | Flash spawns at the barrel tip (from `muzzles[turretFrame]`) and is rotated at the true target angle (`79.1°`) even though the turret art is quantised to the nearest 60° frame — same behaviour as ma3. | PASS |
| `4-death-burst.png` | `bigexplosions_atlas` burst plays on the target while the shooter's second salvo flash is still on screen (`flash_count: 2`, `flash_salvo_delay: 0.4`). | PASS |
| `5-wreck.png` | After the 0.15 s beat the body swaps to `wrecks_atlas_pl` (`unit_state = 2`), the turret addon is hidden, and the `burnt_place` scorch decal is drawn on the ground plane below the wreck. | PASS |
| `6-direction-sheet.png` | Row 1: all 12 hull frames at 30° steps, turret following — smooth progression, no frame-offset break. Row 2: hull pinned south, turret swept through 12 aims — hull sprite is identical in all 12 while the barrel walks around; pairs repeat because the tank turret atlas ships 6 directions, as in ma3. Anchors/pivots keep the turret seated on the hull at every frame. | PASS |

## Notes / follow-ups

- Turret aim resolution is 60° (6 frames of art). Smooth 30° turret aiming would need
  either 12-frame tank turret art or reusing the 12-frame tower turret block.
- `_unitScaleMultiplier = 7.5` in the sandbox is a visual fit to a 92 px hex, not a
  balance value — the shipped board will set its own zoom.
- Mipmaps were enabled on the unit/wreck/turret atlases (`mipmaps/generate=true`) to kill
  zoom shimmer; watch for cell bleed at extreme zoom-out, since the shader clamps UV per
  frame but mip levels still average across cell borders.
- Running the Godot **4.6.2** editor rewrites `IronHex.csproj` to `Godot.NET.Sdk/4.6.2`
  and leaves an `IronHex.csproj.old.N` backup. That change was reverted; the project stays
  on 4.6.1 as committed.
