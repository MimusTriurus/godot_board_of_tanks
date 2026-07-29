shader_type canvas_item;

// Atlas sprite animation — shared implementation.
// Include this in canvas_item shaders; add render_mode before the #include if needed.
//
// Per-instance via Sprite2D.SetInstanceShaderParameter() — all addon sprites
// share one ShaderMaterial. Requires Godot 4.3+ for canvas_item.
instance uniform int   frame_count  = 6;
instance uniform int   frame_offset = 0;
instance uniform float alpha        = 1.0;
instance uniform int   frame_index  = 0;
instance uniform vec3  rgb_modulate = vec3(1.0);
instance uniform ivec2 atlas_frames = ivec2(4, 4);

void fragment() {
	int cols = atlas_frames.x;
	int rows = atlas_frames.y;

	int global_index = frame_index + frame_offset; 
	
	int col = global_index % cols;
	int row = global_index / cols;

	// Remap UV to the selected frame
	vec2 frame_size = 1.0 / vec2(float(cols), float(rows));
	vec2 frame_uv   = (vec2(float(col), float(row)) + UV) * frame_size;

	// Clamp inside the frame to prevent texel bleeding from adjacent frames
	frame_uv = clamp(
		frame_uv,
		vec2(float(col),     float(row))     * frame_size + TEXTURE_PIXEL_SIZE * 0.5,
		vec2(float(col + 1), float(row + 1)) * frame_size - TEXTURE_PIXEL_SIZE * 0.5
	);

	vec4 c = texture(TEXTURE, frame_uv);
	COLOR.rgb = c.rgb * rgb_modulate;
	COLOR.a = c.a * alpha;
}
