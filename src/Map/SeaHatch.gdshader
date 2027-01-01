shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, blend_mix, depth_draw_never;

// Ours: slanted lines over the seas a country has marked for its convoys, and a fine line round each of them, with the
// sea seen between (docs/mechanics/ownconvoys.md, section 7). The sea's one quad, drawn only while a sea is marked; a
// pixel's province is read from the map's raster, and the land hides it by its depth.
//
// The lines lie on the map and not on the screen, so that they stand still as it is moved. Their distance goes by the
// zoom in steps of two, and between two steps every second line comes in or goes out, so that nothing jumps and they are
// never closer than SPACING nor further apart than twice that. Their width is the screen's, at every zoom.

// The camera as water.fx is given it, and the quad placed from it as the water is, so that the two are rounded alike.
uniform mat4 view_projection;
uniform vec2 camera_place;
// A province's colour, by its low byte across and its high byte down; its alpha is whole where it is marked, a half
// for any other sea and nought for land.
uniform sampler2D marks : filter_nearest, repeat_disable;
// The province raster, its low byte red and its high byte green, north at the top.
uniform sampler2D province_ids : filter_nearest, repeat_disable;
uniform float strength = 1.0;

// In pixels of a screen 1080 high.
const float SPACING = 14.0;
const float HALF_LINE = 1.7;
const float HALF_EDGE = 1.1;
// How far apart the raster is asked for the line round a sea, at the least.
const float REACH = 2.5;
// What a line has of a dark rim, so that it is seen on a sea of its own colour too.
const float DARK_EDGE = 1.0;
const float DARK_STRENGTH = 0.45;

varying vec2 place;

vec3 to_linear(vec3 c) {
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	return c;
#else
	return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
#endif
}

int province_at(ivec2 texel, ivec2 size) {
	texel = ivec2((texel.x % size.x + size.x) % size.x, clamp(texel.y, 0, size.y - 1));
	vec2 bytes = texelFetch(province_ids, texel, 0).rg * 255.0;
	return int(round(bytes.r)) + 256 * int(round(bytes.g));
}

void vertex() {
	// The corner's place on the map, and as a share of the map with south at nought.
	place = CUSTOM0.zw;
	vec2 at = CUSTOM0.xy - camera_place;
	POSITION = view_projection * vec4(at.x, -0.22, at.y, 1.0);
	POSITION.z = POSITION.w - POSITION.z;
	POSITION.y = -POSITION.y;
}

// How much of a pixel a line this far from it covers, both in pixels.
float line(float far, float half_width) {
	return clamp(half_width - abs(far) + 0.5, 0.0, 1.0);
}

// How far a point is from the nearest of lines that lie `apart`, in the same measure.
float from_lines(float along, float apart) {
	return (fract(along / apart + 0.5) - 0.5) * apart;
}

vec4 mark_of(int province) {
	return texelFetch(marks, ivec2(province % 256, province / 256), 0);
}

void fragment() {
	ivec2 size = textureSize(province_ids, 0);
	vec2 at = vec2(place.x, 1.0 - place.y) * vec2(size);
	// Before anything is left out, so that a pixel's neighbours have it too.
	vec2 across = dFdx(at);
	vec2 down = dFdy(at);
	float screen = VIEWPORT_SIZE.y / 1080.0;

	// The raster about the pixel, two texels to either side, or so many pixels from far off.
	float texel = max(1.0, REACH * screen * max(length(across), length(down)));
	vec2 from = at / texel - 0.5;
	vec2 first = floor(from);
	int about[16];
	bool any = false;
	for (int i = 0; i < 16; i++) {
		about[i] = province_at(ivec2(floor((first + vec2(float(i % 4 - 1), float(i / 4 - 1)) + 0.5) * texel)), size);
		any = any || (i == 0 || about[i] != about[i - 1]) && mark_of(about[i]).a > 0.9;
	}
	if (!any) {
		discard;
	}
	vec2 part = from - first;
	vec2 squared = part * part;
	vec2 cubed = squared * part;
	vec2 w0 = (1.0 - part) * (1.0 - part) * (1.0 - part) / 6.0;
	vec2 w1 = (4.0 - 6.0 * squared + 3.0 * cubed) / 6.0;
	vec2 w3 = cubed / 6.0;
	vec2 w2 = 1.0 - w0 - w1 - w3;
	vec4 over_x = vec4(w0.x, w1.x, w2.x, w3.x);
	vec4 over_y = vec4(w0.y, w1.y, w2.y, w3.y);

	// The sea the pixel is in is the one with the most of what lies about it, which makes of the raster's steps a smooth
	// border. Land counts for whichever sea it is: the coast is the land's own, and no line is drawn along it.
	int here = 0;
	float own = 0.0;
	float land = 0.0;
	for (int i = 0; i < 16; i++) {
		if (mark_of(about[i]).a < 0.1) {
			land += over_x[i % 4] * over_y[i / 4];
			continue;
		}
		if (about[i] == here) {
			continue;
		}
		float weight = 0.0;
		for (int j = 0; j < 16; j++) {
			weight += about[j] == about[i] ? over_x[j % 4] * over_y[j / 4] : 0.0;
		}
		if (weight > own) {
			own = weight;
			here = about[i];
		}
	}
	vec4 mark = mark_of(here);
	if (mark.a < 0.9) {
		discard;
	}
	own = min(own + land, 1.0);

	// The lines rise to the right: where x and the rows, which count down, make the same sum.
	vec2 slant = vec2(across.x + across.y, down.x + down.y);
	float pixels = 1.0 / max(length(slant), 1e-6);             // of the screen to one of the sum
	float widest = float(size.x) / max(1.0, round(float(size.x) / 192.0));    // goes into the map's width, so that the lines meet where it closes
	float steps = log2(max(widest * pixels / (SPACING * screen), 1e-6));
	float apart = widest * exp2(-floor(steps));
	float along = at.x + at.y;
	float far = abs(from_lines(along, apart)) * pixels;
	float between = abs(from_lines(along + apart * 0.5, apart)) * pixels;
	float coming = smoothstep(0.35, 1.0, fract(steps));
	float drawn = max(line(far, HALF_LINE * screen), coming * line(between, HALF_LINE * screen));
	float rim = max(line(far, (HALF_LINE + DARK_EDGE) * screen), coming * line(between, (HALF_LINE + DARK_EDGE) * screen));

	// The fine line round the sea, on its own side of the border, where half of what lies about is its own. Two thirds of
	// the weight is a texel's on a straight border.
	float in_pixels = texel / max(min(length(across), length(down)), 1e-6);
	float inside = max(own - 0.5, 0.0) * 1.5 * in_pixels + 10.0 * smoothstep(0.93, 1.0, own);
	drawn = max(drawn, line(inside, HALF_EDGE * screen));
	rim = max(rim, line(inside, (HALF_EDGE + DARK_EDGE) * screen));

	float dark = rim * DARK_STRENGTH;
	float whole = drawn + dark * (1.0 - drawn);
	ALBEDO = to_linear(whole > 0.0 ? mark.rgb * drawn / whole : vec3(0.0));
	ALPHA = whole * strength;
}
