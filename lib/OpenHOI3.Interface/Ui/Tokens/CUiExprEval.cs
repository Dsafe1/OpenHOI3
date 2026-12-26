using System;
using System.Linq;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Interface.Ui.Tokens;

/// <summary>
/// Evaluates an expression's tree (<c>docs/mechanics/uilanguage.md</c>, section 7), as CSS's <c>calc()</c> means it:
/// the four operators with their usual precedence (the tree's), <c>min</c> and <c>max</c> of any number of arguments,
/// <c>clamp(x, low, high)</c> - which is <c>max(low, min(x, high))</c>, so the low bound wins where the two cross, as
/// CSS's <c>clamp(MIN, VAL, MAX)</c> - <c>round</c> to the nearest, a half going up (CSS's default, "nearest", rounds a
/// half towards positive infinity). A percentage is that share of the scope's base; a token is the look's; an anchor's
/// edge its rectangle's. Colours: <c>mix</c>, <c>alpha</c>, <c>lighten</c>, <c>darken</c> (<see cref="CUiRgba"/>).
/// Ours where CSS gives infinity: a division by nought is reported and comes to nought.
/// </summary>
public static class CUiExprEval
{
	public static double Number(CUiExpr expr, CUiLook look, CUiEvalScope? scope = null)
	{
		scope ??= CUiEvalScope.None;
		switch (expr.Kind)
		{
			case EUiExprKind.Number:
				return expr.Number;
			case EUiExprKind.Percent:
				return expr.Number / 100 * scope.PercentBase;
			case EUiExprKind.Token:
				return expr.Token!.Group switch
				{
					"size" => look.Size(expr.Token.Name),
					"number" => look.Number(expr.Token.Name),
					_ => Wrong(look, expr, "a figure"),
				};
			case EUiExprKind.Anchor:
				return Anchor(expr, look, scope);
			case EUiExprKind.Param:
				look.Report($"param:{expr.Name}", $"`${expr.Name}$` is a template's parameter outside a template's use; nought is taken");
				return 0;
			case EUiExprKind.Negate:
				return -Number(expr.Operands[0], look, scope);
			case EUiExprKind.Add:
				return Number(expr.Operands[0], look, scope) + Number(expr.Operands[1], look, scope);
			case EUiExprKind.Subtract:
				return Number(expr.Operands[0], look, scope) - Number(expr.Operands[1], look, scope);
			case EUiExprKind.Multiply:
				return Number(expr.Operands[0], look, scope) * Number(expr.Operands[1], look, scope);
			case EUiExprKind.Divide:
			{
				double divisor = Number(expr.Operands[1], look, scope);
				if (divisor == 0)
				{
					look.Report($"divide:{expr}", $"\"{expr}\" divides by nought; nought is taken");
					return 0;
				}
				return Number(expr.Operands[0], look, scope) / divisor;
			}
			case EUiExprKind.Call:
				return Call(expr, look, scope);
			default:
				return Wrong(look, expr, "a figure");
		}
	}

	public static CUiRgba Colour(CUiExpr expr, CUiLook look, CUiEvalScope? scope = null)
	{
		scope ??= CUiEvalScope.None;
		switch (expr.Kind)
		{
			case EUiExprKind.Colour:
				return CUiRgba.From(expr.Colour);
			case EUiExprKind.Token when expr.Token!.Group == "colour":
				return look.Colour(expr.Token.Name);
			case EUiExprKind.Call:
				CUiExpr[] a = expr.Operands.ToArray();
				switch (expr.Name)
				{
					case "mix":
						return CUiRgba.Mix(Colour(a[0], look, scope), Colour(a[1], look, scope), Number(a[2], look, scope));
					case "alpha":
						return Colour(a[0], look, scope).TimesAlpha(Number(a[1], look, scope));
					case "lighten":
						return Colour(a[0], look, scope).Lighten(Number(a[1], look, scope));
					case "darken":
						return Colour(a[0], look, scope).Darken(Number(a[1], look, scope));
				}
				break;
		}
		look.Report($"colour:{expr}", $"\"{expr}\" is no colour; magenta is drawn");
		return CUiRgba.Magenta;
	}

	private static double Call(CUiExpr expr, CUiLook look, CUiEvalScope scope)
	{
		double[] a = expr.Operands.Select(operand => Number(operand, look, scope)).ToArray();
		switch (expr.Name)
		{
			case "min":
				return a.Min();
			case "max":
				return a.Max();
			case "clamp":
				return Math.Max(a[1], Math.Min(a[0], a[2]));
			case "round":
				return Math.Floor(a[0] + 0.5);
			default:
				return Wrong(look, expr, "a figure");
		}
	}

	private static double Anchor(CUiExpr expr, CUiLook look, CUiEvalScope scope)
	{
		if (expr.Name.Equals("fact", System.StringComparison.OrdinalIgnoreCase))
		{
			return scope.Anchors?.Fact(expr.Edge) is { } fact && double.TryParse(fact, System.Globalization.NumberStyles.Float,
				System.Globalization.CultureInfo.InvariantCulture, out double figure) ? figure : 0;
		}
		if (scope.Anchors is null || !scope.Anchors.TryGet(expr.Name, out CUiRect rect))
		{
			look.Report($"anchor:{expr.Name}", $"no rectangle `{expr.Name}` is known here; nought is taken");
			return 0;
		}
		return expr.Edge switch
		{
			"left" or "x" => rect.Left,
			"right" => rect.Right,
			"top" or "y" => rect.Top,
			"bottom" => rect.Bottom,
			"width" => rect.W,
			"height" => rect.H,
			_ => Wrong(look, expr, "an edge"),
		};
	}

	private static double Wrong(CUiLook look, CUiExpr expr, string wanted)
	{
		look.Report($"wrong:{expr}", $"\"{expr}\" is not {wanted}; nought is taken");
		return 0;
	}
}
