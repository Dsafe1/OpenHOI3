using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// Cuts a <c>.shade</c> file into tokens, each with its line and column: names, whole numbers and numbers with a point,
/// a colour (<c>#B81712FF</c>) and a theme's token (<c>@colour.accent</c>) for a parameter's default, and symbols, the
/// two-character operators kept whole. Comments are GLSL's, <c>//</c> and <c>/* */</c>. What GLSL ES 3.00 reads one way
/// and a reader might take another - a number in hexadecimal or octal, one marked unsigned - and a preprocessor's line
/// are reported where they stand, as is a character the language does not have; the rest is read on
/// (<c>docs/mechanics/uilanguage.md</c>, section 15.4).
/// </summary>
public static class CShadeLexer
{
	private static readonly string[] TwoCharacter =
	{
		"==", "!=", "<=", ">=", "&&", "||", "^^", "++", "--", "+=", "-=", "*=", "/=", "%=", "&=", "|=", "^=", "<<", ">>", "..",
	};

	private const string Singles = "+-*/%<>=!&|^~?:;,.(){}[]";

	private static readonly HashSet<string> Directives = new(StringComparer.Ordinal)
	{
		"define", "undef", "include", "if", "ifdef", "ifndef", "else", "elif", "endif", "error", "pragma", "extension",
		"version", "line",
	};

	public static List<CShadeToken> Tokenise(string text, string file, List<CShadeProblem> problems)
	{
		var tokens = new List<CShadeToken>();
		int line = 1;
		int lineStart = 0;
		int i = 0;
		while (i < text.Length)
		{
			char c = text[i];
			int column = i - lineStart + 1;
			if (c == '\n')
			{
				line++;
				i++;
				lineStart = i;
				continue;
			}
			if (char.IsWhiteSpace(c))
			{
				i++;
				continue;
			}
			if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
			{
				while (i < text.Length && text[i] != '\n')
				{
					i++;
				}
				continue;
			}
			if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
			{
				int startLine = line;
				i += 2;
				while (i < text.Length && !(text[i] == '*' && i + 1 < text.Length && text[i + 1] == '/'))
				{
					if (text[i] == '\n')
					{
						line++;
						lineStart = i + 1;
					}
					i++;
				}
				if (i >= text.Length)
				{
					problems.Add(new CShadeProblem(file, startLine, column, "a comment begun with /* is never closed with */"));
					break;
				}
				i += 2;
				continue;
			}
			int start = i;
			if (char.IsAsciiLetter(c) || c == '_')
			{
				while (i < text.Length && (char.IsAsciiLetterOrDigit(text[i]) || text[i] == '_'))
				{
					i++;
				}
				tokens.Add(new CShadeToken(EShadeTokenKind.Identifier, text[start..i], line, column));
				continue;
			}
			if (char.IsAsciiDigit(c) || c == '.' && i + 1 < text.Length && char.IsAsciiDigit(text[i + 1]))
			{
				tokens.Add(Number(text, ref i, line, column, file, problems));
				continue;
			}
			if (c == '#')
			{
				i++;
				while (i < text.Length && (char.IsAsciiLetterOrDigit(text[i]) || text[i] == '_'))
				{
					i++;
				}
				string word = text[(start + 1)..i];
				if (Directives.Contains(word) || word.Length == 0 && i < text.Length && text[i] == ' ')
				{
					problems.Add(new CShadeProblem(file, line, column,
						$"'#{word}': there is no preprocessor - a file is read as it stands, and what is shared is a built-in"));
					while (i < text.Length && text[i] != '\n')
					{
						i++;
					}
					continue;
				}
				if (word.Length is 6 or 8 && IsHex(word))
				{
					tokens.Add(new CShadeToken(EShadeTokenKind.Colour, word, line, column));
				}
				else
				{
					problems.Add(new CShadeProblem(file, line, column,
						$"'#{word}': a colour is # and six or eight hexadecimal digits, #RRGGBB or #RRGGBBAA"));
				}
				continue;
			}
			if (c == '@')
			{
				i++;
				while (i < text.Length && (char.IsAsciiLetterOrDigit(text[i]) || text[i] is '_' or '.'))
				{
					i++;
				}
				string name = text[(start + 1)..i];
				if (name.Length == 0 || name.IndexOf('.') <= 0 || name.EndsWith('.'))
				{
					problems.Add(new CShadeProblem(file, line, column, $"'@{name}': a token is written @group.name"));
					continue;
				}
				tokens.Add(new CShadeToken(EShadeTokenKind.Token, name, line, column));
				continue;
			}
			string pair = i + 1 < text.Length ? text.Substring(i, 2) : "";
			if (Array.IndexOf(TwoCharacter, pair) >= 0)
			{
				// <<= and >>= are kept whole, so that the checker names them as the bitwise operators they are.
				if (pair is "<<" or ">>" && i + 2 < text.Length && text[i + 2] == '=')
				{
					tokens.Add(new CShadeToken(EShadeTokenKind.Symbol, pair + "=", line, column));
					i += 3;
					continue;
				}
				tokens.Add(new CShadeToken(EShadeTokenKind.Symbol, pair, line, column));
				i += 2;
				continue;
			}
			if (Singles.IndexOf(c) >= 0)
			{
				tokens.Add(new CShadeToken(EShadeTokenKind.Symbol, c.ToString(), line, column));
				i++;
				continue;
			}
			problems.Add(new CShadeProblem(file, line, column, $"'{c}' is not a character of the language"));
			i++;
		}
		tokens.Add(new CShadeToken(EShadeTokenKind.End, "", line, i - lineStart + 1));
		return tokens;
	}

	private static bool IsHex(string word)
	{
		foreach (char c in word)
		{
			if (!char.IsAsciiHexDigit(c))
			{
				return false;
			}
		}
		return true;
	}

	private static CShadeToken Number(string text, ref int i, int line, int column, string file, List<CShadeProblem> problems)
	{
		int start = i;
		if (text[i] == '0' && i + 1 < text.Length && (text[i + 1] is 'x' or 'X'))
		{
			i += 2;
			while (i < text.Length && char.IsAsciiHexDigit(text[i]))
			{
				i++;
			}
			problems.Add(new CShadeProblem(file, line, column,
				$"'{text[start..i]}': a number in hexadecimal is not in the language; write it in decimal"));
			return new CShadeToken(EShadeTokenKind.Integer, "0", line, column);
		}
		bool point = false;
		while (i < text.Length && (char.IsAsciiDigit(text[i]) || text[i] == '.' && !point && !(i + 1 < text.Length && text[i + 1] == '.')))
		{
			point |= text[i] == '.';
			i++;
		}
		bool exponent = false;
		if (i < text.Length && (text[i] is 'e' or 'E'))
		{
			int after = i + 1;
			if (after < text.Length && (text[after] is '+' or '-'))
			{
				after++;
			}
			if (after < text.Length && char.IsAsciiDigit(text[after]))
			{
				exponent = true;
				i = after;
				while (i < text.Length && char.IsAsciiDigit(text[i]))
				{
					i++;
				}
			}
		}
		string written = text[start..i];
		if (i < text.Length && (text[i] is 'f' or 'F') && (point || exponent))
		{
			i++;
		}
		else if (i < text.Length && (text[i] is 'u' or 'U'))
		{
			i++;
			problems.Add(new CShadeProblem(file, line, column,
				$"'{text[start..i]}': unsigned numbers are not in the language; whole numbers are int"));
		}
		if (i < text.Length && (char.IsAsciiLetter(text[i]) || text[i] == '_'))
		{
			int end = i;
			while (end < text.Length && (char.IsAsciiLetterOrDigit(text[end]) || text[end] == '_'))
			{
				end++;
			}
			problems.Add(new CShadeProblem(file, line, column, $"'{text[start..end]}' is not a number"));
			i = end;
		}
		if (point || exponent)
		{
			return new CShadeToken(EShadeTokenKind.Float, written, line, column);
		}
		if (written.Length > 1 && written[0] == '0')
		{
			problems.Add(new CShadeProblem(file, line, column,
				$"'{written}': a whole number begun with 0 is octal in GLSL; write it without the 0"));
		}
		return new CShadeToken(EShadeTokenKind.Integer, written, line, column);
	}
}
