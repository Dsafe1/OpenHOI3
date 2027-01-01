// Ours, for an enhanced mod's map look (docs/mechanics/mapdraw.md, section 9): the map as drawn so far - the surface and
// what lies over it, not the interface - read back and drawn again over itself: blurred along its top and bottom margins as
// the camera leans (a tilt-shift), and graded - a vignette, film grain, and shadows of one colour against lights of another, cool and warm where the look says none. Every
// strength is the mod's map look's; nought draws the map as it is.
shader_type canvas_item;

uniform sampler2D screen_texture : hint_screen_texture, filter_linear_mipmap;
uniform float tilt_shift = 0.0;   // the blur along the top and bottom margins, in mipmap levels
uniform float focus_blur = 0.0;   // the whole map out of focus, in mipmap levels (the lobby's arrival)

#include "MapScreen.gdshaderinc"

void fragment() {
	vec2 uv = SCREEN_UV;
	// Only along the margins: the top's edge, where the leant ground is farthest, and a little at the bottom's.
	float blur = tilt_shift * (smoothstep(0.16, 0.0, uv.y) + 0.5 * smoothstep(0.92, 1.0, uv.y));
	blur = max(blur, focus_blur);
	vec3 c = textureLod(screen_texture, uv, blur).rgb;
	COLOR = graded(c, uv, SCREEN_PIXEL_SIZE, TIME);
}
