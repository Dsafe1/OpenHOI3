// A window's picture as it goes out (docs/mechanics/frontendlook.md, section 8): read at the halving `lod` - blurred as
// it goes - and faded by `alpha`.
shader_type canvas_item;

uniform float lod = 0.0;
uniform float alpha = 1.0;

void fragment() {
	vec4 c = textureLod(TEXTURE, UV, lod);
	COLOR = vec4(c.rgb, c.a * alpha);
}
