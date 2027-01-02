// How a plate stands up off a lean group's plane (docs/mechanics/uilanguage.md, section 15.3), by the sums of CUiRaise: asked by
// the plate's own shader, which draws it, and by the plane's, which leaves out what the plate covers while the group is faded.

// Where a point of the screen lies on the flat plane as the plate shows it; whether anything is there in the z.
vec3 raise_back(vec2 at, vec2 hinge, vec2 inward, float sine, float cosine, float distance_to, vec2 foot, float grown, float by) {
	vec2 side = vec2(-inward.y, inward.x);
	vec2 unmoved = foot + (at - inward * by - foot) / grown;
	vec2 from = unmoved - hinge;
	float depth = dot(from, inward);
	float room = distance_to * cosine - depth * sine;
	float plane = depth * distance_to / max(room, 0.0001);
	float along = dot(from, side) * (distance_to + plane * sine) / distance_to;
	return vec3(hinge + inward * plane + side * along, room > 0.0 ? 1.0 : 0.0);
}

// How far inside the plate's outline a point of the flat plane is, the cut corners too.
float raise_inside(vec2 on, vec4 plate, vec4 cuts) {
	vec2 in_plate = on - plate.xy;
	vec2 left = plate.zw - in_plate;
	float inside = min(min(in_plate.x, in_plate.y), min(left.x, left.y));
	inside = min(inside, (in_plate.x + in_plate.y - cuts.x) * 0.7071);
	inside = min(inside, (left.x + in_plate.y - cuts.y) * 0.7071);
	inside = min(inside, (left.x + left.y - cuts.z) * 0.7071);
	return min(inside, (in_plate.x + left.y - cuts.w) * 0.7071);
}

// How high up its front a point is - from the edge the plane leans about to the plate's foot - and nought or less where it is not on it.
float raise_front(vec2 at, vec2 hinge, vec2 inward, vec4 plate, vec2 foot, float grown, float by, float pixel) {
	vec2 side = vec2(-inward.y, inward.x);
	vec2 unmoved = foot + (at - inward * by - foot) / grown;
	float up = dot(at - hinge, inward);
	vec2 far_side = abs(side);
	float across = dot(unmoved - plate.xy, far_side);
	return by > 0.0 && up >= 0.0 && up <= by + pixel && across >= 0.0 && across <= dot(plate.zw, far_side) ? max(up, 0.0001) : 0.0;
}
