namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// A transform begun or ended (<c>docs/mechanics/uilanguage.md</c>, section 19.1): what follows moved, scaled about a point
/// and turned about it by degrees - a lift, a state's scale, a free child's turn, an animation's frame.
/// </summary>
public sealed record CUiDrawTransform(int Node, bool Push) : CUiDrawCommand(Node)
{
	public double Dx { get; init; }

	public double Dy { get; init; }

	public double Scale { get; init; } = 1;

	public double Turn { get; init; }

	public (double X, double Y) About { get; init; }
}
