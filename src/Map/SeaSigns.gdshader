shader_type canvas_item;
render_mode unshaded;

// The signs on the seas a country marked for its convoys (CSeaSigns; docs/mechanics/ownconvoys.md, section 7): a yellow
// triangle with a stroke and a dot to avoid, a red disc with a white bar never to enter. Each is a quad of a multimesh at its
// sea, two wide and two high, blown up here to its size on the screen, so that nothing is drawn anew as the map is zoomed. An
// instance's custom data says in x whether it is never.

// A sign's half width in pixels of the screen, from the far view to the near, and how many it has to one of the map between.
const float SMALL = 5.0;
const float LARGE = 11.0;
const float GROWTH = 6.0;

const vec4 EDGE = vec4(0.05, 0.05, 0.05, 0.9);
const vec3 AVOID = vec3(1.0, 0.88, 0.1);
const vec3 NEVER = vec3(0.85, 0.05, 0.08);

varying vec2 place;
varying flat float size;
varying flat float never;

void vertex() {
	float scale = max(length((CANVAS_MATRIX * MODEL_MATRIX)[0].xy), 0.0001);
	size = clamp(GROWTH * scale, SMALL, LARGE);
	never = INSTANCE_CUSTOM.x;
	// The triangle's rim reaches furthest, 1.3 of the size, and a pixel to spare.
	place = VERTEX * (size * 1.3 + 1.0);
	VERTEX = place / scale;
}

// How far outside a triangle standing on its base a point is: its top at one of the size, its base 0.72 under the middle.
float triangle(vec2 at, float side) {
	return max((1.72 * abs(at.x) - at.y - side) / 1.9896, at.y - 0.72 * side);
}

float box(vec2 at, vec2 corner, vec2 extent) {
	vec2 away = abs(at - corner - extent * 0.5) - extent * 0.5;
	return max(away.x, away.y);
}

float inside(float away, float soft) {
	return 1.0 - smoothstep(-soft, soft, away);
}

void fragment() {
	float soft = max(fwidth(place.x), 0.0001) * 0.5;
	vec4 shown = EDGE;
	if (never > 0.5) {
		float away = length(place);
		shown = mix(shown, vec4(NEVER, 1.0), inside(away - size, soft));
		shown = mix(shown, vec4(1.0), inside(box(place, vec2(-0.62, -0.2) * size, vec2(1.24, 0.4) * size), soft));
		shown.a *= inside(away - size * 1.15, soft);
	} else {
		shown = mix(shown, vec4(AVOID, 1.0), inside(triangle(place, size * 0.95), soft));
		float mark = min(box(place, vec2(-0.11, -0.42) * size, vec2(0.22, 0.5) * size),
			box(place, vec2(-0.11, 0.2) * size, vec2(0.22, 0.2) * size));
		shown = mix(shown, vec4(EDGE.rgb, 1.0), EDGE.a * inside(mark, soft));
		shown.a *= inside(triangle(place, size * 1.3), soft);
	}
	COLOR = shown;
}
