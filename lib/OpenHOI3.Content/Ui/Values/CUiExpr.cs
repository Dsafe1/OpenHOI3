using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Values;

/// <summary>
/// An expression's tree, parsed once at load and checked for names that do not exist (<c>docs/mechanics/uilanguage.md</c>,
/// section 7); evaluated by <c>Interface/Ui</c>, as CSS's <c>calc()</c> means and with colours mixed premultiplied.
/// </summary>
public sealed class CUiExpr
{
	public EUiExprKind Kind { get; init; }

	/// <summary>A <see cref="EUiExprKind.Number"/>'s or a <see cref="EUiExprKind.Percent"/>'s figure.</summary>
	public double Number { get; init; }

	public CUiColour Colour { get; init; }

	public CUiTokenRef? Token { get; init; }

	/// <summary>An anchor's rectangle (<c>parent</c>, <c>window:unitpanel</c>), a call's function or a parameter's name.</summary>
	public string Name { get; init; } = "";

	/// <summary>An anchor's edge or size: <c>left</c>, <c>width</c>...</summary>
	public string Edge { get; init; } = "";

	/// <summary>A call's arguments, an operator's one or two operands.</summary>
	public IReadOnlyList<CUiExpr> Operands { get; init; } = Array.Empty<CUiExpr>();

	public override string ToString() => Kind switch
	{
		EUiExprKind.Number => Number.ToString(System.Globalization.CultureInfo.InvariantCulture),
		EUiExprKind.Percent => Number.ToString(System.Globalization.CultureInfo.InvariantCulture) + "%",
		EUiExprKind.Colour => Colour.ToString(),
		EUiExprKind.Token => Token!.ToString(),
		EUiExprKind.Anchor => $"{Name}.{Edge}",
		EUiExprKind.Param => $"${Name}$",
		EUiExprKind.Call => $"{Name}({string.Join(", ", Operands)})",
		EUiExprKind.Negate => $"-({Operands[0]})",
		_ => $"({Operands[0]} {Operator(Kind)} {Operands[1]})",
	};

	private static string Operator(EUiExprKind kind) => kind switch
	{
		EUiExprKind.Add => "+",
		EUiExprKind.Subtract => "-",
		EUiExprKind.Multiply => "*",
		_ => "/",
	};
}
