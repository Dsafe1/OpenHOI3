using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content;
using OpenHOI3.Content.Headless;
using OpenHOI3.Content.Mods;
using OpenHOI3.Content.Rules;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// How a mod names the country a headless game is played as, against <c>docs/mechanics/headless.md</c>, section 6: its
/// <c>common/openhoi_headless.txt</c> found in the mod's folder laid over the install, the country it names, what else
/// it says reported - and that the file has nothing to do with the enhanced mode.
/// </summary>
public class HeadlessFileTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-headless-" + Guid.NewGuid().ToString("N"));

	public HeadlessFileTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "tfh", "common"));
		Directory.CreateDirectory(Path.Combine(_root, "Documents"));
	}

	public void Dispose()
	{
		try
		{
			Directory.Delete(_root, recursive: true);
		}
		catch (IOException)
		{
			// A locked file must not fail the test that already passed.
		}
		GC.SuppressFinalize(this);
	}

	private void Write(string relative, string content)
	{
		string path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, content);
	}

	/// <summary>The install with a mod "Manager" laid over it, whose folder holds the file given.</summary>
	private CDirectorySettings WithMod(string? headless)
	{
		Write("tfh/mod/Manager.mod", "name = \"Manager\"\npath = \"tfh/mod/Manager\"\n");
		Directory.CreateDirectory(Path.Combine(_root, "tfh", "mod", "Manager", "common"));
		if (headless is not null)
		{
			Write("tfh/mod/Manager/common/openhoi_headless.txt", headless);
		}
		var warnings = new List<string>();
		IReadOnlyList<CMod> mods = CModReader.Select(_root, Path.Combine(_root, "Documents"), new[] { "mod/Manager.mod" },
			warnings.Add);
		Assert.Empty(warnings);
		return CDirectorySettings.At(_root, mods, Path.Combine(_root, "Documents"));
	}

	[Fact]
	public void With_no_file_nobody_is_named()
	{
		Assert.Null(CHeadlessFile.Player(CDirectorySettings.At(_root)));
		Assert.Null(CHeadlessFile.Player(WithMod(null)));
	}

	[Fact]
	public void A_mods_file_names_its_stand_in_and_makes_no_game_an_enhanced_one()
	{
		var warnings = new List<string>();
		CDirectorySettings settings = WithMod("# the manager country takes the player's chair\nplayer = OMG\n");

		Assert.Equal(new CCountryTag("OMG"), CHeadlessFile.Player(settings, warnings.Add));
		Assert.Empty(warnings);
		Assert.False(CRulesReader.IsEnhanced(settings));
		// The install alone, under the mod, names nobody.
		Assert.Null(CHeadlessFile.Player(CDirectorySettings.At(_root)));
	}

	[Fact]
	public void What_else_the_file_says_is_reported_and_the_last_country_named_counts()
	{
		var warnings = new List<string>();

		CCountryTag? named = CHeadlessFile.Parse("player = GER\nplayer = omg\nplayers = ITA\nplayer = { OMG }\nplayer = OMG\n",
			"test", warnings.Add);

		Assert.Equal(new CCountryTag("OMG"), named);
		Assert.Equal(3, warnings.Count);
		Assert.Contains(warnings, w => w.Contains("'omg' is not a country's tag"));
		Assert.Contains(warnings, w => w.Contains("'players' is not a key of common/openhoi_headless.txt"));
		Assert.Contains(warnings, w => w.Contains("'player' is not a key of common/openhoi_headless.txt"));
	}
}
