// Ours, for an enhanced mod's map look (docs/mechanics/mapdraw.md, section 9): the map as drawn so far - the surface and
// what lies over it, not the interface - read back and drawn again over itself: blurred along its top and bottom margins as
// the camera leans (a tilt-shift), and graded - a vignette, film grain, and shadows of one colour against lights of another, cool and warm where the look says none. Every
// strength is the mod's map look's; nought draws the map as it is.
shader_type canvas_item;

uniform sampler2D screen_texture : hint_screen_texture, filter_linear_mipmap;
uniform float tilt_shift = 0.0;   // the blur along the top and bottom margins, in mipmap levels
uniform float vignette = 0.0;     // how dark the corners
uniform float vignette_from = 0.35; // how far from the middle they begin
uniform float grain = 0.0;        // the grain's strength
uniform float grade = 0.0;        // how far shadows go cold and lights warm
uniform vec3 grade_shadows = vec3(0.90, 0.96, 1.10); // what the shadows are taken towards
uniform vec3 grade_lights = vec3(1.07, 1.0, 0.90);   // and the lights
uniform float focus_blur = 0.0;   // the whole map out of focus, in mipmap levels (the lobby's arrival)
uniform float focus_dark = 0.0;   // how much of its light is held back, 0 to 1
uniform float focus_grey = 0.0;   // how much of its colour is held back, 0 to 1 (a game's opening)

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453);
}

void fragment() {
	vec2 uv = SCREEN_UV;
	// Only along the margins: the top's edge, where the leant ground is farthest, and a little at the bottom's.
	float blur = tilt_shift * (smoothstep(0.16, 0.0, uv.y) + 0.5 * smoothstep(0.92, 1.0, uv.y));
	blur = max(blur, focus_blur);
	vec3 c = textureLod(screen_texture, uv, blur).rgb;
	float l = dot(c, vec3(0.299, 0.587, 0.114));
	c = mix(c, c * grade_shadows, (1.0 - l) * grade);
	c = mix(c, c * grade_lights, l * grade * 0.6);
	vec2 centred = (uv - 0.5) * vec2(SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x, 1.0);
	c *= 1.0 - vignette * smoothstep(vignette_from, 1.0, length(centred) * 1.25);
	c = mix(c, vec3(dot(c, vec3(0.299, 0.587, 0.114))), focus_grey);
	c *= 1.0 - focus_dark;
	c += (hash(uv / SCREEN_PIXEL_SIZE + fract(TIME) * 61.7) - 0.5) * grain;
	COLOR = vec4(c, 1.0);
}
