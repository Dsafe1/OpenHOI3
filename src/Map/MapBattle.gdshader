// Ours, for a mod's map look (docs/mechanics/mapbattles.md): the battles on the map, all of them in one drawing of many
// quads. Nothing is told of a shell or a tracer: a quad's number says which it is - of which battle, which gun, which round -
// and where it is, how large and how bright is worked out here from that number, the battle's seed and the clock. So a frame
// costs the processor the setting of a clock, and a battle that is not on screen nothing at all.
//
// A battle is four vectors of `lanes` (CBattleStage.Write): where the two sides stand; the attacker's share, the battle's size,
// its seed and its kind; its guns, its armour, whose side the player is on, with two more for a landing
// from the sea, and how wide it is; when it began, when it ended,
// how thick its smoke is and how clear it is as a whole. Places are the map's pixels, rows counting down, heights the same
// measure; every point goes through the map's own leant camera, so a shell rises over the ground and smoke stands on it.
//
// Smoke covers and light adds, in one drawing: the colour is given multiplied by its cover already, light with next to none.
shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

global uniform vec4 fx_map_sun;     // where the sun is overhead, its declination, 1 where the map has a night (mapdraw.md, section 9)
global uniform vec4 fx_map_globe;

uniform vec4 lanes[96];
uniform int per_lane = 118;
uniform float clock;                // the shots' clock, which all but stops while the game is paused
uniform float drift;                // the smoke's and the fires', which only slows
uniform float breath = 1.0;         // how much of the shots' light shows, nought while the game is paused
uniform float zoom = 5.0;           // screen pixels to a map pixel
uniform sampler2D smoke : repeat_enable, filter_linear_mipmap;

uniform vec2 lean_origin;           // the camera, as in MapLean.gdshader
uniform vec3 lean_eye = vec3(0.0, 260.0, 0.0);
uniform vec3 lean_right = vec3(1.0, 0.0, 0.0);
uniform vec3 lean_up = vec3(0.0, 0.0, 1.0);
uniform vec3 lean_forward = vec3(0.0, -1.0, 0.0);
uniform vec2 lean_tan = vec2(0.735, 0.414);
uniform vec2 lean_centre;
uniform vec2 lean_screen = vec2(1920.0, 1080.0);
uniform vec2 lean_map = vec2(5616.0, 2160.0);

uniform vec3 fire_colour = vec3(1.0, 0.56, 0.20);
uniform vec3 glow_colour = vec3(1.0, 0.42, 0.13);
uniform vec3 own_tracer = vec3(1.0, 0.80, 0.42);
uniform vec3 enemy_tracer = vec3(1.0, 0.36, 0.20);
uniform vec3 smoke_colour = vec3(0.30, 0.29, 0.28);
uniform vec3 dust_colour = vec3(0.55, 0.47, 0.36);
uniform vec3 water_colour = vec3(0.92, 0.97, 1.0);
uniform float light_day = 0.45;
uniform float light_night = 1.0;
uniform float smoke_strength = 1.0;
uniform float paused_light = 0.5;

varying flat int shape;             // what the quad is; nought draws nothing
varying flat vec4 tint;
varying flat vec4 more;
varying vec2 at;

const int PUFF = 1, FLAME = 10, GLOW = 2, BURST = 3, STREAK = 4, PLANE = 5, FOAM = 6, TRAIL = 7, HULL = 8, WAKE = 9, COLUMN = 11;
const float TAU_ = 6.2831853;
const vec2 WIND = vec2(0.62, -0.24);

// ---- chance: the same for the same number, every frame

uint mixed(uint v) {
	uint s = v * 747796405u + 2891336453u;
	uint w = ((s >> ((s >> 28u) + 4u)) ^ s) * 277803737u;
	return (w >> 22u) ^ w;
}

uint keyed(uint seed, int a, int b) {
	return mixed(mixed(seed ^ (uint(a) * 73856093u)) ^ (uint(b) * 19349663u));
}

float chance(inout uint s) {
	s = mixed(s);
	return float(s >> 8u) / 16777216.0;
}

float spread(inout uint s) {
	return chance(s) * 2.0 - 1.0;
}

// ---- a point of the map, so high over it, as the camera has it: where to draw it, and how large things are there

vec3 seen(vec2 p, float high) {
	float dx = mod(p.x - 0.5 - lean_origin.x + lean_map.x * 0.5, lean_map.x) - lean_map.x * 0.5;
	vec3 rel = vec3(dx, high, lean_map.y - 0.5 - p.y - lean_origin.y) - lean_eye;
	float depth = max(dot(rel, lean_forward), 0.001);
	vec2 screen = vec2(dot(rel, lean_right) / (depth * lean_tan.x), -dot(rel, lean_up) / (depth * lean_tan.y)) * 0.5 * lean_screen;
	return vec3(lean_centre + screen / zoom, length(lean_eye) / depth);
}

// ---- the battle a quad belongs to

struct Lane {
	vec2 a; vec2 d;
	float share; float size; uint seed; int kind;
	float guns; float armour; float own; float wide; bool landing;
	float begun; float ended; float smoke; float clear;
	vec2 way; vec2 side; float apart; float inner; float night; float grown; float flown;
};

float night_at(vec2 p) {
	float lon = (p.x / lean_map.x - fx_map_globe.x) / fx_map_globe.z;
	float lat = clamp(((lean_map.y - p.y) / lean_map.y - fx_map_globe.y) / fx_map_globe.w, -89.0, 89.0);
	float h = radians(lon - fx_map_sun.x), phi = radians(lat), dec = radians(fx_map_sun.y);
	float e = sin(phi) * sin(dec) + cos(phi) * cos(dec) * cos(h);
	return smoothstep(0.10, -0.12, e) * fx_map_sun.z;
}

Lane lane_of(int n) {
	Lane l;
	vec4 v0 = lanes[n * 4], v1 = lanes[n * 4 + 1], v2 = lanes[n * 4 + 2], v3 = lanes[n * 4 + 3];
	l.a = v0.xy; l.d = v0.zw;
	l.share = v1.x; l.size = v1.y; l.seed = uint(v1.z); l.kind = int(v1.w + 0.5);
	l.guns = v2.x; l.armour = v2.y; l.landing = v2.z > 1.5; l.own = l.landing ? v2.z - 2.0 : v2.z; l.wide = v2.w;
	l.begun = v3.x; l.ended = v3.y; l.smoke = v3.z; l.clear = v3.w;
	vec2 way = l.d - l.a;
	l.apart = max(length(way), 0.01);
	// Two that stand on one point face each other as a sea battle's sides do.
	l.way = l.apart > 0.5 ? way / l.apart : vec2(0.7071, -0.7071);
	l.side = vec2(-l.way.y, l.way.x);
	// Where the two stand far apart on the screen they fight about their marker, half way, and not at their counters.
	float most = 520.0 / zoom;
	if (l.kind == 0 && l.apart > most) {
		vec2 middle = (l.a + l.d) * 0.5;
		l.a = middle - l.way * most * 0.5;
		l.d = middle + l.way * most * 0.5;
		l.apart = most;
	}
	// A counter's half, or less where the two stand close.
	l.inner = min(3.0, l.apart * 0.3);
	l.night = night_at((l.a + l.d) * 0.5);
	// Things grow with the map as one comes down, but a little less than it does, so that at the heights one plays at a battle
	// is as large beside the counters as from farther off; only close to the ground they are held back.
	l.grown = 1.25 * (zoom < 5.0 ? min(pow(5.0 / zoom, 0.4), 1.7) : pow(5.0 / min(zoom, 22.0), 0.13)) * pow(22.0 / max(zoom, 22.0), 0.6);
	// The fighting spreads as far to either side as clears the counters and the marker, and from close by no farther: it is to be
	// seen at once whose it is.
	if (l.kind == 0) { l.wide = clamp(l.wide, 95.0 / zoom, 210.0 / zoom); }
	l.flown = 1.25 * clamp(pow(5.0 / zoom, 0.4), 0.5, 1.7);
	return l;
}

// How much of the fight is on: battles draw breath for three seconds, small ones more often.
float mood(Lane l, float when) {
	uint s = l.seed;
	float turn = floor(when / 3.0 + chance(s));
	s = keyed(l.seed, int(turn), 91);
	// Never two lulls one after the other: a battle is not to be looked for.
	return int(turn) % 2 == 0 && chance(s) < mix(0.5, 0.15, l.size) ? 0.10 : 1.0;
}

bool in_its_time(Lane l, float when) {
	return when >= l.begun && when <= l.ended;
}

// ---- what a quad comes out as

struct Quad { int shape; vec2 place; vec4 tint; vec4 more; };

Quad nothing() { return Quad(0, vec2(0.0), vec4(0.0), vec4(0.0)); }

vec4 lit(Lane l, vec3 colour, float strength) {
	return vec4(colour * strength, strength * mix(0.80, 0.12, l.night));
}

float light_of(Lane l) { return mix(light_day, light_night, l.night) * breath * l.clear; }

// A flash or a flame itself is bright by day as well; it is what it throws about it that the daylight drowns.
float heart_of(Lane l) { return sqrt(mix(light_day, light_night, l.night)) * mix(1.25, 1.0, l.night) * l.clear; }

// A soft cloud facing the eye. `warm` is the fire's light on it.
Quad puff(Lane l, vec2 corner, vec2 p, float high, float radius, vec3 colour, float cover, float age, float warm, float seed) {
	vec3 s = seen(p, high);
	cover *= smoothstep(0.9, 2.2, zoom) * l.smoke * l.clear * smoke_strength;
	if (cover < 0.004) { return nothing(); }
	vec2 place = s.xy + corner * radius * l.grown * s.z * 1.3;
	vec3 dark = mix(vec3(1.0), vec3(0.50, 0.50, 0.53), l.night);
	return Quad(PUFF, place, vec4(colour * dark, cover), vec4(age, seed, warm * mix(0.55, 1.0, l.night), 1.0 - l.night));
}

// Light on the ground, lying on it.
Quad glow(Lane l, vec2 corner, vec2 p, float radius, float strength) {
	strength *= light_of(l) * mix(0.55, 1.0, l.night);
	if (strength < 0.004) { return nothing(); }
	float r = max(radius * l.grown, 5.0 / zoom);
	return Quad(GLOW, seen(p + corner * r, 0.0).xy, vec4(glow_colour * strength, strength * mix(0.35, 0.0, l.night)), vec4(0.0));
}

// A flash: its heart, its rays and its sparks. `age` in seconds.
Quad burst(Lane l, vec2 corner, vec2 p, float high, float radius, float age, float life, float strength, float seed) {
	if (age < 0.0 || age > life) { return nothing(); }
	vec3 s = seen(p, high);
	float r = max(radius * l.grown * s.z, 4.0 / zoom);
	return Quad(BURST, s.xy + corner * r, vec4(fire_colour, strength * heart_of(l) * breath), vec4(age / life, seed, mix(0.75, 0.10, l.night), 0.0));
}

// A round of light from tail to head.
Quad streak(Lane l, vec2 corner, vec2 p0, float h0, vec2 p1, float h1, float width, vec3 colour, float strength) {
	strength *= smoothstep(1.5, 2.8, zoom) * mix(0.8, 1.0, l.night) * breath * l.clear;
	if (strength < 0.01) { return nothing(); }
	// Against bright ground a deeper colour.
	colour *= mix(vec3(1.0, 0.70, 0.36), vec3(1.0), l.night);
	vec3 s0 = seen(p0, h0), s1 = seen(p1, h1);
	vec2 along = s1.xy - s0.xy;
	float len = max(length(along), 0.0001);
	along /= len;
	float half_width = max(width * l.grown * s1.z, 1.5 / zoom);
	vec2 place = mix(s0.xy, s1.xy, corner.x * 0.5 + 0.5) + along * corner.x * half_width + vec2(-along.y, along.x) * corner.y * half_width;
	return Quad(STREAK, place, vec4(colour, strength), vec4(mix(0.7, 0.05, l.night), 0.0, 0.0, 0.0));
}

// Something flat, turned on the ground or over it: an aeroplane, its shadow, a ship, its wake, foam.
Quad laid(int kind, vec2 corner, vec2 p, float high, vec2 heading, vec2 half_size, vec4 colour, vec4 extra) {
	if (colour.a < 0.004) { return nothing(); }
	vec2 q = p + heading * corner.x * half_size.x + vec2(-heading.y, heading.x) * corner.y * half_size.y;
	return Quad(kind, seen(q, high).xy, colour, extra);
}

// ---- shells: who fired one, when, from where and to where

struct Shell { bool on; float fired; float lands; vec2 gun; vec2 hit; float weight; int by; float seed; float age; };

float clear_of_middle(float v) { return sign(v) * mix(0.40, 1.0, abs(v)); }

// `reach` seconds a salvo's turn, of which its last smoke is gone by the end.
Shell shell_of(Lane l, int group, int k, float now) {
	const float TURN = 11.0;
	Shell sh;
	uint first = keyed(l.seed, group, 7);
	float t = now + TURN * (float(group) / 4.0 + 0.12 * chance(first));
	float n = floor(t / TURN);
	float start = now - (t - n * TURN);
	uint s = keyed(l.seed, int(n), 100 + group);
	float who = mix(0.12, 0.88, smoothstep(0.1, 0.9, l.share));
	sh.by = chance(s) < who ? 0 : 1;
	float ours = sh.by == 0 ? l.share : 1.0 - l.share;
	float wish = mix(0.80, 1.1, l.size) * mix(0.82, 1.0, l.guns) * mood(l, start);
	sh.on = chance(s) < wish;
	float ease = chance(s) * 1.7;
	vec2 toward = sh.by == 0 ? l.way : -l.way;
	vec2 from = sh.by == 0 ? l.a : l.d, to = sh.by == 0 ? l.d : l.a;
	float battery = clear_of_middle(spread(s)), target = clear_of_middle(clamp(battery + spread(s) * 0.7, -1.0, 1.0));
	vec2 guns_at = from + toward * mix(-1.0, 0.5, chance(s)) * l.inner + l.side * battery * l.wide * 0.85;
	// The winner's shells fall close about the enemy; the loser's short.
	float shy = mix(0.55, 0.05, smoothstep(0.2, 0.8, ours));
	vec2 falls_at = to - toward * l.apart * shy * mix(0.5, 1.0, chance(s)) + l.side * target * l.wide * 0.75;
	// The loser's last shots of a salvo are not fired.
	sh.on = sh.on && float(k) < 2.0 + 3.0 * ours;
	uint one = keyed(s, k, 3);
	sh.fired = start + ease + float(k) * 0.23 + chance(one) * 0.20;
	sh.lands = sh.fired + 0.8 + l.apart * 0.012 + 0.35 * chance(one);
	sh.gun = guns_at + l.side * (float(k) - 1.5) * 1.15 + toward * spread(one) * 0.3;
	sh.hit = falls_at + vec2(spread(one), spread(one)) * mix(3.4, 2.2, ours);
	sh.weight = mix(0.62, 1.0, l.guns) * mix(0.8, 1.15, chance(one)) * mix(0.72, 1.12, ours);
	sh.seed = chance(one);
	sh.age = now - sh.lands;
	sh.on = sh.on && in_its_time(l, sh.fired);
	return sh;
}

// What rises where a shell fell: earth first, then smoke.
Quad thrown(Lane l, vec2 corner, Shell sh, bool earth) {
	if (!sh.on || sh.age < 0.0) { return nothing(); }
	float life = earth ? 3.2 : 6.6, age = sh.age / life;
	if (age >= 1.0) { return nothing(); }
	float out_ = 1.0 - exp(-sh.age * (earth ? 5.0 : 1.5));
	float radius = sh.weight * (earth ? mix(0.7, 2.5, out_) : mix(0.8, 3.6, out_) + 0.16 * sh.age);
	float high = earth ? 0.4 : 0.5 + 1.8 * out_ + 0.25 * sh.age;
	float cover = (earth ? 0.88 : mix(0.82, 0.68, l.night)) * smoothstep(0.0, 0.10, sh.age) * pow(1.0 - age, earth ? 1.2 : 1.5);
	vec2 p = sh.hit + WIND * sh.age * (earth ? 0.15 : 0.7);
	// Shells that fall about a landing fall in the sea.
	bool wet = l.landing && sh.by == 1;
	return puff(l, corner, p, high, radius, wet ? water_colour * mix(1.0, 1.35, l.night) : earth ? dust_colour : smoke_colour, wet && !earth ? cover * 0.35 : cover, age, exp(-sh.age * 6.0) * 1.6 * breath, sh.seed);
}

// ---- fires: where the losing side stands, burning as long as it goes badly

// `broad` how large its smoke is, a burning vehicle's 1.
struct Fire { float strength; vec2 p; float seed; float broad; };

Fire fire_of(Lane l, int n) {
	Fire f;
	// A spot burns for half a minute or so and another takes its place.
	const float TURN = 34.0;
	float t = drift + TURN * (float(n) * 0.37 + 0.1);
	float turn = floor(t / TURN), u = t / TURN - turn;
	uint s = keyed(l.seed, int(turn), 300 + n);
	int loser = l.share > 0.5 ? 1 : 0;
	float worse = smoothstep(0.08, 0.34, abs(l.share - 0.5));
	bool at_line = n == 0;
	vec2 to = loser == 1 ? l.d : l.a, toward = loser == 1 ? -l.way : l.way;
	float v = clear_of_middle(spread(s));
	f.p = at_line ? mix(l.a, l.d, 0.5 + (l.share - 0.5) * 0.4) + l.side * v * l.wide * 0.7
		: to + toward * l.inner * mix(-0.4, 1.4, chance(s)) + l.side * v * l.wide * 0.6;
	// Nothing burns on the open water a landing comes over.
	f.strength = (l.landing && (at_line || loser == 0) ? 0.0 : at_line ? 0.62 : worse) * mix(0.55, 1.0, l.size) * (n == 2 ? smoothstep(0.45, 0.8, l.size) : 1.0) * smoothstep(0.0, 0.12, u) * smoothstep(1.0, 0.82, u);
	f.seed = chance(s);
	f.broad = 1.0;
	return f;
}

float flicker(float seed) {
	float t = drift * 7.0 + seed * 90.0;
	return 0.72 + 0.28 * sin(t) * sin(t * 1.7 + 1.0) + 0.16 * sin(t * 3.1);
}

Quad fire_smoke(Lane l, vec2 corner, Fire f, int k, int of) {
	float turn = 7.5;
	float u = fract(drift / turn + float(k) / float(of) + f.seed);
	float age = u * turn;
	float wobble = sin(age * 0.9 + f.seed * 40.0) * 0.35 * u;
	vec2 p = f.p + WIND * age * 1.05 + vec2(0.0, wobble);
	return puff(l, corner, p, 0.4 + age * 0.85, mix(0.60, 3.7, sqrt(u)) * f.broad, smoke_colour * mix(0.48, 0.62, l.night), f.strength * 0.80 * smoothstep(0.0, 0.08, u) * pow(1.0 - u, mix(0.9, 1.3, l.night)),
		u, exp(-age * 1.8) * 0.9, fract(f.seed + float(k) * 0.37));
}

Quad fire_light(Lane l, vec2 corner, Fire f, bool ground) {
	float strength = f.strength * flicker(f.seed) * mix(paused_light, 1.0, breath);
	// A fire goes on while the game holds its breath: not by light_of's.
	float own_light = mix(light_day, light_night, l.night) * l.clear * l.smoke * strength;
	if (own_light < 0.01) { return nothing(); }
	if (!ground) { own_light = heart_of(l) * l.smoke * strength * 1.2; }
	if (ground) {
		float r = max(5.4 * l.grown, 6.0 / zoom);
		return Quad(GLOW, seen(f.p + corner * r, 0.0).xy, vec4(glow_colour * own_light * 0.55, 0.0), vec4(0.0));
	}
	vec3 s = seen(f.p, 0.3);
	// Dying down it draws together rather than pales.
	float r = max(1.6 / sqrt(f.broad) * mix(0.45, 1.0, smoothstep(0.1, 0.9, own_light)) * l.grown * s.z, 2.5 / zoom);
	return Quad(FLAME, s.xy + corner * r, vec4(fire_colour, smoothstep(0.02, 0.35, own_light)), vec4(f.seed, mix(0.92, 0.35, l.night), 0.0, 0.0));
}

// The smoke that hangs over the line where the two meet.
Quad haze(Lane l, vec2 corner, int k) {
	uint s = keyed(l.seed, k, 500);
	const float TURN = 19.0;
	float t = drift / TURN + float(k) * 0.2 + chance(s) * 0.1, turn = floor(t), u = t - turn;
	s = keyed(l.seed, int(turn), 510 + k);
	// It gathers somewhere along the line, thins and goes off with the wind.
	float v = clear_of_middle(spread(s));
	vec2 p = mix(l.a, l.d, 0.5 + (l.share - 0.5) * 0.45 + spread(s) * 0.12) + l.side * v * l.wide * 0.8 + WIND * u * 9.0;
	return puff(l, corner, p, 0.8 + u * 2.0, mix(2.6, 6.2, sqrt(u)) * mix(0.8, 1.2, l.size), mix(smoke_colour, dust_colour, 0.35),
		mix(0.30, 0.46, l.size) * smoothstep(0.0, 0.25, u) * pow(1.0 - u, 1.2), u, 0.0, chance(s));
}

// ---- small arms and tanks: six rounds of a gun's, one after another

struct Gun { bool on; bool heavy; float since; float flies; vec2 p; vec2 q; float len; int by; float speed; uint key; };

Gun gun_of(Lane l, int g) {
	Gun u;
	float turn = 1.9 + 0.37 * float(g);
	uint first = keyed(l.seed, g, 11);
	float t = clock + turn * chance(first), n = floor(t / turn);
	t -= n * turn;
	uint s = keyed(l.seed, int(n), 200 + g);
	float start = clock - t;
	u.by = chance(s) < mix(0.14, 0.86, smoothstep(0.12, 0.88, l.share)) ? 0 : 1;
	float ours = u.by == 0 ? l.share : 1.0 - l.share;
	u.on = chance(s) < mix(0.55, 0.95, l.size) * mood(l, start) && in_its_time(l, start);
	u.heavy = g == 2 && chance(s) < l.armour * 1.4;
	u.since = t - chance(s) * (turn - 1.3);
	vec2 toward = u.by == 0 ? l.way : -l.way;
	vec2 from = u.by == 0 ? l.a : l.d, to = u.by == 0 ? l.d : l.a;
	float v = clear_of_middle(spread(s));
	u.p = from + toward * l.inner * mix(0.55, 1.1, chance(s)) + l.side * v * l.wide * 0.7;
	u.q = to - toward * mix(l.inner * 0.9, l.apart * 0.36, chance(s) * (1.15 - ours)) + l.side * clamp(v + spread(s) * 0.45, -1.0, 1.0) * l.wide * 0.7;
	u.len = max(distance(u.p, u.q), 0.5);
	u.speed = clamp(u.len * 2.3, 26.0, 70.0) * (u.heavy ? 1.5 : 1.0);
	u.flies = u.len / u.speed;
	u.key = s;
	return u;
}

const float ROUNDS = 0.085;

Quad round_of(Lane l, vec2 corner, Gun u, int k) {
	if (!u.on || (u.heavy && k > 0)) { return nothing(); }
	uint s = keyed(u.key, k, 5);
	// A gap here and there in the row, as only some rounds are seen.
	if (k > 1 && chance(s) < 0.2) { return nothing(); }
	float x = (u.since - float(k) * ROUNDS) / u.flies;
	if (x <= 0.0 || x >= 1.0) { return nothing(); }
	vec2 q = u.q + vec2(spread(s), spread(s)) * u.len * 0.022;
	float tail = max(x - (u.heavy ? 0.085 : 0.065) * u.speed / u.len, 0.0), bow = u.len * 0.10;
	float strength = smoothstep(0.0, 0.06, x) * smoothstep(1.0, 0.86, x);
	bool mine = (u.by == 0) == (l.own < 0.5);
	return streak(l, corner, mix(u.p, q, tail), 0.2 + bow * tail * (1.0 - tail), mix(u.p, q, x), 0.2 + bow * x * (1.0 - x),
		u.heavy ? 0.30 : 0.19, mine ? own_tracer : enemy_tracer, strength * (u.heavy ? 1.2 : 0.95));
}

Quad muzzle(Lane l, vec2 corner, Gun u) {
	if (!u.on || u.since < 0.0) { return nothing(); }
	if (u.heavy) { return burst(l, corner, u.p, 0.2, 1.9, u.since, 0.22, 0.95, fract(float(u.key) * 0.001)); }
	float n = floor(u.since / ROUNDS);
	return n > 5.0 ? nothing() : burst(l, corner, u.p, 0.2, 0.85, u.since - n * ROUNDS, 0.09, 0.6, fract(n * 0.37));
}

Quad strike(Lane l, vec2 corner, Gun u) {
	float since = u.since - u.flies;
	if (!u.on || since < 0.0) { return nothing(); }
	if (u.heavy) { return burst(l, corner, u.q, 0.3, 3.0, since, 0.4, 0.9, fract(float(u.key) * 0.0013)); }
	float n = floor(since / ROUNDS);
	return n > 5.0 ? nothing() : burst(l, corner, u.q + vec2(sin(n * 9.0), cos(n * 7.0)) * 0.35, 0.2, 0.6, since - n * ROUNDS, 0.09, 0.42, fract(n * 0.61));
}

// ---- the five kinds of fight

// The light of all the shells of the moment on the whole of the ground fought over: what is seen of a battle at a glance.
Quad lightning(Lane l, vec2 c, int half_) {
	float light = 0.0;
	vec2 at_ = vec2(0.0);
	for (int n = 0; n < 16; n++) {
		Shell sh = shell_of(l, n / 4, n % 4, clock);
		if (sh.on && sh.age >= 0.0 && sh.by == half_) {
			float one = sh.weight * (exp(-sh.age * 5.0) + 0.25 * exp(-sh.age * 1.6));
			light += one;
			at_ += sh.hit * one;
		}
	}
	if (light < 0.02) { return nothing(); }
	return glow(l, c, mix(at_ / light, (l.a + l.d) * 0.5, 0.25), max(l.wide * 1.1, 7.0) / l.grown, min(light, 1.4) * mix(0.27, 0.15, l.night));
}

Quad land(Lane l, vec2 c, int e) {
	if (e < 5) { return haze(l, c, e); }
	e -= 5;
	if (e < 32) { return thrown(l, c, shell_of(l, e / 8, (e / 2) % 4, clock), e % 2 == 0); }
	e -= 32;
	if (e < 15) { return fire_smoke(l, c, fire_of(l, e / 5), e % 5, 5); }
	e -= 15;
	if (e < 2) { return lightning(l, c, e); }
	e -= 2;
	if (e < 6) { return fire_light(l, c, fire_of(l, e / 2), e % 2 == 0); }
	e -= 6;
	if (e < 32) {
		// A shell's light: on the ground where it falls, and at the gun; then the flash of each.
		Shell sh = shell_of(l, (e % 16) / 4, e % 4, clock);
		if (!sh.on) { return nothing(); }
		float since = clock - sh.fired;
		if (sh.age < 0.0) {
			return since > 0.4 || since < 0.0 ? nothing() : e < 16 ? glow(l, c, sh.gun, 7.0 * sh.weight, exp(-since * 14.0) * 0.42)
				: burst(l, c, sh.gun, 0.3, 2.3 * sh.weight, since, 0.18, 1.0, sh.seed);
		}
		return e < 16 ? glow(l, c, sh.hit, 10.5 * sh.weight, exp(-sh.age * 5.5) * 0.62)
			: burst(l, c, sh.hit, 0.5, 4.3 * sh.weight, sh.age, 0.6, 1.2, sh.seed);
	}
	e -= 32;
	if (e < 18) { return round_of(l, c, gun_of(l, e / 6), e % 6); }
	e -= 18;
	if (e < 3) { return muzzle(l, c, gun_of(l, e)); }
	e -= 3;
	return e < 3 ? strike(l, c, gun_of(l, e)) : nothing();
}

// Ships in two lines, one either side of the counters, turning about them slowly as they fire.
vec2 ship_at(Lane l, int by, int n, float when, out vec2 heading) {
	uint s = keyed(l.seed, by * 8 + n, 600);
	float angle = atan(l.way.y, l.way.x) + (by == 0 ? PI : 0.0) + (float(n) - 1.0) * 0.46 + spread(s) * 0.06 + when * 0.012;
	float r = l.wide * (1.0 + 0.10 * spread(s));
	heading = vec2(-sin(angle) * 1.25, cos(angle));
	heading = normalize(heading);
	return (l.a + l.d) * 0.5 + vec2(cos(angle) * 1.25, sin(angle)) * r;
}

struct Salvo { bool on; float fired; float lands; int by; int ship; int at_ship; vec2 gun; vec2 hit; bool hurts; float seed; vec2 toward; };

Salvo salvo_of(Lane l, int group, int k) {
	const float TURN = 9.0;
	Salvo v;
	uint first = keyed(l.seed, group, 17);
	float t = clock + TURN * (float(group) / 3.0 + 0.2 * chance(first)), n = floor(t / TURN);
	float start = clock - (t - n * TURN);
	uint s = keyed(l.seed, int(n), 700 + group);
	v.by = chance(s) < mix(0.18, 0.82, l.share) ? 0 : 1;
	v.ship = int(chance(s) * 2.99); v.at_ship = int(chance(s) * 2.99);
	v.on = chance(s) < mix(0.6, 1.0, l.size) * mood(l, start);
	float ours = v.by == 0 ? l.share : 1.0 - l.share;
	v.fired = start + chance(s) * 1.4;
	v.lands = v.fired + 1.9;
	uint one = keyed(s, k, 3);
	vec2 h0, h1;
	vec2 p = ship_at(l, v.by, v.ship, v.fired, h0), q = ship_at(l, 1 - v.by, v.at_ship, v.lands, h1);
	v.toward = normalize(q - p);
	v.gun = p + h0 * (float(k) - 1.5) * 0.55 + v.toward * 0.5;
	v.lands += float(k) * 0.09 + chance(one) * 0.12;
	v.fired += float(k) * 0.05;
	v.hurts = k == 1 && chance(one) < 0.16 + 0.55 * smoothstep(0.35, 0.85, ours);
	v.hit = v.hurts ? q : q + v.toward * (float(k) - 1.4) * 1.7 + vec2(spread(one), spread(one)) * 1.1;
	v.seed = chance(one);
	v.on = v.on && in_its_time(l, start);
	return v;
}

// How pale water thrown up is: white by day, and at night still the palest thing on the sea.
vec3 water_of(Lane l) { return water_colour * mix(1.0, 0.74, l.night); }

// A shell or a bomb in the sea: the ring it leaves, the column it throws, which stands up as the counters do, and its spray.
Quad splash(Lane l, vec2 c, vec2 p, float since, float weight, float seed, int part) {
	if (since < 0.0) { return nothing(); }
	float there = l.clear * smoothstep(0.9, 1.8, zoom);
	if (part == 0) {
		float u = since / 5.0;
		if (u >= 1.0) { return nothing(); }
		float r = weight * mix(0.5, 1.9, 1.0 - exp(-since * 1.3)) * l.grown;
		return laid(FOAM, c, p, 0.0, vec2(cos(seed * 6.0), sin(seed * 6.0)), vec2(r), vec4(water_of(l), 0.52 * pow(1.0 - u, 1.5) * there), vec4(u, seed, 0.0, 0.0));
	}
	if (part == 1) {
		float u = since / 2.1;
		if (u >= 1.0) { return nothing(); }
		vec3 s = seen(p, 0.0);
		float tall = max(weight * mix(4.2, 5.8, seed) * l.grown * s.z, 11.0 / zoom) * (1.0 - exp(-since * 6.5)) * (1.0 - 0.35 * u * u);
		float wide = max(weight * mix(1.35, 2.1, u) * l.grown * s.z, 4.0 / zoom);
		vec2 place = s.xy + vec2(c.x * wide, (c.y * 0.5 - 0.5) * tall);
		return Quad(COLUMN, place, vec4(water_of(l), 0.95 * smoothstep(0.0, 0.06, since) * smoothstep(1.0, 0.45, u) * there), vec4(u, seed, 0.0, 0.0));
	}
	// What falls back drifts off as a veil.
	float u = (since - 0.8) / 2.6;
	if (u <= 0.0 || u >= 1.0) { return nothing(); }
	return puff(l, c, p + WIND * u * 2.0, 1.2, weight * mix(0.9, 1.9, u), water_colour * mix(1.0, 1.35, l.night), 0.30 * smoothstep(0.0, 0.2, u) * (1.0 - u) / max(smoke_strength * l.smoke, 0.05), u, 0.0, seed);
}

Quad sea(Lane l, vec2 c, int e) {
	if (e < 12) {
		// Too near a coast for ships: their flashes and the water they throw up alone.
		if (l.wide < 6.0) { return nothing(); }
		vec2 heading;
		int by = (e % 6) / 3, n = e % 3;
		vec2 p = ship_at(l, by, n, clock, heading);
		// The one in the middle of each line the largest.
		float big = n == 1 ? 1.0 : 0.76, there = l.clear * smoothstep(1.1, 1.9, zoom);
		float half_ = max(2.5 * big * l.grown * mix(0.6, 1.0, clamp((l.wide - 6.0) / 8.0, 0.0, 1.0)), 7.0 * big / zoom);
		if (e < 6) {
			return laid(WAKE, c, p - heading * half_ * 2.3, 0.0, heading, vec2(half_ * 3.4, half_ * 0.92), vec4(water_of(l), 0.66 * there), vec4(clock * 0.16, float(n) * 0.3, 0.0, 0.0));
		}
		return laid(HULL, c, p, 0.0, heading, vec2(half_ * 1.15, half_ * 0.42), vec4(mix(vec3(0.46, 0.48, 0.49), vec3(0.31, 0.325, 0.34), l.night), there), vec4(l.night, 0.0, 0.0, 0.0));
	}
	e -= 12;
	if (e < 36) {
		Salvo v = salvo_of(l, (e % 12) / 4, e % 4);
		return !v.on || v.hurts ? nothing() : splash(l, c, v.hit, clock - v.lands, 1.0, v.seed, e / 12);
	}
	e -= 36;
	if (e < 7) {
		if (l.wide < 6.0) { return nothing(); }
		// The ship that has it worst burns once its side goes clearly badly, its smoke lit from below against the dark sea.
		vec2 heading;
		int loser = l.share > 0.5 ? 1 : 0;
		Fire f;
		f.p = ship_at(l, loser, 1, clock, heading);
		f.strength = 1.15 * smoothstep(0.10, 0.28, abs(l.share - 0.5));
		f.seed = 0.31;
		f.broad = 1.5;
		if (e < 5) {
			Quad q = fire_smoke(l, c, f, e, 5);
			q.tint.rgb = mix(smoke_colour * 0.55, smoke_colour * 1.25 + glow_colour * 0.05, l.night);
			q.tint.a = min(q.tint.a * 1.5, 0.95);
			q.more.z *= 0.45;
			return q;
		}
		return fire_light(l, c, f, e == 5);
	}
	e -= 7;
	if (e < 24) {
		Salvo v = salvo_of(l, (e % 12) / 4, e % 4);
		if (!v.on) { return nothing(); }
		float since = clock - v.fired, landed = clock - v.lands;
		if (since >= 0.0 && since < 0.7) {
			// A long tongue of flame the way it fires, and its light lying far out over the water.
			if (e < 12) {
				if (e % 4 > 0) { return nothing(); }
				float lit_ = exp(-since * 6.0) * 0.62 * light_of(l) * mix(0.6, 1.0, l.night);
				return laid(GLOW, c, v.gun + v.toward * 4.6 * l.grown, 0.0, v.toward, vec2(8.6, 4.4) * l.grown, vec4(glow_colour * lit_, lit_ * mix(0.3, 0.0, l.night)), vec4(0.0));
			}
			return e % 4 > 2 ? nothing() : streak(l, c, v.gun + v.toward * 4.0 * l.grown, 0.7, v.gun, 0.4, 0.34, fire_colour, 1.7 * exp(-since * 7.5));
		}
		if (!v.hurts || landed < 0.0) { return nothing(); }
		return e < 12 ? glow(l, c, v.hit, 10.0, exp(-landed * 3.5) * 0.6) : burst(l, c, v.hit, 0.6, 4.4, landed, 0.6, 1.2, v.seed);
	}
	return nothing();
}

// Aircraft over a province: a formation crosses it, its shadow under it, and the stick of its bombs walks after it.
struct Raid { bool on; float t; vec2 way; vec2 side; vec2 over; int planes; uint key; float speed; };

Raid raid_of(Lane l) {
	const float TURN = 14.0;
	Raid r;
	uint first = keyed(l.seed, 1, 23);
	float base = chance(first) * TAU_, t = clock - l.begun, n = floor(t / TURN);
	r.t = t - n * TURN;
	uint s = keyed(l.seed, int(n), 800);
	float angle = base + spread(s) * 0.5 + (chance(s) < 0.5 ? 0.0 : PI);
	r.way = vec2(cos(angle), sin(angle) * 0.8);
	r.way = normalize(r.way);
	r.side = vec2(-r.way.y, r.way.x);
	r.over = l.d + r.side * spread(s) * 2.5;
	r.planes = 3 + int(floor(l.size * 4.5));
	r.on = t >= 0.0 && in_its_time(l, clock - r.t);
	r.key = s;
	r.speed = 8.6;
	return r;
}

const float OVER = 4.6;

// An aeroplane over the dark of the sea has a pale edge, or it could not be seen: its battle is told so in place of its guns.
float over_water(Lane l) { return l.kind == 3 || ((l.kind == 4 || l.kind == 2) && l.guns > 0.5) ? 1.0 : 0.0; }

Quad plane_of(Lane l, vec2 c, vec2 p, float high, vec2 way, float half_span, float shown, bool shadow, float engines) {
	float s = max(half_span * l.flown, 6.0 / zoom);
	shown *= l.clear * smoothstep(1.5, 2.6, zoom);
	if (shadow) {
		return laid(PLANE, c, p + vec2(0.36, 0.42) * high, 0.0, way, vec2(s * 1.15), vec4(vec3(0.0), 0.30 * shown * mix(1.0, 0.35, l.night)), vec4(engines, 1.0, 0.0, 0.0));
	}
	return laid(PLANE, c, p, high, way, vec2(s), vec4(mix(vec3(0.17, 0.18, 0.17), vec3(0.085, 0.088, 0.095), l.night), shown), vec4(engines, 0.0, l.night, over_water(l)));
}

Quad bombs(Lane l, vec2 c, int e, bool water) {
	Raid r = raid_of(l);
	if (e < 7) {
		int n = e;
		if (!r.on || n >= r.planes) { return nothing(); }
		// A vee, its leader in front.
		float rank = float((n + 1) / 2), wing = n % 2 == 0 ? 1.0 : -1.0;
		uint s = keyed(r.key, n, 1);
		float x = (r.t - OVER) * r.speed;
		vec2 p = r.over + r.way * (x - rank * 2.5) + r.side * (wing * rank * 2.9 + sin(clock * 0.8 + float(n)) * 0.12);
		float shown = smoothstep(-36.0, -26.0, x) * smoothstep(36.0, 26.0, x);
		// Shadows go first, and bursts are drawn over them.
		return plane_of(l, c, p, 9.0, r.way, 1.55, shown, true, 1.0);
	}
	e -= 7;
	if (e < 60) {
		int k = e % 12, part = e / 12;
		uint s = keyed(r.key, k, 2);
		float along = (float(k) - 5.5) * 1.75;
		if (!r.on || k > 5 + r.planes) { return nothing(); }
		Shell sh;
		sh.on = true;
		sh.lands = clock - r.t + OVER + along / r.speed + 0.75 + chance(s) * 0.1;
		sh.hit = r.over + r.way * (along + spread(s) * 0.5) + r.side * spread(s) * 2.6;
		sh.weight = mix(0.85, 1.15, chance(s));
		sh.seed = chance(s);
		sh.age = clock - sh.lands;
		if (water) { return part < 3 ? splash(l, c, sh.hit, sh.age, 1.15 * sh.weight, sh.seed, part) : nothing(); }
		if (part < 2) { return thrown(l, c, sh, part == 0); }
		if (part == 2 || sh.age < 0.0) { return nothing(); }
		return part == 3 ? glow(l, c, sh.hit, 9.0, exp(-sh.age * 7.0) * 0.5) : burst(l, c, sh.hit, 0.5, 4.0 * sh.weight, sh.age, 0.5, 1.1, sh.seed);
	}
	e -= 60;
	if (e < 12 && !water) {
		Fire f = fire_of(l, 1 + e / 6);
		f.p = l.d + (f.p - l.d) * 0.8;
		f.strength = 0.75 * smoothstep(0.0, 6.0, clock - l.begun);
		return e % 6 < 4 ? fire_smoke(l, c, f, e % 6, 4) : fire_light(l, c, f, e % 6 == 4);
	}
	e -= 12;
	if (e >= 0 && e < 7) {
		// The aircraft themselves, over their bombs.
		if (!r.on || e >= r.planes) { return nothing(); }
		float rank = float((e + 1) / 2), wing = e % 2 == 0 ? 1.0 : -1.0, x = (r.t - OVER) * r.speed;
		vec2 p = r.over + r.way * (x - rank * 2.5) + r.side * (wing * rank * 2.9 + sin(clock * 0.8 + float(e)) * 0.12);
		return plane_of(l, c, p, 9.0, r.way, 1.55, smoothstep(-36.0, -26.0, x) * smoothstep(36.0, 26.0, x), false, 1.0);
	}
	return nothing();
}

// Fighters turning about each other, one on another's tail, their trails behind them.
vec2 fighter(Lane l, int pair, float when, out float high) {
	uint s = keyed(l.seed, pair, 900);
	float p1 = chance(s) * TAU_, p2 = chance(s) * TAU_, w = mix(0.34, 0.46, chance(s)) * (chance(s) < 0.5 ? 1.0 : -1.0);
	float r = l.wide * mix(0.75, 1.05, chance(s));
	high = 9.0 + 1.5 * sin(when * 0.31 + p2);
	return (l.a + l.d) * 0.5 + vec2(cos(when * w + p1), sin(when * w + p1)) * r * vec2(1.15, 0.9)
		+ vec2(cos(when * w * 2.3 + p2), sin(when * w * 1.9 + p1)) * r * 0.36;
}

Quad air(Lane l, vec2 c, int e) {
	int pairs = 1 + int(floor(l.size * 2.99));
	const int CUTS = 13;
	if (e < CUTS * 6) {
		int n = e / CUTS, k = e % CUTS;
		if (n / 2 >= pairs) { return nothing(); }
		// A ribbon in cuts, each beginning where the last ended.
		float lag = n % 2 == 0 ? 0.0 : 0.95, step_ = 0.30, h, h2;
		float u = (float(k) + (c.x * 0.5 + 0.5)) / float(CUTS), when = clock - lag - 0.10 - u * float(CUTS) * step_;
		vec2 p = fighter(l, n / 2, when, h), q = fighter(l, n / 2, when + 0.05, h2);
		vec3 s0 = seen(p, h), s1 = seen(q, h2);
		vec2 along = normalize(s1.xy - s0.xy);
		float shown = l.clear * smoothstep(1.3, 2.4, zoom) * (when < l.begun || when > l.ended + 1.0 ? 0.0 : 1.0) * mix(0.34, 0.22, l.night);
		float half_width = max(mix(0.10, 0.62, u) * l.flown * s0.z, 1.0 / zoom);
		return Quad(TRAIL, s0.xy + vec2(-along.y, along.x) * c.y * half_width, vec4(vec3(0.93, 0.95, 1.0) * mix(1.0, 0.55, l.night), shown), vec4(u, float(n), 0.0, 0.0));
	}
	e -= CUTS * 6;
	if (e < 6) {
		if (e / 2 >= pairs) { return nothing(); }
		float lag = e % 2 == 0 ? 0.0 : 0.95, h, h2;
		vec2 p = fighter(l, e / 2, clock - lag, h), q = fighter(l, e / 2, clock - lag + 0.05, h2);
		return plane_of(l, c, p, h, normalize(q - p), 1.25, smoothstep(l.ended + 1.5, l.ended, clock), false, 0.0);
	}
	e -= 6;
	if (e < 12) {
		int pair = e / 4, k = e % 4;
		if (pair >= pairs) { return nothing(); }
		float turn = 2.6 + 0.5 * float(pair), t = clock + float(pair), n = floor(t / turn);
		uint s = keyed(l.seed, int(n), 950 + pair);
		float since = t - n * turn - 0.3 - float(k) * 0.07, h, h2;
		if (chance(s) > 0.55 || since < 0.0 || since > 0.28 || !in_its_time(l, clock)) { return nothing(); }
		vec2 p = fighter(l, pair, clock - 0.95, h), q = fighter(l, pair, clock - 0.1, h2);
		float x = since / 0.28;
		return streak(l, c, mix(p, q, x), h, mix(p, q, min(x + 0.22, 1.05)), h, 0.09, l.own < 0.5 ? own_tracer : enemy_tracer, 0.9);
	}
	return nothing();
}

void vertex() {
	vec2 corner = UV * 2.0 - 1.0;
	Lane l = lane_of(INSTANCE_ID / per_lane);
	int e = INSTANCE_ID % per_lane;
	Quad q = l.clear <= 0.0 ? nothing() : l.kind == 0 ? land(l, corner, e) : l.kind == 1 ? sea(l, corner, e) : l.kind == 4 ? air(l, corner, e)
		: bombs(l, corner, e, l.kind == 3);
	shape = q.shape;
	tint = q.tint;
	more = q.more;
	at = corner;
	VERTEX = q.place;
}

// ---- the drawing of each

vec4 draw_puff(vec2 p) {
	vec2 q = p * 1.3;
	float seed = more.y * 7.31;
	vec2 from = vec2(seed, seed * 1.7) + vec2(more.x * 0.05, -more.x * 0.03);
	// Each cloud cut from the picture at a turn of its own.
	mat2 turned = mat2(vec2(cos(seed * 5.0), sin(seed * 5.0)), vec2(-sin(seed * 5.0), cos(seed * 5.0)));
	float r = length(q);
	float n = texture(smoke, turned * q * 0.20 + from).r * 0.68 + texture(smoke, q * turned * 0.47 - from).g * 0.32;
	float body = 1.0 - r + (n - 0.5) * 1.5 - more.x * 0.32;
	float a = smoothstep(0.02, 0.62, body) * smoothstep(1.3, 0.95, r);
	// Lit from the north west, as the map's relief is.
	float beside = texture(smoke, turned * (q + vec2(-0.16, -0.20)) * 0.20 + from).r;
	float light = 1.0 + (n - beside) * 1.5 - dot(q, vec2(0.55, 0.65)) * 0.22;
	vec3 colour = tint.rgb * clamp(light, 0.45, 1.6) + fire_colour * more.z * exp(-r * r * 2.2);
	a *= tint.a;
	// By day it throws a shadow on the ground beside it.
	vec2 off = q - vec2(0.24, 0.30);
	float shade = smoothstep(0.05, 0.8, 1.0 - length(off) + (n - 0.5)) * 0.30 * more.w * tint.a;
	return vec4(colour * a, a + shade * (1.0 - a));
}

// Some flames close together, licking up and downwind: dull red at their edge, orange, and yellow where they are hottest.
vec4 draw_flame(vec2 p) {
	float seed = more.x * 9.0;
	float n = texture(smoke, p * 0.22 + vec2(seed - drift * 0.21, seed * 1.3 + drift * 0.34)).r;
	float m = texture(smoke, p * 0.50 + vec2(seed * 2.0 - drift * 0.45, drift * 0.55)).g;
	float body = 1.0 - length(p * vec2(1.0, 1.1)) * 1.25 + (n - 0.55) * 1.35 + (m - 0.5) * 0.65;
	float heat = smoothstep(0.0, 1.15, body) * smoothstep(1.0, 0.55, length(p));
	vec3 colour = mix(tint.rgb * vec3(0.80, 0.34, 0.20), tint.rgb * vec3(1.0, 0.82, 0.62), smoothstep(0.08, 0.42, heat));
	colour = mix(colour, tint.rgb * vec3(1.0, 1.30, 1.75), smoothstep(0.45, 0.95, heat) * 0.85);
	float all = min(heat * 1.7, 1.0) * tint.a;
	return vec4(colour * all, all * more.y);
}

vec4 draw_burst(vec2 p) {
	float r = length(p), u = more.x, seed = more.y;
	float turn = atan(p.y, p.x) / TAU_;
	float ray = texture(smoke, vec2(turn * 1.0 + seed * 3.0, seed * 5.0)).g;
	float heart = exp(-r * r * mix(26.0, 60.0, u)) * exp(-u * 5.0) * 1.9;
	float rays = pow(clamp(ray * 1.5 - 0.35, 0.0, 1.0), 3.0) * exp(-r * 4.2) * exp(-u * 7.0) * 1.6;
	// Sparks thrown out, slowing.
	float cell = floor(turn * 13.0), gone = fract(sin(cell * 12.9898 + seed * 78.233) * 43758.5453);
	float far = mix(0.25, 0.95, gone) * (1.0 - exp(-u * 3.4));
	vec2 spark = vec2((fract(turn * 13.0) - 0.5) * r * TAU_ / 13.0, r - far);
	float sparks = exp(-dot(spark, spark) * 900.0) * step(0.35, gone) * (1.0 - u) * smoothstep(0.0, 0.1, u) * 0.9;
	float all = (heart + rays + sparks) * tint.a * smoothstep(1.0, 0.8, r);
	vec3 colour = mix(tint.rgb, vec3(1.0, 0.93, 0.78), clamp(heart * 0.9, 0.0, 1.0));
	return vec4(colour * all, min(all, 1.0) * more.z);
}

vec4 draw_streak(vec2 p) {
	float along = p.x * 0.5 + 0.5, across = 1.0 - p.y * p.y;
	float all = across * across * along * along * smoothstep(1.0, 0.92, along) * tint.a;
	return vec4(mix(tint.rgb, vec3(1.0, 0.95, 0.85), along * across * 0.45) * all, min(all, 1.0) * more.x);
}

float box(vec2 p, vec2 centre, vec2 half_size) {
	vec2 d = abs(p - centre) - half_size;
	return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
}

// How much of an edge faces the light, which comes from the north west: by how the distance to the edge slopes on the screen.
float facing(float d) {
	vec2 slope = vec2(dFdx(d), dFdy(d));
	return clamp(dot(slope / max(length(slope), 1e-5), vec2(-0.64, -0.77)) * 0.75 + 0.35, 0.0, 1.0);
}

// Seen from above, its nose to the right.
vec4 draw_plane(vec2 p) {
	p.y = abs(p.y);
	bool bomber = more.x > 0.5;
	float body = length(p * vec2(1.0, bomber ? 9.0 : 8.0) - vec2(0.02, 0.0)) - 0.78;
	body /= bomber ? 6.0 : 5.0;
	float root = bomber ? 0.17 : 0.21;
	float wing = max(abs(p.x - 0.18 + p.y * 0.10) - root * (1.0 - p.y * 0.62), p.y - 0.96);
	float tail = max(abs(p.x + 0.66 + p.y * 0.12) - 0.09, p.y - 0.30);
	float d = min(min(body, wing), tail);
	if (bomber) {
		d = min(d, min(box(p, vec2(0.36, 0.28), vec2(0.13, 0.028)), box(p, vec2(0.32, 0.55), vec2(0.11, 0.026))));
	}
	float soft = more.y > 0.5 ? 0.16 : max(fwidth(p.x), 0.02);
	float a = smoothstep(soft, -soft, d) * tint.a;
	// The sun on the wing's front edge, or the moon.
	vec3 colour = tint.rgb * (1.0 + smoothstep(0.05, 0.30, p.x) * 0.9) + vec3(0.035, 0.037, 0.042) * more.z;
	if (more.w > 0.5) {
		float rim = smoothstep(-0.09, 0.0, d) * facing(d);
		colour = mix(vec3(0.34, 0.355, 0.37) * mix(1.0, 0.86, more.z), water_colour * mix(0.92, 0.74, more.z), rim * 0.8);
	}
	return vec4(colour * a, a);
}

vec4 draw_foam(vec2 p) {
	float r = length(p), n = texture(smoke, p * 0.55 + more.y * 3.0).g;
	float ring = smoothstep(0.30, 0.0, abs(r - 0.72) - 0.10 * n) * (0.35 + n * 1.1);
	float inside = smoothstep(0.8, 0.1, r) * smoothstep(0.42, 0.72, n + 0.25 * (1.0 - more.x)) * 0.8;
	float a = clamp(ring * 0.8 + inside, 0.0, 1.0) * tint.a * smoothstep(1.0, 0.86, r);
	return vec4(tint.rgb * a, a);
}

vec4 draw_trail(vec2 p) {
	float a = (1.0 - p.y * p.y) * (1.0 - more.x) * (1.0 - more.x) * smoothstep(0.0, 0.03, more.x) * tint.a;
	return vec4(tint.rgb * a, a);
}

float hull(vec2 p) {
	// Below nought inside: a fine bow to the right, a fuller stern.
	float half_ = p.x > 0.0 ? 0.60 * (1.0 - pow(clamp(p.x / 0.98, 0.0, 1.0), 2.3)) : 0.60 * sqrt(max(1.0 - pow(clamp(-p.x / 0.90, 0.0, 1.0), 5.0), 0.0));
	return abs(p.y) - half_;
}

// A ship from above: a pale rim where the light catches its side, a deck with its bridge and turrets, its shadow on the water.
vec4 draw_hull(vec2 p) {
	p.x *= 1.08;
	float soft = max(fwidth(p.y), 0.04), d = hull(p);
	float a = smoothstep(soft, -soft, d);
	float house = smoothstep(0.30, 0.20, abs(p.y)) * smoothstep(0.30, 0.24, abs(p.x + 0.04));
	float turret = smoothstep(0.20, 0.12, length((p - vec2(0.50, 0.0)) * vec2(1.9, 0.62))) + smoothstep(0.20, 0.12, length((p + vec2(0.52, 0.0)) * vec2(1.9, 0.62)));
	vec3 colour = tint.rgb * (1.0 + house * 0.85 + min(turret, 1.0) * 0.5);
	float rim = smoothstep(-0.34, -0.04, d) * facing(d);
	colour = mix(colour, water_colour * mix(1.0, 0.80, more.x), rim * 0.85);
	float shade = smoothstep(0.16, -0.22, hull(p - vec2(-0.03, 0.26))) * 0.45;
	a *= tint.a;
	shade *= tint.a * (1.0 - a);
	return vec4(colour * a, a + shade);
}

vec4 draw_wake(vec2 p) {
	// The ship at the right hand end: a bright churn behind it and two lines spreading.
	float back = 0.5 - p.x * 0.5, n = texture(smoke, vec2(p.x * 0.4 + more.x, p.y * 0.3 + more.y)).g;
	float churn = exp(-p.y * p.y * mix(46.0, 12.0, back)) * (0.55 + n * 0.75);
	float arm = exp(-pow((abs(p.y) - 0.12 - back * 0.70) * 9.0, 2.0)) * (0.35 + n * 0.45);
	float a = min(churn + arm, 1.0) * pow(1.0 - back, 1.25) * smoothstep(0.0, 0.08, back) * tint.a;
	return vec4(tint.rgb * a, a);
}

// Water thrown up: narrow at its foot, feathered above, falling apart from the top.
vec4 draw_column(vec2 p) {
	float up = 0.5 - p.y * 0.5, u = more.x;
	float n = texture(smoke, vec2(p.x * 0.30 + more.y * 5.0, up * 0.24 - u * 0.30 + more.y * 3.0)).r;
	float m = texture(smoke, vec2(p.x * 0.70 - more.y * 7.0, up * 0.42 - u * 0.55)).g;
	// A dense heart that leans a little, and a loose edge of spray wider towards the top.
	float x = p.x - (more.y - 0.5) * 0.35 * up;
	float half_ = mix(0.20, 0.46, smoothstep(0.0, 0.7, up)) * smoothstep(1.10, 0.55, up);
	float body = half_ - abs(x) + (n - 0.5) * 0.75 + (m - 0.5) * 0.45 - u * up * 0.55;
	float a = smoothstep(-0.18, 0.42, body) * smoothstep(1.0, 0.70, abs(p.x)) * smoothstep(0.0, 0.12, 1.0 - up) * smoothstep(-0.02, 0.10, up - x * x * 0.12) * tint.a;
	vec3 colour = tint.rgb * (0.80 + 0.32 * n - x * 0.18);
	return vec4(colour * a, a);
}

void fragment() {
	vec4 drawn = vec4(0.0);
	if (shape == PUFF) {
		drawn = draw_puff(at);
	} else if (shape == GLOW) {
		float r2 = dot(at, at), fall = (1.0 - r2) * (1.0 - r2) * step(r2, 1.0);
		fall *= exp(-r2 * 2.2);
		drawn = tint * fall;
	} else if (shape == BURST) {
		drawn = draw_burst(at);
	} else if (shape == FLAME) {
		drawn = draw_flame(at);
	} else if (shape == STREAK) {
		drawn = draw_streak(at);
	} else if (shape == PLANE) {
		drawn = draw_plane(at);
	} else if (shape == FOAM) {
		drawn = draw_foam(at);
	} else if (shape == TRAIL) {
		drawn = draw_trail(at);
	} else if (shape == HULL) {
		drawn = draw_hull(at);
	} else if (shape == WAKE) {
		drawn = draw_wake(at);
	} else if (shape == COLUMN) {
		drawn = draw_column(at);
	}
	COLOR = drawn;
}
