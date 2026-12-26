using System;

namespace OpenHOI3.Interface.Sound;

/// <summary>
/// A sound reworked the way a mod's <c>interface/openhoi/sounds.txt</c> asks (<c>docs/mechanics/frontendlook.md</c>,
/// section 8.5), on its sixteen-bit samples, once as it is loaded: cut short with a fade so that it does not click off,
/// muffled by a low-pass, and made quieter. Ours, an enhanced game's.
/// </summary>
public static class CSoundShape
{
	/// <summary>How long the fade at a cut is, in seconds.</summary>
	public const double CutFade = 0.06;

	/// <summary>
	/// The samples - little-endian sixteen-bit, one or two channels interleaved, at the rate - cut after
	/// <paramref name="seconds"/> (none where nought or more than they last), low-passed at <paramref name="muffleHz"/>
	/// by two one-pole filters in a row (none where nought) and multiplied by <paramref name="gain"/>.
	/// </summary>
	public static byte[] Apply16(byte[] data, bool stereo, int rate, double seconds, double muffleHz, double gain)
	{
		int channels = stereo ? 2 : 1;
		int frames = data.Length / (2 * channels);
		int kept = seconds > 0 && rate > 0 ? Math.Min(frames, (int)Math.Round(seconds * rate)) : frames;
		int fade = seconds > 0 && kept < frames ? Math.Min(kept, (int)Math.Round(CutFade * rate)) : 0;
		// The filter's share of a step: 1 - e^(-2 pi f / rate), the one-pole low-pass's own.
		double k = muffleHz > 0 && rate > 0 ? 1.0 - Math.Exp(-2.0 * Math.PI * muffleHz / rate) : 1.0;
		var output = new byte[kept * 2 * channels];
		var first = new double[channels];
		var second = new double[channels];
		for (int frame = 0; frame < kept; frame++)
		{
			double tail = fade > 0 && frame >= kept - fade ? (kept - frame) / (double)fade : 1.0;
			for (int c = 0; c < channels; c++)
			{
				int at = (frame * channels + c) * 2;
				double sample = (short)(data[at] | (data[at + 1] << 8));
				first[c] += (sample - first[c]) * k;
				second[c] += (first[c] - second[c]) * k;
				double value = second[c] * gain * tail;
				short written = (short)Math.Clamp(Math.Round(value), short.MinValue, short.MaxValue);
				output[at] = (byte)written;
				output[at + 1] = (byte)(written >> 8);
			}
		}
		return output;
	}
}
