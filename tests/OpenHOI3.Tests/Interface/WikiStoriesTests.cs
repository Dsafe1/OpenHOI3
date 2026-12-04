using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Stories;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The story sifter (<c>docs/mechanics/wiki.md</c>, section 4b): each pattern's match in a record written for it, told
/// with its figures and its rule; a near miss of each left out; the main page's hooks and developing stories, the unusual
/// battles, a story's section on the page it is about, and a mod's stories through <see cref="IModWiki"/>.
/// </summary>
public class WikiStoriesTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Sov = new("SOV");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"SOV" => "Soviet Union",
		"GER_ADJ" => "German",
		"SOV_ADJ" => "Soviet",
		"BATTLE_OF" => "Battle of",
		"battleship" => "Battleship",
		"submarine" => "Submarine",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>An hour of 1941, a day of the year from 1 January.</summary>
	private static long Day(int day, int hour = 0) => ((long)new CDate(1941, 1, 1).DayNumber + day) * CGameState.HoursPerDay + hour;

	/// <summary>
	/// Germany against the Soviet Union from 1 January 1941, read on 1 January 1942. The Soviet 7th Rifle Division (10)
	/// loses Kiev, the Soviet capital, to the 1. Panzer-Division (20) on day 12, is brought from 10,000 men to 800 and back
	/// to 9,000 with its brigades unchanged, and retakes Kiev on day 102, 90 days later; Kiev changes hands twice more. The
	/// 2. Panzer-Division (30) wins four battles at Minsk, loses the fifth and is destroyed two days after. A German
	/// submarine sinks the battleship Marat; the battleship Oktyabrskaya Revolutsiya is hit in twenty battles and never
	/// sunk. A Minsk pocket holds the last month of the year.
	/// </summary>
	private static CGameState Game(int returnDay = 102, long lowStrength = 8_000)
	{
		var battleship = new CSubUnitType("battleship", EUnitBranch.Naval);
		battleship.Flags["capital"] = true;
		var submarine = new CSubUnitType("submarine", EUnitBranch.Naval);
		submarine.Flags["capital"] = false;
		var state = new CGameState(new CDate(1942, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Kiev", isSea: false) { Owner = Sov, Controller = Sov },
				new CProvince(3, "Minsk", isSea: false) { Owner = Sov, Controller = Sov },
				new CProvince(4, "Black Sea", isSea: true),
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Sov, Name = "Soviet Union", DefinitionFile = "", Capital = 2 },
			})
		{
			SubUnitTypes = new Dictionary<string, CSubUnitType>(StringComparer.OrdinalIgnoreCase) { ["battleship"] = battleship, ["submarine"] = submarine },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Barbarossa");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Sov);
		state.Wars.Add(war);
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		var rows = new List<(string Table, long Hour, int[] Figures)>();
		void Row(string table, long hour, params int[] figures) => rows.Add((table, hour, figures));
		int ger = Of("GER"), sov = Of("SOV");
		void Battle(int number, ECombatKind kind, int province, long from, long to, int winner, (int Unit, int Owner, int Side)[] units, int weather = 0, int night = 0)
		{
			Row("battle_started", from, number, (int)kind, province, 30_000, 20_000, weather, 0, 0, 0, night, 0, 100, 100);
			foreach (int country in units.Select(u => u.Owner).Distinct())
			{
				Row("battle_country", to, number, country, units.First(u => u.Owner == country).Side);
			}
			foreach (var u in units)
			{
				Row("battle_unit", to, number, u.Unit, u.Owner, u.Side, 0, 0, 0, 0, 0, 100);
			}
			Row("battle_ended", to, number, (int)kind, province, 0, 0, winner, 0, 0, 1, weather, 0, night);
		}

		Row("unit_created", Day(0), 10, sov, (int)EUnitKind.Division, 2, Of("infantry_brigade"), Of("7th Rifle Division"), 0);
		Row("unit_created", Day(0), 20, ger, (int)EUnitKind.Division, 1, Of("armor_brigade"), Of("1. Panzer-Division"), 0);
		Row("unit_created", Day(0), 30, ger, (int)EUnitKind.Division, 1, Of("armor_brigade"), Of("2. Panzer-Division"), 0);
		Row("unit_created", Day(0), 40, sov, (int)EUnitKind.Division, 3, Of("infantry_brigade"), Of("Minsk Rifles"), 0);
		Row("unit_created", Day(0), 50, ger, (int)EUnitKind.Navy, 1, Of("submarine"), Of("1. U-Flottille"), 0);
		Row("unit_created", Day(0), 60, sov, (int)EUnitKind.Navy, 4, Of("battleship"), Of("Black Sea Fleet"), 0);
		Row("brigade_created", Day(0), 500, 50, ger, Of("submarine"), Of("U-47"));
		Row("brigade_created", Day(0), 600, 60, sov, Of("battleship"), Of("Marat"));
		Row("brigade_created", Day(0), 601, 60, sov, Of("battleship"), Of("Oktyabrskaya Revolutsiya"));

		// Kiev lost on day 12 in a snowstorm by night; retaken on the return day; twice more.
		Battle(101, ECombatKind.Land, 2, Day(10), Day(12), 1, new[] { (20, ger, 1), (10, sov, 2) }, weather: 6, night: 1);
		Row("province_controller", Day(12), 2, sov, ger);
		Row("unit_moved", Day(12), 20, 2);
		Battle(102, ECombatKind.Land, 2, Day(returnDay - 2), Day(returnDay), 1, new[] { (10, sov, 1), (20, ger, 2) });
		Row("province_controller", Day(returnDay), 2, ger, sov);
		Row("unit_moved", Day(returnDay), 10, 2);
		Row("province_controller", Day(150), 2, sov, ger);
		Row("province_controller", Day(200), 2, ger, sov);

		// The 7th Rifle Division's months: 10,000 men, 800, 9,000.
		Row("unit_month", Day(31), 10, sov, 100_000, 2, 0, 0, 0, 0);
		Row("unit_month", Day(59), 10, sov, (int)lowStrength, 2, 0, 0, 0, 0);
		Row("unit_month", Day(90), 10, sov, 90_000, 2, 0, 0, 0, 0);

		// The 2. Panzer-Division's four wins at Minsk and its last battle, lost; destroyed two days after.
		for (int i = 0; i < 4; i++)
		{
			Battle(103 + i, ECombatKind.Land, 3, Day(20 + 20 * i), Day(21 + 20 * i), 1, new[] { (30, ger, 1), (40, sov, 2) });
		}
		Battle(107, ECombatKind.Land, 3, Day(110), Day(111), 2, new[] { (30, ger, 1), (40, sov, 2) });
		Row("unit_removed", Day(113), 30, ger, 3, (int)EUnitRemoval.NoRetreat, 0);

		// At sea: U-47 sinks the Marat out of any battle; the Oktyabrskaya Revolutsiya hit in twenty battles.
		Row("ship_sunk", Day(120), 600, sov, Of("battleship"), 500, 0);
		for (int i = 0; i < CWikiAfloatPattern.LeastBattles; i++)
		{
			int number = 201 + i;
			Battle(number, ECombatKind.Naval, 4, Day(130 + 9 * i), Day(130 + 9 * i, 6), 1, new[] { (50, ger, 1), (60, sov, 2) });
			Row("ship_hit", Day(130 + 9 * i, 6), number, 50, 601);
		}

		// The Minsk pocket, formed on day 330 and holding.
		Row("pocket_started", Day(337), 1, sov, ger, 1, 3, 1, 2, 20_000, 0, (int)Day(330));

		foreach (var row in rows.OrderBy(r => r.Hour))
		{
			record.TableNamed(row.Table)!.Add(row.Hour, row.Figures);
		}
		return state;
	}

	private static CWiki Wiki() => new(Localise) { Rotation = null };

	private static CWikiRecord Record(CGameState state) => new(state, new CWikiWords(Localise));

	private static CWikiStory One(CGameState state, string pattern) => Record(state).Stories.Found.Single(p => p.Key.Key == pattern).Value.Single(s => !s.Open || pattern == "afloat");

	[Fact]
	public void A_division_back_where_it_was_driven_out_is_a_return()
	{
		CWikiStory story = One(Game(), "return");
		Assert.Equal("Return of the 7th Rifle Division to Kiev", story.Title);
		Assert.Equal("the 7th Rifle Division, driven out of Kiev on 13 January 1941, took it back 90 days later", Says(story.Hook));
		Assert.Contains("On 13 April 1941, 90 days later, the division moved back into Kiev as the Soviet Union took it from Germany.", Says(CWikiStoryPage.Paragraph(story)));
		// Back within the month is the ebb and flow of a front, not a return.
		Assert.Empty(Record(Game(returnDay: 40)).Stories.Found.Single(p => p.Key.Key == "return").Value);
	}

	[Fact]
	public void A_division_brought_back_from_a_tenth_of_its_strength_is_rebuilt()
	{
		CWikiStory story = One(Game(), "rebuilt");
		Assert.Equal("the 7th Rifle Division, down to 800 men on 1 March 1941, was rebuilt and fought again", Says(story.Hook));
		Assert.StartsWith("The 7th Rifle Division had 10,000 men on 1 February 1941. By 1 March 1941 it was down to 800 men", Says(CWikiStoryPage.Paragraph(story)));
		// A fall to a little more than a tenth is none.
		Assert.Empty(Record(Game(lowStrength: 10_001)).Stories.Found.Single(p => p.Key.Key == "rebuilt").Value);
	}

	[Fact]
	public void A_division_beaten_only_in_its_last_battle_is_undefeated_until_the_last()
	{
		CWikiStory story = One(Game(), "undefeated");
		Assert.Equal("Last battle of the 2. Panzer-Division", story.Title);
		Assert.Contains("fought four battles without a defeat", Says(story.Hook));
		Assert.EndsWith("and was destroyed with no way to retreat two days later", Says(story.Hook));
		Assert.Contains("fought four battles and won every one.", Says(CWikiStoryPage.Paragraph(story)));
	}

	[Fact]
	public void A_capital_ship_sunk_by_a_smaller_ship_and_a_ship_hit_twenty_times_are_told()
	{
		CGameState state = Game();
		CWikiStory sunk = One(state, "giant-killers");
		Assert.Equal("Sinking of the Marat", sunk.Title);
		Assert.Equal("the U-47 (Submarine) sank the Marat (Battleship)", Says(sunk.Hook));
		Assert.Contains("It is the only ship of its type the record has seen sunk by a ship of the type Submarine.", Says(CWikiStoryPage.Paragraph(sunk)));
		CWikiStory afloat = One(state, "afloat");
		Assert.Equal("the Oktyabrskaya Revolutsiya (Battleship) was hit in 20 battles and never sunk", Says(afloat.Hook));
	}

	[Fact]
	public void A_capital_that_changed_hands_four_times_is_told_with_each_change()
	{
		CWikiStory story = One(Game(), "capitals");
		Assert.Equal("Kiev, the capital of the Soviet Union, has changed hands four times", Says(story.Hook));
		Assert.Equal(4, story.Sections.Single().Blocks.Single().Timeline!.Entries.Count);
	}

	[Fact]
	public void The_main_page_draws_its_hooks_from_the_stories_and_shows_what_is_still_open()
	{
		CGameState state = Game();
		CWikiPage main = Wiki().Page(state, CWikiAddress.Main)!;
		var know = main.Sections.Single(s => s.Heading == "Did you know…").Blocks.First(b => b.List is not null).List!.Items.Select(Says).ToList();
		// Drawn by no generator: the first patterns' latest stories, each a question.
		Assert.Equal("… that the 7th Rifle Division, down to 800 men on 1 March 1941, was rebuilt and fought again?", know[0]);
		Assert.StartsWith("… that the 7th Rifle Division, driven out of Kiev", know[1]);
		// The words that lead to a story are in bold, a link to it.
		Assert.Contains(main.Sections.SelectMany(s => s.Blocks).Where(b => b.List is not null).SelectMany(b => b.List!.Items).SelectMany(i => i),
			run => run.Bold && run.Link is { Kind: EWikiKind.Story } link && link.Id == "return/10-2-" + Day(102) / CGameState.HoursPerDay);
		var developing = main.Sections.Single(s => s.Heading == "Developing stories").Blocks.Single().List!.Items.Select(Says).ToList();
		long days = CWikiRecord.Days(Day(330), state.TotalHours);
		Assert.Equal($"Minsk pocket: two divisions cut off for {days} days", developing[0]);
	}

	[Fact]
	public void A_drawn_main_page_still_takes_one_hook_of_a_pattern()
	{
		var wiki = new CWiki(Localise) { Rotation = new Random(7) };
		CWikiPage main = wiki.Page(Game(), CWikiAddress.Main)!;
		var hooks = main.Sections.Single(s => s.Heading == "Did you know…").Blocks.First(b => b.List is not null).List!.Items
			.Where(i => i.Any(run => run.Bold)).ToList();
		Assert.Equal(3, hooks.Count);
		Assert.Equal(3, hooks.Select(i => i.First(run => run.Bold).Link!.Value.Id.Split('/')[0]).Distinct().Count());
	}

	[Fact]
	public void A_story_has_a_page_with_its_rule_and_a_section_on_the_page_it_is_about()
	{
		CGameState state = Game();
		CWiki wiki = Wiki();
		CWikiStory story = One(state, "return");
		CWikiPage page = wiki.Page(state, story.Address)!;
		Assert.Equal("Return of the 7th Rifle Division to Kiev", page.Title);
		Assert.Contains("thirty days or more later", page.Sections.Single(s => s.Heading == "Notes").Blocks.Single().Note);
		CWikiPage unit = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "10"))!;
		var section = unit.Sections.Single(s => s.Heading == story.Title);
		Assert.Equal("Main article: Return of the 7th Rifle Division to Kiev", Says(section.Blocks[0].Paragraph!));
		Assert.NotNull(section.Blocks.Last().Note);
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Story, "return/nothing")));
		Assert.Equal(new CWikiAddress(EWikiKind.Stories, ""), CWikiAddress.Parse("wiki://stories"));
	}

	[Fact]
	public void Each_pattern_names_pages_of_the_kinds_it_says_and_a_page_is_told_what_the_whole_sift_tells_it()
	{
		CGameState state = Game();
		CWikiRecord whole = Record(state);
		var stories = whole.Stories.Found.SelectMany(p => p.Value).Where(s => s.Pattern.OnSubjectPages).ToList();
		Assert.NotEmpty(stories);
		foreach (CWikiStory story in stories)
		{
			Assert.All(story.Subjects, subject => Assert.Contains(subject.Kind, story.Pattern.SubjectKinds ?? new[] { subject.Kind }));
		}
		// A page asks only the patterns that can name it, on a record read afresh: the same stories as the whole sift's.
		foreach (CWikiAddress subject in stories.SelectMany(s => s.Subjects).Distinct())
		{
			Assert.Equal(stories.Where(s => s.Subjects.Contains(subject)).Select(s => s.Address),
				Record(state).Stories.About(subject).Select(s => s.Address));
		}
	}

	[Fact]
	public void A_page_made_for_a_preview_sifts_no_stories_and_the_whole_page_tells_them()
	{
		CGameState state = Game();
		CWiki wiki = Wiki();
		CWikiStory story = One(state, "return");
		var address = new CWikiAddress(EWikiKind.Unit, "10");
		CWikiMaking preview = wiki.Prepare(state, address);
		preview.Preview = true;
		wiki.Make(preview);
		Assert.DoesNotContain(wiki.Finish(preview)!.Sections, s => s.Heading == story.Title);
		CWikiMaking whole = wiki.Prepare(state, address);
		wiki.Make(whole);
		Assert.Contains(wiki.Finish(whole)!.Sections, s => s.Heading == story.Title);
	}

	[Fact]
	public void A_battle_no_other_matches_is_an_unusual_article_told_by_count()
	{
		CGameState state = Game();
		var unusual = Record(state).Stories.Unusual;
		var kiev = unusual.Single(u => u.Battle == 101);
		Assert.Equal("won by its attackers in snow", Says(kiev.Words));
		CWikiPage page = Wiki().Page(state, new CWikiAddress(EWikiKind.Stories, CWikiStories.UnusualKey))!;
		Assert.StartsWith($"Of the {kiev.Of} land battles fought to their end", Says(page.Lead));
	}

	/// <summary>A mod's pattern, answered as its Lua would: one story about the 7th Rifle Division, still open.</summary>
	private sealed class CModStories : IModWiki
	{
		public int Built { get; private set; }

		public IReadOnlyList<CModWikiEntry> Entries { get; } = new[] { new CModWikiEntry("stories/guards", "", "", 0, "stories") };

		public CModWikiContent? Build(CGameState state, CModWikiEntry entry, string player, string id)
		{
			Built++;
			var content = new CModWikiContent { Definition = "A division made a guards division." };
			content.Stories.Add(new CModWikiStory
			{
				Key = "10", Title = "Guards status of the 7th Rifle Division", Hook = "the [[wiki://unit/10]] was made a guards division", Text = "It was made a guards division.",
				Open = true, Subject = "wiki://unit/10", Developing = "[[wiki://unit/10]]: guards since 1941",
			});
			return content;
		}
	}

	[Fact]
	public void A_mods_stories_are_gathered_once_and_shown_as_the_engines_are()
	{
		CGameState state = Game();
		var mods = new CModStories();
		var wiki = new CWiki(Localise) { Rotation = null, ModWiki = () => mods };
		CWikiPage main = wiki.Page(state, CWikiAddress.Main)!;
		Assert.Contains("… that the 7th Rifle Division was made a guards division?",
			main.Sections.Single(s => s.Heading == "Did you know…").Blocks.First(b => b.List is not null).List!.Items.Select(Says));
		Assert.Contains("7th Rifle Division: guards since 1941", main.Sections.Single(s => s.Heading == "Developing stories").Blocks.Single().List!.Items.Select(Says));
		CWikiPage unit = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "10"))!;
		var section = unit.Sections.Single(s => s.Heading == "Guards status of the 7th Rifle Division");
		Assert.Equal("A division made a guards division.", section.Blocks.Last().Note);
		Assert.Equal(1, mods.Built);
	}
}
