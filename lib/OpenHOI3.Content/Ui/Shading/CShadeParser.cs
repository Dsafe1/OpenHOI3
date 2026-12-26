using System;
using System.Collections.Generic;
using System.Globalization;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// Reads a <c>.shade</c> file into a <see cref="CShadeFile"/>: the head - <c>shade &lt;n&gt;</c> first, then any of
/// <c>kind</c>, <c>blend</c> and <c>reads screen;</c> - and the parameters, constants and functions after it, the
/// statements and expressions of GLSL ES 3.00's function bodies within. What GLSL has and the language does not -
/// <c>while</c>, <c>discard</c>, an array, an <c>out</c> parameter, a <c>uniform</c> - is reported where it is written
/// with a message saying why; a syntax error is reported, and reading goes on after the next <c>;</c> or block
/// (<c>docs/mechanics/uilanguage.md</c>, section 15.4). Types and names are the checker's.
/// </summary>
public sealed class CShadeParser
{
	/// <summary>The newest version of the language this engine reads.</summary>
	public const int Version = 1;

	/// <summary>
	/// How deep blocks, statements and expressions may stand in each other. The reader, the checker and the writer go
	/// down a file by calling themselves, and a stack run out ends the process, which nothing can catch: a file past
	/// this is reported like any other mistake.
	/// </summary>
	public const int MostNested = 200;

	/// <summary>How many operators and components one statement may join: each is a level of the tree it is read into.</summary>
	public const int MostJoined = 300;

	private sealed class ParseError : Exception
	{
		public ParseError(CShadeToken at, string message) : base(message)
		{
			At = at;
		}

		public CShadeToken At { get; }
	}

	private static readonly Dictionary<string, string> NotInTheLanguage = new(StringComparer.Ordinal)
	{
		["while"] = "a while loop is not in the language: a loop is a for by the loop rule, which a compiler can always unroll",
		["do"] = "a do loop is not in the language: a loop is a for by the loop rule, which a compiler can always unroll",
		["switch"] = "switch is not in the language: write if and else",
		["discard"] = "discard is not in the language: transparency is an alpha of nought",
		["goto"] = "goto is not in the language",
		["struct"] = "a struct is not in the language",
		["uniform"] = "a uniform is not written: what a material sets is a param",
		["varying"] = "a varying is not in the language: vertex code is the engine's",
		["in"] = "in, out and inout are not written at the file's level: what a material sets is a param",
		["out"] = "in, out and inout are not written at the file's level: what a material sets is a param",
		["inout"] = "in, out and inout are not written at the file's level: what a material sets is a param",
		["layout"] = "layout is not in the language",
		["precision"] = "precision is the engine's, not a file's",
		["highp"] = "precision is the engine's, not a file's",
		["mediump"] = "precision is the engine's, not a file's",
		["lowp"] = "precision is the engine's, not a file's",
		["invariant"] = "invariant is not in the language",
		["sampler2D"] = "a sampler is not in the language: a second picture is a param picture",
	};

	private readonly List<CShadeToken> _tokens;
	private readonly string _file;
	private readonly List<CShadeProblem> _problems;
	private int _at;
	private int _nested;
	private int _joined;

	private CShadeParser(List<CShadeToken> tokens, string file, List<CShadeProblem> problems)
	{
		_tokens = tokens;
		_file = file;
		_problems = problems;
	}

	/// <summary>A file read from its text, <paramref name="path"/> naming it in what is reported.</summary>
	public static CShadeFile Parse(string text, string path)
	{
		var problems = new List<CShadeProblem>();
		List<CShadeToken> tokens = CShadeLexer.Tokenise(text, path, problems);
		return new CShadeParser(tokens, path, problems).ParseFile();
	}

	private CShadeToken Current => _tokens[_at];

	private CShadeToken Peek(int ahead = 1) => _tokens[Math.Min(_at + ahead, _tokens.Count - 1)];

	private CShadeToken Next() => _tokens[_at < _tokens.Count - 1 ? _at++ : _at];

	private bool Accept(string text)
	{
		if (!Current.Is(text))
		{
			return false;
		}
		_at++;
		return true;
	}

	private CShadeToken Expect(string text, string? what = null)
	{
		if (!Current.Is(text))
		{
			throw new ParseError(Current, $"{what ?? $"'{text}'"} expected, {Found(Current)} found");
		}
		return Next();
	}

	private static string Found(CShadeToken token) => token.Kind switch
	{
		EShadeTokenKind.End => "the end of the file",
		EShadeTokenKind.Colour => $"'#{token.Text}'",
		EShadeTokenKind.Token => $"'@{token.Text}'",
		_ => $"'{token.Text}'",
	};

	private CShadeToken ExpectName(string what)
	{
		if (Current.Kind != EShadeTokenKind.Identifier)
		{
			throw new ParseError(Current, $"{what} expected, {Found(Current)} found");
		}
		if (NotInTheLanguage.TryGetValue(Current.Text, out string? why))
		{
			throw new ParseError(Current, why);
		}
		return Next();
	}

	/// <summary>One level further down: what calls it takes it back when done, and a caught error where it is caught.</summary>
	private void Deeper()
	{
		if (++_nested > MostNested)
		{
			throw new ParseError(Current, $"nested more than {MostNested} deep");
		}
	}

	/// <summary>One more operator, index or component joined to what is read of this statement.</summary>
	private void Join(CShadeToken at)
	{
		if (++_joined > MostJoined)
		{
			throw new ParseError(at, $"more than {MostJoined} operators in one statement");
		}
	}

	private void Report(CShadeToken at, string message) => _problems.Add(new CShadeProblem(_file, at.Line, at.Column, message));

	private bool IsTypeName(CShadeToken token) =>
		token.Kind == EShadeTokenKind.Identifier && CShadeTypes.Named(token.Text) is not null;

	private EShadeType ParseType()
	{
		CShadeToken token = Current;
		if (token.Kind == EShadeTokenKind.Identifier && NotInTheLanguage.TryGetValue(token.Text, out string? why))
		{
			throw new ParseError(token, why);
		}
		EShadeType? type = token.Kind == EShadeTokenKind.Identifier ? CShadeTypes.Named(token.Text) : null;
		if (type is null)
		{
			throw new ParseError(token, $"a type expected, {Found(token)} found");
		}
		_at++;
		return type.Value;
	}

	private CShadeFile ParseFile()
	{
		int version = ParseVersion();
		if (version > Version)
		{
			return new CShadeFile(_file, version, EShadeBlend.Mix, false, Array.Empty<CShadeTopLevel>(), _problems);
		}
		EShadeBlend blend = EShadeBlend.Mix;
		bool blendSeen = false;
		bool readsScreen = false;
		bool kindSeen = false;
		bool bodyBegun = false;
		var items = new List<CShadeTopLevel>();
		while (Current.Kind != EShadeTokenKind.End)
		{
			int start = _at;
			_nested = 0;
			_joined = 0;
			try
			{
				CShadeToken head = Current;
				if (head.Is("kind") || head.Is("blend") || head.Is("reads"))
				{
					if (bodyBegun)
					{
						Report(head, $"'{head.Text}' belongs to the head, before the first param, const or function");
					}
					if (head.Is("kind"))
					{
						ParseKind(ref kindSeen);
					}
					else if (head.Is("blend"))
					{
						blend = ParseBlend(ref blendSeen, blend);
					}
					else
					{
						ParseReads(ref readsScreen);
					}
					continue;
				}
				bodyBegun = true;
				if (head.Is("param"))
				{
					items.Add(ParseParam());
				}
				else if (head.Is("const"))
				{
					items.Add(new CShadeConstants(ParseDeclaration()));
				}
				else if (head.Is("shade"))
				{
					Next();
					throw new ParseError(head, "'shade <version>' is the file's first line, and only there");
				}
				else
				{
					CShadeFunction? function = ParseFunctionOrVariable();
					if (function is not null)
					{
						items.Add(function);
					}
				}
			}
			catch (ParseError error)
			{
				Report(error.At, error.Message);
				SkipTopLevel(start);
			}
		}
		return new CShadeFile(_file, version, blend, readsScreen, items, _problems);
	}

	private int ParseVersion()
	{
		CShadeToken first = Current;
		if (!first.Is("shade"))
		{
			Report(first, "a .shade file begins with its version, 'shade 1'");
			return 0;
		}
		Next();
		CShadeToken number = Current;
		if (number.Kind != EShadeTokenKind.Integer)
		{
			Report(number, $"the language's version, a whole number, expected after 'shade', {Found(number)} found");
			return 0;
		}
		Next();
		Accept(";");
		int version = int.TryParse(number.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int n) ? n : int.MaxValue;
		if (version > Version)
		{
			Report(number, $"this file is shade {number.Text}; this engine reads shade {Version}, and the material falls back");
		}
		else if (version < 1)
		{
			Report(number, $"there is no shade {number.Text}: the first version is shade 1");
		}
		return version;
	}

	private void ParseKind(ref bool seen)
	{
		CShadeToken keyword = Next();
		CShadeToken kind = ExpectName("a kind, surface");
		Expect(";");
		if (seen)
		{
			Report(keyword, "a file has one kind line");
		}
		seen = true;
		if (kind.Text == "group")
		{
			Report(kind, "kind group is reserved and not yet available: until it is built, group effects are the engine's (tilt, lean, sway, fade)");
		}
		else if (kind.Text != "surface")
		{
			Report(kind, $"'{kind.Text}' is not a kind of file: a file with no kind line is a surface");
		}
	}

	private EShadeBlend ParseBlend(ref bool seen, EShadeBlend blend)
	{
		CShadeToken keyword = Next();
		CShadeToken mode = ExpectName("a blend, mix, add or multiply");
		Expect(";");
		if (seen)
		{
			Report(keyword, "a file has one blend line");
		}
		seen = true;
		switch (mode.Text)
		{
			case "mix":
				return EShadeBlend.Mix;
			case "add":
				return EShadeBlend.Add;
			case "multiply":
				return EShadeBlend.Multiply;
			default:
				Report(mode, $"'{mode.Text}' is not a blend: mix, add or multiply");
				return blend;
		}
	}

	private void ParseReads(ref bool readsScreen)
	{
		CShadeToken keyword = Next();
		CShadeToken what = ExpectName("'screen'");
		Expect(";");
		if (what.Text != "screen")
		{
			Report(what, $"'reads {what.Text}': a file reads only the screen, 'reads screen;'");
			return;
		}
		if (readsScreen)
		{
			Report(keyword, "'reads screen;' is said once");
		}
		readsScreen = true;
	}

	private CShadeParam ParseParam()
	{
		Next();
		EShadeType type = ParseType();
		if (type == EShadeType.Void)
		{
			throw new ParseError(_tokens[_at - 1], "a param has a type: float, int, bool, vec2, vec3, vec4, color or picture");
		}
		CShadeToken name = ExpectName("the param's name");
		CShadeExpression? @default = null;
		string? colour = null;
		string? token = null;
		double? low = null;
		double? high = null;
		if (Accept("="))
		{
			if (type == EShadeType.Picture)
			{
				throw new ParseError(_tokens[_at - 1], "a picture param has no default: the material names its sprite");
			}
			if (Current.Kind == EShadeTokenKind.Colour)
			{
				colour = Next().Text;
			}
			else if (Current.Kind == EShadeTokenKind.Token)
			{
				token = Next().Text;
			}
			else
			{
				@default = ParseConditional();
			}
		}
		else if (type != EShadeType.Picture)
		{
			throw new ParseError(Current, $"the param '{name.Text}' needs a default, '= ...', {Found(Current)} found");
		}
		if (Current.Is(":"))
		{
			CShadeToken colon = Next();
			low = ParseBound();
			Expect("..", "'..' between a range's two ends");
			high = ParseBound();
			if (type is not (EShadeType.Float or EShadeType.Int))
			{
				Report(colon, $"a range is a number's: '{name.Text}' is {CShadeTypes.Name(type)}");
				low = high = null;
			}
			else if (low > high)
			{
				Report(colon, $"the range of '{name.Text}' runs from {Show(low!.Value)} down to {Show(high!.Value)}");
			}
		}
		Expect(";");
		return new CShadeParam(name.Line, name.Column, type, name.Text, @default, colour, token, low, high);
	}

	private static string Show(double value) => value.ToString("R", CultureInfo.InvariantCulture);

	private double ParseBound()
	{
		bool negative = Accept("-");
		CShadeToken number = Current;
		if (number.Kind is not (EShadeTokenKind.Integer or EShadeTokenKind.Float))
		{
			throw new ParseError(number, $"a number expected for the range, {Found(number)} found");
		}
		Next();
		double value = double.Parse(number.Text, NumberStyles.Float, CultureInfo.InvariantCulture);
		return negative ? -value : value;
	}

	private CShadeFunction? ParseFunctionOrVariable()
	{
		CShadeToken start = Current;
		EShadeType type = ParseType();
		CShadeToken name = ExpectName("a function's name");
		if (!Current.Is("("))
		{
			throw new ParseError(start,
				$"'{name.Text}': a value at the file's level is a param or a const; a variable lives in a function");
		}
		Next();
		var parameters = new List<CShadeParameter>();
		if (Current.Is("void") && Peek().Is(")"))
		{
			Next();
		}
		if (!Current.Is(")"))
		{
			do
			{
				CShadeToken at = Current;
				if (at.Is("out") || at.Is("inout"))
				{
					throw new ParseError(at, "an out parameter is not in the language: a function gives what it returns");
				}
				if (at.Is("const"))
				{
					throw new ParseError(at, "a parameter is not const: it is a copy the function may change");
				}
				Accept("in");
				EShadeType parameterType = ParseType();
				CShadeToken parameterName = ExpectName("a parameter's name");
				if (Current.Is("["))
				{
					throw new ParseError(Current, "an array is not in the language");
				}
				parameters.Add(new CShadeParameter(parameterName.Line, parameterName.Column, parameterType, parameterName.Text));
			}
			while (Accept(","));
		}
		Expect(")");
		if (Current.Is(";"))
		{
			throw new ParseError(start, $"'{name.Text}' is declared without a body: a function is written once, with its body, before it is called");
		}
		CShadeBlock body = ParseBlock();
		return new CShadeFunction(name.Line, name.Column, type, name.Text, parameters, body);
	}

	/// <summary>Past what could not be read at the file's level: to the next <c>;</c>, or past a whole block.</summary>
	private void SkipTopLevel(int start)
	{
		if (_at == start)
		{
			_at++;
		}
		int depth = 0;
		while (Current.Kind != EShadeTokenKind.End)
		{
			CShadeToken token = Next();
			if (token.Is("{"))
			{
				depth++;
			}
			else if (token.Is("}"))
			{
				if (--depth <= 0)
				{
					// A struct's or a block's closing ';' goes with it.
					Accept(";");
					return;
				}
			}
			else if (token.Is(";") && depth == 0)
			{
				return;
			}
		}
	}

	private CShadeBlock ParseBlock()
	{
		CShadeToken open = Expect("{");
		var statements = new List<CShadeStatement>();
		while (!Current.Is("}"))
		{
			if (Current.Kind == EShadeTokenKind.End)
			{
				throw new ParseError(open, "this '{' is never closed");
			}
			int start = _at;
			int nested = _nested;
			try
			{
				CShadeStatement? statement = ParseStatement();
				if (statement is not null)
				{
					statements.Add(statement);
				}
			}
			catch (ParseError error)
			{
				Report(error.At, error.Message);
				_nested = nested;
				SkipStatement(start);
			}
		}
		CShadeToken close = Next();
		return new CShadeBlock(open.Line, open.Column, statements, close.Line);
	}

	/// <summary>Past what could not be read in a block: to after the next <c>;</c>, past a whole block, or to the block's end.</summary>
	private void SkipStatement(int start)
	{
		if (_at == start && !Current.Is("}"))
		{
			_at++;
		}
		int depth = 0;
		while (Current.Kind != EShadeTokenKind.End)
		{
			if (Current.Is("}"))
			{
				if (depth == 0)
				{
					return;
				}
				depth--;
				Next();
				if (depth == 0)
				{
					return;
				}
				continue;
			}
			CShadeToken token = Next();
			if (token.Is("{"))
			{
				depth++;
			}
			else if (token.Is(";") && depth == 0)
			{
				return;
			}
		}
	}

	private CShadeStatement? ParseStatement()
	{
		Deeper();
		_joined = 0;
		CShadeStatement? statement = ReadStatement();
		_nested--;
		return statement;
	}

	private CShadeStatement? ReadStatement()
	{
		CShadeToken token = Current;
		if (token.Is("{"))
		{
			return ParseBlock();
		}
		if (token.Is(";"))
		{
			Next();
			return null;
		}
		if (token.Is("do"))
		{
			// Read past the whole of it, its body and its while, so that the one report stands for it.
			Report(token, NotInTheLanguage["do"]);
			Next();
			ParseStatement();
			if (Accept("while"))
			{
				SkipStatement(_at);
			}
			Accept(";");
			return null;
		}
		if (token.Kind == EShadeTokenKind.Identifier && NotInTheLanguage.TryGetValue(token.Text, out string? why))
		{
			throw new ParseError(token, why);
		}
		if (token.Is("if"))
		{
			Next();
			Expect("(");
			CShadeExpression condition = ParseExpression();
			Expect(")");
			CShadeStatement then = ParseStatement() ?? new CShadeBlock(token.Line, token.Column, Array.Empty<CShadeStatement>(), token.Line);
			CShadeStatement? otherwise = null;
			int elseLine = 0;
			if (Current.Is("else"))
			{
				elseLine = Next().Line;
				otherwise = ParseStatement() ?? new CShadeBlock(elseLine, 0, Array.Empty<CShadeStatement>(), elseLine);
			}
			return new CShadeIf(token.Line, token.Column, condition, then, otherwise, elseLine);
		}
		if (token.Is("for"))
		{
			Next();
			Expect("(");
			CShadeStatement? init = null;
			if (!Current.Is(";"))
			{
				init = IsDeclarationStart() ? ParseDeclaration() : ParseExpressionStatement();
			}
			else
			{
				Next();
			}
			CShadeExpression? condition = Current.Is(";") ? null : ParseExpression();
			Expect(";");
			CShadeExpression? step = Current.Is(")") ? null : ParseExpression();
			Expect(")");
			CShadeStatement body = ParseStatement() ?? new CShadeBlock(token.Line, token.Column, Array.Empty<CShadeStatement>(), token.Line);
			return new CShadeFor(token.Line, token.Column, init, condition, step, body);
		}
		if (token.Is("return"))
		{
			Next();
			CShadeExpression? value = Current.Is(";") ? null : ParseExpression();
			Expect(";");
			return new CShadeReturn(token.Line, token.Column, value);
		}
		if (token.Is("break") || token.Is("continue"))
		{
			Next();
			Expect(";");
			return new CShadeJump(token.Line, token.Column, token.Text);
		}
		if (token.Is("else"))
		{
			throw new ParseError(token, "an else with no if before it");
		}
		if (IsDeclarationStart())
		{
			return ParseDeclaration();
		}
		return ParseExpressionStatement();
	}

	private bool IsDeclarationStart() =>
		Current.Is("const") || IsTypeName(Current) && Peek().Kind == EShadeTokenKind.Identifier;

	private CShadeExpressionStatement ParseExpressionStatement()
	{
		CShadeToken start = Current;
		CShadeExpression expression = ParseExpression();
		Expect(";");
		return new CShadeExpressionStatement(start.Line, start.Column, expression);
	}

	private CShadeDeclaration ParseDeclaration()
	{
		CShadeToken start = Current;
		bool isConst = Accept("const");
		EShadeType type = ParseType();
		var declarators = new List<CShadeDeclarator>();
		do
		{
			CShadeToken name = ExpectName("a name");
			if (Current.Is("["))
			{
				throw new ParseError(Current, "an array is not in the language");
			}
			if (Current.Is("("))
			{
				throw new ParseError(name, isConst
					? "a const is a value, not a function"
					: $"'{name.Text}': a function is declared at the file's level, not in another function");
			}
			CShadeExpression? initialiser = Accept("=") ? ParseAssignment() : null;
			declarators.Add(new CShadeDeclarator(name.Line, name.Column, name.Text, initialiser));
		}
		while (Accept(","));
		Expect(";");
		return new CShadeDeclaration(start.Line, start.Column, isConst, type, declarators);
	}

	private CShadeExpression ParseExpression()
	{
		CShadeExpression expression = ParseAssignment();
		if (Current.Is(","))
		{
			throw new ParseError(Current, "the comma operator is not in the language: write two statements");
		}
		return expression;
	}

	private static readonly HashSet<string> AssignmentOperators = new(StringComparer.Ordinal)
	{
		"=", "+=", "-=", "*=", "/=", "%=", "&=", "|=", "^=", "<<=", ">>=",
	};

	private CShadeExpression ParseAssignment()
	{
		Deeper();
		CShadeExpression expression = ReadAssignment();
		_nested--;
		return expression;
	}

	private CShadeExpression ReadAssignment()
	{
		CShadeExpression left = ParseConditional();
		if (Current.Kind == EShadeTokenKind.Symbol && AssignmentOperators.Contains(Current.Text))
		{
			CShadeToken op = Next();
			CShadeExpression right = ParseAssignment();
			return new CShadeAssign(op.Line, op.Column, op.Text, left, right);
		}
		return left;
	}

	private CShadeExpression ParseConditional()
	{
		CShadeExpression condition = ParseBinary(0);
		if (!Current.Is("?"))
		{
			return condition;
		}
		CShadeToken question = Next();
		CShadeExpression then = ParseAssignment();
		Expect(":");
		CShadeExpression otherwise = ParseAssignment();
		return new CShadeConditional(question.Line, question.Column, condition, then, otherwise);
	}

	/// <summary>GLSL's binary operators, loosest first.</summary>
	private static readonly string[][] Levels =
	{
		new[] { "||" }, new[] { "^^" }, new[] { "&&" }, new[] { "|" }, new[] { "^" }, new[] { "&" }, new[] { "==", "!=" },
		new[] { "<", ">", "<=", ">=" }, new[] { "<<", ">>" }, new[] { "+", "-" }, new[] { "*", "/", "%" },
	};

	/// <summary>
	/// Operators of <paramref name="loosest"/> and tighter, those of one level from the left. It calls itself for an
	/// operator's right side alone, and not once for each level, so that brackets in brackets take little of the stack.
	/// </summary>
	private CShadeExpression ParseBinary(int loosest)
	{
		CShadeExpression left = ParseUnary();
		while (LevelOf(Current) is var level && level >= loosest)
		{
			CShadeToken op = Next();
			Join(op);
			CShadeExpression right = ParseBinary(level + 1);
			left = new CShadeBinary(op.Line, op.Column, op.Text, left, right);
		}
		return left;
	}

	/// <summary>Where a binary operator stands among <see cref="Levels"/>; -1 for anything else.</summary>
	private static int LevelOf(CShadeToken token) =>
		token.Kind == EShadeTokenKind.Symbol ? Array.FindIndex(Levels, level => Array.IndexOf(level, token.Text) >= 0) : -1;

	private CShadeExpression ParseUnary()
	{
		CShadeToken token = Current;
		if (token.Kind == EShadeTokenKind.Symbol && token.Text is "-" or "+" or "!" or "~" or "++" or "--")
		{
			Next();
			Deeper();
			CShadeExpression operand = ParseUnary();
			_nested--;
			return new CShadeUnary(token.Line, token.Column, token.Text, operand, false);
		}
		return ParsePostfix(ParsePrimary());
	}

	private CShadeExpression ParsePrimary()
	{
		CShadeToken token = Current;
		switch (token.Kind)
		{
			case EShadeTokenKind.Integer:
				Next();
				return new CShadeLiteral(token.Line, token.Column, token.Text, EShadeType.Int);
			case EShadeTokenKind.Float:
				Next();
				return new CShadeLiteral(token.Line, token.Column, token.Text, EShadeType.Float);
			case EShadeTokenKind.Colour:
				throw new ParseError(token, $"'#{token.Text}': a colour is written only as a param's default; in code, vec4(...)");
			case EShadeTokenKind.Token:
				throw new ParseError(token, $"'@{token.Text}': a token is written only as a param's default");
			case EShadeTokenKind.End:
				throw new ParseError(token, "an expression expected, the end of the file found");
		}
		if (Accept("("))
		{
			CShadeExpression inner = ParseExpression();
			Expect(")");
			return inner;
		}
		if (token.Is("true") || token.Is("false"))
		{
			Next();
			return new CShadeLiteral(token.Line, token.Column, token.Text, EShadeType.Bool);
		}
		if (token.Kind == EShadeTokenKind.Identifier)
		{
			if (NotInTheLanguage.TryGetValue(token.Text, out string? why))
			{
				throw new ParseError(token, why);
			}
			Next();
			if (Current.Is("("))
			{
				Next();
				var arguments = new List<CShadeExpression>();
				if (Current.Is("void") && Peek().Is(")"))
				{
					Next();
				}
				if (!Current.Is(")"))
				{
					do
					{
						arguments.Add(ParseAssignment());
					}
					while (Accept(","));
				}
				Expect(")");
				return new CShadeCall(token.Line, token.Column, token.Text, arguments);
			}
			if (IsTypeName(token))
			{
				throw new ParseError(token, $"'{token.Text}' is a type: a value of it is made by '{token.Text}(...)'");
			}
			return new CShadeName(token.Line, token.Column, token.Text);
		}
		throw new ParseError(token, $"an expression expected, {Found(token)} found");
	}

	private CShadeExpression ParsePostfix(CShadeExpression expression)
	{
		while (true)
		{
			CShadeToken token = Current;
			if (token.Is(".") || token.Is("[") || token.Is("++") || token.Is("--"))
			{
				Join(token);
			}
			if (token.Is("."))
			{
				Next();
				CShadeToken field = Current;
				if (field.Kind != EShadeTokenKind.Identifier)
				{
					throw new ParseError(field, $"a vector's components expected after '.', {Found(field)} found");
				}
				Next();
				expression = new CShadeSwizzle(token.Line, token.Column, expression, field.Text);
			}
			else if (token.Is("["))
			{
				Next();
				CShadeExpression index = ParseExpression();
				Expect("]");
				expression = new CShadeIndex(token.Line, token.Column, expression, index);
			}
			else if (token.Is("++") || token.Is("--"))
			{
				Next();
				expression = new CShadeUnary(token.Line, token.Column, token.Text, expression, true);
			}
			else
			{
				return expression;
			}
		}
	}
}
