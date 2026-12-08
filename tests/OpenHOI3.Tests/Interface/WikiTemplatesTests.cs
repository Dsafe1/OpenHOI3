using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Notes;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The templates of the player's pages against a record written for them (<c>docs/mechanics/wiki.md</c>, section 8.1):
/// an infobox, a card, each figure, a day given, what pulls nothing shown in red, and the page made whole by the Wiki -
/// its preview from a draft, its revisions, history and comparison.
/// </summary>
public class WikiTemplatesTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// A war from 1 September 1939, and two engagements at Mlawa a month apart, so two battles: on 11 September and 11
	/// October, each costing the German division 500 of strength and the Polish 2,000. The record is read on 31 October.
	/// </summary>
	private static (CGameState State, CWiki Wiki, int First, int Second) Game()
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false), new(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
			new(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } };
		provinces[1].Terrain = new CTerrain("plains", false, default);
		var state = new CGameState(new CDate(1939, 9, 1), provinces,
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 2 }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 1 } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = $"Division {id}" };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			var leader = new CLeader(100 + id) { Country = owner, Rank = 2, Type = ELeaderType.Land, Name = $"leader {id}", Skill = 2, Unit = unit };
			unit.Leader = leader;
			state.Leaders[leader.Id] = leader;
			return unit;
		}
		CUnit german = Division(Ger, 1), polish = Division(Pol, 2);
		state.Playthrough.Start(state);
		long start = state.TotalHours;
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		foreach (int day in new[] { 10, 40 })
		{
			state.SetClock(start + day * 24 + 1);
			var battle = new CCombat(1, ECombatKind.Land);
			battle.Attacker.Add(german);
			battle.Defender.Add(polish);
			state.Combats.Add(battle);
			state.SetClock(start + day * 24 + 6);
			CStrengthTrace.Lost(state, german.SubUnits[0], 500, ELossCause.Combat, battle);
			CStrengthTrace.Lost(state, polish.SubUnits[0], 2_000, ELossCause.Combat, battle);
			state.SetClock(start + day * 24 + 12);
			battle.IsConcluded = true;
			state.Playthrough.BattleEnded(state, battle);
			state.Combats.Remove(battle);
		}
		state.SetClock(start + 60 * 24);
		CPlaythroughTable started = state.Playthrough.TableNamed("battle_started")!;
		int column = started.ColumnOf("battle");
		return (state, new CWiki(Localise), started[0, column], started[1, column]);
	}

	/// <summary>An article of the player's written with a text, and its page as the Wiki makes it.</summary>
	private static CWikiPage Article(CGameState state, CWiki wiki, string text, string name = "Plan")
	{
		state.Notes.Write(CWikiNotes.Key(CWikiNotes.Article(name)), name, text, true, state.Date.DayNumber);
		return wiki.Page(state, CWikiNotes.Article(name))!;
	}

	private static List<CWikiRun> Broken(CWikiPage page) =>
		page.Lead.Concat(page.Sections.SelectMany(s => s.Blocks).SelectMany(b => b.Paragraph ?? new List<CWikiRun>())).Where(r => r.Broken is not null).ToList();

	[Fact]
	public void An_infobox_is_the_pages_own_and_a_second_is_red()
	{
		(CGameState state, CWiki wiki, _, int second) = Game();
		CWikiPage battle = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, second.ToString()))!;
		CWikiPage page = Article(state, wiki, $"Our battle.\n{{{{infobox battle|{second}}}}}\n{{{{Infobox_Country|ger}}}}");
		Assert.Equal(battle.InfoboxTitle, page.InfoboxTitle);
		Assert.Equal(CWikiPageText.Lines(battle, wiki.Words).Where(l => l.Part == "Infobox"), CWikiPageText.Lines(page, wiki.Words).Where(l => l.Part == "Infobox"));
		Assert.Equal("Our battle.", Says(page.Lead.TakeWhile(r => r.Text != "\n")));
		CWikiRun second2 = Assert.Single(Broken(page));
		Assert.Equal("{{Infobox_Country|ger}}", second2.Text);
		// Its card is the page's, as any page's with an infobox.
		Assert.True(CWikiCard.Has(page));
	}

	[Fact]
	public void A_card_stands_on_its_own_and_a_line_is_parted_around_it()
	{
		(CGameState state, CWiki wiki, _, int second) = Game();
		CWikiPage page = Article(state, wiki, $"== Kiev ==\nBefore {{{{card|wiki://battle/{second}|caption=The second fight}}}} after.");
		var blocks = page.Sections.Single().Blocks;
		Assert.Equal("Before ", Says(blocks[0].Paragraph!));
		Assert.Equal($"wiki://battle/{second} · 31 October 1939", blocks[1].CardFooter);
		Assert.True(blocks[1].Card!.HasInfobox);
		Assert.Equal("The second fight", blocks[1].Note);
		Assert.Equal(" after.", Says(blocks[2].Paragraph!));
	}

	[Fact]
	public void Each_figure_is_the_records_by_the_pages_rule()
	{
		(CGameState state, CWiki wiki, int first, int second) = Game();
		var r = new CWikiRecord(state, wiki.Words);
		string Men(long men) => wiki.Words.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(men)));
		CWikiPage page = Article(state, wiki, $"{{{{figure|casualties|{second}}}}}\n{{{{figure|casualties|{second}|GER}}}}\n{{{{figure|war losses|1|POL}}}}\n"
			+ $"{{{{figure|days|{first}}}}}\n{{{{figure|losses|GER|1939}}}}\n{{{{figure|ic|GER}}}}");
		string[] lines = Says(page.Lead).Split('\n');
		Assert.Equal(Men(r.LandMenLost(second)), lines[0]);
		Assert.Equal(Men(r.EngagementsOf(second).Sum(n => r.MenLostIn(n, "GER"))), lines[1]);
		Assert.True(r.LandMenLost(second) > 0);
		Assert.Equal(Men(r.WarLosses(1)["POL"].Men), lines[2]);
		Assert.Equal(wiki.Words.Counted(r.BattleDays(first), "WIKI_N_DAYS", "day", "days"), lines[3]);
		// The year under way and the record begun in it: the months counted said, each written at its end.
		Assert.Equal(Men(0) + " (from 1 September 1939, to the end of September 1939)", lines[4]);
		// The battle page states the same figure for the side.
		CWikiPage battle = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, second.ToString()))!;
		Assert.Contains(CWikiWords.Figure(r.EngagementsOf(second).Sum(n => r.MenLostIn(n, "GER"))), Says(battle.Infobox.SkipWhile(row => !row.Band || row.Label != "Casualties").Skip(1).First().Left!));
		// A country's industry from the record's last month, or red where it counted none.
		CPlaythroughTable months = r.T("country_month");
		var rows = months.Where(CWikiRecord.C(months, "country"), r.Record.Texts.Find("GER"));
		if (rows.Count > 0)
		{
			Assert.Equal($"{CWikiWords.Figure(months[rows[^1], CWikiRecord.C(months, "ic")])} IC ({wiki.Words.Date(months.Hours[rows[^1]])})", lines[5]);
		}
		else
		{
			Assert.Equal("{{figure|ic|GER}}", Assert.Single(Broken(page)).Text);
		}
	}

	[Fact]
	public void A_day_given_reads_the_page_and_the_figure_as_of_it()
	{
		(CGameState state, CWiki wiki, _, int second) = Game();
		// Before the second battle began it was not yet written: no infobox to take.
		CWikiPage early = Article(state, wiki, $"{{{{infobox battle|{second}|@1939-09-20}}}}");
		Assert.Equal($"{{{{infobox battle|{second}|@1939-09-20}}}}", Assert.Single(Broken(early)).Text);
		Assert.False(early.HasInfobox);
		CWikiPage later = Article(state, wiki, $"{{{{infobox|wiki://battle/{second}@1939-10-20}}}}\n{{{{figure|casualties|{second}|@1939-10-20}}}}");
		Assert.True(later.HasInfobox);
		Assert.Empty(Broken(later));
		// The page pulled is the page of that day: its links lead to that day.
		Assert.Contains(later.Infobox.SelectMany(row => (row.Value ?? new()).Concat(row.Left ?? new())), run => run.Link is { AsOfDay: > 0 });
		Assert.Equal(Says(Article(state, wiki, $"{{{{figure|casualties|{second}}}}}").Lead), Says(later.Lead));
		Assert.Equal("{{figure|losses|GER|1939|@1939-02-31}}", Assert.Single(Broken(Article(state, wiki, "{{figure|losses|GER|1939|@1939-02-31}}"))).Text);
	}

	[Fact]
	public void What_names_nothing_is_red_and_says_why()
	{
		(CGameState state, CWiki wiki, _, int second) = Game();
		string[] broken =
		{
			"{{nope|1}}", "{{infobox battle|99999}}", "{{infobox planet|1}}", "{{infobox|wiki://note/Plan}}", "{{map|wiki://battle/" + second + "|sideways}}",
			"{{map|wiki://battle/" + second + "}}", "{{chart|wiki://battle/" + second + "|7}}", "{{card|wiki://countries}}", "{{figure|losses|XXX|1939}}",
			"{{figure|casualties|99999}}", "{{figure|war losses|9|GER}}", "{{figure|nothing}}", "{{figure|losses|GER|1890}}", "{{map}}",
		};
		CWikiPage page = Article(state, wiki, string.Join("\n", broken));
		var red = Broken(page);
		Assert.Equal(broken, red.Select(r => r.Text));
		Assert.All(red, r => Assert.False(string.IsNullOrWhiteSpace(r.Broken)));
	}

	[Fact]
	public void A_mode_is_one_name_an_empty_caption_none_and_a_bare_address_to_no_page_red()
	{
		(CGameState state, CWiki wiki, _, int second) = Game();
		string mode = wiki.Words.Text("WIKI_TEXT_MAP_MODES", "There is no map mode of this name: mixed, political or factions.");
		// A list of modes is none, though the enum's parsing takes one; so is a number, and a name no mode ever had.
		foreach (string asked in new[] { "mixed,factions", "1", "Mixed, Factions", "sideways" })
		{
			Assert.Equal(mode, Assert.Single(Broken(Article(state, wiki, $"{{{{map|wiki://battle/{second}|{asked}}}}}"))).Broken);
		}
		Assert.NotEqual(mode, Assert.Single(Broken(Article(state, wiki, $"{{{{map|wiki://battle/{second}|FACTIONS}}}}"))).Broken);
		Assert.NotEqual(mode, Assert.Single(Broken(Article(state, wiki, $"{{{{map|wiki://battle/{second}|Political}}}}"))).Broken);
		// The roles' mode a reader was offered before, which a note written then may name, is read as the mixed.
		string? mixed = Broken(Article(state, wiki, $"{{{{map|wiki://battle/{second}|mixed}}}}")).SingleOrDefault()?.Broken;
		foreach (string former in new[] { "roles", "Roles" })
		{
			Assert.Equal(mixed, Broken(Article(state, wiki, $"{{{{map|wiki://battle/{second}|{former}}}}}")).SingleOrDefault()?.Broken);
		}

		CWikiPage card = Article(state, wiki, $"{{{{card|wiki://battle/{second}|caption=}}}}");
		Assert.Null(card.Sections.Single().Blocks.Single().Note);

		CWikiPage bare = Article(state, wiki, $"See wiki://battle/99999, wiki://country/GER@1940-13-45 and (wiki://battle/{second}).");
		Assert.Equal(new[] { "wiki://battle/99999", "wiki://country/GER@1940-13-45" }, Broken(bare).Select(r => r.Text));
		Assert.Equal(new CWikiAddress(EWikiKind.Battle, second.ToString()), bare.Lead.Single(r => r.Link is not null).Link);
	}

	[Fact]
	public void A_page_pulls_twenty_pages_at_most_and_each_once()
	{
		(CGameState state, CWiki wiki, _, _) = Game();
		var lines = Enumerable.Range(2, 21).Select(day => $"{{{{card|wiki://country/GER@1939-09-{day:00}}}}}").Prepend("{{card|wiki://country/GER@1939-09-02}}");
		CWikiPage page = Article(state, wiki, string.Join("\n", lines));
		var cards = page.Sections.Single().Blocks.Where(b => b.Card is not null).ToList();
		Assert.Equal(21, cards.Count);
		Assert.Same(cards[0].Card, cards[1].Card);
		Assert.Equal("{{card|wiki://country/GER@1939-09-22}}", Assert.Single(Broken(page)).Text);
	}

	[Fact]
	public void A_modes_name_is_an_offered_ones_or_a_former_ones_read_as_the_mixed()
	{
		Assert.Equal(EWikiMapMode.Factions, CWikiMapColouring.Named("Factions"));
		Assert.Equal(EWikiMapMode.Mixed, CWikiMapColouring.Named("MIXED"));
		Assert.Equal(EWikiMapMode.Political, CWikiMapColouring.Named("political"));
		Assert.Equal(new[] { EWikiMapMode.Mixed, EWikiMapMode.Political, EWikiMapMode.Factions }, CWikiMapColouring.Offered);
		Assert.Equal(EWikiMapMode.Mixed, CWikiMapColouring.Named("roles"));
		Assert.Null(CWikiMapColouring.Named("2"));
		Assert.Null(CWikiMapColouring.Named("mixed,factions"));
		Assert.Null(CWikiMapColouring.Named(""));
	}

	[Fact]
	public void A_map_is_the_pages_own_in_the_mode_asked_and_a_chart_by_number_or_heading()
	{
		var scene = new CWikiMapScene { Mode = EWikiMapMode.Political };
		scene.Moments.Add(new CWikiMapMoment { Caption = "Land" });
		var withMap = new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), "Germany") { InfoboxTitle = "Germany" };
		withMap.InfoboxMap = scene;
		Assert.Equal(EWikiMapMode.Political, CWikiTemplates.MapOf(withMap, null)!.Mode);
		CWikiMapStrip factions = CWikiTemplates.MapOf(withMap, EWikiMapMode.Factions)!;
		Assert.Equal(EWikiMapMode.Factions, factions.Mode);
		Assert.Equal("Land", Assert.Single(factions.Frames).Caption);

		var slider = new CWikiMapScene();
		slider.Moments.Add(new CWikiMapMoment { Caption = "First" });
		slider.Moments.Add(new CWikiMapMoment { Caption = "Last" });
		var charts = new CWikiPage(new CWikiAddress(EWikiKind.Unit, "1"), "Unit");
		var a = new CWikiChart { Unit = "a" };
		var b = new CWikiChart { Unit = "b" };
		var c = new CWikiChart { Unit = "c" };
		var service = new CWikiSection("Service");
		service.Blocks.Add(new CWikiBlock { MapSlider = slider });
		service.Blocks.Add(new CWikiBlock { Chart = a, Note = "a's note" });
		var fold = new CWikiFold { Label = "More" };
		fold.Blocks.Add(new CWikiBlock { Chart = b });
		service.Blocks.Add(new CWikiBlock { Fold = fold });
		charts.Sections.Add(service);
		var strength = new CWikiSection("Strength");
		strength.Blocks.Add(new CWikiBlock { Chart = c });
		charts.Statistics.Add(strength);
		Assert.Equal("Last", Assert.Single(CWikiTemplates.MapOf(charts, null)!.Frames).Caption);
		Assert.Same(a, CWikiTemplates.ChartOf(charts, "")!.Chart);
		Assert.Same(b, CWikiTemplates.ChartOf(charts, "2")!.Chart);
		Assert.Same(c, CWikiTemplates.ChartOf(charts, "strength")!.Chart);
		Assert.Null(CWikiTemplates.ChartOf(charts, "4"));
		Assert.Null(CWikiTemplates.ChartOf(new CWikiPage(CWikiAddress.Main, "Main"), ""));
	}

	[Fact]
	public void A_preview_is_made_from_the_draft_and_nothing_is_written()
	{
		(CGameState state, CWiki wiki, _, _) = Game();
		Article(state, wiki, "Kept.");
		var making = wiki.Prepare(state, CWikiNotes.Article("Plan"));
		making.Draft = "== Draft ==\n'''Not''' kept.";
		wiki.Make(making);
		CWikiPage preview = wiki.Finish(making)!;
		Assert.Equal("Draft", preview.Sections.Single().Heading);
		Assert.Equal("Kept.", state.Notes.Get("wiki://note/Plan")!.Text);
		Assert.Equal("Kept.", Says(wiki.Page(state, CWikiNotes.Article("Plan"))!.Lead));
	}

	[Fact]
	public void Revisions_are_listed_shown_as_they_read_and_compared()
	{
		(CGameState state, CWiki wiki, _, int second) = Game();
		CWikiAddress plan = CWikiNotes.Article("Plan");
		int today = state.Date.DayNumber;
		state.Notes.Write(plan.ToString(), "Plan", $"First line.\n{{{{figure|casualties|{second}}}}}", true, today - 30);
		state.Notes.Write(plan.ToString(), "Plan", "First line.\nSecond line.", true, today - 20);
		state.Notes.Write(plan.ToString(), "Plan", $"First line.\n{{{{figure|casualties|{second}}}}}", true, today);
		Assert.Equal(new[] { 1, 2, 3 }, state.Notes.Revisions(plan.ToString()).Select(r => r.Number));

		CWikiPage history = wiki.Page(state, CWikiNoteHistory.HistoryOf(plan))!;
		Assert.Equal("Plan: Revision history", history.Title);
		var rows = history.Sections.Single().Blocks.Single().Table!.Rows;
		Assert.Equal(new[] { "Revision 3", "Revision 2", "Revision 1" }, rows.Select(r => Says(r.Cells[0])));
		Assert.Equal(plan, rows[0].Cells[0][0].Link);
		Assert.Equal(CWikiNoteHistory.RevisionOf(plan, 2), rows[1].Cells[0][0].Link);
		Assert.Equal("1 October 1939", Says(rows[2].Cells[1]));
		Assert.Equal("", Says(rows[2].Cells[3]));
		Assert.Equal(CWikiNoteHistory.CompareOf(plan, 1, 2), rows[1].Cells[4][0].Link);
		Assert.Equal(CWikiNoteHistory.CompareOf(plan, 2, 3), rows[1].Cells[4][2].Link);

		CWikiPage two = wiki.Page(state, CWikiNoteHistory.RevisionOf(plan, 2))!;
		Assert.Equal("First line.\nSecond line.", Says(two.Lead));
		Assert.StartsWith("Revision 2, saved on 11 October 1939", Says(two.Hatnotes[0]));
		// The first revision reads as of the day it was saved, 1 October, before the second battle was fought: its figure red.
		CWikiPage one = wiki.Page(state, CWikiNoteHistory.RevisionOf(plan, 1))!;
		Assert.Equal($"{{{{figure|casualties|{second}}}}}", Assert.Single(Broken(one)).Text);
		Assert.Empty(Broken(wiki.Page(state, plan)!));

		CWikiPage compared = wiki.Page(state, CWikiNoteHistory.CompareOf(plan, 3, 2))!;
		Assert.Equal(CWikiNoteHistory.CompareOf(plan, 3, 2).Kind, compared.Address.Kind);
		string lines = string.Join("|", compared.Sections.SelectMany(s => s.Blocks).SelectMany(b => b.Table!.Rows).SelectMany(r => r.Cells).Select(Says));
		Assert.Contains("− Second line.", lines);
		Assert.Contains("Revision 2 (11 October 1939)", Says(compared.Lead));
		Assert.Null(wiki.Page(state, CWikiNoteHistory.RevisionOf(plan, 9)));
		Assert.Null(wiki.Page(state, CWikiNoteHistory.HistoryOf(CWikiNotes.Article("Nothing"))));
	}

	[Fact]
	public void The_players_categories_and_search_by_the_text()
	{
		(CGameState state, CWiki wiki, _, _) = Game();
		Article(state, wiki, "Through the forest of Ardennes.\n[[Category:Campaign diaries]]", "Diary");
		state.Notes.Write("wiki://country/GER", "Germany", "Watch the Ardennes. [[Category:campaign diaries]]", false, state.Date.DayNumber);

		CWikiPage category = wiki.Page(state, CWikiNotes.PlayerCategory("Campaign Diaries"))!;
		Assert.Equal("Campaign diaries", category.Title);
		Assert.Equal(new[] { "Talk:Germany", "Diary" }, category.Sections.Single().Blocks.Single().List!.Items.Select(Says));
		CWikiPage diary = wiki.Page(state, CWikiNotes.Article("Diary"))!;
		Assert.Equal("Your notes · Campaign diaries", Says(diary.Categories));
		CWikiPage notes = wiki.Page(state, CWikiNotes.Category)!;
		Assert.Equal("Campaign diaries (two pages)", Says(notes.Sections.Single(s => s.Heading == "Your categories").Blocks.Single().List!.Items.Single()));

		var found = wiki.Search(state, "ardennes forest");
		Assert.Contains(found, f => f.Address == CWikiNotes.Article("Diary") && f.Kind.StartsWith("Your notes, in the text", StringComparison.Ordinal));
		Assert.DoesNotContain(found, f => f.Address.Kind == EWikiKind.Talk);
		Assert.Contains(wiki.Search(state, "watch the"), f => f.Address == CWikiNotes.TalkOf(new CWikiAddress(EWikiKind.Country, "GER")));
	}
}
