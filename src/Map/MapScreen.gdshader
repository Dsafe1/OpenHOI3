// Ours, for an enhanced mod's map look (docs/mechanics/mapdraw.md, section 9): the map as drawn so far - the surface and
// what lies over it, not the interface - read back and drawn again over itself: blurred towards the top of the screen as
// the camera leans (a tilt-shift), and graded - a vignette, film grain, and cool shadows against warm lights. Every
// strength is the mod's map look's; nought draws the map as it is.
shader_type canvas_item;

uniform sampler2D screen_texture : hint_screen_texture, filter_linear_mipmap;
uniform float tilt_shift = 0.0;   // the blur at the top of the screen, in mipmap levels
uniform float vignette = 0.0;     // how dark the corners
uniform float grain = 0.0;        // the grain's strength
uniform float grade = 0.0;        // how far shadows go cold and lights warm

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453);
}

void fragment() {
	vec2 uv = SCREEN_UV;
	float blur = tilt_shift * smoothstep(0.5, 0.0, uv.y);
	vec3 c = textureLod(screen_texture, uv, blur).rgb;
	float l = dot(c, vec3(0.299, 0.587, 0.114));
	c = mix(c, c * vec3(0.90, 0.96, 1.10), (1.0 - l) * grade);
	c = mix(c, c * vec3(1.07, 1.0, 0.90), l * grade * 0.6);
	vec2 centred = (uv - 0.5) * vec2(SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x, 1.0);
	c *= 1.0 - vignette * smoothstep(0.35, 1.0, length(centred) * 1.25);
	c += (hash(uv / SCREEN_PIXEL_SIZE + fract(TIME) * 61.7) - 0.5) * grain;
	COLOR = vec4(c, 1.0);
}
