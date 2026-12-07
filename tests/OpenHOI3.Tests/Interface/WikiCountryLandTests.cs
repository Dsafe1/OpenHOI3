using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A country's coming into being and going out of it on its Wiki page (<c>docs/mechanics/wiki.md</c>, section 4,
/// <i>Country</i>), read from the record's changes of owner and the events that ran: Slovakia, holding no land, released by
/// an event of Germany's; annexed and restored; gone by a province handed over; and an event named only where the record
/// tells which it was.
/// </summary>
public class WikiCountryLandTests
{
	private static readonly CCountryTag Ger = RebelWorld.Ger;
	private static readonly CCountryTag Slo = RebelWorld.Slo;

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"SLO" => "Slovakia",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	private static void Day(CGameState state)
	{
		for (int i = 0; i < CGameState.HoursPerDay; i++)
		{
			Hour(state);
		}
	}

	/// <summary>
	/// <see cref="RebelWorld"/> recorded from 1 October 1939: Germany holds Posen, a core of Slovakia's, which holds no land.
	/// </summary>
	private static CGameState Recorded()
	{
		CGameState state = RebelWorld.State();
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		Hour(state);
		return state;
	}

	/// <summary>An event of one option, its effects written in the files' syntax, with a text to read, so that it has a page.</summary>
	private static CEvent Event(CGameState state, int id, string title, string effects)
	{
		var made = new CEvent(false, "events/test.txt", id) { Id = id, Title = title, Description = "The news of the day." };
		var option = new CEventOption { Name = "Yes" };
		option.Effects.AddRange(ScriptWorld.Effects(effects));
		made.Options.Add(option);
		state.Events = state.Events.Concat(new[] { made }).ToList();
		return made;
	}

	/// <summary>An event fired for a country and answered in this hour, as the record tells it, its option run.</summary>
	private static void Answer(CGameState state, CEvent answered, CCountryTag country, int province = 0)
	{
		CPlaythrough record = state.Playthrough;
		record.TableNamed("event")!.Add(state.TotalHours, record.Texts.Of(country.Value), answered.Id, province);
		new CSelectEventOptionCommand(answered, CEventScope.Start(country, province), 0).Execute(state);
	}

	private static CWikiPage Slovakia(CGameState state) => new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Country, "SLO"))!;

	private static List<string> History(CWikiPage page) => page.Sections.Single(s => s.Heading == "History").Blocks
		.SelectMany(b => b.Fold is { } fold ? fold.Blocks : new List<CWikiBlock> { b })
		.Where(b => b.Timeline is not null).SelectMany(b => b.Timeline!.Entries).Select(e => Says(e.Runs)).ToList();

	[Fact]
	public void A_country_released_by_an_event_is_told_as_formed_by_it()
	{
		CGameState state = Recorded();
		Answer(state, Event(state, 501, "Slovak Independence", "release = SLO"), Ger);
		Hour(state);

		CWikiPage page = Slovakia(state);
		Assert.Contains("It held no land as the game began, and came into being on 1 October 1939, when it was released from Germany by the event Slovak Independence.",
			Says(page.Lead));
		Assert.Equal("Released from Germany, 1 October 1939", Says(page.Infobox.Single(row => row.Label == "Formed").Value!));
		Assert.DoesNotContain(page.Infobox, row => row.Label is "Restored" or "Fate");
		Assert.Contains("Released from Germany by the event Slovak Independence", History(page));
		// The event is a link to its page.
		Assert.Contains(page.Lead, run => run.Text == "Slovak Independence" && run.Link == CWikiEventPage.Address(501));
	}

	[Fact]
	public void A_country_annexed_and_released_again_is_told_as_restored()
	{
		CGameState state = Recorded();
		Answer(state, Event(state, 501, "Slovak Independence", "release = SLO"), Ger);
		Day(state);
		Answer(state, Event(state, 502, "Slovakia Joins the Reich", "inherit = SLO"), Ger);
		Day(state);
		Answer(state, Event(state, 503, "Slovakia Restored", "release = SLO"), Ger);
		Hour(state);

		CWikiPage page = Slovakia(state);
		string lead = Says(page.Lead);
		Assert.Contains("came into being on 1 October 1939, when it was released from Germany by the event Slovak Independence. "
			+ "It was annexed by Germany on 2 October 1939 through the event Slovakia Joins the Reich. "
			+ "It was restored on 3 October 1939, when it was released from Germany by the event Slovakia Restored.", lead);
		Assert.Equal("Released from Germany, 1 October 1939", Says(page.Infobox.Single(row => row.Label == "Formed").Value!));
		Assert.Equal("Released from Germany, 3 October 1939", Says(page.Infobox.Single(row => row.Label == "Restored").Value!));
		List<string> history = History(page);
		Assert.Contains("Annexed by Germany through the event Slovakia Joins the Reich", history);
		Assert.Contains("Released from Germany by the event Slovakia Restored", history);
	}

	[Fact]
	public void A_country_whose_last_province_was_handed_over_is_told_gone_by_that_event()
	{
		CGameState state = Recorded();
		// No industry in Posen, so that its release raises no army for Slovakia, which would keep it in the game.
		state.Province(3).SetBuildingLevel(RebelWorld.Factory, OpenHOI3.Sim.CFixedPoint.Zero);
		Answer(state, Event(state, 501, "Slovak Independence", "release = SLO"), Ger);
		Day(state);
		// Slovakia's own province event hands Posen back.
		Answer(state, Event(state, 504, "Return of Posen", "secede_province = GER"), Slo, 3);
		Hour(state);

		CWikiPage page = Slovakia(state);
		Assert.Equal("Slovakia was a country of this playthrough, governed from p3; it holds no land now. "
			+ "It held no land as the game began, and came into being on 1 October 1939, when it was released from Germany by the event Slovak Independence. "
			+ "The last of its land passed to Germany on 2 October 1939 by the event Return of Posen.", Says(page.Lead));
		Assert.Equal("Lost the last of its land to Germany, 2 October 1939", Says(page.Infobox.Single(row => row.Label == "Fate").Value!));
		Assert.Contains("Lost the last of its land to Germany by the event Return of Posen", History(page));
	}

	[Fact]
	public void A_country_that_handed_its_land_over_and_was_annexed_later_that_day_is_told_annexed_with_both_events()
	{
		CGameState state = Recorded();
		state.Province(3).SetBuildingLevel(RebelWorld.Factory, OpenHOI3.Sim.CFixedPoint.Zero);
		Answer(state, Event(state, 501, "Slovak Independence", "release = SLO"), Ger);
		Day(state);
		// As the base game's Baltic ultimatum: its own event hands its land over, and the annexer's answer inherits it.
		Answer(state, Event(state, 507, "Ultimatum", "secede_province = GER"), Slo, 3);
		Hour(state);
		Answer(state, Event(state, 508, "Slovakia Accepts Annexation", "inherit = SLO"), Ger);
		Hour(state);

		CWikiPage page = Slovakia(state);
		Assert.EndsWith("until 2 October 1939, when it was annexed by Germany through the event Slovakia Accepts Annexation. "
			+ "It held no land as the game began, and came into being on 1 October 1939, when it was released from Germany by the event Slovak Independence. "
			+ "The last of its land passed to Germany earlier that day by the event Ultimatum.", Says(page.Lead));
		Assert.Equal("Annexed by Germany, 2 October 1939", Says(page.Infobox.Single(row => row.Label == "Fate").Value!));
		List<string> history = History(page);
		Assert.Contains("Lost the last of its land to Germany by the event Ultimatum", history);
		Assert.Contains("Annexed by Germany through the event Slovakia Accepts Annexation", history);
		Assert.True(history.IndexOf("Lost the last of its land to Germany by the event Ultimatum") < history.IndexOf("Annexed by Germany through the event Slovakia Accepts Annexation"));
	}

	[Fact]
	public void An_event_is_named_only_where_it_is_the_one_whose_effect_names_the_country()
	{
		CGameState state = Recorded();
		// In the same hour another event of Germany's releases Poland - named by its tag, not Slovakia: not this one's.
		Answer(state, Event(state, 505, "Polish Question", "release = POL"), Ger);
		Answer(state, Event(state, 501, "Slovak Independence", "release = SLO"), Ger);
		Hour(state);
		Assert.Contains("when it was released from Germany by the event Slovak Independence.", Says(Slovakia(state).Lead));
	}

	[Fact]
	public void Two_events_that_could_have_released_it_name_neither()
	{
		CGameState state = Recorded();
		Answer(state, Event(state, 501, "Slovak Independence", "release = SLO"), Ger);
		Answer(state, Event(state, 506, "Slovak Independence Again", "release = SLO"), Ger);
		Hour(state);

		CWikiPage page = Slovakia(state);
		Assert.Contains("came into being on 1 October 1939, when it was released from Germany.", Says(page.Lead));
		Assert.Contains("Released from Germany", History(page));
	}

	[Fact]
	public void A_country_that_held_land_from_the_start_and_still_does_tells_nothing_of_it()
	{
		CGameState state = Recorded();
		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		Assert.DoesNotContain("held no land", Says(page.Lead), StringComparison.Ordinal);
		Assert.DoesNotContain(page.Infobox, row => row.Label is "Formed" or "Restored");
	}
}
