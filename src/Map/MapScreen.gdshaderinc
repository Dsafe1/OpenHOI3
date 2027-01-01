// Ours: what MapScreen.gdshader and MapScreenFlat.gdshader share, the grading of the screen read back at a point (MapScreen.gdshader).
uniform float vignette = 0.0;     // how dark the corners
uniform float vignette_from = 0.35; // how far from the middle they begin
uniform float grain = 0.0;        // the grain's strength
uniform float grain_moves = 1.0;  // whether it is another each frame: nought where the player wants nothing to move
uniform float grade = 0.0;        // how far shadows go cold and lights warm
uniform vec3 grade_shadows = vec3(0.90, 0.96, 1.10); // what the shadows are taken towards
uniform vec3 grade_lights = vec3(1.07, 1.0, 0.90);   // and the lights
uniform float focus_dark = 0.0;   // how much of its light is held back, 0 to 1
uniform float focus_grey = 0.0;   // how much of its colour is held back, 0 to 1 (a game's opening)

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453);
}

// A colour of the screen as it is drawn back over itself: uv its place there, pixel a pixel's size, time the clock.
vec4 graded(vec3 c, vec2 uv, vec2 pixel, float time) {
	float l = dot(c, vec3(0.299, 0.587, 0.114));
	c = mix(c, c * grade_shadows, (1.0 - l) * grade);
	c = mix(c, c * grade_lights, l * grade * 0.6);
	vec2 centred = (uv - 0.5) * vec2(pixel.y / pixel.x, 1.0);
	c *= 1.0 - vignette * smoothstep(vignette_from, 1.0, length(centred) * 1.25);
	c = mix(c, vec3(dot(c, vec3(0.299, 0.587, 0.114))), focus_grey);
	c *= 1.0 - focus_dark;
	c += (hash(uv / pixel + fract(time * grain_moves) * 61.7) - 0.5) * grain;
	return vec4(c, 1.0);
}
