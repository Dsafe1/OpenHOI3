using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Tests.Content;

/// <summary>The player's <c>settings.txt</c>, against <c>docs/mechanics/settings.md</c>.</summary>
public class UserSettingsTests : IDisposable
{
	private readonly string _path = Path.Combine(Path.GetTempPath(), "openhoi3-settings-" + Guid.NewGuid().ToString("N") + ".txt");

	public void Dispose()
	{
		File.Delete(_path);
	}

	[Fact]
	public void The_file_s_map_options_and_language_are_read()
	{
		File.WriteAllText(_path, "gui=\n{\nlanguage=l_german\n}\nmapRenderingOptions=\n{\nrenderTrees=no\nalwaysCounters=yes\n"
			+ "counter_distance=250.000000\ncounter_scale=2.000000\n}\nautosave=\"MONTHLY\"\n");
		var warnings = new List<string>();
		CUserSettings settings = CUserSettingsReader.Read(_path, warnings.Add);
		Assert.Equal("l_german", settings.Language);
		Assert.True(settings.AlwaysCounters);
		Assert.Equal(2f, settings.CounterScale);
		Assert.Equal(250f, settings.CounterDistance);
		Assert.Empty(warnings);
	}

	[Fact]
	public void Counters_turned_off_are_reported_as_not_supported_and_no_file_gives_the_defaults()
	{
		File.WriteAllText(_path, "mapRenderingOptions=\n{\nalwaysCounters=no\n}\n");
		var warnings = new List<string>();
		Assert.False(CUserSettingsReader.Read(_path, warnings.Add).AlwaysCounters);
		Assert.Contains("not supported", Assert.Single(warnings));

		CUserSettings none = CUserSettingsReader.Read(_path + ".missing", warnings.Add);
		Assert.Same(CUserSettings.Default, none);
		Assert.Equal(1f, none.CounterScale);
		Assert.Equal(100f, none.CounterDistance);
	}

	[Fact]
	public void A_player_with_no_size_has_the_desktop_s_held_to_the_least_size()
	{
		// settings.md, section 1: the original's constructor takes the primary display's size.
		CUserSettings desktop = CUserSettings.ForDesktop(2560, 1440);
		var warnings = new List<string>();
		CUserSettings none = CUserSettingsReader.Read(_path + ".missing", warnings.Add, desktop);
		Assert.Equal((2560, 1440), (none.Width, none.Height));

		// A file with no size keeps the desktop's; a file's size is its own, held to the least.
		File.WriteAllText(_path, "graphics=\n{\nfullScreen=no\n}\n");
		CUserSettings noSize = CUserSettingsReader.Read(_path, warnings.Add, desktop);
		Assert.Equal((2560, 1440, false), (noSize.Width, noSize.Height, noSize.FullScreen));
		File.WriteAllText(_path, "graphics=\n{\nsize=\n{\nx=800\ny=1200\n}\n}\n");
		CUserSettings own = CUserSettingsReader.Read(_path, warnings.Add, desktop);
		Assert.Equal((1024, 1200), (own.Width, own.Height));
		Assert.Empty(warnings);

		// A desktop under the least size is held to it, and with none known the least size is the default.
		CUserSettings small = CUserSettings.ForDesktop(800, 600);
		Assert.Equal((1024, 768), (small.Width, small.Height));
		Assert.Equal((1024, 768), (CUserSettings.Default.Width, CUserSettings.Default.Height));
	}

	[Fact]
	public void The_port_is_a_key_of_ours_written_only_where_it_is_not_the_default()
	{
		// docs/multiplayer.md, section 13.
		Assert.Equal(19390, CUserSettings.Default.Port);
		Assert.DoesNotContain("openhoi3_port", CUserSettingsWriter.Write(CUserSettings.Default));

		string written = CUserSettingsWriter.Write(CUserSettings.Default with { Port = 20001 });
		Assert.Contains("openhoi3_port=20001\r\n", written);
		File.WriteAllText(_path, written);
		var warnings = new List<string>();
		Assert.Equal(20001, CUserSettingsReader.Read(_path, warnings.Add).Port);
		Assert.Empty(warnings);

		// A number that is no port is passed over.
		File.WriteAllText(_path, "openhoi3_port=70000\n");
		Assert.Equal(19390, CUserSettingsReader.Read(_path, warnings.Add).Port);
	}

	[Fact]
	public void The_outliner_s_sections_are_read_whole_and_with_no_key_are_open_with_the_units()
	{
		File.WriteAllText(_path, "outliner=\n{\n2 3 7 8 9 1 10 }\n");
		Assert.Equal(new[] { 2, 3, 7, 8, 9, 1, 10 }, CUserSettingsReader.Read(_path).Outliner);

		File.WriteAllText(_path, "gui=\n{\nlanguage=l_english\n}\n");
		Assert.Equal(new[] { 10, 4, 5, 6 }, CUserSettingsReader.Read(_path).Outliner);
		Assert.Equal(new[] { 10, 4, 5, 6 }, CUserSettings.Default.Outliner);
	}

	[Fact]
	public void The_log_s_categories_are_read_as_written_and_with_no_key_are_six_ones()
	{
		File.WriteAllText(_path, "categories=\n{\n1 0 1 1 0 1 }\n");
		Assert.Equal(new[] { 1, 0, 1, 1, 0, 1 }, CUserSettingsReader.Read(_path).Categories);

		// The file's own numbers are kept, six noughts too: what they mean is the log's (CMessageLogFilter).
		File.WriteAllText(_path, "categories=\n{\n0 0 0 0 0 0 }\n");
		Assert.Equal(new[] { 0, 0, 0, 0, 0, 0 }, CUserSettingsReader.Read(_path).Categories);

		File.WriteAllText(_path, "gui=\n{\nlanguage=l_english\n}\n");
		Assert.Equal(new[] { 1, 1, 1, 1, 1, 1 }, CUserSettingsReader.Read(_path).Categories);
		Assert.Equal(new[] { 1, 1, 1, 1, 1, 1 }, CUserSettings.Default.Categories);
	}

	[Fact]
	public void Written_in_the_originals_order_and_format_and_read_back_the_same()
	{
		CUserSettings settings = CUserSettings.Default with { Width = 1920, Height = 1080, RefreshRate = 144, MasterVolume = 55f, Autosave = "MONTHLY" };

		string text = CUserSettingsWriter.Write(settings);

		Assert.StartsWith("gui=\r\n{\r\nlanguage=l_english\r\n}\r\ngraphics=\r\n{\r\nsize=\r\n{\r\n\tx=1920\r\n\ty=1080\r\n}\r\n\r\n"
			+ "refreshRate=144\r\nfullScreen=yes\r\nshadows=no\r\nshadowSize=2048\r\nmulti_sampling=0\r\nanisotropic_filtering=0\r\n"
			+ "gamma=50.000000\r\n}\r\nsound_fx_volume=100.000000\r\n", text);
		Assert.Contains("master_volume=55.000000\r\nambient_volume=50.000000\r\nmapRenderingOptions=\r\n{\r\nrenderTrees=yes\r\n", text);
		Assert.EndsWith("autosave=\"MONTHLY\"\r\nsimple=yes\r\nuse_legacy_camera=no\r\ncategories=\r\n{\r\n1 1 1 1 1 1 }\r\n"
			+ "outliner=\r\n{\r\n10 4 5 6 }\r\n", text);
		File.WriteAllText(_path, text);
		Assert.Equal(text, CUserSettingsWriter.Write(CUserSettingsReader.Read(_path) with { Path = null }));
	}

	[Fact]
	public void The_keys_off_their_defaults_are_written_only_then_and_a_small_size_is_raised()
	{
		string plain = CUserSettingsWriter.Write(CUserSettings.Default);
		Assert.DoesNotContain("pause_on_event", plain);
		Assert.DoesNotContain("vsync", plain);
		Assert.DoesNotContain("adapter", plain);

		string off = CUserSettingsWriter.Write(CUserSettings.Default with
		{
			PauseOnEvent = false, Vsync = false, Adapter = 1, DebugMonitor = true, Categories = Array.Empty<int>(),
		});
		Assert.Contains("gamma=50.000000\r\nadapter=1\r\nvsync=no\r\n}\r\n", off);   // debugmonitor only with adapter 0
		Assert.Contains("ambient_volume=50.000000\r\npause_on_event=no\r\n", off);
		Assert.DoesNotContain("categories", off);

		File.WriteAllText(_path, "graphics=\n{\nsize=\n{\nx=800\ny=600\n}\nshadowSize=9000\n}\nautosave=\"SOMETIMES\"\n");
		var warnings = new List<string>();
		CUserSettings read = CUserSettingsReader.Read(_path, warnings.Add);
		Assert.Equal((1024, 768, 4096), (read.Width, read.Height, read.ShadowSize));
		Assert.Equal("YEARLY", read.Autosave);
		Assert.Single(warnings);
	}
}
