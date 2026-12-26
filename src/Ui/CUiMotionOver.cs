using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Ui;

/// <summary>
/// What a window's motion lays over all of it (<c>docs/mechanics/uilanguage.md</c>, section 14), in the shape of its plate: a
/// <c>flash</c>'s colour, what covers what a <c>reveal</c> uncovers, and the line a <c>shut</c> closes it into, drawn as
/// high on the screen however far the window is squeezed. The window's last child while there is any of it, and hidden
/// otherwise.
/// </summary>
public partial class CUiMotionOver : Control
{
	/// <summary>How far a reveal has come when what covers its words begins to thin.</summary>
	private const double Thins = 0.35;

	/// <summary>How far the line a window is shut into runs past its sides, and its light.</summary>
	private const float LinePast = 10f, LightPast = 6f;

	/// <summary>How much lower that light is where the line has drawn together to its point.</summary>
	private const double PointLower = 0.6;

	private CUiAnimFrame _frame = CUiAnimFrame.Rest;
	private Vector2[] _plate = System.Array.Empty<Vector2>();
	private float _level;
	private float _squeezed = 1f;

	public CUiMotionOver()
	{
		Name = "UiMotionOver";
		MouseFilter = MouseFilterEnum.Ignore;
	}

	/// <summary>Whether a moment of a motion lays anything over the window.</summary>
	public static bool Has(CUiAnimFrame frame) =>
		frame.FlashStrength > 0 || frame.Shut > 0 || (frame.Reveal < 1 && frame.RevealColour.A > 0);

	/// <param name="plate">The outline of the window's plate, in its coordinates.</param>
	/// <param name="level">The level it is shut on.</param>
	/// <param name="squeezed">How much of its height the window is drawn at.</param>
	public void Show(CUiAnimFrame frame, IEnumerable<System.Numerics.Vector2> plate, float level, float squeezed)
	{
		_frame = frame;
		_plate = plate.Select(point => new Vector2(point.X, point.Y)).ToArray();
		_level = level;
		_squeezed = squeezed;
		Visible = true;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_plate.Length < 3)
		{
			return;
		}
		if (_frame.Reveal < 1 && _frame.RevealColour.A > 0)
		{
			double left = 1 - System.Math.Clamp((_frame.Reveal - Thins) / (1 - Thins), 0, 1);
			DrawColoredPolygon(_plate, Of(_frame.RevealColour.TimesAlpha(left)));
		}
		if (_frame.Flash is { } flash && _frame.FlashStrength > 0)
		{
			DrawColoredPolygon(_plate, Of(flash.TimesAlpha(_frame.FlashStrength)));
		}
		if (_frame.Shut > 0)
		{
			float left = _plate.Min(point => point.X), right = _plate.Max(point => point.X);
			(double width, CUiRgba colour, double glow, CUiRgba light) = _frame.ShutLine;
			float line = (float)width / _squeezed, lit = (float)(glow * (1 - PointLower * _frame.ShutPoint)) / _squeezed;
			DrawRect(new Rect2(left - LightPast, _level - lit / 2f, right - left + 2f * LightPast, lit), Of(light.TimesAlpha(_frame.Shut)));
			DrawRect(new Rect2(left - LinePast, _level - line / 2f, right - left + 2f * LinePast, line), Of(colour.TimesAlpha(_frame.Shut)));
		}
	}

	private static Color Of(CUiRgba colour) => new((float)colour.R, (float)colour.G, (float)colour.B, (float)colour.A);
}
