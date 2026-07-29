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

group_uniforms faction_recolour;
// Same colour-key repaint as unit_frame.gdshader, so a turret addon drawn from a
// single-colour sheet matches the hull's alliance hue. 0 = off.
instance uniform float hue_shift = 0.0;
instance uniform float hue_min_saturation = 0.25;
group_uniforms;

const float HUE_SATURATION_FEATHER = 0.06;

// Branchless RGB<->HSV (Hocevar/Sam). Instance uniforms are read in fragment() and
// passed in — Godot 4's canvas_item compiler has historically dropped instance uniform
// reads made inside a helper function.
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
	COLOR.rgb = recolour_faction(c.rgb, hue_shift, hue_min_saturation) * rgb_modulate;
	COLOR.a = c.a * alpha;
}
