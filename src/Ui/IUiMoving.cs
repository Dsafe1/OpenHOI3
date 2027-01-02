namespace OpenHOI3.Ui;

/// <summary>
/// What the one animator advances (<see cref="CUiAnimator"/>): a node of the interface language's - a window's surface, a
/// list's rail - asked each frame while something of it moves.
/// </summary>
public interface IUiMoving
{
	/// <summary>The frame's work by the wall's clock; answers whether anything of it still moves.</summary>
	bool Resolve(double now);
}
