shader_type canvas_item;
render_mode unshaded;

// The discs of the harbours a convoy may be drawn from or to (CConvoyHarbourDiscs; docs/mechanics/ownconvoys.md, section 7).
// Each is a quad of a multimesh at its harbour, two wide and two high, blown up here to so many pixels of the screen whatever
// the zoom, so that nothing is drawn anew as the map is zoomed. An instance's colour is its disc's; its custom data says in x
// whether it is one of the large ones - the start and the one pointed at - and in y whether it is the start.

// Half a quad's side, in pixels of the screen: the largest disc with its rim and a pixel to spare.
const float HALF = 12.0;

const vec4 EDGE = vec4(0.05, 0.05, 0.05, 0.9);

varying vec2 place;
varying flat vec4 disc;
varying flat vec2 kind;

void vertex() {
	place = VERTEX * HALF;
	disc = COLOR;
	kind = INSTANCE_CUSTOM.xy;
	float scale = length((CANVAS_MATRIX * MODEL_MATRIX)[0].xy);
	VERTEX = place / max(scale, 0.0001);
}

void fragment() {
	float away = length(place);
	float soft = max(fwidth(away), 0.0001) * 0.5;
	float radius = mix(6.0, 9.0, kind.x);
	float rim = radius + 2.0;
	vec4 shown = mix(EDGE, vec4(1.0), kind.x);
	shown = mix(shown, disc, 1.0 - smoothstep(radius - soft, radius + soft, away));
	float dot_radius = radius * 0.45;
	shown = mix(shown, vec4(EDGE.rgb, 1.0), kind.y * EDGE.a * (1.0 - smoothstep(dot_radius - soft, dot_radius + soft, away)));
	shown.a *= 1.0 - smoothstep(rim - soft, rim + soft, away);
	COLOR = shown;
}
