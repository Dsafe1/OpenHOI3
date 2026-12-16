shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, blend_mix, depth_draw_never, depth_test_disabled;

// Ours: a colour laid over each province's land and beaches, whatever the land is drawn by (docs/mechanics/mapdraw.md,
// section 8). Drawn with the land's own meshes, placed as terrain_2_0.fx places them; a tile's middle is its instance's place.

uniform mat4 map_view;
uniform mat4 map_projection;
// A province a texel, 256 a row: the colour and, in its alpha, how much of it.
uniform sampler2D tint : filter_nearest, repeat_disable;
// The beaches keep their province as the lookup's place in their colour, the land as its two bytes.
uniform bool beach;

varying vec2 lookup;

vec3 to_linear(vec3 c) {
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	return c;
#else
	return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
#endif
}

void vertex() {
	lookup = beach ? COLOR.rg + vec2(-0.001 / 256.0, 0.0) : (UV + 0.5) / 256.0;
	vec2 at = VERTEX.xy + (beach ? 0.0 : 0.5) + MODEL_MATRIX[3].xz;
	POSITION = map_projection * map_view * vec4(at.x, 0.35, at.y, 1.0);
	POSITION.z = POSITION.w - POSITION.z;
	POSITION.y = -POSITION.y;
}

void fragment() {
	vec4 laid = texture(tint, lookup);
	ALBEDO = to_linear(laid.rgb);
	ALPHA = laid.a;
}
