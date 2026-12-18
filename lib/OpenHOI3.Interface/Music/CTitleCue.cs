using System;

namespace OpenHOI3.Interface.Music;

/// <summary>
/// A mod's title music in its parts (<c>docs/mechanics/frontendlook.md</c>, section 3): the loading's part from the start,
/// going back to the intro's loop where the loading reaches the drop; its fade as the loading ends, linear in loudness; the
/// menu's part from the drop; then the whole track round and round.
/// </summary>
public static class CTitleCue
{
	/// <summary>
	/// Where the loading's part plays from, given where the track is: the same, or the intro's loop once it reaches the
	/// drop. Null where it may go on.
	/// </summary>
	public static double? IntroSeek(double position, float drop, float introLoop)
	{
		return drop > 0f && position >= drop ? Math.Min(introLoop, drop) : null;
	}

	/// <summary>The loudness of the loading's part, 1 to 0, so many seconds into its fade.</summary>
	public static float FadeGain(double seconds, float fadeOut)
	{
		return fadeOut <= 0f ? 0f : Math.Clamp(1f - (float)(seconds / fadeOut), 0f, 1f);
	}

	/// <summary>The decibels of a track at the music's volume brought down to a share of its loudness; -80 for nought.</summary>
	public static float Decibels(float volumeDecibels, float gain)
	{
		return gain <= 0.0001f ? -80f : volumeDecibels + 20f * MathF.Log10(gain);
	}
}
