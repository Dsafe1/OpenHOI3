// A layer of a mod's main menu scene (docs/mechanics/frontendlook.md, section 4.2): its picture drifted and pushed about
// by a slow noise where its mask allows, broken up under a flash, darkened, lit by the flash, and laid over what is behind
// as the layer's blend says. CMenuSceneLayer puts the blend's lines in the place of the two markers.
shader_type canvas_item;

// The menu's own fading, its modulate's alpha: the lobby's arrival fades the whole menu off the map
// (docs/mechanics/frontendlook.md, section 7).
varying float fade;

void vertex() {
	fade = COLOR.a;
}
//RENDER_MODE

uniform sampler2D picture : repeat_enable, filter_linear;
uniform sampler2D mask : filter_linear;
uniform bool has_mask = false;
uniform sampler2D clip_picture : filter_linear;
uniform bool has_clip = false;
uniform float flicker = 0.0;
uniform float flicker_speed = 3.0;
uniform float alpha = 1.0;
uniform float lit_alpha = 1.0;
uniform float lit = 0.0;
uniform float darken = 0.0;
uniform vec3 lit_tint = vec3(1.0);
uniform vec2 drift = vec2(0.0);
uniform vec2 flow = vec2(0.0);
uniform float flow_cycle = 6.0;
uniform float flow_turbulence = 0.0;
uniform float warp = 0.0;
uniform float warp_speed = 0.05;
uniform float warp_scale = 3.0;
uniform float glitch = 0.0;
uniform float flash = 0.0;
uniform float seconds = 0.0;
//SCREEN_UNIFORM

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

float fbm(vec2 p) {
	float v = 0.0;
	float a = 0.5;
	for (int i = 0; i < 4; i++) {
		v += a * noise(p);
		p *= 2.03;
		a *= 0.5;
	}
	return v;
}

void fragment() {
	float m = has_mask ? texture(mask, UV).r : 1.0;
	vec2 move = drift * seconds;
	if (warp > 0.0) {
		float t = seconds * warp_speed;
		vec2 w = vec2(fbm(UV * warp_scale + vec2(t, 0.0)), fbm(UV * warp_scale + vec2(5.2, 1.3) - vec2(0.0, t))) - 0.5;
		move += w * 2.0 * warp;
	}
	// The picture is moved whole, never by the mask's share - a share that changes from row to row would shear it into
	// streaks - and the mask then says how much of the moved picture is seen over the still one.
	vec2 uv = UV + move;
	bool moves = move != vec2(0.0) || flow != vec2(0.0);
	float g = glitch * flash;
	vec4 c;
	if (flow != vec2(0.0)) {
		// Two copies half a cycle apart, each carried along the flow and given way to as it has gone a whole cycle: the
		// picture moves on for ever and is never stretched further than one cycle's way.
		float t = seconds / flow_cycle;
		float p0 = fract(t);
		float p1 = fract(t + 0.5);
		vec2 turn = flow_turbulence > 0.0
			? (vec2(fbm(UV * warp_scale + vec2(seconds * warp_speed, 3.1)), fbm(UV * warp_scale + vec2(7.7, -seconds * warp_speed))) - 0.5) * 2.0 * flow_turbulence * length(flow)
			: vec2(0.0);
		vec2 way = (flow + turn) * flow_cycle;
		vec4 a = texture(picture, uv - way * p0);
		vec4 b = texture(picture, uv - way * p1);
		c = mix(a, b, abs(1.0 - 2.0 * p0));
	} else if (g > 0.001) {
		float frame = floor(seconds * 24.0);
		float row = floor(UV.y * 48.0);
		float slip = step(0.75, hash(vec2(row, frame))) * (hash(vec2(row * 1.7, frame)) - 0.5) * 0.06 * g;
		vec2 at = uv + vec2(slip, 0.0);
		vec2 split = vec2(0.006 * g, 0.0);
		c = texture(picture, at);
		c.r = texture(picture, at + split).r;
		c.b = texture(picture, at - split).b;
	} else {
		c = texture(picture, uv);
	}
	if (moves && has_mask) {
		c = mix(texture(picture, UV), c, m);
	}
	c.rgb *= (1.0 - darken) * (vec3(1.0) + lit * flash * lit_tint);
	c.a *= mix(alpha, lit_alpha, flash);
	if (has_clip) {
		c.a *= texture(clip_picture, UV).r;
	}
	if (flicker > 0.0) {
		c.a *= 1.0 - flicker * fbm(vec2(seconds * flicker_speed, UV.x * 3.0));
	}
	//SCREEN_BLEND
	c.a *= fade;
	COLOR = c;
}
