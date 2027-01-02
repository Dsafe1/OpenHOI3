// The lights of an effect of the atmosphere (docs/mechanics/uilanguage.md, section 15.1): soft pictures laid on by mixing, held
// back where a picture that stands before them is solid.
shader_type canvas_item;

uniform sampler2D before : filter_linear, repeat_disable;
uniform vec4 before_rect = vec4(0.0, 0.0, 1.0, 1.0);
uniform float has_before = 0.0;
varying vec2 at;

void vertex() {
	at = VERTEX;
}

void fragment() {
	vec4 c = COLOR;
	if (has_before > 0.5) {
		vec2 uv = (at - before_rect.xy) / before_rect.zw;
		if (uv.x >= 0.0 && uv.y >= 0.0 && uv.x <= 1.0 && uv.y <= 1.0) {
			c.a *= 1.0 - 0.92 * texture(before, uv).a;
		}
	}
	COLOR = c;
}
