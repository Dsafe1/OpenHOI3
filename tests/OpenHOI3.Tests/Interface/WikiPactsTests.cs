using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Paper;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The pacts and what a war's end gave on the Wiki's pages (<c>docs/mechanics/wiki.md</c>, section 4), from the record's
/// <c>pact</c>, <c>war_goal</c>, <c>peace</c> and <c>exile</c>: a country's foreign relations, standing pacts dated by their
/// own start or "by" the record's first day; a war's aftermath with the goals enforced and who offered its peace, its
/// course with the pacts its outbreak broke; a day's events; a paper's story; and a save recorded before pacts were kept,
/// said to be so and nothing guessed.
/// </summary>
public class WikiPactsTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Fra = new("FRA");
	private static readonly CCountryTag Ita = new("ITA");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"FRA" => "France",
		"ENG" => "United Kingdom",
		"ITA" => "Italy",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"FRA_ADJ" => "French",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>
	/// <see cref="WarTests.World"/> recorded from 1 June 1936 - France guaranteeing Poland since 1934, Poland and Britain
	/// allied - then on 2 June Germany and Poland sign a non-aggression pact, and on 3 June Germany declares war on Poland.
	/// </summary>
	private static CGameState Played()
	{
		CGameState state = WarTests.World();
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Guarantees.Clear();
		state.Guarantees.Add(new CGuarantee(Fra, Pol, new CDate(1934, 3, 1).DayNumber * (long)CGameState.HoursPerDay));
		state.Playthrough.Start(state);
		for (int i = 0; i < 24; i++)
		{
			Hour(state);
		}
		state.Naps.Add(new CNap(Ger, Pol, state.TotalHours));
		for (int i = 0; i < 24; i++)
		{
			Hour(state);
		}
		CDeclarations.Apply(state, state.Country(Ger)!, state.Country(Pol)!, true, new CWarGoal(state.CasusBelliTypes[1], Ger, Pol));
		Hour(state);
		return state;
	}

	[Fact]
	public void A_countrys_foreign_relations_list_its_pacts_with_when_each_began_and_ended()
	{
		CGameState state = Played();
		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Country, "POL"))!;

		CWikiSection relations = page.Sections.Single(s => s.Heading == "Foreign relations");
		CWikiTable table = relations.Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal(new[] { "Pact", "With", "Began", "Ended" }, table.Columns.Select(c => c.Header));
		// In force first, the latest first: the alliance "by" the record's first day, the guarantee by its own date; then
		// the NAP the declaration ended.
		Assert.Equal(new[]
		{
			"Alliance | United Kingdom | by 1 Jun 1936 | In force",
			"Guaranteed by | France | 1 Mar 1934 | In force",
			"Non-aggression pact | Germany | 2 Jun 1936 | 3 Jun 1936",
		}, table.Rows.Select(row => string.Join(" | ", row.Cells.Select(Says))));
	}

	[Fact]
	public void A_war_s_course_tells_the_pact_its_outbreak_broke_and_the_day_tells_the_pacts_made_and_ended()
	{
		CGameState state = Played();
		var wiki = new CWiki(Localise);
		CWikiPage war = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		CWikiTimeline course = war.Sections.Single(s => s.Heading == "Course of the war").Blocks.Single(b => b.Timeline is not null).Timeline!;
		Assert.Contains("The non-aggression pact between Germany and Poland ended", course.Entries.Select(e => Says(e.Runs)));

		int day = new CDate(1936, 6, 2).DayNumber;
		CWikiPage made = wiki.Page(state, CWikiDayPage.AddressOf(day))!;
		Assert.Contains(made.Sections.Single(s => s.Heading == "Events").Blocks[0].Timeline!.Entries,
			e => Says(e.Runs) == "Germany and Poland signed a non-aggression pact.");
	}

	[Fact]
	public void A_war_s_aftermath_tells_the_goals_enforced_and_who_offered_its_peace()
	{
		CGameState state = Played();
		state.CasusBelliTypes[1].PeaceOptions.Add(CWarGoalEnforcement.Annex);
		CCapitulation.Capitulate(state, state.Country(Pol)!, state.Country(Ger)!);
		Hour(state);
		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.War, "1"))!;

		CWikiSection aftermath = page.Sections.Single(s => s.Heading == "Aftermath");
		var entries = aftermath.Blocks.Single(b => b.Timeline is not null).Timeline!.Entries.Select(e => Says(e.Runs)).ToList();
		// The declaration's own goal, the war's: enforced, not imposed. No goal type is localised here: its key is shown.
		Assert.Contains("Germany enforced its war goal “conquer” on Poland, which was annexed", entries);
		Assert.DoesNotContain(aftermath.Blocks, b => b.Paragraph is not null && Says(b.Paragraph).Contains("not recorded", StringComparison.Ordinal));
	}

	[Fact]
	public void A_peace_is_told_by_who_offered_it()
	{
		CGameState state = Played();
		state.Province(2).Controller = Ger;
		state.Province(2).Cores.Add(Ger);
		CPeace.Apply(state, new COffer(EOfferKind.Peace, Pol, Ger, EOfferStage.Accepted, true, state.TotalHours), state.Country(Pol)!, state.Country(Ger)!);
		Hour(state);
		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		var entries = page.Sections.Single(s => s.Heading == "Aftermath").Blocks.Single(b => b.Timeline is not null).Timeline!.Entries.Select(e => Says(e.Runs)).ToList();
		Assert.Contains("Poland offered peace and Germany accepted it, one province changing owner by it", entries);
		Assert.DoesNotContain(entries, e => e.Contains("made peace", StringComparison.Ordinal));
	}

	[Fact]
	public void A_save_recorded_before_pacts_were_kept_says_so_and_guesses_nothing()
	{
		CGameState state = Played();
		state.Playthrough.TableNamed("pact")!.Clear();
		state.CasusBelliTypes[1].PeaceOptions.Add(CWarGoalEnforcement.Annex);
		using (state.Playthrough.Settling(state, ESettlement.Capitulation, Ger, Pol))
		{
			CWarSides.Leave(state, state.Wars[0], Pol);
		}
		var wiki = new CWiki(Localise);
		CWikiPage country = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "POL"))!;
		CWikiSection relations = country.Sections.Single(s => s.Heading == "Foreign relations");
		Assert.Equal("Not recorded: this game was saved before the record kept pacts.", Says(relations.Blocks.Single().Paragraph!));
		Assert.DoesNotContain(relations.Blocks, b => b.Table is not null);

		CWikiPage war = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		Assert.Contains(war.Sections.Single(s => s.Heading == "Aftermath").Blocks,
			b => b.Paragraph is not null && Says(b.Paragraph) == "Which war goals were enforced at its capitulations is not recorded: the record did not keep them then.");
	}

	[Fact]
	public void An_exile_a_goal_sent_a_country_into_is_told_once_and_alignment_in_a_sentence()
	{
		CGameState state = Played();
		CPlaythrough record = state.Playthrough;
		long hour = state.TotalHours;
		int Of(string text) => record.Texts.Of(text);
		record.TableNamed("war_goal")!.Add(hour, 1, Of("GER"), Of("POL"), Of("conquer"), 1, 0, 0, 1, 0, 0, 0, 0);
		record.TableNamed("exile")!.Add(hour, Of("POL"), 1);
		record.TableNamed("exile")!.Add(hour, Of("FRA"), 1);
		record.TableNamed("pact")!.Add(hour, Of("ITA"), Of("POL"), (int)EPact.Align, 1, 0);
		var wiki = new CWiki(Localise);
		var said = CWikiPacts.Happenings(new CWikiRecord(state, new CWikiWords(Localise)), hour, hour, year: false).Select(h => Says(h.Runs)).ToList();
		Assert.Equal(new[]
		{
			"Germany imposed the war goal “conquer” on Poland, whose government went into exile.",
			"The government of France went into exile.",
			"The non-aggression pact between Germany and Poland ended.",
			"Italy began to align towards Poland's faction.",
		}, said);

		CWikiSection relations = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "POL"))!.Sections.Single(s => s.Heading == "Foreign relations");
		Assert.Equal("One country aligned towards its faction at one time or another. Its government went into exile on 3 June 1936.",
			Says(relations.Blocks[0].Paragraph!));
		// Alignment is no row of the table.
		Assert.DoesNotContain(relations.Blocks.Single(b => b.Table is not null).Table!.Rows, row => Says(row.Cells[0]).StartsWith("Align", StringComparison.Ordinal));
	}

	[Fact]
	public void A_pact_of_a_country_of_some_industry_is_news()
	{
		CGameState state = Played();
		var record = new CWikiRecord(state, new CWikiWords(Localise));
		// No month counted: no country of the pact has industry enough, so it is no story.
		Assert.DoesNotContain(CWikiPaperDesk.Gather(record, 0, long.MaxValue), s => s.Kind == EWikiPaperStory.Pact);

		var month = new int[25];
		month[0] = state.Playthrough.Texts.Of("GER");
		month[1] = 50;
		state.Playthrough.TableNamed("country_month")!.Add(state.Playthrough.TableNamed("pact")!.Hours[0], month);
		record = new CWikiRecord(state, new CWikiWords(Localise));
		CWikiPaperStory story = CWikiPaperDesk.Gather(record, 0, long.MaxValue).Single(s => s.Kind == EWikiPaperStory.Pact);
		Assert.Equal(new[] { "GER", "POL" }, story.Concerns);
		Assert.Equal(new CDate(1936, 6, 2), CWikiRecord.DateOf(story.Hour));
	}
}
