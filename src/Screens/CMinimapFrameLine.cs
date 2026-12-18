using Godot;

namespace OpenHOI3.Screens;

/// <summary>
/// The minimap's frame: a white, opaque line a pixel wide along its sides, as the original's line object draws it
/// (<c>reversing/findings/FINDINGS-minimap.md</c>, section 2), cut at the picture's edges. It lets the mouse through.
/// The line is a hairline, one pixel of the screen whatever the canvas is scaled by: a line a canvas unit wide, scaled
/// below one, fell between the pixels and left a side undrawn.
/// </summary>
public partial class CMinimapFrameLine : Control
{
	private Vector2[] _segments = System.Array.Empty<Vector2>();

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	/// <summary>The sides to draw, as pairs of end points.</summary>
	public void SetSegments(Vector2[] segments)
	{
		_segments = segments;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_segments.Length > 1)
		{
			DrawMultiline(_segments, Colors.White, -1f);
		}
	}
}
