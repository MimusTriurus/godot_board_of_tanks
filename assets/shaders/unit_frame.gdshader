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
	final *= custom_modulate;


	COLOR = final;
}
