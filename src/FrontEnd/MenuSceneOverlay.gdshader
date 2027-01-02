// What lies over a mod's main menu scene (docs/mechanics/frontendlook.md, sections 4.2 and 5): the corners darkened, film
// grain, and the black the entrance brings the scene out of - which a flash of the lightning lights through.
shader_type canvas_item;

// The menu's own fading (MenuSceneLayer.gdshader).
varying float fade;

void vertex() {
	fade = COLOR.a;
}

uniform sampler2D screen_texture : hint_screen_texture, filter_linear;
uniform float grain = 0.0;
uniform float vignette = 0.0;
uniform float shown = 1.0;
uniform float seconds = 0.0;
uniform vec2 size = vec2(1920.0, 1080.0);

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453);
}

void fragment() {
	vec3 back = texture(screen_texture, SCREEN_UV).rgb;
	vec2 p = UV - 0.5;
	p.x *= size.x / size.y;
	float dark = smoothstep(0.3, 1.05, length(p)) * vignette;
	float n = hash(floor(UV * size) + fract(seconds * 7.13) * vec2(91.7, 37.3)) - 0.5;
	vec3 c = back * (1.0 - dark) + n * grain;
	COLOR = vec4(c * shown, fade);
}
