using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Sound;

namespace OpenHOI3.Tests.Interface;

/// <summary>The volumes of single sounds on the options' Audio tab: <c>docs/mechanics/gameoptions.md</c>, section 3.</summary>
public class SoundVolumeRowsTests
{
	private sealed class CSounds : ISoundVolumes
	{
		public Dictionary<string, int> Set { get; } = new(StringComparer.OrdinalIgnoreCase);

		public IReadOnlyList<string> Names { get; } = new[] { "bomb_1", "bomb_2", "click", "horn", "ding" };

		public int Volume(string name) => Set.GetValueOrDefault(name, 100);

		public void SetVolume(string name, int percent) => Set[name] = Math.Clamp(percent, 0, 100);

		public bool Try(string name) => Volume(name) > 0;

		public void Stop(string name)
		{
		}

		public bool IsPlaying(string name) => false;
	}

	private const string Groups = """
		sound = { name = "click" pitch = 0.5 }
		sound_group = { title = "AIR" sounds = { Bomb_2 bomb_1 bomb_9 } }
		sound_group = { title = "NOT_HERE" sounds = { splash } }
		sound_group = { title = "INTERFACE" sounds = { click } }
		sound_group = { title = "OTHER" others = yes }
		sound_group = { hidden = yes sounds = { ding } }
		""";

	private static CSoundVolumeRows Rows(CSounds sounds)
	{
		var problems = new List<string>();
		CSoundLooks looks = CSoundLookReader.Parse(Groups, problems.Add);
		Assert.Empty(problems);
		Assert.Equal(0.5f, looks.Find("click")!.Pitch);
		return new CSoundVolumeRows(sounds, looks.Groups);
	}

	[Fact]
	public void The_groups_hold_the_sounds_there_are_and_the_last_what_nobody_named()
	{
		CSoundVolumeRows rows = Rows(new CSounds());
		Assert.Equal(new[] { "AIR: Bomb_2 bomb_1", "INTERFACE: click", "OTHER: horn" }, rows.Groups.Select(group => $"{group.Title}: {string.Join(' ', group.Sounds)}"));
	}

	[Fact]
	public void A_groups_volume_is_its_sounds_average_and_sets_all_of_them()
	{
		var sounds = new CSounds();
		CSoundVolumeRows rows = Rows(sounds);
		CSoundGroup air = rows.Groups[0];
		rows.Set("bomb_1", 25);
		Assert.Equal(63, rows.Volume(air));
		Assert.False(rows.IsFull(air));
		Assert.False(rows.AllFull);
		rows.Set(air, 40);
		Assert.Equal((40, 40, 40), (rows.Volume(air), sounds.Volume("bomb_1"), sounds.Volume("bomb_2")));
		rows.ResetAll();
		Assert.True(rows.AllFull);
	}

	[Fact]
	public void Leaving_the_options_puts_back_what_the_volumes_were()
	{
		var sounds = new CSounds();
		CSoundVolumeRows rows = Rows(sounds);
		rows.PutBack();
		Assert.Empty(sounds.Set);
		rows.Set("click", 30);
		rows.Remember();
		rows.Set("click", 0);
		rows.Set("horn", 5);
		rows.PutBack();
		Assert.Equal((30, 100), (rows.Volume("click"), rows.Volume("horn")));
	}

	[Fact]
	public void A_sound_is_called_by_its_text_or_as_its_file_calls_it()
	{
		Assert.Equal("Button click", CSoundVolumeRows.Title("click", key => key == "OPENHOI_WIN_SOUND_CLICK" ? "Button click" : null));
		Assert.Equal("horn", CSoundVolumeRows.Title("horn", _ => null));
	}
}
