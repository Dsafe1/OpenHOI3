// A lean group of the interface language (docs/mechanics/uilanguage.md, section 15.3): what the group drew flat, in a buffer
// of its own, shown leant back about an edge in perspective - each pixel read back to where it lies on the flat plane, by
// the sums of CUiLean, which move the hit areas the same way. The buffer's colours are already times their alpha.
shader_type canvas_item;
render_mode blend_premul_alpha;

uniform vec2 hinge;          // the middle of the edge it leans about
uniform vec2 inward;         // the way from it into the plane
uniform float sine;
uniform float cosine;
uniform float distance_to;   // the eye's
uniform vec4 flat_rect;      // what the buffer holds of the flat plane: x, y, width, height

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
	COLOR = texture(TEXTURE, uv) * there * fade;
}
