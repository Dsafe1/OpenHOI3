using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.UiCheck;

/// <summary>
/// A screen the check lays every window out for (<c>docs/uicheck.md</c>, section 3): its size in pixels and the player's
/// interface scale. The canvas is the client's: <c>project.godot</c>'s base of 1920 by 1080, stretched as
/// <c>canvas_items</c> with the aspect <c>expand</c> - shown at the smaller of the two ratios of screen to base, and widened
/// or heightened to fill the screen at it - then divided by the interface scale (<c>gameoptions.md</c>, section 3).
/// <see cref="PixelScale"/> is canvas units to the screen's pixels, by which layout rounds edges and the least text size is judged.
/// </summary>
internal sealed record CUiCheckShape(int ScreenWidth, int ScreenHeight, double InterfaceScale)
{
	/// <summary>The least the mod lets the canvas be shrunk by (<c>least_scale</c>, uilanguage.md, section 18); nought where it says nothing.</summary>
	public double LeastScale { get; init; }

	/// <summary>The screens tried where <c>shapes=</c> does not say: 16:9 at two sizes, 21:9, 16:10 and 5:4.</summary>
	public static readonly (int Width, int Height)[] DefaultScreens =
	{
		(1920, 1080), (1366, 768), (2560, 1080), (1680, 1050), (1280, 1024),
	};

	/// <summary>The interface scale each screen is tried at where <c>scales=</c> does not say: as it comes.</summary>
	public static readonly double[] DefaultScales = { 1 };

	/// <summary>
	/// What is tried beside them where neither <c>shapes=</c> nor <c>scales=</c> says: the least the slider gives, on a screen it is
	/// for. On one of a thousand lines half the scale leaves a key half its room and its words no smaller than can be read.
	/// </summary>
	public static readonly CUiCheckShape Large = new(3840, 2160, 0.5);

	/// <summary>The canvas's stretch: the smaller ratio of the screen to the base, or the least the mod allows.</summary>
	public double Stretch => CUiCanvasSize.Stretch(ScreenWidth, ScreenHeight, LeastScale);

	public double PixelScale => Stretch * InterfaceScale;

	public double CanvasWidth => ScreenWidth / PixelScale;

	public double CanvasHeight => ScreenHeight / PixelScale;

	public override string ToString() =>
		$"{ScreenWidth}x{ScreenHeight}" + (InterfaceScale == 1 ? "" : "@" + InterfaceScale.ToString("0.##", CultureInfo.InvariantCulture));

	/// <summary>
	/// <c>1920x1080,1366x768@0.75</c>: each screen at the scale it names, or at each of <paramref name="scales"/>; null with the
	/// reason where one is not a size.
	/// </summary>
	public static List<CUiCheckShape>? Parse(string text, IReadOnlyList<double> scales, out string fault)
	{
		fault = "";
		var shapes = new List<CUiCheckShape>();
		foreach (string part in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
		{
			string size = part;
			double? scale = null;
			int at = part.IndexOf('@');
			if (at >= 0)
			{
				if (!double.TryParse(part[(at + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out double given) || given <= 0)
				{
					fault = $"'{part}': the scale after @ is not a figure above nought";
					return null;
				}
				scale = given;
				size = part[..at];
			}
			string[] sides = size.Split('x', 'X');
			if (sides.Length != 2 || !int.TryParse(sides[0], out int width) || !int.TryParse(sides[1], out int height) || width <= 0 || height <= 0)
			{
				fault = $"'{part}' is not a screen's width and height, as 1920x1080";
				return null;
			}
			foreach (double each in scale is { } one ? new[] { one } : scales)
			{
				shapes.Add(new CUiCheckShape(width, height, each));
			}
		}
		return shapes;
	}
}
