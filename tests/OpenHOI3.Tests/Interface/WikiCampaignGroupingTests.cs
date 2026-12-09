using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A war's campaigns grouped by place and time and named as an encyclopedia names them (<c>docs/mechanics/wiki.md</c>,
/// section 2, <i>A war's campaigns</i>): two fronts of one land far apart two campaigns, an invasion opened on several
/// fronts one; a year from its opening and its land's surrender each close one; "Invasion of X", years and the region
/// telling two apart, a land on another continent by its region or its continent; a civil war's two lands one; a
/// campaign's id of before opening the campaign that holds its battle now, else its war, and its notes moved there; and
/// the grouping the same on the record cut at any hour.
/// </summary>
public class WikiCampaignGroupingTests
{
	private static string Localise(string key) => key switch
	{
		"GER" => "Germany", "POL" => "Poland", "ENG" => "United Kingdom", "SPA" => "Nationalist Spain", "SPR" => "Republican Spain",
		"GER_ADJ" => "German", "POL_ADJ" => "Polish", "ENG_ADJ" => "British", "SPA_ADJ" => "Spanish", "SPR_ADJ" => "Republican",
		"malaya_region" => "Federated Malaya",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>An hour of a day counted from 1 January 1939, noon by default.</summary>
	private static long Day(int day, int hour = 12) => ((long)new CDate(1939, 1, 1).DayNumber + day) * CGameState.HoursPerDay + hour;

	/// <summary>
	/// A world on a map 1,000 pixels wide, four kilometres a pixel. In Europe: Berlin (1); Poland's west, Warszawa (2) to
	/// 9, ten pixels apart from x 200; its east, Brest (10) to 17, from x 600, 1,600 km away; between, 18 to 21 from x 420,
	/// 720 km from the east and 840 from the west; London (30). The United Kingdom's land in Asia, 40 to 45, the region
	/// Federated Malaya, and 46 in none; in Africa, 50 to 53, in none. Spain: Burgos (60), the Nationalists' capital, and
	/// 61 to 63 theirs; Madrid (64), the Republic's, and 65 to 67 theirs - every Spanish province a core of both. Wars:
	/// Germany on Poland (1), Germany on the United Kingdom (2), the Republic on the Nationalists (3), all from 1 January
	/// 1939.
	/// </summary>
	private sealed class CWorld
	{
		public CGameState State { get; }
		private readonly List<(long Hour, int Order, string Table, int[] Figures)> _rows = new();
		private int _next = 1;
		private int _order;

		public CWorld()
		{
			var provinces = Enumerable.Range(0, 70).Select(id => new CProvince(id, "", isSea: false)).ToList();
			void Put(int id, string name, string owner, int x, int y, string continent, params string[] cores)
			{
				var p = new CProvince(id, name, isSea: false) { Owner = new CCountryTag(owner), Controller = new CCountryTag(owner), CentreX = x, CentreY = y, Continent = continent };
				p.Cores.AddRange(cores.Select(c => new CCountryTag(c)));
				provinces[id] = p;
			}
			Put(1, "Berlin", "GER", 100, 100, "europe", "GER");
			for (int id = 2; id <= 9; id++)
			{
				Put(id, id == 2 ? "Warszawa" : $"West{id}", "POL", 200 + 10 * (id - 2), 100, "europe", "POL");
			}
			for (int id = 10; id <= 17; id++)
			{
				Put(id, id == 10 ? "Brest" : $"East{id}", "POL", 600 + 10 * (id - 10), 100, "europe", "POL");
			}
			for (int id = 18; id <= 21; id++)
			{
				Put(id, $"Middle{id}", "POL", 420 + 10 * (id - 18), 100, "europe", "POL");
			}
			Put(30, "London", "ENG", 60, 300, "europe", "ENG");
			for (int id = 40; id <= 46; id++)
			{
				Put(id, $"Malaya{id}", "ENG", id == 46 ? 950 : 800 + 10 * (id - 40), id == 46 ? 700 : 500, "asia", "ENG");
			}
			for (int id = 50; id <= 53; id++)
			{
				Put(id, $"Africa{id}", "ENG", 300 + 10 * (id - 50), 700, "africa", "ENG");
			}
			for (int id = 60; id <= 67; id++)
			{
				Put(id, id == 60 ? "Burgos" : id == 64 ? "Madrid" : $"Spain{id}", id < 64 ? "SPA" : "SPR", 100 + 10 * (id - 60), 850, "europe", "SPA", "SPR");
			}
			for (int id = 40; id <= 45; id++)
			{
				provinces[id].Regions.Add(0);
			}
			var countries = new[] { ("GER", 1), ("POL", 2), ("ENG", 30), ("SPA", 60), ("SPR", 64) }
				.Select(c => new CCountry { Tag = new CCountryTag(c.Item1), Name = Localise(c.Item1), DefinitionFile = "", Capital = c.Item2 }).ToArray();
			State = new CGameState(new CDate(1939, 1, 1), provinces, countries)
			{
				MapWidth = 1000,
				Regions = new[] { new CRegion("malaya_region", Enumerable.Range(40, 6).ToList(), false) },
			};
			State.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
			foreach ((string attacker, string defender) in new[] { ("GER", "POL"), ("GER", "ENG"), ("SPR", "SPA") })
			{
				var war = new CWar($"{attacker} on {defender}");
				war.Attackers.Add(new CCountryTag(attacker));
				war.Defenders.Add(new CCountryTag(defender));
				State.Wars.Add(war);
			}
			State.Playthrough.Start(State);
			for (int war = 1; war <= 3; war++)
			{
				string attacker = State.Wars[war - 1].Attackers[0].Value, defender = State.Wars[war - 1].Defenders[0].Value;
				Row("war_started", Day(0, 0), war, Of(attacker), Of(defender));
				Row("war_side", Day(0, 0), war, Of(attacker), 1, 1, 0, 0);
				Row("war_side", Day(0, 0), war, Of(defender), 0, 1, 0, 0);
			}
		}

		public int Of(string text) => State.Playthrough.Texts.Of(text);

		public void Row(string table, long hour, params int[] figures) => _rows.Add((hour, _order++, table, figures));

		/// <summary>A land battle of one engagement at a province, begun on a day at noon and lasting some days; its number.</summary>
		public int Battle(int war, int province, int day, string attacker, string defender, int days = 1)
		{
			int number = _next++;
			Row("battle_started", Day(day), number, (int)ECombatKind.Land, province, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 0, 0);
			Row("battle_country", Day(day + days), number, Of(attacker), 1);
			Row("battle_country", Day(day + days), number, Of(defender), 2);
			Row("battle_ended", Day(day + days), number, (int)ECombatKind.Land, province, 0, 0, 2, 0, 0, war, 0, 0, 0);
			return number;
		}

		/// <summary>The rows written in the order of their hours, and the game read on a day.</summary>
		public CGameState Read(int day)
		{
			foreach (var row in _rows.OrderBy(r => r.Hour).ThenBy(r => r.Order))
			{
				State.Playthrough.TableNamed(row.Table)!.Add(row.Hour, row.Figures);
			}
			_rows.Clear();
			State.SetClock(Day(day, 0));
			return State;
		}
	}

	/// <summary>
	/// Poland's west fought over on days 1 to 4 (battles 1, 3, 6, 9), its east, 1,600 km away, on the same days (2, 4, 7,
	/// 10), and two battles between (5, 8) on days 2 and 3, 720 km from the east and 840 from the west; and a raid on Berlin
	/// on day 5 (11), a sideshow of its own.
	/// </summary>
	private static (CGameState State, CWiki Wiki) TwoFronts()
	{
		var world = new CWorld();
		for (int day = 1; day <= 4; day++)
		{
			world.Battle(1, 1 + day, day, "GER", "POL");
			world.Battle(1, 9 + day, day, "GER", "POL");
			if (day is 2 or 3)
			{
				world.Battle(1, 16 + day, day, "GER", "POL");
			}
		}
		world.Battle(1, 1, 5, "POL", "GER");
		return (world.Read(30), new CWiki(Localise));
	}

	[Fact]
	public void Two_fronts_of_one_land_far_apart_are_two_campaigns_and_a_battle_between_them_joins_the_first_opened()
	{
		(CGameState state, _) = TwoFronts();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		List<CWikiCampaign> campaigns = r.Campaigns(1, out int smaller);
		Assert.Equal(1, smaller);
		Assert.Equal(new[] { 1, 2 }, campaigns.Select(c => c.Id).ToArray());
		// The west, and the two between: near neither front, but within 1,200 km of both, opened the same hour - the lower id.
		Assert.Equal(new[] { 1, 3, 5, 6, 8, 9 }, campaigns[0].Battles);
		Assert.Equal(new[] { 2, 4, 7, 10 }, campaigns[1].Battles);
		Assert.Same(campaigns[0], r.CampaignOf(5));
		Assert.Equal(("POL", "europe"), (campaigns[0].Land, campaigns[0].Continent));
		Assert.Equal(("GER", "POL"), (campaigns[0].First, campaigns[0].Second));
		// One name, the same year: told apart by where - here, with no regions, the province fought over first.
		Assert.Equal(new[] { "Polish campaign (1939, Warszawa)", "Polish campaign (1939, Brest)" }, campaigns.Select(c => c.Display).ToArray());
	}

	[Fact]
	public void A_campaign_takes_no_battle_a_year_after_it_opened_and_the_two_are_named_by_their_years()
	{
		var world = new CWorld();
		// One front fought over every thirty days for nearly two years.
		for (int day = 0; day <= 690; day += 30)
		{
			world.Battle(1, day % 60 == 0 ? 2 : 3, day, "GER", "POL");
		}
		CGameState state = world.Read(700);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		List<CWikiCampaign> campaigns = r.Campaigns(1, out _);
		Assert.Equal(2, campaigns.Count);
		Assert.Equal(13, campaigns[0].Battles.Count);
		// The battle of day 390, more than 365 days after the first, opened the second.
		Assert.Equal(Day(390), campaigns[1].Engagements[0].Start);
		Assert.Equal(new[] { "Polish campaign (1939)", "Polish campaign (1940)" }, campaigns.Select(c => c.Display).ToArray());
	}

	[Fact]
	public void A_campaign_closes_when_its_lands_country_surrenders_and_is_named_its_invasion()
	{
		var world = new CWorld();
		for (int i = 0; i < 6; i++)
		{
			world.Battle(1, 2 + i, 4 * i, "GER", "POL");
		}
		world.Row("surrender", Day(22), world.Of("POL"), world.Of("GER"), 1, 500, 0);
		// A rising on its land after, near the same fields.
		for (int i = 0; i < 4; i++)
		{
			world.Battle(1, 2 + i, 30 + 4 * i, "GER", "POL");
		}
		CGameState state = world.Read(60);
		var wiki = new CWiki(Localise);
		var r = new CWikiRecord(state, wiki.Words);
		List<CWikiCampaign> campaigns = r.Campaigns(1, out _);
		Assert.Equal(new[] { "Invasion of Poland", "Polish campaign" }, campaigns.Select(c => c.Display).ToArray());
		Assert.Equal(new[] { 6, 4 }, campaigns.Select(c => c.Battles.Count).ToArray());
		Assert.Equal(("POL", Day(22)), (campaigns[0].Invaded, campaigns[0].Surrendered));
		Assert.Equal("", campaigns[1].Invaded);

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, campaigns[0].Id.ToString()))!;
		Assert.EndsWith("Poland surrendered on 23 January 1939.", Says(page.Lead));
		// Its location: its land's country, the map naming no region of it.
		Assert.Equal("Poland", Says(page.Infobox[page.Infobox.FindIndex(row => row.Label == "Location")].Value!));
	}

	[Fact]
	public void Land_on_another_continent_is_named_by_the_region_holding_three_in_five_of_its_battles_else_by_its_continent()
	{
		var world = new CWorld();
		for (int i = 0; i < 5; i++)
		{
			world.Battle(2, 40 + i, i, "GER", "ENG");
		}
		for (int i = 0; i < 4; i++)
		{
			world.Battle(2, 50 + i, i, "GER", "ENG");
		}
		CGameState state = world.Read(30);
		var wiki = new CWiki(Localise);
		var r = new CWikiRecord(state, wiki.Words);
		List<CWikiCampaign> campaigns = r.Campaigns(2, out _);
		Assert.Equal(new[] { "Federated Malaya campaign", "British campaign in Africa" }, campaigns.Select(c => c.Display).ToArray());

		// Its infobox's location: the region, then whose land it was.
		CWikiPage malaya = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, campaigns[0].Id.ToString()))!;
		Assert.Equal("Federated Malaya, United Kingdom", Says(malaya.Infobox[malaya.Infobox.FindIndex(row => row.Label == "Location")].Value!));

		// The war's page lists them a continent a table, and its box a continent a row.
		CWikiPage war = wiki.Page(state, new CWikiAddress(EWikiKind.War, "2"))!;
		CWikiSection section = war.Sections.Single(s => s.Heading == "Campaigns");
		Assert.Equal(new[] { "Asia", "Africa" }, section.Blocks.Where(b => b.Subheading is not null).Select(b => b.Subheading).ToArray());
		Assert.Equal(2, section.Blocks.Count(b => b.Table is not null));
		CWikiTable box = war.Footer.Where(b => b.Fold is not null).Select(b => b.Fold!.Blocks.Single().Table!).Single();
		Assert.Contains(box.Rows, row => Says(row.Cells[0]) == "Campaigns, Asia" && Says(row.Cells[1]) == "Federated Malaya campaign");
		Assert.Contains(box.Rows, row => Says(row.Cells[0]) == "Campaigns, Africa");
	}

	[Fact]
	public void A_civil_wars_two_lands_are_one_where_both_capitals_hold_the_same_of_its_leaders_cores()
	{
		var world = new CWorld();
		for (int i = 0; i < 4; i++)
		{
			world.Battle(3, i % 2 == 0 ? 61 + i / 2 : 65 + i / 2, i, "SPR", "SPA");
		}
		CGameState state = world.Read(30);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		CWikiCampaign spain = Assert.Single(r.Campaigns(3, out _));
		Assert.Equal(4, spain.Battles.Count);
		Assert.Equal("SPA+SPR", spain.Land);
		Assert.Equal("Spanish campaign", spain.Display);
		Assert.Equal(new[] { "SPA", "SPR" }, CWikiCampaignGrouping.SharedCores(state, "SPR", "SPA"));

		// An invader's claim on its victim's capital is no civil war: Warszawa a core of Germany's too, Berlin none of Poland's.
		state.Province(2).Cores.Add(new CCountryTag("GER"));
		Assert.Empty(CWikiCampaignGrouping.SharedCores(state, "GER", "POL"));
	}

	[Fact]
	public void A_campaigns_old_id_opens_the_campaign_holding_its_battle_and_its_notes_move_there()
	{
		(CGameState state, CWiki wiki) = TwoFronts();
		state.Notes.Write("wiki://campaign/1", "", "Its own note.", false, 1);
		state.Notes.Write("wiki://campaign/3", "", "A note of before.", false, 2);
		state.Notes.Write("wiki://battles/campaign-5", "", "A list's note.", false, 3);
		state.Notes.Write("wiki://campaign/2", "", "Still a campaign's.", false, 4);
		state.Notes.Write("wiki://campaign/11", "", "A sideshow's.", false, 5);

		// Battle 3 is the west's campaign's now: its address opens that campaign's page, and its list its list.
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "3"))!;
		Assert.Equal(new CWikiAddress(EWikiKind.Campaign, "1"), page.Address);
		CWikiPage list = wiki.Page(state, new CWikiAddress(EWikiKind.Battles, "campaign-5"))!;
		Assert.Equal(new CWikiAddress(EWikiKind.Battles, "campaign-1"), list.Address);
		// Battle 11 is no listed campaign's: its war's page, and its war's list.
		Assert.Equal(new CWikiAddress(EWikiKind.War, "1"), wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "11"))!.Address);
		Assert.Equal(new CWikiAddress(EWikiKind.Battles, "war-1"), wiki.Page(state, new CWikiAddress(EWikiKind.Battles, "campaign-11"))!.Address);

		// The notes went with them once, after the page's own.
		Assert.Equal("Its own note.\n\nA note of before.", state.Notes.Get("wiki://campaign/1")!.Text);
		Assert.Null(state.Notes.Get("wiki://campaign/3"));
		Assert.Equal("A list's note.", state.Notes.Get("wiki://battles/campaign-1")!.Text);
		Assert.Equal("Still a campaign's.", state.Notes.Get("wiki://campaign/2")!.Text);
		// The sideshow is a campaign still, too small to list but able to grow until a year after it opened: its note stays.
		Assert.Equal("A sideshow's.", state.Notes.Get("wiki://campaign/11")!.Text);
		Assert.Equal(0, CWikiFormerCampaigns.MoveNotes(new CWikiRecord(state, wiki.Words)));
		// A year on it can take no battle, and can never be listed: its note goes where its address leads, its war's page.
		state.SetClock(Day(371, 0));
		Assert.Equal(1, CWikiFormerCampaigns.MoveNotes(new CWikiRecord(state, wiki.Words)));
		Assert.Equal("A sideshow's.", state.Notes.Get("wiki://war/1")!.Text);
		Assert.Equal(0, CWikiFormerCampaigns.MoveNotes(new CWikiRecord(state, wiki.Words)));
	}

	[Fact]
	public void Two_campaigns_of_one_land_years_and_province_are_told_apart_by_the_day_each_opened()
	{
		var world = new CWorld();
		// Warszawa fought over on days 1 to 3, and again on days 100 to 102, more than sixty days on: two campaigns of 1939
		// whose province fought over most is Warszawa.
		for (int day = 1; day <= 3; day++)
		{
			world.Battle(1, 2, day, "GER", "POL");
		}
		for (int day = 100; day <= 102; day++)
		{
			world.Battle(1, 2, day, "GER", "POL");
		}
		CGameState state = world.Read(120);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(new[] { "Polish campaign (1939, Warszawa, Warszawa, 2 Jan 1939)", "Polish campaign (1939, Warszawa, Warszawa, 11 Apr 1939)" },
			r.Campaigns(1, out _).Select(c => c.Display).ToArray());
	}

	[Fact]
	public void The_grouping_is_the_same_on_the_record_cut_at_any_hour()
	{
		// Three years of fighting over Poland's west, east and middle, a battle every few days at a province drawn at random,
		// Poland surrendering on day 400; and the United Kingdom's lands in Asia and Africa.
		var world = new CWorld();
		var random = new Random(7);
		int[] poland = Enumerable.Range(2, 20).ToArray();
		for (int day = 0; day < 1_000; day += random.Next(1, 6))
		{
			world.Battle(1, poland[random.Next(poland.Length)], day, "GER", "POL", random.Next(1, 20));
			if (random.Next(3) == 0)
			{
				world.Battle(2, random.Next(2) == 0 ? 40 + random.Next(7) : 50 + random.Next(4), day, "GER", "ENG", random.Next(1, 10));
			}
		}
		world.Row("surrender", Day(400), world.Of("POL"), world.Of("GER"), 1, 500, 0);
		CGameState state = world.Read(1_010);
		var words = new CWikiWords(Localise);

		Dictionary<int, int> Grouped(CWikiRecord r)
		{
			var of = new Dictionary<int, int>();
			foreach (int war in new[] { 1, 2 })
			{
				var land = r.EngagementsOfWar(war).Select(r.Eng).Where(e => e.Kind == ECombatKind.Land).ToList();
				foreach (CWikiCampaignGrouping.CGroup g in CWikiCampaignGrouping.Of(r, war, land))
				{
					foreach (int battle in g.Battles)
					{
						of[battle] = g.Id;
					}
				}
			}
			return of;
		}
		Dictionary<int, int> whole = Grouped(new CWikiRecord(state, words));
		Assert.True(whole.Values.Distinct().Count() >= 6);
		int compared = 0;
		for (int cut = 50; cut < 1_000; cut += 95)
		{
			Dictionary<int, int> then = Grouped(new CWikiRecord(state, words, Day(cut, 0)));
			Assert.NotEmpty(then);
			foreach ((int battle, int campaign) in then)
			{
				Assert.Equal(whole[battle], campaign);
				compared++;
			}
		}
		Assert.True(compared > 1_000);
	}
}
