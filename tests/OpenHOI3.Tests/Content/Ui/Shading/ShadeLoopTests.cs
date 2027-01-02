using OpenHOI3.Content.Ui.Shading;
using static OpenHOI3.Tests.Content.Ui.Shading.ShadeFixture;

namespace OpenHOI3.Tests.Content.Ui.Shading;

/// <summary>
/// The loop rule - GLSL ES 1.00's, one int index from a constant to a constant by a constant, never assigned in the
/// body - and the budgets of <c>surface()</c>: 256 turns in all, 64 reads of a picture or the screen
/// (<c>docs/mechanics/uilanguage.md</c>, section 15.4).
/// </summary>
public class ShadeLoopTests
{
	[Fact]
	public void A_loop_by_the_rule_is_counted()
	{
		CShadeChecked result = Check(@"shade 1
const int TAPS = 3;
vec4 surface() {
	float k = 0.0;
	for (int i = 0; i < TAPS * 2; i++) { k += 1.0; }
	for (int j = 10; 0 < j; j -= 3) { k += 1.0; }
	for (int m = 0; m != 8; m += 2) { if (m == 4) { continue; } k += 1.0; }
	return vec4(k);
}");

		Assert.Empty(Reports(result));
		Assert.Equal(new[] { 6, 4, 4 }, result.LoopTurns.Values);
		Assert.Equal(14, result.Cost.Turns);
	}

	[Fact]
	public void The_index_is_one_int_from_a_constant()
	{
		Assert.Equal(
			new[]
			{
				"4:7: the loop rule: a for begins by declaring one int index with a constant value, for (int i = 0; ...)",
				"5:7: the loop rule: a for begins by declaring one int index with a constant value, for (int i = 0; ...)",
				"6:2: the loop rule: a for begins by declaring one int index with a constant value, for (int i = 0; ...)",
			},
			Reports(Check(@"shade 1
vec4 surface() {
	int n = 3;
	for (float f = 0.0; f < 1.0; f += 0.5) { }
	for (int i = n; i < 4; i++) { }
	for (; n < 4; n++) { }
	return vec4(1.0);
}")));
	}

	[Fact]
	public void The_condition_compares_the_index_with_a_constant_and_the_step_is_a_constant()
	{
		Assert.Equal(
			new[]
			{
				"4:18: the loop rule: the condition compares the index with a constant, i < 4",
				"5:25: the loop rule: the step is j++, j--, j += a constant or j -= a constant",
				"6:25: the loop rule: the step is k++, k--, k += a constant or k -= a constant",
			},
			Reports(Check(@"shade 1
vec4 surface() {
	int n = 3;
	for (int i = 0; i < n; i++) { }
	for (int j = 0; j < 4; j *= 2) { }
	for (int k = 0; k < 4; k += 0) { }
	return vec4(1.0);
}")));
	}

	[Fact]
	public void The_index_is_never_assigned_in_the_body()
	{
		Assert.Equal("3:32: the loop's index 'i' is assigned in its body: the loop rule forbids it",
			Only(Surface("\tfor (int i = 0; i < 4; i++) { i += 1; }\n\treturn vec4(1.0);")));
	}

	[Fact]
	public void A_loop_that_never_ends_or_turns_past_the_budget_is_reported()
	{
		Assert.Equal(
			new[]
			{
				"3:2: this loop turns more than 256 times, or never ends",
				"4:2: this loop turns more than 256 times, or never ends",
			},
			Reports(Surface("\tfor (int i = 0; i < 300; i++) { }\n\tfor (int j = 0; j != 5; j += 2) { }\n\treturn vec4(1.0);")));
	}

	[Fact]
	public void Nested_loops_multiply_and_loops_one_after_another_add()
	{
		Assert.Equal(256, Surface("\tfor (int i = 0; i < 16; i++) { for (int j = 0; j < 16; j++) { } }\n\treturn vec4(1.0);").Cost.Turns);
		Assert.Equal(80, Surface("\tfor (int i = 0; i < 10; i++) { for (int j = 0; j < 5; j++) { } for (int k = 0; k < 3; k++) { } }\n\treturn vec4(1.0);").Cost.Turns);
		Assert.Equal(
			"2:6: the loops of surface() turn 272 times in all, through nested loops and the functions it calls; at most 256",
			Only(Surface("\tfor (int i = 0; i < 17; i++) { for (int j = 0; j < 16; j++) { } }\n\treturn vec4(1.0);")));
	}

	[Fact]
	public void A_function_called_in_a_loop_brings_its_loops_and_reads_with_it()
	{
		CShadeChecked result = Check(@"shade 1
vec4 around(vec2 p) {
	vec4 sum = vec4(0.0);
	for (int x = -1; x <= 1; x++) { for (int y = -1; y <= 1; y++) { sum += picture(p + vec2(float(x), float(y)) * picture_pixel); } }
	return sum / 9.0;
}
vec4 surface() {
	vec4 c = vec4(0.0);
	for (int i = 0; i < 7; i++) { c += around(uv); }
	return c;
}");

		Assert.Empty(Reports(result));
		Assert.Equal(new CShadeCost(63, 63), result.Cost);
	}

	[Fact]
	public void Reads_past_the_budget_along_one_path_are_reported_and_a_branch_counts_its_dearer_side()
	{
		CShadeChecked within = Surface("\tvec4 c = vec4(0.0);\n\tif (hover > 0.5) { for (int i = 0; i < 60; i++) { c += picture(uv); } } else { for (int i = 0; i < 40; i++) { c += picture(uv); } }\n\treturn c;");
		Assert.Empty(Reports(within));
		Assert.Equal(60, within.Cost.Reads);

		Assert.Equal(
			"2:6: surface() reads a picture or the screen 72 times along one path, through its loops and the functions it calls; at most 64",
			Only(Surface("\tvec4 c = vec4(0.0);\n\tfor (int i = 0; i < 9; i++) { for (int j = 0; j < 8; j++) { c += picture_blurred(uv, 1.0); } }\n\treturn c;")));
	}
}
