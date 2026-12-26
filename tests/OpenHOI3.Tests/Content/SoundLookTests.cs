using System.Collections.Generic;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Tests.Content;

/// <summary>A mod's way with the game's sounds: <c>docs/mechanics/frontendlook.md</c>, section 8.5.</summary>
public class SoundLookTests
{
	[Fact]
	public void A_sound_gives_its_pitch_and_whether_it_is_heard_once()
	{
		var problems = new List<string>();
		CSoundLooks looks = CSoundLookReader.Parse(
			"sound = { name = \"diplomaticoffer\" pitch = 0.6 }\nsound = { name = \"message\" once = yes }", problems.Add);
		Assert.Empty(problems);
		Assert.Equal(0.6f, looks.Find("DiplomaticOffer")!.Pitch, 3);
		Assert.False(looks.Find("diplomaticoffer")!.Once);
		Assert.True(looks.Find("message")!.Once);
		Assert.Equal(1f, looks.Find("message")!.Pitch);
		Assert.Null(looks.Find("click"));
	}

	[Fact]
	public void A_sound_cut_short_ends_in_a_fade_is_quieter_and_muffled()
	{
		// A tenth of a second of a full square wave at 1 kHz, 44.1 kHz mono.
		const int rate = 44100;
		var data = new byte[rate / 10 * 2];
		for (int i = 0; i < data.Length / 2; i++)
		{
			short v = (i / 22) % 2 == 0 ? (short)20000 : (short)-20000;
			data[2 * i] = (byte)v;
			data[2 * i + 1] = (byte)(v >> 8);
		}
		short At(byte[] d, int i) => (short)(d[2 * i] | (d[2 * i + 1] << 8));
		byte[] same = OpenHOI3.Interface.Sound.CSoundShape.Apply16(data, false, rate, 0, 0, 1);
		Assert.Equal(data, same);
		byte[] cut = OpenHOI3.Interface.Sound.CSoundShape.Apply16(data, false, rate, 0.05, 0, 0.5);
		Assert.Equal(rate / 20 * 2, cut.Length);
		Assert.Equal(10000, At(cut, 0));
		Assert.Equal(0, At(cut, cut.Length / 2 - 1) / 400);
		byte[] muffled = OpenHOI3.Interface.Sound.CSoundShape.Apply16(data, false, rate, 0, 200, 1);
		int peak = 0;
		for (int i = rate / 20; i < data.Length / 2; i++)
		{
			peak = System.Math.Max(peak, System.Math.Abs((int)At(muffled, i)));
		}
		Assert.InRange(peak, 1, 3000);
	}

	[Fact]
	public void A_sound_with_no_name_a_pitch_out_of_range_and_a_key_not_known_are_reported()
	{
		var problems = new List<string>();
		CSoundLooks looks = CSoundLookReader.Parse(
			"sound = { pitch = 0.5 }\nsound = { name = \"click\" pitch = 9 loud = yes }\ncolour = red", problems.Add);
		Assert.Equal(1, looks.Count);
		Assert.Equal(4f, looks.Find("click")!.Pitch);
		Assert.Equal(4, problems.Count);
	}
}
