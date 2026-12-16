shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, blend_mix, depth_draw_never;

// Ours: a colour laid over each sea province, over the water as its own effect draws it (docs/mechanics/mapdraw.md,
// section 8). The sea is one quad, so a pixel's province is read from the map's raster; the land hides it by its depth.

// The camera as water.fx is given it, and the quad placed from it as the water is, so that the two are rounded alike.
uniform mat4 view_projection;
uniform vec2 camera_place;
uniform sampler2D tint : filter_nearest, repeat_disable;
// The province raster, its low byte red and its high byte green, north at the top.
uniform sampler2D province_ids : filter_nearest, repeat_disable;
// A picture of the map's size laid over it pixel by pixel instead, as over the land.
uniform bool by_pixel;
uniform sampler2D pixels : filter_nearest, repeat_disable;
uniform sampler2D pixel_colours : filter_nearest, repeat_disable;

varying vec2 place;

vec3 to_linear(vec3 c) {
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	return c;
#else
	return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
#endif
}

vec4 laid_at(ivec2 texel, ivec2 size) {
	texel = ivec2((texel.x % size.x + size.x) % size.x, clamp(texel.y, 0, size.y - 1));
	vec2 bytes = texelFetch(province_ids, texel, 0).rg * 255.0;
	vec4 laid = texelFetch(tint, ivec2(int(round(bytes.r)), int(round(bytes.g))), 0);
	return vec4(laid.rgb * laid.a, laid.a);
}

void vertex() {
	// The corner's place on the map, and as a share of the map with south at nought.
	place = CUSTOM0.zw;
	vec2 at = CUSTOM0.xy - camera_place;
	POSITION = view_projection * vec4(at.x, -0.22, at.y, 1.0);
	POSITION.z = POSITION.w - POSITION.z;
	POSITION.y = -POSITION.y;
}

void fragment() {
	// The four nearest texels blended, so that two zones meet softly where a texel is many pixels.
	ivec2 size = textureSize(province_ids, 0);
	vec2 at = vec2(place.x, 1.0 - place.y) * vec2(size) - 0.5;
	ivec2 corner = ivec2(floor(at));
	vec2 part = fract(at);
	vec4 laid = mix(
		mix(laid_at(corner, size), laid_at(corner + ivec2(1, 0), size), part.x),
		mix(laid_at(corner + ivec2(0, 1), size), laid_at(corner + ivec2(1, 1), size), part.x), part.y);
	if (by_pixel) {
		ivec2 texel = ivec2(clamp(vec2(place.x, 1.0 - place.y) * vec2(textureSize(pixels, 0)), vec2(0.0), vec2(textureSize(pixels, 0) - 1)));
		laid = texelFetch(pixel_colours, ivec2(int(round(texelFetch(pixels, texel, 0).r * 255.0)), 0), 0);
		laid.rgb *= laid.a;
	}
	ALBEDO = to_linear(laid.a > 0.0 ? laid.rgb / laid.a : vec3(0.0));
	ALPHA = laid.a;
}
