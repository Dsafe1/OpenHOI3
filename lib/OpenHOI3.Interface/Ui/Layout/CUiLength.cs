using System;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// A length as layout takes it (<c>docs/mechanics/uilanguage.md</c>, sections 7 and 10.1): a figure in canvas units,
/// <c>fit</c> - as large as what it holds - <c>fill</c> - what room is left, shared by <c>grow</c> - or a share of the
/// parent's inner size less its gaps. Tokens and expressions are figures by the time layout sees them, but for an
/// expression that holds a percentage or measures from <c>parent</c>: that is <see cref="EUiLength.Computed"/>, worked out
/// from the parent's inner size on the way down, as a share is.
/// </summary>
public readonly record struct CUiLength(EUiLength Kind, double Value, Func<double, double>? Compute = null)
{
	/// <summary>Whether it is measured from the children of a <c>free</c> beside it, whose places and sizes are known only as they are laid out.</summary>
	public bool Beside { get; init; }

	public static readonly CUiLength Fit = new(EUiLength.Fit, 0);

	public static readonly CUiLength Fill = new(EUiLength.Fill, 0);

	public static CUiLength Units(double units) => new(EUiLength.Fixed, units);

	/// <summary>A share, as a percentage: <c>40</c> for <c>40%</c>.</summary>
	public static CUiLength Percent(double percent) => new(EUiLength.Percent, percent);

	/// <summary>An expression evaluated from the parent's inner size along its axis.</summary>
	public static CUiLength Computed(Func<double, double> compute) => new(EUiLength.Computed, 0, compute);

	public bool IsFixed => Kind == EUiLength.Fixed;

	/// <summary>Whether it is known only from the parent's size: a share or a computed expression.</summary>
	public bool FromParent => Kind is EUiLength.Percent or EUiLength.Computed;

	/// <summary>A share's or a computed expression's figure, given the parent's inner size less its gaps.</summary>
	public double Of(double parentInner) => Kind == EUiLength.Percent ? Value / 100 * parentInner : Compute?.Invoke(parentInner) ?? Value;

	public override string ToString() => Kind switch
	{
		EUiLength.Fixed => Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
		EUiLength.Percent => Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "%",
		_ => Kind.ToString().ToLowerInvariant(),
	};
}
