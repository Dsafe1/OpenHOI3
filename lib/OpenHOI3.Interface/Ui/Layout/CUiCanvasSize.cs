using System;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// The canvas a window of the screen is laid out on (<c>docs/mechanics/uilanguage.md</c>, section 18): the base of 1920 by
/// 1080 shown at the smaller of the two ratios of window to base and widened or heightened to fill it - and, where a mod
/// says how small it may be drawn (<c>least_scale</c>), a smaller base for a window that would shrink it further, so that
/// the canvas loses room there and not size.
/// </summary>
public static class CUiCanvasSize
{
	public const int BaseWidth = 1920;
	public const int BaseHeight = 1080;

	/// <summary>How many of the window's pixels a unit is, before the interface's own scale.</summary>
	public static double Stretch(double width, double height, double least) =>
		Math.Max(least, Math.Min(width / BaseWidth, height / BaseHeight));

	/// <summary>The base for a window: 1920 by 1080, or in its shape as much smaller as the least scale wants.</summary>
	public static (int Width, int Height) Base(int width, int height, double least)
	{
		double ratio = Math.Min((double)width / BaseWidth, (double)height / BaseHeight);
		if (ratio <= 0 || ratio >= least)
		{
			return (BaseWidth, BaseHeight);
		}
		return ((int)Math.Round(BaseWidth * ratio / least), (int)Math.Round(BaseHeight * ratio / least));
	}
}
