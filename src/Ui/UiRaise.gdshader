// A plate standing up off a lean group's plane (docs/mechanics/uilanguage.md, section 15.3): its part of the group's flat
// buffer shown on a lean of its own - turned part of the way back up, nearer, moved off the plane - by the sums of CUiRaise, and
// its front, the thickness that shows between its foot and where it lay. The buffer's colours are already times their alpha.
shader_type canvas_item;
render_mode blend_premul_alpha;

uniform vec2 hinge;          // the middle of the edge the plane leans about
uniform vec2 inward;         // the way from it into the plane
uniform float sine;          // of the plate's own lean
uniform float cosine;
uniform float distance_to;   // the eye's
uniform vec4 flat_rect;      // what the buffer holds of the flat plane: x, y, width, height
uniform vec4 plate;          // the plate on it, the same way
uniform vec4 cuts;           // its corners cut off: upper left, upper right, lower right, lower left
uniform vec2 foot;           // what it grows from
uniform float grown;         // how much larger it is
uniform float by;            // how far it has come off the plane
uniform vec4 edge_colour;    // its front; clear for none
uniform vec4 lip_colour;     // a line along the foot of that
uniform float dim;           // how much darker the far edge is
uniform float deep;          // how far that is from the edge it leans about
uniform float pixel;         // how many units one pixel of the screen is

varying vec2 at;
varying float fade;

void vertex() {
	at = VERTEX;
	fade = COLOR.a;
}

void fragment() {
	vec2 side = vec2(-inward.y, inward.x);
	vec2 unmoved = foot + (at - inward * by - foot) / grown;
	vec2 from = unmoved - hinge;
	float depth = dot(from, inward);
	float room = distance_to * cosine - depth * sine;
	float plane = depth * distance_to / max(room, 0.0001);
	float along = dot(from, side) * (distance_to + plane * sine) / distance_to;
	vec2 on = hinge + inward * plane + side * along;
	vec2 in_plate = on - plate.xy;
	vec2 left = plate.zw - in_plate;
	// How far inside its outline, the cut corners too; smoothed over a pixel.
	float inside = min(min(in_plate.x, in_plate.y), min(left.x, left.y));
	inside = min(inside, (in_plate.x + in_plate.y - cuts.x) * 0.7071);
	inside = min(inside, (left.x + in_plate.y - cuts.y) * 0.7071);
	inside = min(inside, (left.x + left.y - cuts.z) * 0.7071);
	inside = min(inside, (in_plate.x + left.y - cuts.w) * 0.7071);
	float there = room > 0.0 ? clamp(inside / pixel + 0.5, 0.0, 1.0) : 0.0;
	vec4 seen = texture(TEXTURE, (on - flat_rect.xy) / flat_rect.zw);
	seen.rgb *= 1.0 - dim * clamp(plane / deep, 0.0, 1.0);
	// Its sides turned from the light.
	seen.rgb *= mix(0.62, 1.0, smoothstep(0.0, 5.0, inside));
	vec4 c = seen * there;
	// Its front: from the edge the plane leans about to the plate's foot.
	float up = dot(at - hinge, inward);
	vec2 far_side = abs(side);
	float across = dot(unmoved - plate.xy, far_side);
	float wide = dot(plate.zw, far_side);
	if (edge_colour.a > 0.0 && by > 0.0 && up >= 0.0 && up <= by + pixel && across >= 0.0 && across <= wide) {
		vec3 iron = edge_colour.rgb * (0.7 + 0.6 * clamp(up / by, 0.0, 1.0));
		float line = (1.0 - smoothstep(0.0, 2.0, up)) * lip_colour.a;
		vec4 front = vec4(mix(iron, lip_colour.rgb, line) * edge_colour.a, edge_colour.a);
		c += front * (1.0 - c.a);
	}
	COLOR = c * fade;
}
