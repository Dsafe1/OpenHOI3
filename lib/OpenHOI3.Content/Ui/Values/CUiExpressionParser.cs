using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Values;

/// <summary>
/// Reads a quoted expression into its tree and checks it (<c>docs/mechanics/uilanguage.md</c>, section 7): the four
/// operators and brackets; figures, percentages, colours, tokens, anchors and a template's parameters; the registry's
/// functions, each argument of the type it must be. A name nothing registers, an argument of another type, and
/// arithmetic on a colour are each a fault, given in words; nothing is evaluated here.
/// </summary>
public sealed class CUiExpressionParser
{
	/// <summary>
	/// How deep brackets, functions and signs may stand in each other. The reader and everything that evaluates its tree
	/// go down it by calling themselves, and a stack run out ends the process, which nothing can catch.
	/// </summary>
	public const int MostNested = 200;

	/// <summary>How many operators one expression may hold: each is a level of its tree.</summary>
	public const int MostOperators = 300;

	private readonly string _text;
	private readonly CUiRegistry _registry;
	private int _at;
	private int _nested;
	private int _operators;

	private CUiExpressionParser(string text, CUiRegistry registry)
	{
		_text = text;
		_registry = registry;
	}

	/// <summary>The tree, or null with the fault; <paramref name="type"/> what it comes to.</summary>
	public static CUiExpr? Parse(string text, CUiRegistry registry, out EUiExprType type, out string fault)
	{
		var parser = new CUiExpressionParser(text, registry);
		type = EUiExprType.Unknown;
		try
		{
			CUiExpr expr = parser.Sum();
			parser.Space();
			if (parser._at < text.Length)
			{
				throw new FormatException($"'{text[parser._at..]}' after the expression's end");
			}
			type = parser.TypeOf(expr);
			fault = "";
			return expr;
		}
		catch (FormatException e)
		{
			fault = e.Message;
			return null;
		}
	}

	private void Deeper()
	{
		if (++_nested > MostNested)
		{
			throw new FormatException($"nested more than {MostNested} deep");
		}
	}

	private void Join()
	{
		if (++_operators > MostOperators)
		{
			throw new FormatException($"more than {MostOperators} operators in one expression");
		}
	}

	private CUiExpr Sum()
	{
		Deeper();
		CUiExpr left = Product();
		while (Peek() is '+' or '-')
		{
			EUiExprKind kind = _text[_at++] == '+' ? EUiExprKind.Add : EUiExprKind.Subtract;
			Join();
			left = new CUiExpr { Kind = kind, Operands = new[] { left, Product() } };
		}
		_nested--;
		return left;
	}

	private CUiExpr Product()
	{
		CUiExpr left = Unary();
		while (Peek() is '*' or '/')
		{
			EUiExprKind kind = _text[_at++] == '*' ? EUiExprKind.Multiply : EUiExprKind.Divide;
			Join();
			left = new CUiExpr { Kind = kind, Operands = new[] { left, Unary() } };
		}
		return left;
	}

	private CUiExpr Unary()
	{
		if (Peek() == '-')
		{
			_at++;
			Deeper();
			CUiExpr operand = Unary();
			_nested--;
			return new CUiExpr { Kind = EUiExprKind.Negate, Operands = new[] { operand } };
		}
		return Primary();
	}

	private CUiExpr Primary()
	{
		char c = Peek();
		if (c == '(')
		{
			_at++;
			CUiExpr inner = Sum();
			Expect(')');
			return inner;
		}
		if (char.IsDigit(c) || c == '.')
		{
			int start = _at;
			while (_at < _text.Length && (char.IsDigit(_text[_at]) || _text[_at] == '.'))
			{
				_at++;
			}
			if (!double.TryParse(_text.AsSpan(start, _at - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
			{
				throw new FormatException($"'{_text[start.._at]}' is not a figure");
			}
			if (_at < _text.Length && _text[_at] == '%')
			{
				_at++;
				return new CUiExpr { Kind = EUiExprKind.Percent, Number = number };
			}
			return new CUiExpr { Kind = EUiExprKind.Number, Number = number };
		}
		if (c == '#')
		{
			string hex = Word(allowHash: true);
			if (!CUiColour.TryParseHex(hex, out CUiColour colour))
			{
				throw new FormatException($"'{hex}' is not a colour: #RRGGBB or #RRGGBBAA");
			}
			return new CUiExpr { Kind = EUiExprKind.Colour, Colour = colour };
		}
		if (c == '@')
		{
			_at++;
			string name = "@" + Word(allowHash: false);
			if (!CUiTokenRef.TryParse(name, out CUiTokenRef? token))
			{
				throw new FormatException($"'{name}' is not a token: @group.name");
			}
			if (!_registry.TokenGroups.ContainsKey(token!.Group))
			{
				throw new FormatException($"'{name}': no token group is called '{token.Group}'" +
					CUiNearest.Suggest(token.Group, _registry.TokenGroups.Keys));
			}
			return new CUiExpr { Kind = EUiExprKind.Token, Token = token };
		}
		if (c == '$')
		{
			int close = _text.IndexOf('$', _at + 1);
			if (close < 0)
			{
				throw new FormatException("a '$' with no '$' to close its parameter");
			}
			string param = _text[(_at + 1)..close];
			_at = close + 1;
			return new CUiExpr { Kind = EUiExprKind.Param, Name = param };
		}
		if (char.IsLetter(c) || c == '_')
		{
			string word = Word(allowHash: false);
			if (Peek() == '(')
			{
				return Call(word);
			}
			return Anchor(word);
		}
		throw new FormatException(_at < _text.Length ? $"'{c}' where a figure, a token, an anchor or a function was wanted" : "the expression ends early");
	}

	private CUiExpr Call(string name)
	{
		if (!_registry.Functions.ContainsKey(name))
		{
			throw new FormatException($"no function is called '{name}'" + CUiNearest.Suggest(name, _registry.Functions.Keys));
		}
		_at++;
		var arguments = new List<CUiExpr>();
		if (Peek() != ')')
		{
			arguments.Add(Sum());
			while (Peek() == ',')
			{
				_at++;
				arguments.Add(Sum());
			}
		}
		Expect(')');
		return new CUiExpr { Kind = EUiExprKind.Call, Name = name.ToLowerInvariant(), Operands = arguments };
	}

	private CUiExpr Anchor(string word)
	{
		int dot = word.LastIndexOf('.');
		if (dot <= 0 || dot == word.Length - 1)
		{
			throw new FormatException($"'{word}' is not an anchor's edge, as 'parent.width' is");
		}
		string rectangle = word[..dot];
		string edge = word[(dot + 1)..].ToLowerInvariant();
		int colon = rectangle.IndexOf(':');
		string anchorName = colon < 0 ? rectangle : rectangle[..colon];
		if (!_registry.Anchors.TryGetValue(anchorName, out CUiAnchor? anchor))
		{
			throw new FormatException($"no anchor is called '{anchorName}'" + CUiNearest.Suggest(anchorName, _registry.Anchors.Keys));
		}
		if (colon >= 0 && (!anchor.TakesName || colon == rectangle.Length - 1))
		{
			throw new FormatException($"'{rectangle}': only 'window:', 'node:' and 'sibling:' take a name");
		}
		if (anchor.Within && colon < 0)
		{
			throw new FormatException($"'{rectangle}' names no part beside this one, as 'sibling:first.bottom' does");
		}
		if (anchor.NeedsName && !anchor.Within && (colon < 0 || rectangle.IndexOf('/', colon) is var slash && (slash <= colon + 1 || slash == rectangle.Length - 1)))
		{
			throw new FormatException($"'{rectangle}' names no part of a window, as 'node:topbar/alerts.left' does");
		}
		if (!anchor.AnyEdge && !System.Linq.Enumerable.Contains(anchor.Edges, edge))
		{
			throw new FormatException($"'{anchorName}' has no '{edge}'; it has {string.Join(", ", anchor.Edges)}");
		}
		return new CUiExpr { Kind = EUiExprKind.Anchor, Name = rectangle, Edge = edge };
	}

	/// <summary>What a tree comes to, each argument and operand checked.</summary>
	private EUiExprType TypeOf(CUiExpr expr)
	{
		switch (expr.Kind)
		{
			case EUiExprKind.Number:
			case EUiExprKind.Percent:
			case EUiExprKind.Anchor:
				return EUiExprType.Number;
			case EUiExprKind.Colour:
				return EUiExprType.Colour;
			case EUiExprKind.Param:
				return EUiExprType.Unknown;
			case EUiExprKind.Token:
				return expr.Token!.Group == "colour" ? EUiExprType.Colour : EUiExprType.Number;
			case EUiExprKind.Call:
			{
				CUiFunction function = _registry.Functions[expr.Name];
				int least = function.Arguments.Count;
				bool countFits = function.MoreOfLast ? expr.Operands.Count >= least : expr.Operands.Count == least;
				if (!countFits)
				{
					throw new FormatException($"{expr.Name} takes {(function.MoreOfLast ? "at least " : "")}{least} " +
						$"argument{(least == 1 ? "" : "s")}, not {expr.Operands.Count}");
				}
				for (int i = 0; i < expr.Operands.Count; i++)
				{
					EUiExprType wanted = function.Arguments[Math.Min(i, function.Arguments.Count - 1)];
					EUiExprType given = TypeOf(expr.Operands[i]);
					if (given != EUiExprType.Unknown && given != wanted)
					{
						throw new FormatException($"{expr.Name}'s argument {i + 1} is a {Name(given)} where a {Name(wanted)} is wanted");
					}
				}
				return function.Result;
			}
			default:
				foreach (CUiExpr operand in expr.Operands)
				{
					if (TypeOf(operand) == EUiExprType.Colour)
					{
						throw new FormatException("arithmetic on a colour: mix, alpha, lighten and darken are what change one");
					}
				}
				return EUiExprType.Number;
		}
	}

	private static string Name(EUiExprType type) => type == EUiExprType.Colour ? "colour" : "figure";

	private string Word(bool allowHash)
	{
		int start = _at;
		if (allowHash && _at < _text.Length && _text[_at] == '#')
		{
			_at++;
		}
		// A part of a window has one stroke in its name, `node:topbar/alerts.left`; anywhere else it divides.
		bool Part() => _text[_at] == '/' && _text.AsSpan(start, _at - start) is var said && said.StartsWith("node:", StringComparison.OrdinalIgnoreCase)
			&& !said.Contains('/');
		while (_at < _text.Length && (char.IsLetterOrDigit(_text[_at]) || _text[_at] is '_' or '.' or ':' || Part()))
		{
			_at++;
		}
		return _text[start.._at];
	}

	private char Peek()
	{
		Space();
		return _at < _text.Length ? _text[_at] : '\0';
	}

	private void Space()
	{
		while (_at < _text.Length && char.IsWhiteSpace(_text[_at]))
		{
			_at++;
		}
	}

	private void Expect(char c)
	{
		if (Peek() != c)
		{
			throw new FormatException(_at < _text.Length ? $"'{_text[_at]}' where '{c}' was wanted" : $"a '{c}' missing at the end");
		}
		_at++;
	}
}
