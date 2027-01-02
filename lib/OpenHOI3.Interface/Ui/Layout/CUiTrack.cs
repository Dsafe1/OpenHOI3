namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// A grid's column or row (<c>docs/mechanics/uilanguage.md</c>, section 10.1): fixed, <c>fit</c> or <c>fill</c> - a star
/// track, sharing room by its <c>grow</c> - with a least and a most; a <c>columns</c> set's names it so a child's
/// <c>col</c> finds it, and says how its cells' children stand across it.
/// </summary>
public sealed record CUiTrack(CUiLength Length)
{
	public string Name { get; init; } = "";

	public double Least { get; init; }

	public double Most { get; init; } = double.PositiveInfinity;

	public double Grow { get; init; } = 1;

	/// <summary>Where a child stands across it, where the child says nothing.</summary>
	public EUiAlign Align { get; init; } = EUiAlign.Start;

	/// <summary>Its size, once laid out.</summary>
	public double Size { get; internal set; }

	/// <summary>Its start within the grid's inner rectangle, once laid out.</summary>
	public double Start { get; internal set; }
}
