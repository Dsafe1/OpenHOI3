using System;
using System.Globalization;
using OpenHOI3.Content.Settings;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The interface's scale, ours: how large everything an interface file declares is drawn. 1 is an interface file's
/// pixel as one unit of a canvas 1080 high, whatever the screen - the engine with no setting
/// (<c>docs/compatibility.md</c>, entry 2); 0.5 on a screen 2160 high is the original's pixel for pixel. The game
/// options' Video tab chooses it with a slider a mod declares (<see cref="CUiScaleRow"/>; entry 37), in steps of a
/// twentieth. See <c>docs/mechanics/gameoptions.md</c>, section 3.
/// </summary>
public static class CUiScale
{
	public const float Least = CEnhancedSettings.LeastUiScale;

	public const float Most = CEnhancedSettings.MostUiScale;

	/// <summary>The slider's step: five in a hundred.</summary>
	public const float Step = 0.05f;

	/// <summary>A scale held to the range and to the nearest step.</summary>
	public static float Held(float scale)
	{
		if (float.IsNaN(scale))
		{
			return 1f;
		}
		return Math.Clamp(MathF.Round(scale / Step) / MathF.Round(1f / Step), Least, Most);
	}

	/// <summary>A scale in whole hundredths, as the row writes it: 85.</summary>
	public static int Percent(float scale) => (int)MathF.Round(Held(scale) * 100f);

	/// <summary>What the slider stands at as the row writes it, which nothing else shows before Apply: <c>85%</c>.</summary>
	public static string Value(float scale) => Percent(scale).ToString(CultureInfo.InvariantCulture) + "%";

	/// <summary>A scale as a slider's thousandths.</summary>
	public static CFixedPoint Fixed(float scale) => new((long)MathF.Round(scale * CFixedPoint.Scale));
}
