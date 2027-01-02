// Ours: MapScreen.gdshader where nothing is blurred. It reads the screen alone and not its halvings, which the engine makes
// of the whole screen for every frame a shader that names them is drawn in.
shader_type canvas_item;

uniform sampler2D screen_texture : hint_screen_texture, filter_linear;

#include "MapScreen.gdshaderinc"

void fragment() {
	COLOR = graded(textureLod(screen_texture, SCREEN_UV, 0.0).rgb, SCREEN_UV, SCREEN_PIXEL_SIZE, TIME);
}
