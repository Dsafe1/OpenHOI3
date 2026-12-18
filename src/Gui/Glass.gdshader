// Dark glass over what is drawn behind it (docs/mechanics/frontendlook.md, section 6): the screen behind, blurred by its
// halvings at the level `blur`, five taps a step apart smoothing them; darkened towards `tint` by `darken`; a still grain.
// Where `shaped`, the glass is only where the picture `shape` is drawn - the frame `frame` of it, its corners in the
// picture's own coordinates nought to one - its edge eased over the picture's faintest alpha.
shader_type canvas_item;

uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap;
uniform sampler2D shape : filter_linear;
uniform bool shaped = false;
uniform vec4 frame = vec4(0.0, 0.0, 1.0, 1.0);
uniform float blur = 3.5;
uniform float darken = 0.45;
uniform vec3 tint = vec3(0.03, 0.04, 0.055);
uniform float grain = 0.025;

void fragment() {
	vec2 step = SCREEN_PIXEL_SIZE * exp2(blur) * 0.6;
	vec3 behind = textureLod(screen, SCREEN_UV, blur).rgb * 0.4;
	behind += textureLod(screen, SCREEN_UV + vec2(step.x, step.y), blur).rgb * 0.15;
	behind += textureLod(screen, SCREEN_UV + vec2(-step.x, step.y), blur).rgb * 0.15;
	behind += textureLod(screen, SCREEN_UV + vec2(step.x, -step.y), blur).rgb * 0.15;
	behind += textureLod(screen, SCREEN_UV + vec2(-step.x, -step.y), blur).rgb * 0.15;
	float noise = fract(sin(dot(floor(FRAGCOORD.xy), vec2(12.9898, 78.233))) * 43758.5453) - 0.5;
	vec3 glass = mix(behind, tint, darken) + noise * grain;
	float alpha = COLOR.a;
	if (shaped) {
		alpha *= smoothstep(0.02, 0.25, texture(shape, mix(frame.xy, frame.zw, UV)).a);
	}
	COLOR = vec4(glass, alpha);
}
