// A lean group of the interface language (docs/mechanics/uilanguage.md, section 15.3): what the group drew flat, in a buffer
// of its own, shown leant back about an edge in perspective - each pixel read back to where it lies on the flat plane, by
// the sums of CUiLean, which bring the pointer to it the same way. The buffer's colours are already times their alpha.
shader_type canvas_item;
render_mode blend_premul_alpha;

#include "UiRaise.gdshaderinc"

uniform vec2 hinge;          // the middle of the edge it leans about
uniform vec2 inward;         // the way from it into the plane
uniform float sine;
uniform float cosine;
uniform float distance_to;   // the eye's
uniform vec4 flat_rect;      // what the buffer holds of the flat plane: x, y, width, height
uniform float dim;           // how much darker the far edge is
uniform float deep;          // how far that is from the edge it leans about

// The plates that stand up off it, drawn over it by items of their own (UiRaise.gdshader): while the group is seen through, what
// they cover is left out here, or a plate would be seen twice, up where it stands and flat where it lay.
const int MOST_PLATES = 8;
uniform int plates = 0;
uniform vec4 plate_rect[8];     // the plate on the plane: x, y, width, height
uniform vec4 plate_cuts[8];
uniform vec4 plate_lean[8];     // the sine and the cosine of its own lean, how much larger it is, how far off the plane
uniform vec2 plate_foot[8];
uniform float plate_front[8];   // how solid its front is
uniform float pixel = 1.0;

varying vec2 at;
varying float fade;

void vertex() {
	at = VERTEX;
	fade = COLOR.a;
}

void fragment() {
	vec2 from = at - hinge;
	vec2 side = vec2(-inward.y, inward.x);
	float depth = dot(from, inward);
	float room = distance_to * cosine - depth * sine;
	float plane = depth * distance_to / max(room, 0.0001);
	float along = dot(from, side) * (distance_to + plane * sine) / distance_to;
	vec2 uv = (hinge + inward * plane + side * along - flat_rect.xy) / flat_rect.zw;
	float there = room > 0.0 && uv.x >= 0.0 && uv.y >= 0.0 && uv.x <= 1.0 && uv.y <= 1.0 ? 1.0 : 0.0;
	vec4 seen = texture(TEXTURE, uv);
	seen.rgb *= 1.0 - dim * clamp(plane / deep, 0.0, 1.0);
	float left_out = 1.0;
	if (fade < 1.0) {
		// What the plates cover of it, and what they will let through again, being faded as it is: the two undone, the group is
		// one picture seen through. Solid, a plate covers what is under it by itself.
		for (int i = 0; i < min(plates, MOST_PLATES); i++) {
			vec4 lean = plate_lean[i];
			vec3 back = raise_back(at, hinge, inward, lean.x, lean.y, distance_to, plate_foot[i], lean.z, lean.w);
			float covers = back.z * clamp(raise_inside(back.xy, plate_rect[i], plate_cuts[i]) / pixel + 0.5, 0.0, 1.0)
				* texture(TEXTURE, (back.xy - flat_rect.xy) / flat_rect.zw).a;
			if (raise_front(at, hinge, inward, plate_rect[i], plate_foot[i], lean.z, lean.w, pixel) > 0.0) {
				covers += plate_front[i] * (1.0 - covers);
			}
			left_out *= (1.0 - covers) / max(1.0 - covers * fade, 0.0001);
		}
	}
	COLOR = seen * there * fade * left_out;
}
