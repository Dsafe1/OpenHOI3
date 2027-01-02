// A window's place pulled into focus as it comes in (docs/mechanics/frontendlook.md, section 8): the screen behind -
// the window drawn on it - blurred by `amount` of `radius` pixels, five taps a step apart smoothing the halving read.
shader_type canvas_item;

uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap;
uniform float radius = 10.0;
uniform float amount = 1.0;

void fragment() {
	float r = max(radius * amount, 0.0);
	float lod = log2(max(r, 1.0));
	vec2 step = SCREEN_PIXEL_SIZE * r * 0.5;
	vec3 c = textureLod(screen, SCREEN_UV, lod).rgb * 0.4;
	c += textureLod(screen, SCREEN_UV + vec2(step.x, step.y), lod).rgb * 0.15;
	c += textureLod(screen, SCREEN_UV + vec2(-step.x, step.y), lod).rgb * 0.15;
	c += textureLod(screen, SCREEN_UV + vec2(step.x, -step.y), lod).rgb * 0.15;
	c += textureLod(screen, SCREEN_UV + vec2(-step.x, -step.y), lod).rgb * 0.15;
	COLOR = vec4(c, 1.0);
}
