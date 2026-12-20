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
