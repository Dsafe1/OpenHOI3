using System;

namespace OpenHOI3.Interface.Sound;

/// <summary>
/// A sound's <c>pan</c> of <c>sound.sfx</c> as the original's DirectSound takes it (<c>SetPan</c>): -10000 to 10000, in
/// hundredths of a decibel taken off the far side - a positive pan leaves the right channel whole and turns the left down,
/// 10000 silencing it, and a negative one the other way. Applied here to the sound's samples as it is loaded, a mono sound
/// made stereo, so that each side has exactly that gain. See <c>docs/mechanics/sound.md</c>, section 2.
/// </summary>
public static class CSoundPan
{
	public const int Most = 10000;

	/// <summary>The gain of each channel, the near one whole and the far one turned down by a hundredth of a decibel a step.</summary>
	public static (double Left, double Right) Gains(int pan)
	{
		int held = Math.Clamp(pan, -Most, Most);
		double far = Math.Abs(held) == Most ? 0 : Math.Pow(10, -Math.Abs(held) / 2000.0);
		return held > 0 ? (far, 1) : held < 0 ? (1, far) : (1, 1);
	}

	/// <summary>
	/// Sixteen-bit samples, little-endian, mono or stereo interleaved, as stereo with each side at its gain - each sample
	/// rounded to the nearest whole.
	/// </summary>
	public static byte[] Apply16(byte[] data, bool stereo, int pan)
	{
		(double left, double right) = Gains(pan);
		int frames = data.Length / (stereo ? 4 : 2);
		var result = new byte[frames * 4];
		for (int frame = 0; frame < frames; frame++)
		{
			short l = BitConverter.ToInt16(data, frame * (stereo ? 4 : 2));
			short r = stereo ? BitConverter.ToInt16(data, frame * 4 + 2) : l;
			Write(result, frame * 4, l * left);
			Write(result, frame * 4 + 2, r * right);
		}
		return result;
	}

	private static void Write(byte[] into, int at, double value)
	{
		short sample = (short)Math.Clamp(Math.Round(value), short.MinValue, short.MaxValue);
		into[at] = (byte)sample;
		into[at + 1] = (byte)(sample >> 8);
	}
}
