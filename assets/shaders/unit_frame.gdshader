shader_type canvas_item;
render_mode unshaded, blend_mix;

instance uniform vec4 custom_modulate = vec4(1.0, 1.0, 1.0, 1.0);
// 3-state selector packed into a single instance uniform:
//   0.0 = alive (default)
//   1.0 = ghost preview (deploy ghost) — translucent, no outline
//   2.0 = dead / wreck — samples from atlas_dead_{primary,alt} when bound
// Ghost previews and battlefield wrecks are mutually exclusive (a deploy
// preview can never die), so the same uniform serves both states.
instance uniform float unit_state = 0.0;
instance uniform int frame_index = 0;
instance uniform ivec2 atlas_frames = ivec2(16, 16);
// Per-unit alliance selector. Same-material rendering across both alliances
// preserves cross-alliance Y-sort and lets the canvas batcher merge them into a
// single draw call. The branch is wave-coherent (constant per Sprite2D) so the
// cost is essentially zero. 0.0 → TEXTURE (Sprite2D.Texture, alliance 0); else
// → atlas_alt (alliance 1). In vanilla single-atlas mode atlas_alt is bound to
// the same texture as TEXTURE, so both branch arms sample identically.
instance uniform float alliance_id = 0.0;
// filter_linear_mipmap: sample the atlas mip chain so units don't shimmer /
// pixel-crunch on zoom-out. The primary atlas is the built-in TEXTURE, whose
// filter comes from the node (unit.tscn texture_filter = LinearWithMipmaps).
uniform sampler2D atlas_alt : filter_linear_mipmap;
// Wreck atlases (mods that ship dedicated wreck art). When the active config
// has no wreck atlases, Unit.InitFrames binds these to the live atlases so the
// dead-branch sampling still returns sensible art. Vanilla therefore renders
// the dead state from the live atlas + gray tint (existing behavior).
uniform sampler2D atlas_dead_primary : filter_linear_mipmap;
uniform sampler2D atlas_dead_alt : filter_linear_mipmap;

group_uniforms faction_recolour;
// Hue rotation in turns (0 = off, 1 = full circle) applied to SATURATED pixels only,
// so one colour-keyed atlas can serve both alliances (used by the HeavyTank art, which
// ships a single green sheet). Greys — tracks, barrels — and whites keep their colour.
instance uniform float hue_shift = 0.0;
// Saturation above which a pixel counts as faction paint rather than a neutral detail.
instance uniform float hue_min_saturation = 0.25;
// Greyscale blend (0 = untouched, 1 = fully grey). Used for the dead-state fallback when
// the art ships no wreck atlas: a burnt-out hull has to read as burnt-out, and a tint
// multiply alone only darkens the paint, it does not drain it.
instance uniform float desaturate = 0.0;
group_uniforms;

// Rec. 601 luma — matches how the rest of the 2D pipeline weighs perceived brightness.
const vec3 LUMA_WEIGHTS = vec3(0.299, 0.587, 0.114);

// Width of the saturation ramp around hue_min_saturation. Keeps the paint/neutral
// split from aliasing along anti-aliased edges.
const float HUE_SATURATION_FEATHER = 0.06;

// Branchless RGB<->HSV (Hocevar/Sam). Uniforms are read in fragment() and passed in as
// arguments — Godot 4's canvas_item compiler has historically dropped instance uniform
// reads that happen inside a helper function.
vec3 rgb_to_hsv(vec3 c) {
	vec4 k = vec4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
	vec4 p = mix(vec4(c.bg, k.wz), vec4(c.gb, k.xy), step(c.b, c.g));
	vec4 q = mix(vec4(p.xyw, c.r), vec4(c.r, p.yzx), step(p.x, c.r));
	float d = q.x - min(q.w, q.y);
	float e = 1.0e-10;
	return vec3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
}

vec3 hsv_to_rgb(vec3 c) {
	vec4 k = vec4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
	vec3 p = abs(fract(c.xxx + k.xyz) * 6.0 - k.www);
	return c.z * mix(k.xxx, clamp(p - k.xxx, 0.0, 1.0), c.y);
}

// Rotates the hue of the painted areas only. `shift`/`min_saturation` come from the
// instance uniforms; `paint` is a ramp, not an if, so there is no fragment branch.
vec3 recolour_faction(vec3 rgb, float shift, float min_saturation) {
	vec3 hsv = rgb_to_hsv(rgb);
	float paint = smoothstep(
		min_saturation - HUE_SATURATION_FEATHER,
		min_saturation + HUE_SATURATION_FEATHER,
		hsv.y);
	vec3 rotated = hsv_to_rgb(vec3(fract(hsv.x + shift), hsv.y, hsv.z));
	return mix(rgb, rotated, paint);
}

void fragment() {
	// Decode the 3-state unit_state at the top so each branch is a single
	// uniform compare downstream.
	bool use_alt  = alliance_id >= 0.5;
	bool is_ghost = unit_state > 0.5 && unit_state < 1.5;
	bool is_dead  = unit_state > 1.5;

	// Per-instance atlas frame selection. Sprite2D quad keeps Frame=0 so UV is in
	// [0, 1/cols] x [0, 1/rows] — the frame-0 region. We offset by the chosen
	// frame's origin and clamp the sample to the frame's atlas bounds.
	int cols = atlas_frames.x;
	int rows = atlas_frames.y;
	vec2 frame_size = 1.0 / vec2(float(cols), float(rows));
	int col = frame_index % cols;
	int row = frame_index / cols;
	vec2 frame_origin = vec2(float(col), float(row)) * frame_size;
	vec2 frame_min = frame_origin + TEXTURE_PIXEL_SIZE * 0.5;
	vec2 frame_max = frame_origin + frame_size - TEXTURE_PIXEL_SIZE * 0.5;
	vec2 base_uv = UV + frame_origin;

	// Branch inlined here (not via helper function) — Godot 4's canvas_item
	// shader compiler has historically dropped instance uniform reads inside
	// helper functions, causing every instance to read defaults.
	vec2 sample_uv = clamp(base_uv, frame_min, frame_max);
	vec4 final;
	if (is_dead) {
		if (use_alt) final = texture(atlas_dead_alt, sample_uv);
		else         final = texture(atlas_dead_primary, sample_uv);
	} else {
		if (use_alt) final = texture(atlas_alt, sample_uv);
		else         final = texture(TEXTURE, sample_uv);
	}
	if (is_ghost) {
		final.a *= 0.85;
	}
	// Faction repaint happens on the raw art, before the state tint (grey corpse /
	// highlight) is folded in, so the tint keeps working on any hue.
	final.rgb = recolour_faction(final.rgb, hue_shift, hue_min_saturation);
	final.rgb = mix(final.rgb, vec3(dot(final.rgb, LUMA_WEIGHTS)), desaturate);
	final *= custom_modulate;


	COLOR = final;
}
