using System;
using System.Linq;
using OpenHOI3.Content.Ui.Shading;
using static OpenHOI3.Tests.Content.Ui.Shading.ShadeFixture;

namespace OpenHOI3.Tests.Content.Ui.Shading;

/// <summary>
/// The text written for Godot, line for line, against <c>docs/mechanics/uilanguage.md</c>, section 15.4, step 2: the
/// head, the uniforms and the node's values, the engine's functions, the file's own code, the vertex stage and the tail.
/// </summary>
public class ShadeGodotWriterTests
{
	private const string Corner = @"
// How far inside the shape a point is, in units: by the nearest side, or a corner's cut (more than nought) or
// round (less than nought, its radius); negative outside. Corners upper left, upper right, lower right, lower left.
float openhoi_fn_corner(vec2 d, float c) {
	if (c > 0.0) {
		return (d.x + d.y - c) * 0.70710678;
	}
	if (c < 0.0 && d.x < -c && d.y < -c) {
		return -c - length(vec2(-c) - d);
	}
	return 1000000.0;
}
float openhoi_fn_edge(vec2 at, vec2 size, vec4 shape) {
	vec2 hi = size - at;
	float e = min(min(at.x, at.y), min(hi.x, hi.y));
	e = min(e, openhoi_fn_corner(at, shape.x));
	e = min(e, openhoi_fn_corner(vec2(hi.x, at.y), shape.y));
	e = min(e, openhoi_fn_corner(hi, shape.z));
	return min(e, openhoi_fn_corner(vec2(at.x, hi.y), shape.w));
}
";

	[Fact]
	public void A_small_file_is_written_whole()
	{
		CShadeGodotShader shader = Write("shade 1\nparam color tone = #FF000080;\n\nvec4 surface() {\n\treturn tone;\n}\n");

		string expected = @"shader_type canvas_item;
render_mode blend_mix;
// Written by OpenHOI3 from test.shade (shade 1): edits here are lost.

uniform float openhoi_ok = 1.0;
uniform vec4 s_tone : source_color = vec4(1.0, 0.0, 0.0, 0.501960784313725);
instance uniform vec4 openhoi_node0 = vec4(0.0, 0.0, 0.0, 0.0); // shape
instance uniform vec4 openhoi_node1 = vec4(100.0, 100.0, 1.0, 0.0); // size, pixel
varying vec4 openhoi_fade;
" + Corner + @"
vec4 s_surface() {
	return s_tone;
}

void vertex() {
	openhoi_fade = COLOR;
}

void fragment() {
	vec2 openhoi_uv = UV;
	vec2 openhoi_at = openhoi_uv * openhoi_node1.xy;
	float openhoi_edge = openhoi_fn_edge(openhoi_at, openhoi_node1.xy, openhoi_node0);
	vec4 openhoi_colour = s_surface();
	float openhoi_shown = openhoi_fade.a * clamp(openhoi_edge / openhoi_node1.z + 0.5, 0.0, 1.0);
	COLOR = vec4(openhoi_colour.rgb, openhoi_colour.a * openhoi_shown);
}
";
		Assert.Equal(expected.Replace("\r\n", "\n"), shader.Code);
	}

	[Fact]
	public void Each_written_line_maps_to_the_files_line_and_the_writers_own_to_nought()
	{
		CShadeGodotShader shader = Write("shade 1\nparam color tone = #FF000080;\n\nvec4 surface() {\n\tvec4 c = tone;\n\treturn c;\n}\n");
		string[] lines = shader.Code.Split('\n');

		int Line(string text) => shader.ShadeLine(Array.FindIndex(lines, l => l.Trim() == text) + 1);
		Assert.Equal(2, Line("uniform vec4 s_tone : source_color = vec4(1.0, 0.0, 0.0, 0.501960784313725);"));
		Assert.Equal(4, Line("vec4 s_surface() {"));
		Assert.Equal(5, Line("vec4 s_c = s_tone;"));
		Assert.Equal(6, Line("return s_c;"));
		Assert.Equal(0, Line("shader_type canvas_item;"));
		Assert.Equal(0, Line("uniform float openhoi_ok = 1.0;"));
		Assert.Equal(0, shader.ShadeLine(0));
		Assert.Equal(0, shader.ShadeLine(lines.Length + 5));
	}

	[Fact]
	public void Numbers_are_written_as_godot_reads_them()
	{
		Assert.Equal(
			new[] { "vec4 s_surface() {", "float s_a = 1000.0 + 0.5 + 2.5 + 3.0;", "vec2 s_b = vec2(1.0, 2.0);", "int s_c = 7;",
				"return vec4(s_a, s_b, float(s_c));", "}" },
			Body(Write("shade 1\nvec4 surface() {\n\tfloat a = 1e3 + .5 + 2.5f + 3.;\n\tvec2 b = vec2(1, 2);\n\tint c = 7;\n\treturn vec4(a, b, float(c));\n}")));
	}

	[Fact]
	public void Brackets_are_written_where_the_order_needs_them_and_only_there()
	{
		Assert.Equal(
			"float s_a = (s_x + 1.0) * 2.0 - (s_x - (s_x - 1.0)) + -(-s_x) + (s_x > 0.0 ? 1.0 : 0.0) * s_x;",
			Body(Write("shade 1\nfloat f(float x) {\n\tfloat a = (x + 1.0) * 2.0 - (x - (x - 1.0)) + -(-x) + (x > 0.0 ? 1.0 : 0.0) * ((x));\n\treturn a;\n}\nvec4 surface() { return vec4(f(1.0)); }"))[1]);
	}

	[Fact]
	public void Glsls_exclusive_or_is_written_as_godot_has_it()
	{
		Assert.Equal("bool s_b = s_a > 1.0 != true;",
			Body(Write("shade 1\nvec4 surface() {\n\tfloat a = uv.x;\n\tbool b = a > 1.0 ^^ true;\n\treturn vec4(float(b));\n}"))[2]);
		Assert.Equal("bool s_c = (s_a > 1.0 != true) == false;",
			Body(Write("shade 1\nvec4 surface() {\n\tfloat a = uv.x;\n\tbool c = (a > 1.0 ^^ true) == false;\n\treturn vec4(float(c));\n}"))[2]);
	}

	[Fact]
	public void A_matrix_made_from_its_numbers_is_written_from_its_columns()
	{
		Assert.Equal("mat2 s_m = mat2(vec2(1.0, 0.0), vec2(0.0, float(s_n)));",
			Body(Write("shade 1\nvec4 surface() {\n\tint n = 1;\n\tmat2 m = mat2(1.0, 0, 0.0, n);\n\treturn vec4(m * uv, 0.0, 1.0);\n}"))[2]);
	}

	[Fact]
	public void Statements_keep_their_shape()
	{
		Assert.Equal(
			new[]
			{
				"vec4 s_surface(vec2 openhoi_uv) {", "float s_k = 0.0;", "for (int s_i = 0; s_i < 4; s_i++) {", "if (s_i == 1) {",
				"continue;", "} else if (s_i == 3) {", "break;", "} else {", "s_k += 1.0;", "}", "}", "{", "float s_j = 2.0;",
				"s_k *= s_j;", "}", "return vec4(s_k, openhoi_uv, 1.0);", "}",
			},
			Body(Write(@"shade 1
vec4 surface() {
	float k = 0.0;
	for (int i = 0; i < 4; i++)
		if (i == 1) continue; else if (i == 3) { break; } else { k += 1.0; }
	{ float j = 2.0; k *= j; }
	return vec4(k, uv, 1.0);
}")));
	}

	[Fact]
	public void The_inputs_worked_out_per_pixel_are_handed_to_every_function_that_reaches_them()
	{
		CShadeGodotShader shader = Write(@"shade 1
float inner() { return edge + at.x; }
float outer(float k) { return inner() * k; }
vec4 surface() { return vec4(outer(2.0), uv, base.a); }");

		Assert.Equal(
			new[]
			{
				"float s_inner(vec2 openhoi_at, float openhoi_edge) {", "return openhoi_edge + openhoi_at.x;", "}",
				"float s_outer(float s_k, vec2 openhoi_at, float openhoi_edge) {", "return s_inner(openhoi_at, openhoi_edge) * s_k;", "}",
				"vec4 s_surface(vec2 openhoi_uv, vec2 openhoi_at, float openhoi_edge, vec4 openhoi_base) {",
				"return vec4(s_outer(2.0, openhoi_at, openhoi_edge), openhoi_uv, openhoi_base.a);", "}",
			},
			Body(shader));
		Assert.Contains("\tvec4 openhoi_colour = s_surface(openhoi_uv, openhoi_at, openhoi_edge, openhoi_base);\n", shader.Code);
		Assert.Contains("\tvec4 openhoi_base = openhoi_node1 * texture(openhoi_picture, openhoi_node2.xy + openhoi_uv * openhoi_node2.zw);\n", shader.Code);
	}

	[Fact]
	public void The_engines_built_ins_are_written_as_the_engines_names()
	{
		CShadeGodotShader shader = Write(@"shade 1
reads screen;
vec4 surface() {
	float a = time + flash + seed + hover + open + changed + pixel + size.y;
	float b = hash(a) + hash(uv) + noise(at);
	vec4 c = picture(uv) + picture_blurred(uv, 2.0) + vec4(picture_pixel, 0.0, 0.0) + tint;
	return c + screen(screen_uv) + screen_blurred(screen_uv, 3.0) + vec4(b);
}");

		Assert.Equal(
			new[]
			{
				"float s_a = TIME + openhoi_flash + openhoi_node3.w + openhoi_node4.x + openhoi_node4.y + openhoi_node4.z + openhoi_node3.z + openhoi_node3.y;",
				"float s_b = openhoi_fn_hash1(s_a) + openhoi_fn_hash2(openhoi_uv) + openhoi_fn_noise(openhoi_at);",
				"vec4 s_c = openhoi_fn_read(openhoi_picture, openhoi_node1, openhoi_uv) + openhoi_fn_read_blurred(openhoi_picture, openhoi_node1, openhoi_uv, 2.0) + vec4((vec2(1.0) / vec2(textureSize(openhoi_picture, 0)) / openhoi_node1.zw), 0.0, 0.0) + openhoi_node2;",
				"return s_c + texture(openhoi_screen, openhoi_screen_uv) + openhoi_fn_screen_blurred(openhoi_screen_uv, 3.0) + vec4(s_b);",
			},
			Body(shader).Skip(1).Take(4));
		Assert.Contains("global uniform float openhoi_flash;\n", shader.Code);
		Assert.Contains("uniform sampler2D openhoi_screen : hint_screen_texture, filter_linear_mipmap;\n", shader.Code);
		Assert.Contains("uniform sampler2D openhoi_picture : hint_default_white, filter_linear_mipmap, repeat_disable;\n", shader.Code);
		Assert.Contains("\tvec2 openhoi_screen_uv = SCREEN_UV;\n", shader.Code);
		Assert.Contains("\treturn textureLod(openhoi_screen, p, log2(max(units / openhoi_node3.z, 1.0)));\n", shader.Code);
		Assert.Contains("float openhoi_fn_hash1(float n) {\n", shader.Code);
		Assert.True(shader.ReadsPicture && shader.ReadsScreen && shader.UsesFlash);
	}

	[Fact]
	public void Only_the_engines_functions_a_file_uses_are_written()
	{
		string code = Write("shade 1\nvec4 surface() { return vec4(hash(1.0)); }").Code;

		Assert.Contains("float openhoi_fn_hash1(float n) {", code);
		Assert.DoesNotContain("openhoi_fn_hash2", code);
		Assert.DoesNotContain("openhoi_fn_noise", code);
		Assert.DoesNotContain("openhoi_fn_read", code);
		Assert.DoesNotContain("openhoi_picture", code);
		Assert.DoesNotContain("openhoi_screen", code);
		Assert.DoesNotContain("openhoi_flash", code);
	}

	[Fact]
	public void Params_are_uniforms_with_their_hints_and_a_nodes_own_are_read_from_its_slots()
	{
		CShadeGodotShader shader = Write(@"shade 1
param float amount = 0.35 : 0..1;
param int steps = 3 : 1..8;
param bool lit = true;
param vec4 band = @colour.accent;
param picture logo;
param float per = 0.5;
param int count = 2;
param bool on = false;
vec4 surface() {
	float k = amount * float(steps) * (lit ? 1.0 : 0.0) * per * float(count) * (on ? 1.0 : 0.0);
	return band * k + logo(uv) + logo_blurred(uv, 1.0);
}", "per", "count", "on");

		Assert.Contains("uniform float s_amount : hint_range(0.0, 1.0) = 0.35;\n", shader.Code);
		Assert.Contains("uniform int s_steps : hint_range(1, 8) = 3;\n", shader.Code);
		Assert.Contains("uniform bool s_lit = true;\n", shader.Code);
		Assert.Contains("uniform vec4 s_band;\n", shader.Code);
		Assert.Contains("uniform sampler2D s_logo : hint_default_transparent, filter_linear_mipmap, repeat_disable;\n", shader.Code);
		Assert.Contains("uniform vec4 openhoi_frame_logo = vec4(0.0, 0.0, 1.0, 1.0);\n", shader.Code);
		Assert.Contains("instance uniform vec4 openhoi_node1 = vec4(100.0, 100.0, 1.0, 0.5); // size, pixel, param per\n", shader.Code);
		Assert.Contains("instance uniform vec4 openhoi_node2 = vec4(2.0, 0.0, 0.0, 0.0); // param count, param on\n", shader.Code);
		Assert.Equal(
			"float s_k = s_amount * float(s_steps) * (s_lit ? 1.0 : 0.0) * openhoi_node1.w * float(int(openhoi_node2.x)) * ((openhoi_node2.y > 0.5) ? 1.0 : 0.0);",
			Body(shader)[1]);
		Assert.Equal("return s_band * s_k + openhoi_fn_read(s_logo, openhoi_frame_logo, openhoi_uv) + openhoi_fn_read_blurred(s_logo, openhoi_frame_logo, openhoi_uv, 1.0);",
			Body(shader)[2]);
		Assert.Equal(new[] { "amount", "steps", "lit", "band", "logo" }, shader.Uniforms.Select(u => u.Param.Name));
		Assert.Equal("openhoi_frame_logo", shader.Uniforms.Single(u => u.Param.Name == "logo").Frame);
	}

	[Fact]
	public void The_tail_lays_the_colour_by_the_files_blend()
	{
		string add = Write("shade 1\nblend add;\nvec4 surface() { return vec4(1.0); }").Code;
		Assert.Contains("render_mode blend_add;\n", add);
		Assert.Contains("\tCOLOR = vec4(openhoi_colour.rgb * openhoi_shown, openhoi_colour.a);\n", add);

		string multiply = Write("shade 1\nblend multiply;\nvec4 surface() { return vec4(1.0); }").Code;
		Assert.Contains("render_mode blend_mul;\n", multiply);
		Assert.Contains("\tCOLOR = vec4(mix(vec3(1.0), openhoi_colour.rgb, openhoi_colour.a * openhoi_shown), 1.0);\n", multiply);
	}

	[Fact]
	public void The_sentinel_is_always_written_and_a_file_with_an_error_never()
	{
		Assert.Contains("\nuniform float openhoi_ok = 1.0;\n", Write("shade 1\nvec4 surface() { return vec4(1.0); }").Code);
		Assert.Throws<InvalidOperationException>(() => CShadeGodotWriter.Write(Check("shade 1\nvec4 surface() { return 1.0; }")));
	}

	[Fact]
	public void A_float_is_written_with_a_point_and_an_exponent_only_at_the_extremes()
	{
		Assert.Equal(new[] { "0.0", "1.0", "-2.5", "0.001", "1000000.0", "1.0e-7", "1.0e+20" },
			new[] { 0.0, 1.0, -2.5, 0.001, 1e6, 1e-7, 1e20 }.Select(CShadeGodotWriter.Float));
	}
}
