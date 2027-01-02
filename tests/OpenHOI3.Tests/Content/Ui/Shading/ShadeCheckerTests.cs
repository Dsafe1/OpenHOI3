using System.Linq;
using OpenHOI3.Content.Ui.Shading;
using static OpenHOI3.Tests.Content.Ui.Shading.ShadeFixture;

namespace OpenHOI3.Tests.Content.Ui.Shading;

/// <summary>
/// The checker's every report by its text, with its line and column, against <c>docs/mechanics/uilanguage.md</c>,
/// section 15.4: names, types, built-ins, the screen, params and the entry point. The loop rule and the budgets are
/// <see cref="ShadeLoopTests"/>'.
/// </summary>
public class ShadeCheckerTests
{
	[Fact]
	public void A_clean_file_has_no_report_and_names_the_capabilities_it_leans_on()
	{
		CShadeChecked result = Surface("\tfloat n = noise(at / 40.0) * hover;\n\treturn vec4(base.rgb * n, base.a);");

		Assert.Empty(Reports(result));
		Assert.True(result.Ok);
		Assert.Equal(new[] { "shade", "shade_noise", "shade_states" }, result.Capabilities);
		Assert.Equal(new[] { "at", "base", "hover", "noise" }, result.UsedBuiltIns.OrderBy(n => n));
	}

	[Fact]
	public void A_name_used_before_it_is_declared_or_never_declared_is_reported()
	{
		Assert.Equal(
			new[]
			{
				"3:12: 'later' is declared at line 8, after it is used: declare it first",
				"4:12: 'nowhere' is not declared",
				"5:12: 'g' is declared at line 9, after it is called: declare it first",
			},
			Reports(Check("shade 1\nvec4 surface() {\n\tfloat a = later;\n\tfloat b = nowhere;\n\tfloat c = g();\n\treturn vec4(a + b + c);\n}\nconst float later = 1.0;\nfloat g() { return 1.0; }")));
		Assert.Equal("3:14: 'round' is one of GLSL's functions the language does not have",
			Only(Surface("\treturn vec4(round(1.5));")));
	}

	[Fact]
	public void A_built_ins_name_or_a_word_glsl_reserves_may_not_be_declared()
	{
		Assert.Equal(
			new[]
			{
				"3:7: 'at' is a built-in input and may not be declared again (legal GLSL, refused here)",
				"4:8: 'step' is a built-in function and may not be declared again (legal GLSL, refused here)",
				"5:8: 'input' is a word GLSL reserves",
				"6:8: 'trunc' is one of GLSL's built-in functions, which may not be declared again",
				"7:8: 'gl_x': names beginning gl_ or holding two underscores are GLSL's",
				"8:7: 'picture' is a built-in function and may not be declared again (legal GLSL, refused here)",
			},
			Reports(Surface("\tvec2 at = uv;\n\tfloat step = 1.0;\n\tfloat input = 1.0;\n\tfloat trunc = 1.0;\n\tfloat gl_x = 1.0;\n\tbool picture = true;\n\treturn vec4(1.0);")));
		Assert.Equal("2:7: 'hash' is a built-in function and may not be declared again (legal GLSL, refused here)",
			Only(Check("shade 1\nfloat hash(float n) { return n; }\nvec4 surface() { return vec4(1.0); }")));
	}

	[Fact]
	public void A_name_is_declared_once_in_all_the_scopes_it_can_be_seen_from()
	{
		Assert.Equal(
			new[]
			{
				"5:9: 'a' is already declared at line 3",
				"7:8: 'amount' is already declared at line 2",
				"10:7: a function 'f' is declared at line 9: the language has no overloading",
			},
			Reports(Check(@"shade 1
param float amount = 1.0;
vec4 surface() { float a = amount;
	if (a > 0.0) {
		float a = 2.0;
	}
	float amount = 1.0;
	return vec4(a); }
float f(float x) { return x; }
float f(vec2 x) { return x.x; }")));
	}

	[Fact]
	public void No_conversion_is_made_unless_written()
	{
		Assert.Equal(
			new[]
			{
				"3:12: 'a' is float and is given int",
				"4:16: '+' between int and float: there is no conversion unless written - float(n), or 1.0 for 1",
				"5:11: 'c' is vec4 and is given vec3",
				"6:11: vec3 takes 3 components, or one number for all, and is given 4: pick them with a swizzle, .xyz",
				"7:14: '*' does not take vec2 and vec3",
			},
			Reports(Surface("\tfloat a = 1;\n\tfloat b = 1.0 + 2;\n\tvec4 c = vec3(1.0);\n\tvec3 d = vec3(vec4(1.0));\n\tvec2 e = uv * vec3(1.0);\n\treturn vec4(1.0);")));
	}

	[Fact]
	public void A_matrix_is_made_as_godot_and_glsl_both_read_it()
	{
		Assert.Empty(Reports(Surface("\tmat2 a = mat2(1.0);\n\tmat2 b = mat2(uv, uv);\n\tmat3 c = mat3(1.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 1.0);\n\treturn vec4(a * b * uv, (c * vec3(1.0)).xy);")));
		Assert.Equal(
			new[]
			{
				"3:11: mat2 is made from one number for its diagonal, its 2 columns (vec2), or its 4 numbers",
				"4:11: mat2 is made from one number for its diagonal, its 2 columns (vec2), or its 4 numbers",
			},
			Reports(Surface("\tmat2 a = mat2(uv, 1.0, 0.0);\n\tmat2 b = mat2(a);\n\treturn vec4(1.0);")));
	}

	[Fact]
	public void A_swizzle_picks_one_set_of_letters_within_the_vector()
	{
		Assert.Equal(
			new[]
			{
				"3:13: '.xg' is not a swizzle: one to four of xyzw, of rgba or of stpq, not mixed",
				"4:14: '.z' reaches past a vec2's 2 components",
				"5:17: '.x': a swizzle picks a vector's components, and this is float",
				"7:3: '.xx' names a component twice, and cannot be assigned",
			},
			Reports(Surface("\tvec2 a = uv.xg;\n\tfloat b = uv.z;\n\tfloat c = pixel.x;\n\tvec2 d = uv;\n\td.xx = vec2(1.0);\n\treturn vec4(1.0);")));
	}

	[Fact]
	public void Only_a_local_or_a_parameter_is_assigned_and_only_as_a_statement()
	{
		Assert.Equal(
			new[]
			{
				"5:2: 'amount' is a param, which the material sets: copy it into a local to change it",
				"6:2: 'TOP' is a const",
				"7:2: 'uv' is a built-in input, and cannot be assigned",
				"8:9: an assignment stands as a statement of its own, not within an expression",
				"9:7: '++' stands as a statement of its own, not within an expression",
			},
			Reports(Check(@"shade 1
param float amount = 1.0;
const float TOP = 1.0;
vec4 surface() { float a = 0.0; float b = 0.0;
	amount = 2.0;
	TOP = 2.0;
	uv = vec2(0.5);
	a = (b = 1.0);
	b = a++;
	return vec4(a + b + amount + TOP); }")));
	}

	[Fact]
	public void Indexing_bitwise_operators_and_the_remainder_are_not_in_the_language()
	{
		Assert.Equal(
			new[]
			{
				"3:14: indexing is not in the language: a vector's component is a swizzle, v.x",
				"4:12: '&': the bitwise operators are not in the language",
				"5:12: '%' is not in the language: mod(x, y) on floats",
				"6:10: the bitwise operators are not in the language",
			},
			Reports(Surface("\tfloat a = uv[0];\n\tint b = 1 & 2;\n\tint c = 5 % 2;\n\tint d = ~1;\n\treturn vec4(1.0);")));
	}

	[Fact]
	public void A_function_does_not_call_itself_returns_a_value_on_every_path_and_returns_something()
	{
		Assert.Equal(
			new[]
			{
				"2:31: 'f' calls itself: recursion is not in the language",
				"6:1: not every path of 'g' returns a value",
				"7:6: 'h' returns nothing: with no out parameters, a function that returns nothing does nothing",
			},
			Reports(Check(@"shade 1
float f(float x) { return x * f(x - 1.0); }
float g(float x) {
	if (x > 0.0) { return 1.0; }
	else if (x < 0.0) { return -1.0; }
}
void h() { }
vec4 surface() { return vec4(1.0); }")));
	}

	[Fact]
	public void A_call_to_a_function_of_the_files_own_takes_its_parameters_types()
	{
		Assert.Equal(
			new[] { "3:32: 'x' of 'f' is float, and is given vec2", "3:38: 'f' takes 1 and is given 2" },
			Reports(Check("shade 1\nfloat f(float x) { return x; }\nvec4 surface() { return vec4(f(uv) + f(1.0, 2.0)); }")));
	}

	[Fact]
	public void The_entry_point_is_vec4_surface_taking_nothing()
	{
		Assert.Equal("2:7: the file has no entry point: vec4 surface() { ... }",
			Only(Check("shade 1\nfloat f() { return 1.0; }")));
		Assert.Equal("2:6: the entry point is 'vec4 surface()': it returns a vec4 and takes nothing",
			Only(Check("shade 1\nvec4 surface(vec2 p) { return vec4(p, 0.0, 1.0); }")));
		Assert.Empty(Reports(Check("shade 1\ncolor surface() { return vec4(1.0); }")));
	}

	[Fact]
	public void The_screen_is_read_only_where_the_head_says_so()
	{
		Assert.Equal(
			new[]
			{
				"3:11: 'screen_uv' reads the screen: only a file whose head says 'reads screen;' may use it",
				"4:9: 'screen' reads the screen: only a file whose head says 'reads screen;' may use it",
			},
			Reports(Surface("\tvec2 p = screen_uv;\n\treturn screen(uv);")));
		CShadeChecked reads = Check("shade 1\nreads screen;\nvec4 surface() { return screen_blurred(screen_uv, 4.0); }");
		Assert.Empty(Reports(reads));
		Assert.Contains("shade_screen", reads.Capabilities);
	}

	[Fact]
	public void Content_is_reserved_for_kind_group()
	{
		Assert.Equal("3:9: 'content' is reserved and not yet available: it belongs to kind group, which is not built",
			Only(Surface("\treturn content(uv);")));
	}

	[Fact]
	public void A_built_in_called_with_arguments_none_of_its_forms_takes_is_reported_with_its_forms()
	{
		Assert.Equal(
			"3:14: no form of 'mix' takes (vec3, vec3, int): its forms are genType mix(genType, genType, genType), genType mix(genType, genType, float)",
			Only(Surface("\treturn vec4(mix(vec3(0.0), vec3(1.0), 1), 1.0);")));
		Assert.Equal("3:12: no form of 'hash' takes (vec3): its forms are float hash(vec2), float hash(float)",
			Only(Surface("\tfloat h = hash(vec3(1.0));\n\treturn vec4(h);")));
		Assert.Empty(Reports(Surface("\tfloat a = atan(uv.y, uv.x) + atan(1.0) + exp2(1.0) + log2(2.0) + inversesqrt(4.0) + hash(1.0);\n\treturn vec4(a);")));
	}

	[Fact]
	public void A_picture_param_is_read_by_calling_it_and_blurred_by_its_second_name()
	{
		Assert.Empty(Reports(Check("shade 1\nparam picture logo;\nvec4 surface() { return logo(uv) + logo_blurred(uv, 2.0); }")));
		Assert.Equal("3:25: 'logo' is a picture: it is read by calling it, logo(uv)",
			Only(Check("shade 1\nparam picture logo;\nvec4 surface() { return logo; }")));
		Assert.Equal("3:25: 'logo' is read at a place: logo(vec2)",
			Only(Check("shade 1\nparam picture logo;\nvec4 surface() { return logo(1.0); }")));
		Assert.Equal("3:7: 'logo_blurred' is already declared at line 2",
			Only(Check("shade 1\nparam picture logo;\nfloat logo_blurred() { return 1.0; }\nvec4 surface() { return logo(uv); }")));
	}

	[Fact]
	public void A_param_never_used_is_a_warning_and_the_file_is_still_written()
	{
		CShadeChecked result = Check("shade 1\nparam float unused = 1.0;\nvec4 surface() { return vec4(1.0); }");

		Assert.Equal("2:13: warning: the param 'unused' is never used", Only(result));
		Assert.True(result.Ok);
	}

	[Fact]
	public void A_params_default_has_the_params_type_and_lies_in_its_range()
	{
		Assert.Equal(
			new[]
			{
				"2:17: 'a' is float and its default is int",
				"3:17: the default of 'b' lies outside its range",
				"4:13: 'c' is float: a colour is the default of a color or a vec4",
				"5:17: a param's default is a number, a constructor of numbers (vec2(2.0, 5.0)), a colour (#RRGGBBAA) or a token (@group.name)",
			},
			Reports(Check("shade 1\nparam float a = 1;\nparam float b = 2.0 : 0..1;\nparam float c = #FFFFFF;\nparam float d = sin(1.0);\nvec4 surface() { return vec4(a + b + c + d); }")));
	}

	[Fact]
	public void A_params_default_is_kept_as_numbers_a_colour_as_written()
	{
		CShadeChecked result = Check("shade 1\nparam color c = #FF000080;\nparam vec2 v = vec2(-1.0, 2.5);\nparam vec3 s = vec3(0.5);\nvec4 surface() { return c + vec4(v, s.xy); }");

		Assert.Empty(Reports(result));
		Assert.Equal(new[] { new[] { 1.0, 0.0, 0.0, 128 / 255.0 }, new[] { -1.0, 2.5 }, new[] { 0.5, 0.5, 0.5 } },
			result.File.Items.OfType<CShadeParam>().Select(p => result.Defaults[p].ToArray()));
	}

	[Fact]
	public void A_condition_is_a_bool_and_break_is_in_a_loop()
	{
		Assert.Equal(
			new[] { "3:6: the condition of an if is float, not bool: compare it, x > 0.0", "4:2: 'break' outside a loop" },
			Reports(Surface("\tif (pixel) { }\n\tbreak;\n\treturn vec4(1.0);")));
	}

	[Fact]
	public void A_const_is_given_what_is_constant()
	{
		Assert.Equal(
			"2:16: the const 'A' is given what is not constant: numbers, consts, operators and GLSL's functions only",
			Only(Check("shade 1\nconst vec2 A = uv;\nconst float B = sqrt(2.0) * 0.5;\nvec4 surface() { return vec4(A, B, 1.0); }")));
	}

	[Fact]
	public void A_statement_that_does_nothing_is_a_warning()
	{
		Assert.Equal("3:2: warning: this statement does nothing: what it works out is not kept", Only(Surface("\tuv * 2.0;\n\treturn vec4(1.0);")));
	}
}
