// Ours, for a mod's map look that leans the camera (docs/mechanics/mapdraw.md, section 9): every point a layer of the
// 2D view draws moved to where that point of the map shows on the leant ground, so that names, lines and plans lie on
// the ground in perspective. The 2D view's space is the map's pixels, rows counting down; the camera is
// CMapSurfaceCamera's, and the result is put back into the 2D view's space as the flat camera sees it.
shader_type canvas_item;

uniform vec2 lean_origin;   // the camera's place over the map: the world's x and z
uniform vec3 lean_eye;      // the eye from that place
uniform vec3 lean_right;
uniform vec3 lean_up;
uniform vec3 lean_forward;
uniform vec2 lean_tan;      // tangents of half the view across and up
uniform vec2 lean_centre;   // the 2D view's middle
uniform float lean_zoom;    // its screen pixels to a map pixel
uniform vec2 lean_screen;   // the screen's size
uniform vec2 lean_map;      // the map's width and height

void vertex() {
	vec2 world = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
	float dx = mod(world.x - 0.5 - lean_origin.x + lean_map.x * 0.5, lean_map.x) - lean_map.x * 0.5;
	vec3 rel = vec3(dx, 0.0, lean_map.y - 0.5 - world.y - lean_origin.y) - lean_eye;
	float depth = max(dot(rel, lean_forward), 0.001);
	float sx = dot(rel, lean_right) / (depth * lean_tan.x);
	float sy = dot(rel, lean_up) / (depth * lean_tan.y);
	vec2 on_screen = vec2((sx + 1.0) * 0.5 * lean_screen.x, (1.0 - sy) * 0.5 * lean_screen.y);
	vec2 flat_point = lean_centre + (on_screen - lean_screen * 0.5) / lean_zoom;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(flat_point, 0.0, 1.0)).xy;
}
