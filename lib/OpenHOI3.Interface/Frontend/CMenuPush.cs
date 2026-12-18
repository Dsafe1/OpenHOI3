using System;

namespace OpenHOI3.Interface.Frontend;

/// <summary>
/// The slow push of a mod's main menu scene (<c>docs/mechanics/frontendlook.md</c>, section 4.2): the layers drawn from their
/// own size to <i>push</i> times it over <i>push time</i> seconds and back as slowly, eased at both ends - a half cosine.
/// </summary>
public static class CMenuPush
{
	public static float Scale(float push, float pushTime, double seconds)
	{
		if (push <= 1f || pushTime <= 0f)
		{
			return 1f;
		}
		double phase = seconds / pushTime * Math.PI;
		return 1f + (push - 1f) * (float)(0.5 - 0.5 * Math.Cos(phase));
	}
}
