namespace OpenHOI3.Interface.Ui;

/// <summary>
/// Four lengths, one for each side, as <c>pad</c> and <c>margin</c> are written (<c>docs/mechanics/uilanguage.md</c>,
/// section 7): upper, right, lower, left - the order the files give them in.
/// </summary>
public readonly record struct CUiEdges(double Top, double Right, double Bottom, double Left)
{
	public static readonly CUiEdges None = new(0, 0, 0, 0);

	public static CUiEdges All(double each) => new(each, each, each, each);

	/// <summary>Left and right together.</summary>
	public double Across => Left + Right;

	/// <summary>Upper and lower together.</summary>
	public double Down => Top + Bottom;
}
