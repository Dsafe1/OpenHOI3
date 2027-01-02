using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Shading;

namespace OpenHOI3.Tests.Content.Ui.Shading;

/// <summary>Cutting a <c>.shade</c> file into tokens, against <c>docs/mechanics/uilanguage.md</c>, section 15.4.</summary>
public class ShadeLexerTests
{
	private static (List<CShadeToken> Tokens, List<string> Problems) Lex(string text)
	{
		var problems = new List<CShadeProblem>();
		List<CShadeToken> tokens = CShadeLexer.Tokenise(text, "a.shade", problems);
		return (tokens, problems.Select(p => $"{p.Line}:{p.Column}: {p.Message}").ToList());
	}

	[Fact]
	public void Every_token_has_its_line_and_column_and_a_range_is_not_read_as_a_number()
	{
		(List<CShadeToken> tokens, List<string> problems) = Lex("shade 1\nparam float amount = 0.35 : 0..1;");

		Assert.Empty(problems);
		Assert.Equal(
			new[] { "shade", "1", "param", "float", "amount", "=", "0.35", ":", "0", "..", "1", ";", "" },
			tokens.Select(t => t.Text));
		CShadeToken range = tokens[9];
		Assert.Equal((EShadeTokenKind.Symbol, 2, 30), (range.Kind, range.Line, range.Column));
		Assert.Equal(EShadeTokenKind.Float, tokens[6].Kind);
		Assert.Equal(EShadeTokenKind.Integer, tokens[8].Kind);
	}

	[Fact]
	public void Numbers_are_glsls_and_a_float_suffix_is_left_off()
	{
		(List<CShadeToken> tokens, List<string> problems) = Lex("1 1.0 .5 1e3 2.5f 3.");

		Assert.Empty(problems);
		Assert.Equal(
			new[] { (EShadeTokenKind.Integer, "1"), (EShadeTokenKind.Float, "1.0"), (EShadeTokenKind.Float, ".5"),
				(EShadeTokenKind.Float, "1e3"), (EShadeTokenKind.Float, "2.5"), (EShadeTokenKind.Float, "3.") },
			tokens.Take(6).Select(t => (t.Kind, t.Text)));
	}

	[Fact]
	public void Hexadecimal_octal_and_unsigned_numbers_are_reported()
	{
		Assert.Equal(
			new[]
			{
				"1:1: '0x10': a number in hexadecimal is not in the language; write it in decimal",
				"1:6: '010': a whole number begun with 0 is octal in GLSL; write it without the 0",
				"1:10: '3u': unsigned numbers are not in the language; whole numbers are int",
			},
			Lex("0x10 010 3u").Problems);
	}

	[Fact]
	public void A_colour_and_a_token_are_read_for_a_params_default()
	{
		(List<CShadeToken> tokens, List<string> problems) = Lex("#B81712FF #b81712 @colour.accent");

		Assert.Empty(problems);
		Assert.Equal(
			new[] { (EShadeTokenKind.Colour, "B81712FF"), (EShadeTokenKind.Colour, "b81712"), (EShadeTokenKind.Token, "colour.accent") },
			tokens.Take(3).Select(t => (t.Kind, t.Text)));
	}

	[Fact]
	public void A_preprocessors_line_and_a_short_colour_are_reported()
	{
		Assert.Equal(
			new[]
			{
				"1:1: '#define': there is no preprocessor - a file is read as it stands, and what is shared is a built-in",
				"2:3: '#B817': a colour is # and six or eight hexadecimal digits, #RRGGBB or #RRGGBBAA",
				"3:1: '#include': there is no preprocessor - a file is read as it stands, and what is shared is a built-in",
			},
			Lex("#define WIDE 3.0\n  #B817\n#include \"x.shade\"").Problems);
	}

	[Fact]
	public void Comments_are_passed_over_and_keep_the_lines_counted()
	{
		(List<CShadeToken> tokens, List<string> problems) = Lex("a // one\n/* two\nthree */ b\n  c");

		Assert.Empty(problems);
		Assert.Equal(new[] { ("a", 1, 1), ("b", 3, 10), ("c", 4, 3) }, tokens.Take(3).Select(t => (t.Text, t.Line, t.Column)));
	}

	[Fact]
	public void An_unclosed_comment_and_a_character_the_language_lacks_are_reported()
	{
		Assert.Equal(new[] { "1:3: '$' is not a character of the language", "2:1: a comment begun with /* is never closed with */" },
			Lex("a $\n/* never").Problems);
	}

	[Fact]
	public void Two_character_operators_are_kept_whole()
	{
		Assert.Equal(new[] { "+=", "==", "&&", "^^", "++", "<<=", "<", "" },
			Lex("+= == && ^^ ++ <<= <").Tokens.Select(t => t.Text));
	}
}
