// The interface language's shadow and glow (docs/mechanics/uilanguage.md, section 9.2): CSS's box shadow, key for key.
// The shape - a rectangle with each corner cut (a length) or rounded (minus its radius) - moved by the offset and grown
// by the spread with each cut kept the same length, is blurred as a Gaussian of a deviation of half the blur would blur
// it: each pixel the share of the Gaussian on the far side of the shape's edge, worked out from how far the pixel is
// from the edge. Exact along a straight edge; near a corner the distance stands for the corner's own blur. An outer
// shadow is cut out of the node's own shape and an inner one drawn only inside it; a glow from one side is kept to that
// side. Every value a node's own, as per-instance uniforms, so that one material draws every shadow.
shader_type canvas_item;
render_mode blend_mix;

instance uniform vec4 ui_box = vec4(0.0, 0.0, 100.0, 100.0);       // the shadow's shape: x, y, width, height
instance uniform vec4 ui_cuts = vec4(0.0);                         // its corners: upper left, upper right, lower right, lower left
instance uniform vec4 ui_own = vec4(0.0, 0.0, 100.0, 100.0);       // the node's own shape
instance uniform vec4 ui_own_cuts = vec4(0.0);
instance uniform vec4 ui_colour = vec4(0.0, 0.0, 0.0, 0.5);
instance uniform vec4 ui_squeeze = vec4(0.0);                      // a plate narrowed (UiSqueeze): how far in each side is, z across and w down
instance uniform vec4 ui_blur = vec4(0.0, 1.0, 0.0, 0.0);          // deviation, a screen pixel in units, inner, a glow's side

varying vec2 ui_at;
varying vec4 ui_fade;

void vertex() {
	ui_at = VERTEX;
	ui_fade = COLOR;
}

// How far outside a shape a point is, in units; negative inside.
float ui_distance(vec2 p, vec4 box, vec4 cuts) {
	vec2 half_size = box.zw * 0.5;
	vec2 q = p - box.xy;
	float k = q.x < half_size.x ? (q.y < half_size.y ? cuts.x : cuts.w) : (q.y < half_size.y ? cuts.y : cuts.z);
	vec2 d = abs(q - half_size) - half_size;
	if (k < 0.0) {
		float r = min(-k, min(half_size.x, half_size.y));
		vec2 e = d + vec2(r);
		return length(max(e, vec2(0.0))) + min(max(e.x, e.y), 0.0) - r;
	}
	float dist = length(max(d, vec2(0.0))) + min(max(d.x, d.y), 0.0);
	if (k > 0.0) {
		dist = max(dist, (d.x + d.y + k) * 0.70710678);
	}
	return dist;
}

// The error function, to a few parts in ten million (Abramowitz and Stegun, 7.1.26).
float ui_erf(float x) {
	float s = sign(x);
	float a = abs(x);
	float t = 1.0 / (1.0 + 0.3275911 * a);
	float y = 1.0 - (((((1.061405429 * t - 1.453152027) * t) + 1.421413741) * t - 0.284496736) * t + 0.254829592) * t * exp(-a * a);
	return s * y;
}

void fragment() {
	float pixel = max(ui_blur.y, 0.0001);
	vec4 narrowed = vec4(ui_squeeze.zw, -2.0 * ui_squeeze.zw);
	vec4 own_box = ui_own + narrowed;
	float dist = ui_distance(ui_at, ui_box + narrowed, ui_cuts);
	float sigma = ui_blur.x;
	float cover = sigma < 0.01 ? clamp(0.5 - dist / pixel, 0.0, 1.0) : 0.5 * (1.0 - ui_erf(dist / (sigma * 1.41421356)));
	float own = clamp(0.5 - ui_distance(ui_at, own_box, ui_own_cuts) / pixel, 0.0, 1.0);
	float shown = ui_blur.z > 0.5 ? (1.0 - cover) * own : cover * (1.0 - own);
	int side = int(ui_blur.w + 0.5);
	if (side == 1) {
		shown *= clamp((own_box.y - ui_at.y) / pixel + 0.5, 0.0, 1.0);
	} else if (side == 2) {
		shown *= clamp((ui_at.x - own_box.x - own_box.z) / pixel + 0.5, 0.0, 1.0);
	} else if (side == 3) {
		shown *= clamp((ui_at.y - own_box.y - own_box.w) / pixel + 0.5, 0.0, 1.0);
	} else if (side == 4) {
		shown *= clamp((own_box.x - ui_at.x) / pixel + 0.5, 0.0, 1.0);
	}
	COLOR = vec4(ui_colour.rgb, ui_colour.a * shown * ui_fade.a);
}
