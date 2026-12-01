namespace OpenHOI3.Interface.Input;

/// <summary>
/// Where a window that is dragged goes, as the original's own handler puts it (<c>CFixedWindow::Drag</c>,
/// <c>reversing/findings/FINDINGS-windowdrag.md</c>; <c>docs/mechanics/interface.md</c>, section 7).
///
/// The window is moved by what the mouse moved since the handler last ran, and then held on the screen: its corner
/// first at no less than the screen's own, then its far edges at no more than the screen's. The order shows on a
/// window larger than the screen, which ends with its right and its bottom edge on the screen's and its corner off
/// it. And because it is the step that is added and not the mouse that is followed, a mouse carried past an edge
/// and brought back moves the window off the edge at once - the point held slips along the window.
///
/// The size it is held by is the window's as the original answers it: its background's where it has one, and what
/// its file declares only where it has none. A window whose file declares more than its picture - the brigade
/// card's 1024 by 768 - is held by its picture.
/// </summary>
public static class CWindowDrag
{
	/// <summary>The corner after a step of the mouse, held on a screen whose own corner is at nought.</summary>
	/// <param name="x">The window's corner before the step, from the screen's.</param>
	/// <param name="stepX">How far the mouse moved since the last step.</param>
	/// <param name="width">The window's width: its background's, or its file's with none.</param>
	public static (float X, float Y) Step(float x, float y, float stepX, float stepY, float width, float height,
		float screenWidth, float screenHeight)
	{
		return (Hold(x + stepX, width, screenWidth), Hold(y + stepY, height, screenHeight));
	}

	/// <summary>One coordinate held: at nought where it is nought or less, and then back where the far edge reaches the screen's.</summary>
	public static float Hold(float at, float size, float screen)
	{
		if (at <= 0f)
		{
			at = 0f;
		}
		if (at + size >= screen)
		{
			at = screen - size;
		}
		return at;
	}
}
