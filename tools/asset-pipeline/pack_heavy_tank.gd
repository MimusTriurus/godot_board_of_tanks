# Repacks the HeavyTank contact sheet into two engine-ready atlases and measures
# the gun-muzzle anchors straight off the art.
#
#   godot --headless --path . --script res://tools/asset-pipeline/pack_heavy_tank.gd
#
# Why this exists: the source sheet (tools/asset-pipeline/source/HeavyTank.png) is a
# renderer contact sheet, not an atlas — hull and turret sit in two stacked blocks
# with DIFFERENT, non-integer cell pitches (203.125x141.1875 vs 184.14x128.8), and
# the turret block was rendered ~90.7% the scale of the hull. TankView needs one
# uniform integer grid per texture, so each block is re-cut on its own pitch, the
# turret is scaled up to hull scale, and both land in 256px cells.
#
# The cut is centred on each source CELL centre, never on the sprite's bounding box:
# both blocks were rendered about the same model origin, so keeping cell centres is
# what lets the turret sit on the hull with a plain [0.5, 0.5] anchor and pivot.
#
# Deterministic: same input -> byte-identical output.
extends SceneTree

const SOURCE := "res://tools/asset-pipeline/source/HeavyTank.png"
const OUT_HULL := "res://assets/art/units/heavy_tank_hull.png"
const OUT_TURRET := "res://assets/art/units/heavy_tank_turret.png"
const DEBUG_MUZZLES := "user://shots/heavy_tank_muzzle_probe.png"

const COLS := 8
const ROWS := 4
const CELL := 256
const FRAMES := COLS * ROWS

# Grid RECOVERED from the art, not eyeballed from the block edges — see
# _calibrate_grid(). Eyeballed values were off by (-2, -1.1) px on the hull and
# +5.1 px in y on the turret, which is exactly the amount the turret looked
# misaligned on the hull. Kept as constants so the packer stays deterministic and
# reviewable; re-run with VERIFY_GRID to re-measure after any art change.
const HULL_GRID := {"x0": -1.996, "y0": -1.133, "cw": 203.1817, "ch": 140.7760}
const TURRET_GRID := {"x0": -0.540, "y0": 570.099, "cw": 184.1454, "ch": 128.5589}

# Re-measures the grid from the sheet and prints it next to the constants above.
const VERIFY_GRID := true

# The turret is NOT rescaled. The turret block's smaller cell pitch is the exporter
# cropping its canvas tighter around a smaller object — it is not a scale difference, and
# deriving a scale from the pitch ratio (1.10338) blows the turret up by 10%. That reads as
# "fine at cardinal aims, axis drifts at diagonals": an oversized turret stays symmetric
# when it faces N/S/E/W and slides visibly off everywhere else. Verified by compositing
# both candidates onto the same hull — at 1.0 the skirt sits inside the deck with the
# tracks still visible, at 1.103 the roof spills over the hull sides onto the tracks.
const TURRET_SCALE := 1.0

# Frame k faces atlas angle -k * (360 / FRAMES): frame 0 = north, and the index runs
# counter-clockwise (frame 8 = west, 16 = south, 24 = east). That matches TankView's
# quantisation with frame_offset = 0.
const DEGREES_PER_FRAME := 360.0 / FRAMES

# Muzzle probing: a barrel tip is the farthest DARK GREY pixel along the aim ray.
# Greys separate barrels from the green hull; the luminance cap drops the white
# antennae, which would otherwise win at north-facing frames.
const MUZZLE_MAX_SATURATION := 0.28
const MUZZLE_MAX_LUMINANCE := 0.62
const MUZZLE_CONE_DEGREES := 42.0


func _init() -> void:
	var source := _load_source()
	if source == null:
		quit(1)
		return

	if VERIFY_GRID:
		_calibrate_grid(source, "hull", HULL_GRID)
		_calibrate_grid(source, "turret", TURRET_GRID)

	var hull := _repack(source, HULL_GRID, 1.0)
	var turret := _repack(source, TURRET_GRID, TURRET_SCALE)

	_save(hull, OUT_HULL)
	_save(turret, OUT_TURRET)
	print("turret scale %.3f (pitch ratio would have been %.5f — see TURRET_SCALE)"
		% [TURRET_SCALE, HULL_GRID.cw / TURRET_GRID.cw])
	_report_sprite_extents(hull, "hull")
	_report_sprite_extents(turret, "turret")
	_report_muzzles(turret)
	quit()


func _load_source() -> Image:
	var path := ProjectSettings.globalize_path(SOURCE)
	var image := Image.load_from_file(path)
	if image == null:
		printerr("cannot read source sheet: ", path)
		return null
	image.convert(Image.FORMAT_RGBA8)
	print("source ", image.get_width(), "x", image.get_height())
	return image


## Cuts one block on its own pitch and lays it out as COLS x ROWS cells of CELL px,
## optionally rescaling so both blocks end up at the same world scale.
##
## The rotation axis — the source cell centre — is placed on the output cell centre for
## every frame, and the blit offset is derived from where the axis actually fell inside
## the (possibly clamped) cut. Centring the CUT instead would leak the clamping error
## into the pivot: at the sheet edges the cut comes back a pixel or two short, and the
## turret would then ride off the hull's axis by that much.
func _repack(source: Image, grid: Dictionary, scale: float) -> Image:
	var sheet := Image.create(COLS * CELL, ROWS * CELL, false, Image.FORMAT_RGBA8)
	sheet.fill(Color(0, 0, 0, 0))
	var bounds := Rect2i(0, 0, source.get_width(), source.get_height())

	for row in ROWS:
		for col in COLS:
			var axis := Vector2(
				grid.x0 + (col + 0.5) * grid.cw,
				grid.y0 + (row + 0.5) * grid.ch)

			# Widest cut that cannot reach into a neighbouring frame.
			var wanted := Rect2i(
				int(floor(axis.x - grid.cw * 0.5)),
				int(floor(axis.y - grid.ch * 0.5)),
				int(ceil(grid.cw)),
				int(ceil(grid.ch)))
			var src := wanted.intersection(bounds)
			if src.size.x <= 0 or src.size.y <= 0:
				continue

			var cell := source.get_region(src)
			var axis_in_cell := axis - Vector2(src.position)
			if not is_equal_approx(scale, 1.0):
				cell.resize(
					int(round(cell.get_width() * scale)),
					int(round(cell.get_height() * scale)),
					Image.INTERPOLATE_LANCZOS)
				axis_in_cell *= scale

			var dst := Vector2i(
				col * CELL + int(round(CELL * 0.5 - axis_in_cell.x)),
				row * CELL + int(round(CELL * 0.5 - axis_in_cell.y)))
			sheet.blit_rect(cell, Rect2i(Vector2i.ZERO, cell.get_size()), dst)

	return sheet


## Re-derives (x0, cw, y0, ch) for a block straight from the art and prints it against
## the constants in use.
##
## Frames 90 degrees apart share a column and sit on the same projected ellipse, so their
## centroid offsets cancel: the mean of a column's four centroids IS that column's cell
## centre. A line fit over the eight columns then gives cw and x0. For y, frames i and
## i+16 are 180 degrees apart and cancel pairwise, so comparing the two row groups gives
## ch and y0. Neither estimator needs to know anything about the model.
func _calibrate_grid(source: Image, label: String, grid: Dictionary) -> void:
	var centroids := []
	for frame in FRAMES:
		centroids.append(_frame_centroid(source, grid, frame))

	var column_means := []
	for col in COLS:
		var sum := 0.0
		for row in ROWS:
			sum += centroids[row * COLS + col].x
		column_means.append(sum / ROWS)

	var n := float(COLS)
	var sx := 0.0
	var sy := 0.0
	var sxx := 0.0
	var sxy := 0.0
	for i in COLS:
		sx += i
		sy += column_means[i]
		sxx += i * i
		sxy += i * column_means[i]
	var cw: float = (n * sxy - sx * sy) / (n * sxx - sx * sx)
	var x0: float = (sy - cw * sx) / n - 0.5 * cw

	var group := [0.0, 0.0]
	for i in FRAMES / 2:
		group[i / COLS] += (centroids[i].y + centroids[i + FRAMES / 2].y) * 0.5
	group[0] /= float(COLS)
	group[1] /= float(COLS)
	var ch: float = group[1] - group[0]
	var y0: float = group[0] - 1.5 * ch

	print("%s grid: measured x0=%.3f cw=%.4f y0=%.3f ch=%.4f | in use x0=%.3f cw=%.4f y0=%.3f ch=%.4f"
		% [label, x0, cw, y0, ch, grid.x0, grid.cw, grid.y0, grid.ch])
	var drift := Vector2(absf(x0 - grid.x0), absf(y0 - grid.y0))
	if drift.x > 0.5 or drift.y > 0.5:
		print("  ^ constants are off by (%.2f, %.2f) px — update them" % [drift.x, drift.y])


## Alpha-weighted centroid of one frame, in source-sheet pixels.
func _frame_centroid(source: Image, grid: Dictionary, frame: int) -> Vector2:
	var x_start := int(round(grid.x0 + (frame % COLS) * grid.cw))
	var y_start := int(round(grid.y0 + (frame / COLS) * grid.ch))
	var sum := Vector2.ZERO
	var weight := 0.0
	for y in range(maxi(y_start, 0), mini(y_start + int(round(grid.ch)), source.get_height())):
		for x in range(maxi(x_start, 0), mini(x_start + int(round(grid.cw)), source.get_width())):
			var a := source.get_pixel(x, y).a
			if a <= 0.05:
				continue
			sum += Vector2(x, y) * a
			weight += a
	return sum / maxf(weight, 0.0001)


func _save(image: Image, path: String) -> void:
	var err := image.save_png(ProjectSettings.globalize_path(path))
	if err != OK:
		printerr("save failed (", err, "): ", path)
		return
	print("wrote ", path, " ", image.get_width(), "x", image.get_height())


## Widest / tallest sprite in the packed sheet — a sanity check that nothing is
## clipped by the 256px cell, and the number needed to pick unit_sprite_scale.
func _report_sprite_extents(sheet: Image, label: String) -> void:
	var widest := 0
	var tallest := 0
	for frame in FRAMES:
		var bounds := _content_bounds(sheet, frame)
		widest = maxi(widest, bounds.size.x)
		tallest = maxi(tallest, bounds.size.y)
	print("%s: widest sprite %dpx, tallest %dpx (cell %d)" % [label, widest, tallest, CELL])


func _content_bounds(sheet: Image, frame: int) -> Rect2i:
	var origin := _frame_origin(frame)
	var min_x := CELL
	var min_y := CELL
	var max_x := -1
	var max_y := -1
	for y in CELL:
		for x in CELL:
			if sheet.get_pixel(origin.x + x, origin.y + y).a <= 0.1:
				continue
			min_x = mini(min_x, x)
			min_y = mini(min_y, y)
			max_x = maxi(max_x, x)
			max_y = maxi(max_y, y)
	if max_x < 0:
		return Rect2i()
	return Rect2i(min_x, min_y, max_x - min_x + 1, max_y - min_y + 1)


func _frame_origin(frame: int) -> Vector2i:
	return Vector2i((frame % COLS) * CELL, (frame / COLS) * CELL)


## Finds both barrel tips per turret frame and prints them as the `muzzles` table for
## unit-visuals: [barrel][frame] -> [u, v] in cell UV, which is exactly the layout
## TankView reads (muzzle index outer, direction frame inner).
func _report_muzzles(turret: Image) -> void:
	var probe := turret.duplicate() as Image
	var left := []
	var right := []

	for frame in FRAMES:
		var aim_atlas := -frame * DEGREES_PER_FRAME
		# Atlas angle 0 = north; screen space is that minus 90 degrees.
		var dir := Vector2.RIGHT.rotated(deg_to_rad(aim_atlas - 90.0))
		var tips := _find_barrel_tips(turret, frame, dir)
		left.append(tips[0])
		right.append(tips[1])
		for tip in tips:
			_mark(probe, _frame_origin(frame) + Vector2i(int(tip.x * CELL), int(tip.y * CELL)))

	DirAccess.make_dir_recursive_absolute("user://shots")
	probe.save_png(ProjectSettings.globalize_path(DEBUG_MUZZLES))
	print("muzzle probe overlay -> ", DEBUG_MUZZLES)
	print("\n\"muzzles\": [")
	print("  ", _format_uv_list(left), ",")
	print("  ", _format_uv_list(right))
	print("]")


## Farthest qualifying pixel along `dir` on each side of the aim axis, in cell UV.
## Falls back to the cell centre when a side has no barrel pixels (heavily
## foreshortened frames), so the table always has FRAMES entries.
func _find_barrel_tips(sheet: Image, frame: int, dir: Vector2) -> Array:
	var origin := _frame_origin(frame)
	var centre := Vector2(CELL, CELL) * 0.5
	var perpendicular := Vector2(-dir.y, dir.x)
	var cone := cos(deg_to_rad(MUZZLE_CONE_DEGREES))

	var best := [-1.0, -1.0]
	var tips := [centre, centre]

	for y in CELL:
		for x in CELL:
			var colour := sheet.get_pixel(origin.x + x, origin.y + y)
			if colour.a <= 0.5:
				continue
			if colour.s > MUZZLE_MAX_SATURATION or colour.v > MUZZLE_MAX_LUMINANCE:
				continue

			var offset := Vector2(x, y) + Vector2(0.5, 0.5) - centre
			var along := offset.dot(dir)
			if along <= 0.0 or offset.length() < 1.0:
				continue
			if along / offset.length() < cone:
				continue

			var side := 0 if offset.dot(perpendicular) < 0.0 else 1
			if along <= best[side]:
				continue
			best[side] = along
			tips[side] = Vector2(x, y) + Vector2(0.5, 0.5)

	return [tips[0] / CELL, tips[1] / CELL]


func _mark(image: Image, at: Vector2i) -> void:
	for dy in range(-2, 3):
		for dx in range(-2, 3):
			var p := at + Vector2i(dx, dy)
			if p.x < 0 or p.y < 0 or p.x >= image.get_width() or p.y >= image.get_height():
				continue
			image.set_pixel(p.x, p.y, Color(1, 0, 1, 1))


func _format_uv_list(points: Array) -> String:
	var parts := []
	for p in points:
		parts.append("[%.4f,%.4f]" % [p.x, p.y])
	return "[" + ", ".join(parts) + "]"
