using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Shading;

namespace OpenHOI3.Tests.Content.Ui.Shading;

/// <summary>Reading a <c>.shade</c> file's head, params and code, against <c>docs/mechanics/uilanguage.md</c>, section 15.4.</summary>
public class ShadeParserTests
{
	private static CShadeFile Parse(string text) => CShadeParser.Parse(text, "a.shade");

	private static List<string> Problems(string text) =>
		Parse(text).Problems.Select(p => $"{p.Line}:{p.Column}: {p.Message}").ToList();

	[Fact]
	public void The_head_and_the_params_are_read()
	{
		CShadeFile file = Parse(@"shade 1
reads screen;
blend add;
param color accent = #B81712FF;
param float amount = 0.35 : 0..1;
param int steps = 3 : -2..8;
param vec2 lip = vec2(2.0, 5.0);
param vec4 band = @colour.accent;
param picture logo;
const float FOOT = 0.25, TOP = 1.0;
vec4 surface() { return vec4(0.0); }");

		Assert.Empty(file.Problems);
		Assert.Equal((1, EShadeBlend.Add, true), (file.Version, file.Blend, file.ReadsScreen));
		var parameters = file.Items.OfType<CShadeParam>().ToList();
		Assert.Equal(new[] { "accent", "amount", "steps", "lip", "band", "logo" }, parameters.Select(p => p.Name));
		Assert.Equal("B81712FF", parameters[0].Colour);
		Assert.Equal((0.0, 1.0), (parameters[1].Low, parameters[1].High));
		Assert.Equal((-2.0, 8.0), (parameters[2].Low, parameters[2].High));
		Assert.IsType<CShadeCall>(parameters[3].Default);
		Assert.Equal("colour.accent", parameters[4].Token);
		Assert.Equal((EShadeType.Picture, null), (parameters[5].Type, parameters[5].Default));
		Assert.Equal(new[] { "FOOT", "TOP" }, file.Items.OfType<CShadeConstants>().Single().Declaration.Declarators.Select(d => d.Name));
		Assert.Equal("surface", file.Items.OfType<CShadeFunction>().Single().Name);
	}

	[Fact]
	public void A_file_without_blend_mixes_and_reads_no_screen()
	{
		CShadeFile file = Parse("shade 1\nvec4 surface() { return vec4(1.0); }");

		Assert.Equal((EShadeBlend.Mix, false), (file.Blend, file.ReadsScreen));
	}

	[Fact]
	public void The_version_line_comes_first_and_a_later_version_is_refused()
	{
		Assert.Equal(new[] { "1:1: a .shade file begins with its version, 'shade 1'" }, Problems("vec4 surface() { return vec4(1.0); }"));
		Assert.Equal(new[] { "1:7: this file is shade 2; this engine reads shade 1, and the material falls back" },
			Problems("shade 2\nwhatever comes after it is not read"));
		Assert.Equal(new[] { "2:1: 'shade <version>' is the file's first line, and only there" },
			Problems("shade 1\nshade 1\nvec4 surface() { return vec4(1.0); }"));
	}

	[Fact]
	public void Kind_group_is_reserved_and_not_yet_available()
	{
		Assert.Equal(
			new[] { "2:6: kind group is reserved and not yet available: until it is built, group effects are the engine's (tilt, lean, sway, fade)" },
			Problems("shade 1\nkind group;\nvec4 surface() { return vec4(1.0); }"));
		Assert.Empty(Problems("shade 1\nkind surface;\nvec4 surface() { return vec4(1.0); }"));
		Assert.Equal(new[] { "2:6: 'effect' is not a kind of file: a file with no kind line is a surface" },
			Problems("shade 1\nkind effect;\nvec4 surface() { return vec4(1.0); }"));
	}

	[Fact]
	public void The_heads_lines_are_said_once_before_the_rest()
	{
		Assert.Equal(
			new[]
			{
				"3:1: a file has one blend line",
				"4:7: 'screen' expected, ';' found",
				"5:1: a file has one blend line",
				"5:7: 'overlay' is not a blend: mix, add or multiply",
				"7:1: 'reads' belongs to the head, before the first param, const or function",
				"7:7: 'reads paper': a file reads only the screen, 'reads screen;'",
			},
			Problems("shade 1\nblend add;\nblend mix;\nreads ;\nblend overlay;\nparam float a = 1.0;\nreads paper;\nvec4 surface() { return vec4(a); }"));
	}

	[Fact]
	public void What_glsl_has_and_the_language_does_not_is_reported_where_it_stands()
	{
		Assert.Equal(
			new[]
			{
				"2:1: a uniform is not written: what a material sets is a param",
				"3:1: a struct is not in the language",
				"4:8: an out parameter is not in the language: a function gives what it returns",
				"5:1: 'f': a value at the file's level is a param or a const; a variable lives in a function",
				"6:1: 'g' is declared without a body: a function is written once, with its body, before it is called",
				"8:2: a while loop is not in the language: a loop is a for by the loop rule, which a compiler can always unroll",
				"9:2: discard is not in the language: transparency is an alpha of nought",
				"10:2: switch is not in the language: write if and else",
				"11:9: an array is not in the language",
				"12:2: precision is the engine's, not a file's",
				"13:7: the comma operator is not in the language: write two statements",
				"14:2: a do loop is not in the language: a loop is a for by the loop rule, which a compiler can always unroll",
			},
			Problems(@"shade 1
uniform float u;
struct S { float a; };
void h(out float x) { }
float f = 1.0;
float g(float x);
vec4 surface() {
	while (true) { }
	discard;
	switch (1) { }
	float a[3];
	highp float b;
	a = 1, b = 2;
	do { } while (true);
	return vec4(1.0);
}"));
	}

	[Fact]
	public void A_params_default_and_range_are_checked_as_read()
	{
		Assert.Equal(
			new[]
			{
				"2:14: the param 'a' needs a default, '= ...', ';' found",
				"3:17: a picture param has no default: the material names its sprite",
				"4:26: a range is a number's: 'v' is vec2",
				"5:21: the range of 'r' runs from 1 down to 0",
			},
			Problems("shade 1\nparam float a;\nparam picture p = 1.0;\nparam vec2 v = vec2(1.0) : 0..1;\nparam float r = 0.5 : 1..0;\nvec4 surface() { return vec4(1.0); }"));
	}

	[Fact]
	public void After_an_error_reading_goes_on_from_the_next_statement()
	{
		CShadeFile file = Parse("shade 1\nvec4 surface() {\n\tfloat a = ;\n\tfloat b = 1.0 +;\n\tfloat c = 2.0;\n\treturn vec4(c);\n}");

		Assert.Equal(new[] { "3:12: an expression expected, ';' found", "4:17: an expression expected, ';' found" },
			file.Problems.Select(p => $"{p.Line}:{p.Column}: {p.Message}"));
		CShadeFunction surface = file.Items.OfType<CShadeFunction>().Single();
		Assert.Equal(2, surface.Body.Statements.Count);
	}

	[Fact]
	public void A_colour_or_a_token_in_code_is_reported()
	{
		Assert.Equal(
			new[]
			{
				"3:11: '#FF0000FF': a colour is written only as a param's default; in code, vec4(...)",
				"4:11: '@colour.red': a token is written only as a param's default",
			},
			Problems("shade 1\nvec4 surface() {\n\tvec4 a = #FF0000FF;\n\tvec4 b = @colour.red;\n\treturn a;\n}"));
	}

	[Fact]
	public void Expressions_keep_glsls_precedence()
	{
		CShadeFile file = Parse("shade 1\nfloat f(float a, float b, float c) { return a + b * c > a - -b && !(a == c) ? a : b; }");

		var ret = (CShadeReturn)file.Items.OfType<CShadeFunction>().Single().Body.Statements[0];
		var conditional = Assert.IsType<CShadeConditional>(ret.Value);
		var and = Assert.IsType<CShadeBinary>(conditional.Condition);
		Assert.Equal("&&", and.Operator);
		var greater = Assert.IsType<CShadeBinary>(and.Left);
		Assert.Equal(">", greater.Operator);
		Assert.Equal("+", Assert.IsType<CShadeBinary>(greater.Left).Operator);
		Assert.Equal("*", Assert.IsType<CShadeBinary>(Assert.IsType<CShadeBinary>(greater.Left).Right).Operator);
		Assert.Equal("!", Assert.IsType<CShadeUnary>(and.Right).Operator);
	}

	private const int Far = 20_000;

	private static string Times(string text, int count) => string.Concat(Enumerable.Repeat(text, count));

	/// <summary>
	/// What nothing can catch is a stack run out: every way a file can go deep, far past the limit, on a thread with a
	/// small stack, is one report and the process goes on.
	/// </summary>
	[Theory]
	[InlineData("float a = {0};", "(", "1.0", ")")]
	[InlineData("float a = {0};", "-", "1.0", "")]
	[InlineData("float a = {0};", "sin(", "1.0", ")")]
	[InlineData("float a = {0};", "true ? 1.0 : ", "1.0", "")]
	[InlineData("float a = 0.0; {0};", "a = ", "1.0", "")]
	[InlineData("{0}", "{{", "", "}}")]
	[InlineData("{0};", "if (true) ", "", "")]
	[InlineData("{0};", "do ", "", "")]
	public void What_is_nested_too_deep_is_reported_and_ends_nothing(string line, string open, string inner, string close)
	{
		open = open.Replace("{{", "{");
		close = close.Replace("}}", "}");
		string text = "shade 1\nvec4 surface() {\n" + line.Replace("{0}", Times(open, Far) + inner + Times(close, Far)) + "\nreturn vec4(0.0);\n}";

		List<string> problems = Small.Stack(() => Problems(text));

		Assert.Single(problems, problem => problem.EndsWith("nested more than 200 deep"));
	}

	[Fact]
	public void An_endless_row_of_operators_or_components_is_reported_and_ends_nothing()
	{
		foreach (string more in new[] { " + 1.0", " * 2.0", ".x", "[0]" })
		{
			string text = "shade 1\nvec4 surface() {\nfloat a = 1.0;\na = a" + Times(more, Far) + ";\nreturn vec4(a);\n}";

			Assert.Contains("more than 300 operators in one statement", Assert.Single(Small.Stack(() => Problems(text))));
		}
	}

	/// <summary>What the limits let through is read, checked and written, on a small stack too.</summary>
	[Fact]
	public void What_is_as_deep_as_may_be_is_read_checked_and_written()
	{
		string row = "a" + Times(" + a", CShadeParser.MostJoined);
		string deep = Times("sin(", CShadeParser.MostNested - 10) + row + Times(")", CShadeParser.MostNested - 10);
		string text = "shade 1\nvec4 surface() {\nfloat a = 1.0;\na = " + deep + ";\nreturn vec4(a);\n}";

		string code = Small.Stack(() => ShadeFixture.Write(text).Code);

		Assert.Contains("sin(sin(", code);
	}
}
