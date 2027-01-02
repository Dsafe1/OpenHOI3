// A mask of the interface language (docs/mechanics/uilanguage.md, section 8.5): a picture that is a shape, not a colour,
// drawn by its channels - red times the part's tint, plus green times its second tint where it gives one - its alpha as
// it is, times the tint's and every alpha that reaches it. One picture under every theme. The tints are a node's own -
// handed over as four figures: Godot turns a Color given to an instance into linear light, which this canvas is not in.
shader_type canvas_item;
render_mode blend_mix;

instance uniform vec4 ui_tint = vec4(1.0);
instance uniform vec4 ui_tint2 = vec4(0.0);

varying vec4 ui_fade;

void vertex() {
	ui_fade = COLOR;
}

void fragment() {
	vec4 picture = texture(TEXTURE, UV);
	vec3 colour = ui_tint.rgb * picture.r + ui_tint2.rgb * ui_tint2.a * picture.g;
	COLOR = vec4(colour, picture.a * ui_tint.a * ui_fade.a);
}
