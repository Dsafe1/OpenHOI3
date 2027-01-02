// A marker's plate on its way between its two views (docs/mechanics/uilanguage.md, section 11.7): what was drawn once, as large as
// it is close by, with each side as much nearer its middle as asked - the corners' cuts and the lines as wide as they are, where a
// scale would squash them. Only its corners are moved: nothing is drawn again as it goes.
shader_type canvas_item;
render_mode blend_mix;

instance uniform vec4 ui_squeeze = vec4(0.0);                      // its middle, x and y; how far in each side is, z across and w down

void vertex() {
	VERTEX -= sign(VERTEX - ui_squeeze.xy) * ui_squeeze.zw;
}
