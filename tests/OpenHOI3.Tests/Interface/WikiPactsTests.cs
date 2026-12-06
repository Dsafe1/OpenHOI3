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
	public void A_country_that_left_by_an_events_end_war_is_told_by_that_event_and_an_event_that_ends_none_is_not_it()
	{
		CGameState state = Played();
		// Germany's event: its option ends the war with Poland, which leaves it. Another fired for Poland that hour ends nothing.
		var armistice = new OpenHOI3.Sim.Script.CEvent(false, "events/test.txt", 1) { Id = 77, Title = "Armistice at Compiegne" };
		var option = new OpenHOI3.Sim.Script.CEventOption { Name = "Accept" };
		option.Effects.AddRange(ScriptWorld.Effects("end_war = POL"));
		armistice.Options.Add(option);
		var harvest = new OpenHOI3.Sim.Script.CEvent(false, "events/test.txt", 9) { Id = 78, Title = "Harvest" };
		state.Events = state.Events.Concat(new[] { armistice, harvest }).ToList();
		CPlaythrough record = state.Playthrough;
		record.TableNamed("event")!.Add(state.TotalHours, record.Texts.Of("GER"), 77, 0);
		record.TableNamed("event_answer")!.Add(state.TotalHours, record.Texts.Of("GER"), 77, 0);
		record.TableNamed("event")!.Add(state.TotalHours, record.Texts.Of("POL"), 78, 0);
		OpenHOI3.Sim.Script.CEffects.Run(state, option.Effects, OpenHOI3.Sim.Script.CEventScope.Start(Ger, 0));
		Hour(state);

		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		CWikiSection aftermath = page.Sections.Single(s => s.Heading == "Aftermath");
		var entries = aftermath.Blocks.Single(b => b.Timeline is not null).Timeline!.Entries.Select(e => Says(e.Runs)).ToList();
		// Its puppet, Lithuania - not localised here, its tag shown - leaves with it.
		Assert.Contains("Poland and LIT left the war by the event Armistice at Compiegne", entries);
	}

	[Theory]
	// The option chosen ends nothing, another would have: not it.
	[InlineData(0, false, false)]
	[InlineData(1, false, true)]
	// No answer recorded: it is named only where every option ends the war.
	[InlineData(-1, false, false)]
	[InlineData(-1, true, true)]
	public void An_event_is_named_for_a_wars_end_by_the_option_it_ran_or_where_unknown_by_every_option(int chosen, bool bothEnd, bool named)
	{
		CGameState state = Played();
		var armistice = new OpenHOI3.Sim.Script.CEvent(false, "events/test.txt", 1) { Id = 77, Title = "Armistice at Compiegne" };
		var no = new OpenHOI3.Sim.Script.CEventOption { Name = "Refuse" };
		if (bothEnd)
		{
			no.Effects.AddRange(ScriptWorld.Effects("end_war = POL"));
		}
		var yes = new OpenHOI3.Sim.Script.CEventOption { Name = "Accept" };
		yes.Effects.AddRange(ScriptWorld.Effects("end_war = POL"));
		armistice.Options.Add(no);
		armistice.Options.Add(yes);
		state.Events = state.Events.Concat(new[] { armistice }).ToList();
		CPlaythrough record = state.Playthrough;
		record.TableNamed("event")!.Add(state.TotalHours, record.Texts.Of("GER"), 77, 0);
		if (chosen >= 0)
		{
			record.TableNamed("event_answer")!.Add(state.TotalHours, record.Texts.Of("GER"), 77, chosen);
		}
		OpenHOI3.Sim.Script.CEffects.Run(state, yes.Effects, OpenHOI3.Sim.Script.CEventScope.Start(Ger, 0));
		Hour(state);

		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		var entries = page.Sections.Single(s => s.Heading == "Aftermath").Blocks.Single(b => b.Timeline is not null).Timeline!.Entries.Select(e => Says(e.Runs)).ToList();
		Assert.Equal(named, entries.Any(e => e.Contains("by the event Armistice at Compiegne", StringComparison.Ordinal)));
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
		Assert.Contains("Poland offered peace and Germany accepted it, and one province changed owner", entries);
		Assert.DoesNotContain(entries, e => e.Contains("made peace", StringComparison.Ordinal));
	}

	[Fact]
	public void A_save_recorded_before_pacts_were_kept_says_so_and_guesses_nothing()
	{
		CGameState state = Played();
		state.Playthrough.TableNamed("pact")!.Clear();
		state.Playthrough.Pacts.Reopen(-1);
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

	[Fact]
	public void An_annexation_a_goal_tells_is_told_once_on_the_day_and_before_the_wars_end()
	{
		CGameState state = Played();
		state.CasusBelliTypes[1].PeaceOptions.Add(CWarGoalEnforcement.Annex);
		CCapitulation.Capitulate(state, state.Country(Pol)!, state.Country(Ger)!);
		Hour(state);
		var wiki = new CWiki(Localise);
		CWikiPage day = wiki.Page(state, CWikiDayPage.AddressOf(state.Date.DayNumber))!;
		var said = day.Sections.Single(s => s.Heading == "Events").Blocks[0].Timeline!.Entries.Select(e => Says(e.Runs)).ToList();
		int goal = said.IndexOf("Germany enforced its war goal “conquer” on Poland, which was annexed.");
		Assert.True(goal >= 0, string.Join(" / ", said));
		Assert.DoesNotContain(said, s => s.Contains("was annexed by", StringComparison.Ordinal));
		int ended = said.FindIndex(s => s.StartsWith("The ", StringComparison.Ordinal) && s.EndsWith(" ended.", StringComparison.Ordinal)
			&& !s.Contains("pact", StringComparison.Ordinal) && !s.Contains("alliance", StringComparison.Ordinal));
		Assert.True(ended < 0 || goal < ended, string.Join(" / ", said));
	}

	[Fact]
	public void A_puppets_alliance_and_one_folded_into_a_faction_are_no_pacts_told_and_only_a_war_between_two_takes_their_pacts_end_from_the_news()
	{
		CGameState state = Played();
		CPlaythrough record = state.Playthrough;
		long hour = state.TotalHours;
		int Of(string text) => record.Texts.Of(text);
		CPlaythroughTable pact = record.TableNamed("pact")!;
		// Italy made France its puppet, and the game allied the two.
		record.TableNamed("war_goal")!.Add(hour, 1, Of("ITA"), Of("FRA"), Of("puppet"), 1, 0, 0, 0, 1, 0, 0, 0);
		pact.Add(hour, Of("ITA"), Of("FRA"), (int)EPact.Alliance, 1, 0);
		// Poland's alliance with Britain, standing as the record began, taken away as Poland joined Britain's faction.
		int standing = Enumerable.Range(0, pact.Count).Single(row => pact[row, pact.ColumnOf("pact")] == (int)EPact.Alliance && pact[row, pact.ColumnOf("made")] == CPlaythroughPacts.Standing);
		pact.Add(hour, pact[standing, pact.ColumnOf("country")], pact[standing, pact.ColumnOf("other")], (int)EPact.Alliance, 0, 0);
		record.TableNamed("faction")!.Add(hour - 24, Of("ENG"), 0, Of("allies"));
		record.TableNamed("faction")!.Add(hour + 5, Of("POL"), 0, Of("allies"));
		// A non-aggression pact between Germany and Italy ending as Germany's war broke out, the two on one side of it.
		pact.Add(hour, Of("GER"), Of("ITA"), (int)EPact.NonAggression, 0, 0);
		// And leave to run a debt.
		pact.Add(hour, Of("POL"), Of("FRA"), (int)EPact.Debt, 1, 0);
		var month = new int[25];
		month[0] = Of("ITA");
		month[1] = 50;
		record.TableNamed("country_month")!.Add(hour, month);
		// Germany of industry enough too: its pact with Poland, which the war broke, would be news but for the war.
		var german = new int[25];
		german[0] = Of("GER");
		german[1] = 80;
		record.TableNamed("country_month")!.Add(hour, german);

		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var said = CWikiPacts.Happenings(r, hour, hour, year: false).Select(h => Says(h.Runs)).ToList();
		Assert.Contains("Italy imposed the war goal “puppet” on France, which was made its puppet.", said);
		Assert.DoesNotContain(said, s => s.Contains("alliance", StringComparison.Ordinal));
		Assert.Contains("The non-aggression pact between Germany and Italy ended.", said);

		// The papers: Germany and Italy's pact's end is news; the puppet's alliance, and the NAP the war broke between Germany and
		// Poland, are not.
		var stories = CWikiPaperDesk.Gather(r, hour, hour + 1).Where(s => s.Kind == EWikiPaperStory.Pact).ToList();
		CWikiPaperStory story = Assert.Single(stories);
		Assert.Equal(new[] { "GER", "ITA" }, story.Concerns);
		Assert.Equal(EPact.NonAggression, (EPact)pact[story.Row, pact.ColumnOf("pact")]);

		// Poland's page: the alliance ended in one faction, and the debt in a sentence, no row.
		CWikiSection relations = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Country, "POL"))!.Sections.Single(s => s.Heading == "Foreign relations");
		var rows = relations.Blocks.Single(b => b.Table is not null).Table!.Rows.Select(row => string.Join(" | ", row.Cells.Select(Says))).ToList();
		Assert.Contains("Alliance | United Kingdom | by 1 Jun 1936 | 3 Jun 1936, in one faction", rows);
		Assert.DoesNotContain(rows, row => row.Contains("debt", StringComparison.OrdinalIgnoreCase));
		Assert.Contains("It had leave to run a debt with one country.", Says(relations.Blocks[0].Paragraph!));
	}

	[Fact]
	public void A_record_begun_before_it_kept_pacts_says_from_when_before_every_count()
	{
		CGameState state = Played();
		CPlaythrough record = state.Playthrough;
		record.Pacts.Reopen(record.Pacts.KeptFrom + 48);
		record.TableNamed("pact")!.Add(state.TotalHours, record.Texts.Of("POL"), record.Texts.Of("ITA"), (int)EPact.Trade, 1, 0);
		CWikiSection relations = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Country, "POL"))!.Sections.Single(s => s.Heading == "Foreign relations");
		CWikiRun note = Assert.Single(relations.Blocks[0].Paragraph!);
		Assert.True(note.Muted);
		Assert.StartsWith("Pacts are recorded from 3 June 1936", note.Text, StringComparison.Ordinal);
		Assert.Equal("It had trade routes with one country.", Says(relations.Blocks[1].Paragraph!));
		Assert.All(relations.Blocks, b => Assert.Null(b.Note));
	}
}
