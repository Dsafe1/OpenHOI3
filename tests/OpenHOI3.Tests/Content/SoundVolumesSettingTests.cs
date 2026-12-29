using System.Collections.Generic;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The player's volume of single sounds, <c>sound_volumes</c> in <c>openhoi_settings.txt</c>
/// (<c>docs/mechanics/sound.md</c>, section 9).
/// </summary>
public class SoundVolumesSettingTests
{
	[Fact]
	public void With_none_set_the_file_says_nothing_of_them()
	{
		Assert.Null(CEnhancedSettings.Default.SoundVolumes);
		Assert.DoesNotContain("sound_volumes", CEnhancedSettingsFile.Write(CEnhancedSettings.Default));
		Assert.DoesNotContain("sound_volumes",
			CEnhancedSettingsFile.Write(CEnhancedSettings.Default with { SoundVolumes = new Dictionary<string, int>() }));
	}

	[Fact]
	public void The_volumes_are_read_and_written_back_by_name_beside_the_other_settings()
	{
		var warned = new List<string>();
		CEnhancedSettings read = CEnhancedSettingsFile.Parse(
			"sound_volumes = { land_combat_1 = 40 click = 0 }\ngame_cursors = no\n", "test", warned.Add);
		Assert.Equal(2, read.SoundVolumes!.Count);
		Assert.Equal(40, read.SoundVolumes["LAND_COMBAT_1"]);
		Assert.False(read.GameCursors);
		string written = CEnhancedSettingsFile.Write(read);
		Assert.Contains("sound_volumes = { click = 0 land_combat_1 = 40 }\n", written);
		Assert.Equal(read.SoundVolumes, CEnhancedSettingsFile.Parse(written, "test", warned.Add).SoundVolumes);
		Assert.Empty(warned);
	}

	[Fact]
	public void A_full_volume_is_left_out_and_one_that_is_no_number_is_reported()
	{
		var warned = new List<string>();
		CEnhancedSettings read = CEnhancedSettingsFile.Parse(
			"sound_volumes = { click = 100 error = 300 message = loud ding = 5 }\n", "test", warned.Add);
		Assert.Equal(new Dictionary<string, int> { ["ding"] = 5 }, read.SoundVolumes);
		Assert.Contains("message", Assert.Single(warned));
	}
}
