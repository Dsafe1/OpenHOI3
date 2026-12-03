shader_type canvas_item;

// A map scene of the Wiki's drawn flat, where the map has no surface to draw it through (docs/mechanics/wiki.md, section
// 5a), into the off-screen view its block shows: the scene's view cut from the province raster, each province its colour
// in the mode shown, and the lines between provinces a fixed width on the screen at any size. What colour each province takes and which line runs between two provinces is
// worked out once, in the library (CWikiMapColouring, CWikiMapRaster), the same as the painted picture's; this draws it.

// One texel a map pixel of the view, north at the top. The province id is red + 256 * green.
uniform sampler2D province_ids : filter_nearest, repeat_disable;
// One texel a province, 256 to a row: texel (id % 256, id / 256).
uniform sampler2D palette : filter_nearest, repeat_disable;
// One texel a map pixel: red the line to its eastern neighbour, green to its southern one - 0 none, 1 thin, 2 strong.
uniform sampler2D lines : filter_nearest, repeat_disable;
uniform ivec2 view_size = ivec2(1, 1);
// The part of the view in sight, in its texels from its north-western corner: x, y, width, height.
uniform vec4 visible = vec4(0.0, 0.0, 1.0, 1.0);
// Map pixels a screen pixel, at the zoom drawn.
uniform float map_per_pixel = 1.0;
// What a line leaves of the colour under it (CWikiMapPainter.ThinLine, StrongLine), and its half-width in screen pixels.
uniform float thin_keep = 0.8;
uniform float strong_keep = 0.55;
const float THIN_HALF = 0.5;
const float STRONG_HALF = 0.9;

ivec2 clamped(ivec2 texel) {
	return clamp(texel, ivec2(0), view_size - ivec2(1));
}

int province_at(ivec2 texel) {
	vec2 encoded = texelFetch(province_ids, clamped(texel), 0).rg;
	return int(encoded.r * 255.0 + 0.5) + int(encoded.g * 255.0 + 0.5) * 256;
}

// The line on a texel's eastern (x) and southern (y) edge.
ivec2 line_of(ivec2 texel) {
	if (texel.x < 0 || texel.y < 0 || texel.x >= view_size.x || texel.y >= view_size.y) {
		return ivec2(0);
	}
	vec2 encoded = texelFetch(lines, texel, 0).rg;
	return ivec2(int(encoded.r * 255.0 + 0.5), int(encoded.g * 255.0 + 0.5));
}

// How much of a screen pixel a line covers, its edge a distance away in map pixels: a fixed width on the screen, never
// more than half a map pixel on each side however far out the view is.
float cover(float distance, float half_width) {
	float half_map = min(half_width * map_per_pixel, 0.5);
	return clamp((half_map - distance) / map_per_pixel + 0.5, 0.0, 1.0);
}

void fragment() {
	vec2 at = visible.xy + UV * visible.zw;
	ivec2 texel = ivec2(floor(at));
	vec2 within = fract(at);
	int here = province_at(texel);
	vec3 colour = texelFetch(palette, ivec2(here % 256, here / 256), 0).rgb;

	ivec2 own = line_of(texel);
	int west = line_of(texel + ivec2(-1, 0)).x;
	int north = line_of(texel + ivec2(0, -1)).y;
	float strong = 0.0;
	float thin = 0.0;
	// Each edge's line, by its kind, and how far this point is from it.
	int kinds[4] = int[4](own.x, west, own.y, north);
	float distances[4] = float[4](1.0 - within.x, within.x, 1.0 - within.y, within.y);
	for (int i = 0; i < 4; i++) {
		if (kinds[i] == 2) {
			strong = max(strong, cover(distances[i], STRONG_HALF));
		} else if (kinds[i] == 1) {
			thin = max(thin, cover(distances[i], THIN_HALF));
		}
	}
	colour *= mix(1.0, thin_keep, thin * (1.0 - strong));
	colour *= mix(1.0, strong_keep, strong);
	COLOR = vec4(colour, 1.0);
}
