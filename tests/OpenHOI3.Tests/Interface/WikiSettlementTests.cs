using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Diplomacy;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// How a war ended and what the peace gave on its page (<c>docs/mechanics/wiki.md</c>, section 4) - the infobox's result
/// and territorial changes, the aftermath told, its settling as a timeline and each country's gains and losses - and the
/// home front on a country's, from the playthrough record's <c>war_ended</c>, <c>war_side</c>, <c>province_owner</c>,
/// <c>surrender</c>, <c>country_month</c> and <c>party_month</c>.
/// </summary>
public class WikiSettlementTests
{
	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"ITA" => "Italy",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"fascistic" => "Fascism",
		"paternal_autocrat" => "Paternal Autocracy",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Row(CWikiPage page, string label) => Says(page.Infobox.Single(row => row.Label == label).Value!);

	/// <summary>
	/// <see cref="ScriptWorld"/>, its record begun, then Germany at war with Poland, recorded as it is declared; two days
	/// on, Poland surrenders and is annexed - Warsaw (4) and a province given it, Danzig (6), of two and five victory points,
	/// going to Germany.
	/// </summary>
	private static CGameState Annexed()
	{
		CGameState state = ScriptWorld.State();
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Province(4).Points = 2;
		state.Province(6).Owner = ScriptWorld.Pol;
		state.Province(6).Controller = ScriptWorld.Pol;
		state.Province(6).Points = 5;
		state.Playthrough.Start(state);
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(ScriptWorld.Ger);
		war.Defenders.Add(ScriptWorld.Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		state.SetClock(state.TotalHours + 48);
		CCountry germany = state.Country(ScriptWorld.Ger)!, poland = state.Country(ScriptWorld.Pol)!;
		poland.NationalUnity = CFixedPoint.FromInt(40);
		state.Playthrough.Surrendered(state, poland, germany);
		CAnnexation.Annex(state, germany, poland);
		return state;
	}

	[Fact]
	public void A_war_ended_by_an_annexation_has_its_result_its_territorial_changes_and_its_aftermath()
	{
		CGameState state = Annexed();
		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.War, "1"))!;

		Assert.Equal("Polish defeat; Poland annexed by Germany", Row(page, "Result"));
		Assert.Equal("Germany gained two provinces from Poland", Row(page, "Territorial changes"));

		CWikiSection aftermath = page.Sections.Single(s => s.Heading == "Aftermath");
		Assert.Equal("The war ended on 3 June 1936, when Poland was annexed by Germany. As it ended, two provinces changed owner.",
			Says(aftermath.Blocks[0].Paragraph!));
		// Its settling: the surrender - its share occupied left out, being none - then the annexation.
		CWikiTimeline settling = aftermath.Blocks.Single(b => b.Timeline is not null).Timeline!;
		Assert.Equal(new[] { "Poland surrendered to Germany", "Poland was annexed by Germany" },
			settling.Entries.Select(e => Says(e.Runs)));
		CWikiTable land = aftermath.Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal(new[] { "Country", "Gained", "Lost", "Most valuable gained", "Most valuable lost" }, land.Columns.Select(c => c.Header));
		// Danzig, of five points, is the most valuable.
		Assert.Equal(new[] { "Germany 2 – p6 –", "Poland – 2 – p6" },
			land.Rows.Select(row => string.Join(" ", row.Cells.Select(Says))));
	}

	[Fact]
	public void A_peace_is_named_after_the_capital_of_who_gained_by_it_or_is_a_white_peace()
	{
		CGameState state = ScriptWorld.State(atWar: true);
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		CWar war = state.Wars[0];
		using (state.Playthrough.Settling(state, ESettlement.Peace, ScriptWorld.Ger, ScriptWorld.Pol))
		{
			CProvinceHands.ChangeOwner(state, state.Province(4), ScriptWorld.Ger);
			CWarSides.Leave(state, war, ScriptWorld.Ger);
			CWarSides.Leave(state, war, ScriptWorld.Pol);
		}
		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		// Germany's capital is Berlin, p1.
		Assert.Equal("Peace of p1", Row(page, "Result"));
		Assert.StartsWith("The war ended on 1 June 1936 with the Peace of p1 between Germany and Poland.",
			Says(page.Sections.Single(s => s.Heading == "Aftermath").Blocks[0].Paragraph!));

		CGameState white = ScriptWorld.State(atWar: true);
		white.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		white.Playthrough.Start(white);
		using (white.Playthrough.Settling(white, ESettlement.Peace, ScriptWorld.Ger, ScriptWorld.Pol))
		{
			CWarSides.Leave(white, white.Wars[0], ScriptWorld.Pol);
		}
		Assert.Equal("White peace", Row(new CWiki(Localise).Page(white, new CWikiAddress(EWikiKind.War, "1"))!, "Result"));
	}

	[Fact]
	public void A_countrys_home_front_is_told_and_charted_a_month_a_point()
	{
		var group = new CIdeologyGroup("right", 0, 0);
		foreach (string ideology in new[] { "fascistic", "paternal_autocrat" })
		{
			group.Ideologies.Add(ideology);
			group.IdeologyOrder.Add(ideology);
		}
		CGameState state = ScriptWorld.State(groups: new[] { group });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		germany.Popularity = new OpenHOI3.Sim.Politics.CPartyFigures(state.Ideologies.Count);
		germany.Popularity.Values[1] = 40_000;
		germany.Popularity.Values[2] = 3_000;
		germany.ProductionShares[2] = CFixed15.FromThousandths(new CFixedPoint(1000));
		germany.TotalIc = 120;
		state.Playthrough.Start(state);
		// Three months' turns, national unity rising and dissent once at 12.5.
		foreach ((int month, int unity, string dissent) in new[] { (7, 70, "0"), (8, 72, "12.5"), (9, 75, "3") })
		{
			germany.NationalUnity = CFixedPoint.FromInt(unity);
			germany.Dissent = CFixedPoint.Parse(dissent);
			CDate before = state.Date;
			state.SetClock(new CDate(1936, month, 1).DayNumber * (long)CGameState.HoursPerDay);
			state.Playthrough.RunHour(state, before);
		}

		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		CWikiSection home = page.Statistics.Single(s => s.Heading == "Home front");
		Assert.Equal("Germany's national unity rose from 70.0% in July 1936 to 75.0% in September 1936. Dissent was highest in August 1936, at 12.5%.",
			Says(home.Blocks[0].Paragraph!));
		Assert.Equal(new[] { "National unity, neutrality and threat", "Dissent and war exhaustion", "Officer ratio", "Industry by use", "Party popularity" },
			home.Blocks.Where(b => b.Chart is not null).Select(b => b.Subheading));
		// Only the party that reached 5% is a line; production is all the IC.
		CWikiChart parties = home.Blocks.Single(b => b.Subheading == "Party popularity").Chart!;
		Assert.Equal(new[] { "Fascism" }, parties.Lines.Select(l => l.Label));
		Assert.Equal(new long[] { 40, 40, 40 }, parties.Points.Select(p => p.Values[0]));
		CWikiChart unityChart = home.Blocks.Single(b => b.Subheading == "National unity, neutrality and threat").Chart!;
		Assert.Equal(new long[] { 70, 72, 75 }, unityChart.Points.Select(p => p.Values[0]));
		CWikiChart ic = home.Blocks.Single(b => b.Subheading == "Industry by use").Chart!;
		Assert.Equal(new[] { "Production" }, ic.Lines.Select(l => l.Label));
		Assert.Equal(120, ic.Points[0].Values[0]);
	}
}
