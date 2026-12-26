namespace OpenHOI3.Interface.Ui.Groups;

/// <summary>
/// How the in-game interface's plane stands at a moment (<c>docs/mechanics/uilanguage.md</c>, section 15.3): turned about
/// the screen's horizontal line - positive, the top coming nearer - and about its vertical line - positive, the right going
/// away - brought nearer by a share of its size, and moved so many units. At <see cref="Rest"/> it is the screen.
/// </summary>
public readonly record struct CUiPlanePose(double Pitch, double Yaw, double Push, double X, double Y)
{
	public static readonly CUiPlanePose Rest = default;
}
