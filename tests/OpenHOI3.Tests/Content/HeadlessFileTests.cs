using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Headless;
using OpenHOI3.Content.Mods;
using OpenHOI3.Content.Rules;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// How a mod sets up a headless game, against <c>docs/mechanics/headless.md</c>, section 6: its
/// <c>common/openhoi_headless.txt</c> found in the mod's folder laid over the install, or a file read from anywhere by
/// <c>setup=</c>; the country it names, the decisions it lists in their order and the answers it gives by an option's name
/// or place; what else it says reported; the command line's own given over it - and that the file has nothing to do with
/// the enhanced mode.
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

	/// <summary>A mod's set-up as BlackICE would write it, a manager country in the chair.</summary>
	private const string Setup = """
		# the manager country takes the player's chair
		player = OMG
		decisions = { Black_ICE Black_ICE_game_start_events }
		answers = {
			48957 = "Normal"
			50163 = "Normal Soviets"
			50179 = 3
		}
		""";

	[Fact]
	public void With_no_file_nobody_is_named_and_nothing_is_set_up()
	{
		foreach (CDirectorySettings settings in new[] { CDirectorySettings.At(_root), WithMod(null) })
		{
			CHeadlessSetup setup = CHeadlessFile.Read(settings);
			Assert.Null(setup.Player);
			Assert.Empty(setup.Decisions);
			Assert.Empty(setup.Answers);
		}
	}

	[Fact]
	public void A_mods_file_sets_up_its_stand_in_and_makes_no_game_an_enhanced_one()
	{
		var warnings = new List<string>();
		CDirectorySettings settings = WithMod(Setup);

		CHeadlessSetup setup = CHeadlessFile.Read(settings, warnings.Add);

		Assert.Empty(warnings);
		Assert.Equal(new CCountryTag("OMG"), setup.Player);
		Assert.Equal(CHeadlessFile.FileName, setup.PlayerFrom);
		Assert.Equal(new[] { "Black_ICE", "Black_ICE_game_start_events" }, setup.Decisions);
		Assert.Equal(new[] { (48957, "Normal"), (50163, "Normal Soviets"), (50179, "3") },
			setup.Answers.Select(pair => (pair.Key, pair.Value)));
		Assert.False(CRulesReader.IsEnhanced(settings));
		// The install alone, under the mod, names nobody.
		Assert.Null(CHeadlessFile.Read(CDirectorySettings.At(_root)).Player);
	}

	[Fact]
	public void What_else_the_file_says_is_reported_and_the_last_country_named_counts()
	{
		var warnings = new List<string>();

		CHeadlessSetup setup = CHeadlessFile.Parse("""
			player = GER
			player = omg
			players = ITA
			player = { OMG }
			player = OMG
			decisions = { Black_ICE taken = yes }
			decisions = { Second }
			decisions = Third
			answers = { 48957 = "Normal" Hard = 2 48957 = 2 50163 = { 1 } }
			""", "test", warnings.Add);

		Assert.Equal(new CCountryTag("OMG"), setup.Player);
		// Two lists read one after the other; an answer given again replaces the first, in its place.
		Assert.Equal(new[] { "Black_ICE", "Second" }, setup.Decisions);
		Assert.Equal(new[] { (48957, "2") }, setup.Answers.Select(pair => (pair.Key, pair.Value)));
		Assert.Equal(7, warnings.Count);
		Assert.Contains(warnings, w => w.Contains("'omg' is not a country's tag"));
		Assert.Contains(warnings, w => w.Contains("'players' is not a key of common/openhoi_headless.txt"));
		Assert.Contains(warnings, w => w.Contains("'player' is not a key of common/openhoi_headless.txt"));
		Assert.Contains(warnings, w => w.Contains("'taken' in decisions is not a decision's name"));
		Assert.Contains(warnings, w => w.Contains("'decisions' is not a key of common/openhoi_headless.txt"));
		Assert.Contains(warnings, w => w.Contains("'Hard' in answers is not an event's id given an option"));
		Assert.Contains(warnings, w => w.Contains("'50163' in answers is not an event's id given an option"));
	}

	[Fact]
	public void The_files_answers_name_an_option_by_its_name_or_its_place()
	{
		CHeadlessSetup setup = CHeadlessFile.Parse(Setup, "test", _ => { });
		var difficulty = new CEvent(isProvinceEvent: false, "events/test.txt", 1) { Id = 48957 };
		var minors = new CEvent(isProvinceEvent: false, "events/test.txt", 2) { Id = 50179 };
		foreach (string name in new[] { "Very Easy", "Easy", "Normal", "Hard" })
		{
			difficulty.Options.Add(new CEventOption { Name = name });
			minors.Options.Add(new CEventOption { Name = name });
		}
		Dictionary<int, string> answers = setup.Answers.ToDictionary(pair => pair.Key, pair => pair.Value);

		Assert.Equal(2, CEventFiring.OptionTold(difficulty, answers[48957]));
		Assert.Equal(2, CEventFiring.OptionTold(minors, answers[50179]));
		Assert.Equal(2, CEventFiring.OptionTold(difficulty, "normal"));
		Assert.Null(CEventFiring.OptionTold(difficulty, "5"));
		Assert.Null(CEventFiring.OptionTold(difficulty, "Grofaz"));
	}

	[Fact]
	public void The_command_line_gives_its_own_over_the_files()
	{
		var warnings = new List<string>();
		CDirectorySettings settings = WithMod(Setup);

		CHeadlessSetup setup = CHeadlessFile.For(settings, new[]
		{
			"player=BOL", "decision=Second", "decision=First", "answer=50163:Hard Soviets", "answer=50165:2", "answer=Normal",
		}, warnings.Add)!;

		Assert.Equal(new CCountryTag("BOL"), setup.Player);
		Assert.Equal("player=BOL", setup.PlayerFrom);
		// The command line's decisions in place of the file's list, in their own order.
		Assert.Equal(new[] { "Second", "First" }, setup.Decisions);
		// Its answers in place of the file's to the same event, beside the file's others.
		Assert.Equal(new[] { (48957, "Normal"), (50163, "Hard Soviets"), (50179, "3"), (50165, "2") },
			setup.Answers.Select(pair => (pair.Key, pair.Value)));
		Assert.Equal("'answer=Normal' is not answer=EVENT:OPTION and is left aside", Assert.Single(warnings));
	}

	[Fact]
	public void None_on_the_command_line_plays_with_nobody_or_takes_no_decision()
	{
		CDirectorySettings settings = WithMod(Setup);

		CHeadlessSetup nobody = CHeadlessFile.For(settings, new[] { "player=none" }, _ => { })!;
		CHeadlessSetup noDecisions = CHeadlessFile.For(settings, new[] { "decision=none" }, _ => { })!;
		CHeadlessSetup alone = CHeadlessFile.For(settings, Array.Empty<string>(), _ => { })!;

		Assert.Null(nobody.Player);
		Assert.Equal(new CCountryTag("OMG"), noDecisions.Player);
		Assert.Empty(noDecisions.Decisions);
		Assert.Equal(new[] { "Black_ICE", "Black_ICE_game_start_events" }, alone.Decisions);
		// The reload check's stand-in is standin=: its player= is a person's and leaves the file's alone.
		CHeadlessSetup reload = CHeadlessFile.For(settings, new[] { "player=GER", "standin=ITA" }, _ => { }, "standin=")!;
		Assert.Equal(new CCountryTag("ITA"), reload.Player);
	}

	[Fact]
	public void A_setup_file_from_anywhere_is_read_in_place_of_the_mods_own()
	{
		var warnings = new List<string>();
		CDirectorySettings settings = WithMod(Setup);
		Write("elsewhere/bolivia.txt", "player = BOL\ndecisions = { Black_ICE }\nanswers = { 48957 = \"Hard\" }\n");
		string elsewhere = Path.Combine(_root, "elsewhere", "bolivia.txt");

		CHeadlessSetup setup = CHeadlessFile.For(settings, new[] { "setup=" + elsewhere, "answer=50179:1" }, warnings.Add)!;

		Assert.Empty(warnings);
		Assert.Equal(new CCountryTag("BOL"), setup.Player);
		Assert.Equal("bolivia.txt", setup.PlayerFrom);
		Assert.Equal(new[] { "Black_ICE" }, setup.Decisions);
		// Nothing of the mod's own file: its file is not read at all.
		Assert.Equal(new[] { (48957, "Hard"), (50179, "1") }, setup.Answers.Select(pair => (pair.Key, pair.Value)));

		Assert.Null(CHeadlessFile.For(settings, new[] { "setup=" + Path.Combine(_root, "missing.txt") }, warnings.Add));
		Assert.Contains("names no file", Assert.Single(warnings));
	}
}
