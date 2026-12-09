shader_type canvas_item;
render_mode blend_disabled, unshaded;

// A video of the war's land with its borders moving (docs/mechanics/video.md, section 4, "Borders that move"): the map's
// own surface drawn twice at the film's size - each sweeping province in its holder's colour before its sweep, and in its
// taker's - and the second laid over the first wherever a sweep has come: a texel turned once its sweep's level reaches
// its field, the field read between the texels that turn with the same sweep alone, so that the edge is smooth inside a
// province and hard, antialiased over one pixel of the picture. No fade: the one picture or the other at every point.

// The two pictures of the surface, the film's size.
uniform sampler2D before_land : filter_nearest, repeat_disable;
uniform sampler2D after_land : filter_nearest, repeat_disable;
// The view's raster in square tiles, a layer each, row by row from its north-western corner (tile_side, tiles_across),
// so that a sweep begun or ended sends only the tiles about it. A texel a map pixel of the view, north at the top: the
// sweep's slot it turns with, red + 256 * green, 0 for none.
uniform sampler2DArray sweep_of : filter_nearest, repeat_disable;
// Its field in that sweep: 0 where the taker comes from, 1 at the far side.
uniform sampler2DArray field : filter_nearest, repeat_disable;
uniform int tile_side = 256;
uniform int tiles_across = 1;
// A texel a slot, 256 to a row: the level of the sweep under way in it, 0 to 1, or below 0 where none is.
uniform sampler2D levels : filter_nearest, repeat_disable;
uniform bool sweeping = false;
// The part of the view the pictures show, in its texels from its north-western corner: x, y, width, height.
uniform vec4 visible = vec4(0.0, 0.0, 1.0, 1.0);
uniform ivec2 view_size = ivec2(1, 1);

// A texel of the view in its tile's layer.
ivec3 tiled(ivec2 t) {
	ivec2 tile = t / tile_side;
	return ivec3(t - tile * tile_side, tile.y * tiles_across + tile.x);
}

int sweep_at(ivec2 t) {
	if (t.x < 0 || t.y < 0 || t.x >= view_size.x || t.y >= view_size.y) {
		return 0;
	}
	vec2 e = texelFetch(sweep_of, tiled(t), 0).rg;
	return int(e.r * 255.0 + 0.5) + int(e.g * 255.0 + 0.5) * 256;
}

float field_at(ivec2 t) {
	return texelFetch(field, tiled(clamp(t, ivec2(0), view_size - 1)), 0).r;
}

void fragment() {
	vec4 before = texture(before_land, UV);
	COLOR = vec4(before.rgb, 1.0);
	if (sweeping) {
		vec2 at = visible.xy + UV * visible.zw;
		int here = sweep_at(ivec2(floor(at)));
		float level = here > 0 ? texelFetch(levels, ivec2(here % 256, here / 256), 0).r : -1.0;
		// The field between the four texel middles about the point, those of another sweep or none left out.
		vec2 p = at - 0.5;
		ivec2 base = ivec2(floor(p));
		vec2 f = p - vec2(base);
		float sum = 0.0, weight = 0.0;
		for (int j = 0; j < 2; j++) {
			for (int i = 0; i < 2; i++) {
				ivec2 t = base + ivec2(i, j);
				float w = sweep_at(t) == here ? (i == 0 ? 1.0 - f.x : f.x) * (j == 0 ? 1.0 - f.y : f.y) : 0.0;
				sum += field_at(t) * w;
				weight += w;
			}
		}
		float value = weight > 1e-6 ? sum / weight : field_at(ivec2(floor(at)));
		// Hard, over one pixel of the picture: how far the field runs in a pixel - asked of every pixel alike, as a
		// derivative must be.
		float pixel = clamp(fwidth(value), 1e-5, 0.25);
		if (level >= 0.0) {
			float turned = clamp((level - value) / pixel + 0.5, 0.0, 1.0);
			COLOR = vec4(mix(before.rgb, texture(after_land, UV).rgb, turned), 1.0);
		}
	}
}
