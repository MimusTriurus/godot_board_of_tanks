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

# Measured from the source sheet (see analysis in the file header).
const HULL_GRID := {"x0": 0.0, "y0": 0.0, "cw": 1625.0 / COLS, "ch": 564.75 / ROWS}
const TURRET_GRID := {"x0": 0.0, "y0": 565.0, "cw": 184.14, "ch": 128.8}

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

	var hull := _repack(source, HULL_GRID, 1.0)
	var turret_scale: float = HULL_GRID.cw / TURRET_GRID.cw
	var turret := _repack(source, TURRET_GRID, turret_scale)

	_save(hull, OUT_HULL)
	_save(turret, OUT_TURRET)
	print("turret upscaled by %.5f to match hull scale" % turret_scale)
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
func _repack(source: Image, grid: Dictionary, scale: float) -> Image:
	var sheet := Image.create(COLS * CELL, ROWS * CELL, false, Image.FORMAT_RGBA8)
	sheet.fill(Color(0, 0, 0, 0))

	for row in ROWS:
		for col in COLS:
			var centre := Vector2(
				grid.x0 + (col + 0.5) * grid.cw,
				grid.y0 + (row + 0.5) * grid.ch)
			var src := Rect2i(
				int(round(centre.x - grid.cw * 0.5)),
				int(round(centre.y - grid.ch * 0.5)),
				int(round(grid.cw)),
				int(round(grid.ch)))
			src = src.intersection(Rect2i(0, 0, source.get_width(), source.get_height()))
			var cell := source.get_region(src)
			if not is_equal_approx(scale, 1.0):
				cell.resize(
					int(round(cell.get_width() * scale)),
					int(round(cell.get_height() * scale)),
					Image.INTERPOLATE_LANCZOS)

			# Centre the cut inside the square cell so the source cell centre stays the pivot.
			var dst := Vector2i(
				col * CELL + int(round((CELL - cell.get_width()) * 0.5)),
				row * CELL + int(round((CELL - cell.get_height()) * 0.5)))
			sheet.blit_rect(cell, Rect2i(Vector2i.ZERO, cell.get_size()), dst)

	return sheet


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
