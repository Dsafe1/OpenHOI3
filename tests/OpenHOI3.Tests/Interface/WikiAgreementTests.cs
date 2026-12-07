using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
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
/// The Wiki's pages agreeing with their own dates and with the game (<c>docs/mechanics/wiki.md</c>): an encirclement's
/// days counted as its dates give them, as a battle's are, and a siege judged on those days; a campaign's men in the
/// field counted, as its war's men under arms are, while each country was in the war, in each of its spans in it; a
/// country with no land told by what is so of it - the rebels, in exile, its units in the field, or gone; a rising's
/// pocket no encirclement, no infobox row drawn empty, and a pocket's losses its trapped side's by the record's rule.
/// </summary>
public class WikiAgreementTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Eng = new("ENG");
	private static readonly CCountryTag Hun = new("HUN");
	private static readonly CCountryTag Reb = new("REB");
	private static readonly CCountryTag Cze = new("CZE");
	private static readonly CCountryTag Ita = new("ITA");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"ENG" => "United Kingdom",
		"HUN" => "Hungary",
		"REB" => "Partisans",
		"CZE" => "Czechoslovakia",
		"SWE" => "Sweden",
		"ITA" => "Italy",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static IEnumerable<string> Texts(CWikiPage page) => page.Sections.SelectMany(s => s.Blocks)
		.Where(b => b.Paragraph is not null).Select(b => Says(b.Paragraph!));

	/// <summary>An hour of 1939.</summary>
	private static long At(int month, int day, int hour = 0) => (long)new CDate(1939, month, day).DayNumber * CGameState.HoursPerDay + hour;

	/// <summary>
	/// Fall Weiss, declared on 1 August 1939: Germany and Hungary on one side, Poland on the other, Hungary leaving on 20
	/// September and the United Kingdom joining Poland on 5 October. The Lodz pocket, of Poland's, formed on 3 September,
	/// 13:00, and destroyed on 11 September, 02:00; Germany's assaults on Warszawa, 10 September, 20:00, to 23 September,
	/// 04:00; a rising's pocket at Akron, as a save recorded before 2 December 2026 keeps one; and the Kutno pocket, of
	/// Poland's, encircled by nobody the record could name, holding since 20 September. The partisans and Czechoslovakia
	/// hold no land and have a division each. Italy, on Germany's side, left on 31 August and joined again on 5 October,
/// losing men to attrition in August, September and October. Read on 1 November.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Game()
	{
		var state = new CGameState(new CDate(1939, 8, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol, Points = 10 },
				new CProvince(3, "Lodz", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(4, "Akron", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(5, "London", isSea: false) { Owner = Eng, Controller = Eng },
				new CProvince(6, "Budapest", isSea: false) { Owner = Hun, Controller = Hun },
				new CProvince(7, "Kutno", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(8, "Roma", isSea: false) { Owner = Ita, Controller = Ita },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "", Capital = 5 },
				new CCountry { Tag = Hun, Name = "Hungary", DefinitionFile = "", Capital = 6 },
				new CCountry { Tag = Reb, Name = "Partisans", DefinitionFile = "" },
				new CCountry { Tag = Cze, Name = "Czechoslovakia", DefinitionFile = "" },
				new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Capital = 8 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		foreach ((CCountryTag owner, int id) in new[] { (Reb, 90), (Cze, 91) })
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 2, Name = $"{owner.Value} {id}" };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(3) });
			state.Country(owner)!.Units.Add(unit);
		}
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Attackers.Add(Ita);
		war.Defenders.Add(Pol);
		war.Defenders.Add(Eng);
		state.Wars.Add(war);
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), pol = Of("POL"), eng = Of("ENG"), hun = Of("HUN"), reb = Of("REB"), ita = Of("ITA");

		Row("war_started", At(8, 1), 1, ger, pol);
		Row("war_side", At(8, 1), 1, ger, 1, 1);
		Row("war_side", At(8, 1), 1, pol, 0, 1);
		Row("war_side", At(8, 1), 1, hun, 1, 1);
		Row("war_side", At(8, 1), 1, ita, 1, 1);
		Row("war_side", At(8, 31), 1, ita, 1, 0);
		int swe = Of("SWE");
		foreach ((int unit, int owner, int at) in new[] { (10, ger, 1), (11, pol, 2), (12, eng, 5), (13, hun, 1), (14, reb, 4), (15, ger, 7), (16, swe, 7), (17, hun, 3), (18, hun, 7), (19, ita, 8) })
		{
			Row("unit_created", At(8, 1), unit, owner, (int)EUnitKind.Division, at, Of("infantry_brigade"), Of($"Division {unit}"), 0);
		}

		// The first of September: each division in its theatre - Germany's and Hungary's 7, Poland's and Britain's 8.
		Row("unit_month", At(9, 1), 10, ger, 100_000, 1, 7);
		Row("unit_month", At(9, 1), 11, pol, 80_000, 2, 8);
		Row("unit_month", At(9, 1), 12, eng, 50_000, 5, 8);
		Row("unit_month", At(9, 1), 13, hun, 20_000, 1, 7);
		Row("unit_month", At(9, 1), 19, ita, 30_000, 8, 9);
		Row("losses", At(9, 1), 19, ita, (int)ELossCause.Attrition, 1_000);

		// The Lodz pocket: 3 September, 13:00, to 11 September, 02:00 - 7 days and 13 hours, "3–11 September", nine days.
		Row("pocket_started", At(9, 10), 1, pol, ger, 1, 3, 1, 1, 6_000, 0, (int)At(9, 3, 13));
		// A rising's, as a save recorded before keeps one: rebels trapped, nobody's encirclement.
		Row("pocket_started", At(9, 12), 2, reb, 0, 0, 4, 1, 1, 4_500, 0, (int)At(9, 5));
		// A Hungarian division lost attacking into the Lodz pocket while Hungary was at war with Poland, as a save recorded
		// before 2 December 2026 may keep one: not the trapped side's.
		Row("pocket_unit", At(9, 5), 1, 17, hun, (int)EUnitRemoval.NoRetreat, (int)At(9, 5));
		Row("unit_removed", At(9, 5), 17, hun, 3, (int)EUnitRemoval.NoRetreat, 0);

		// Germany's assaults on Warszawa: three, from 10 September, 20:00, to 23 September, 04:00.
		foreach ((int number, long from, long to) in new[] { (101, At(9, 10, 20), At(9, 12)), (102, At(9, 15), At(9, 17)), (103, At(9, 20), At(9, 23, 4)) })
		{
			Row("battle_started", from, number, (int)ECombatKind.Land, 2, 30_000, 20_000, 0, 0, 0, 0, 0, 0, 7, 8);
			Row("battle_country", to, number, ger, 1);
			Row("battle_country", to, number, pol, 2);
			Row("battle_unit", to, number, 10, ger, 1, 0, 0, 0, 0, 0, 1_000);
			Row("battle_unit", to, number, 11, pol, 2, 0, 0, 0, 0, 0, 2_000);
			Row("battle_ended", to, number, (int)ECombatKind.Land, 2, 0, 0, 2, 0, 0, 1);
			if (number == 101)
			{
				Row("pocket_ended", At(9, 11, 2), 1, (int)EPocketEnd.Destroyed, 1, 1, 6_000);
				Row("pocket_unit", At(9, 14), 2, 14, reb, (int)EUnitRemoval.NoRetreat, (int)At(9, 14));
				Row("unit_removed", At(9, 14), 14, reb, 4, (int)EUnitRemoval.NoRetreat, 0);
			}
			if (number == 102)
			{
				Row("war_side", At(9, 20), 1, hun, 1, 0);
				Row("pocket_started", At(9, 27), 3, pol, 0, 0, 7, 1, 1, 3_000, 0, (int)At(9, 20, 18));
			}
			if (number == 103)
			{
				// Lost in the Kutno pocket, of no war: a German division, at war with Poland; a Swedish, neutral; a Hungarian,
				// Hungary having left the war on 20 September.
				foreach ((int unit, int owner) in new[] { (15, ger), (16, swe), (18, hun) })
				{
					Row("pocket_unit", At(9, 25), 3, unit, owner, (int)EUnitRemoval.NoRetreat, (int)At(9, 25));
					Row("unit_removed", At(9, 25), unit, owner, 7, (int)EUnitRemoval.NoRetreat, 0);
				}
			}
		}

		Row("unit_month", At(10, 1), 10, ger, 90_000, 1, 7);
		Row("unit_month", At(10, 1), 11, pol, 60_000, 2, 8);
		Row("unit_month", At(10, 1), 12, eng, 50_000, 5, 8);
		Row("unit_month", At(10, 1), 13, hun, 20_000, 1, 7);
		Row("unit_month", At(10, 1), 19, ita, 30_000, 8, 9);
		Row("losses", At(10, 1), 19, ita, (int)ELossCause.Attrition, 2_000);
		Row("war_side", At(10, 5), 1, eng, 0, 1);
		Row("war_side", At(10, 5), 1, ita, 1, 1);
		Row("losses", At(11, 1), 19, ita, (int)ELossCause.Attrition, 4_000);
		state.SetClock(At(11, 1));
		return (state, new CWiki(Localise));
	}

	[Fact]
	public void An_encirclements_days_are_its_dates_days()
	{
		(CGameState state, CWiki wiki) = Game();

		// 7 days and 13 hours, "3–11 September 1939": nine days, not seven.
		CWikiPage lodz = wiki.Page(state, new CWikiAddress(EWikiKind.Pocket, "1"))!;
		Assert.Equal("3–11 September 1939", Says(lodz.Infobox.Single(row => row.Label == "Date").Value!));
		Assert.EndsWith("It lasted nine days and was destroyed. No division was lost in it.", Says(lodz.Lead));

		// Its war's encirclements say the same.
		CWikiPage war = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		Assert.Contains(Texts(war), t => t.EndsWith("on 3 September 1939; it lasted nine days and was destroyed."));

		// One still holding, from 20 September, 18:00, to 1 November: 20 September to 1 November, both counted.
		CWikiPage kutno = wiki.Page(state, new CWikiAddress(EWikiKind.Pocket, "3"))!;
		Assert.Contains("It has held out for 43 days so far.", Says(kutno.Lead));
		Assert.Equal(9, CWikiRecord.Days(At(9, 3, 13), At(9, 11, 2)));
		Assert.Equal(1, CWikiRecord.Days(At(9, 3), At(9, 3, 23)));
	}

	[Fact]
	public void A_siege_is_judged_on_the_days_its_dates_give()
	{
		(CGameState state, CWiki wiki) = Game();

		// 12 days and 8 hours of assaults, "10–23 September": 14 days, a siege.
		CWikiPage warszawa = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "101"))!;
		Assert.Equal("Siege of Warszawa", warszawa.Title);
		Assert.Contains(Texts(warszawa), t => t.EndsWith("The battle ended on 23 September 1939, after 14 days."));
	}

	/// <summary>
	/// The game's provinces on a map of three rows: Berlin (1), Warszawa (2), London (5) and Roma (8) along the top; Lodz (3)
	/// under Berlin and Warszawa, Kutno (7) under London and Roma; Akron (4) and Budapest (6) along the foot. Warszawa
	/// borders Berlin, London and Lodz, and nothing else.
	/// </summary>
	private static OpenHOI3.Content.Map.CMap Map(string root)
	{
		void Write(string relative, byte[] content)
		{
			string path = System.IO.Path.Combine(root, relative.Replace('/', System.IO.Path.DirectorySeparatorChar));
			System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
			System.IO.File.WriteAllBytes(path, content);
		}
		Write("map/default.map", System.Text.Encoding.Latin1.GetBytes("max_provinces = 9\ndefinitions = \"definition.csv\"\nprovinces = \"provinces.bmp\"\n"));
		Write("map/definition.csv", System.Text.Encoding.Latin1.GetBytes("province;red;green;blue;x;x\n"
			+ string.Concat(Enumerable.Range(1, 8).Select(id => $"{id};{id * 10};0;0;P{id};x\n"))));
		Write("map/adjacencies.csv", System.Text.Encoding.Latin1.GetBytes("From;To;Type;Through;Comment\n-1;-1;;-1;-1\n"));
		(byte, byte, byte) P(int id) => ((byte)(id * 10), 0, 0);
		var rows = new[] { new[] { 4, 4, 4, 4, 6, 6, 6, 6 }, new[] { 3, 3, 3, 3, 3, 7, 7, 7 }, new[] { 1, 1, 2, 2, 5, 5, 8, 8 } };
		Write("map/provinces.bmp", OpenHOI3.Tests.Content.TestBitmap.Rgb24(8, rows.Select(row => row.Select(P).ToArray()).ToArray()));
		return OpenHOI3.Content.Map.CMap.Load(OpenHOI3.Content.CDirectorySettings.At(root), _ => { });
	}

	[Fact]
	public void A_campaigns_men_in_the_field_count_each_country_while_it_was_in_the_war()
	{
		string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "openhoi3-wikiagree-" + Guid.NewGuid().ToString("N"));
		try
		{
			(CGameState state, CWiki wiki) = Game();
			wiki.Map = Map(root);
			Assert.Equal(new[] { 1, 3, 5 }, wiki.Map.Neighbours[2].Where(n => n > 0).OrderBy(n => n).ToArray());
			MenInTheField(state, wiki);
		}
		finally
		{
			if (System.IO.Directory.Exists(root))
			{
				System.IO.Directory.Delete(root, recursive: true);
			}
		}
	}

	[Fact]
	public void A_campaigns_encirclements_are_those_of_its_area()
	{
		string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "openhoi3-wikiagree-" + Guid.NewGuid().ToString("N"));
		try
		{
			(CGameState state, CWiki wiki) = Game();
			CPlaythrough record = state.Playthrough;
			int pol = record.Texts.Of("POL"), ger = record.Texts.Of("GER");
			// Three more Polish pockets while the assaults on Warszawa were made: at Lodz, beside it; at Kutno, away from it;
			// and one formed at Budapest that reached Berlin, beside it, later on.
			record.TableNamed("pocket_started")!.Add(At(9, 15), new[] { 4, pol, ger, 1, 3, 1, 1, 2_000, 0, (int)At(9, 15) });
			record.TableNamed("pocket_started")!.Add(At(9, 16), new[] { 5, pol, ger, 1, 7, 1, 1, 3_000, 0, (int)At(9, 16) });
			record.TableNamed("pocket_started")!.Add(At(9, 17), new[] { 6, pol, ger, 1, 6, 1, 1, 1_000, 0, (int)At(9, 17) });
			record.TableNamed("pocket_province")!.Add(At(9, 18), new[] { 6, 1, 1, (int)At(9, 18), 1 });
			wiki.Map = Map(root);

			CWikiPage campaign = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "101"))!;
			CWikiBlock list = campaign.Sections.Single(s => s.Heading == "Encirclements").Blocks.Single(b => b.Table is not null);
			Assert.Equal(new[] { "4", "6" }, list.Table!.Rows.Select(row => row.Cells[0].Single().Link!.Value.Id).ToArray());
			Assert.NotNull(list.Hint);

			// Its war's page lists every one.
			CWikiPage war = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
			CWikiTable all = war.Sections.Single(s => s.Heading == "Encirclements").Blocks.Single(b => b.Table is not null).Table!;
			Assert.Contains(all.Rows, row => row.Cells[0].Single().Link!.Value.Id == "5");
		}
		finally
		{
			if (System.IO.Directory.Exists(root))
			{
				System.IO.Directory.Delete(root, recursive: true);
			}
		}
	}

	[Fact]
	public void A_pockets_maps_draw_the_trapped_found_in_its_land_and_their_captions_count_those_drawn()
	{
		string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "openhoi3-wikiagree-" + Guid.NewGuid().ToString("N"));
		try
		{
			(CGameState state, CWiki wiki) = Game();
			CPlaythrough record = state.Playthrough;
			int pol = record.Texts.Of("POL"), ger = record.Texts.Of("GER");
			void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
			// Two Polish divisions at Lodz, 9,000 and 6,000 men on 1 October; a pocket there on 3 October that the record
			// counted three divisions in. Both march out to Warszawa on 10 October, and its last land, on 12 October, is
			// counted one division that is not there.
			foreach (int unit in new[] { 20, 21 })
			{
				Row("unit_created", At(8, 1), unit, pol, (int)EUnitKind.Division, 3, record.Texts.Of("infantry_brigade"), record.Texts.Of($"Division {unit}"), 0);
			}
			Row("unit_month", At(10, 1), 20, pol, 90_000, 3, 8);
			Row("unit_month", At(10, 1), 21, pol, 60_000, 3, 8);
			Row("pocket_started", At(10, 3), 7, pol, ger, 1, 3, 1, 3, 20_000, 0, (int)At(10, 3));
			Row("pocket_province", At(10, 3), 7, CPlaythroughPockets.StageFormed, 3, (int)At(10, 3), 3);
			Row("unit_moved", At(10, 10), 20, 2);
			Row("unit_moved", At(10, 10), 21, 2);
			Row("pocket_province", At(10, 12), 7, CPlaythroughPockets.StageLast, 3, (int)At(10, 12), 1);
			Row("pocket_ended", At(10, 13), 7, (int)EPocketEnd.Destroyed, 1, 1, 12_000);
			wiki.Map = Map(root);

			CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Pocket, "7"))!;
			CWikiMapScene scene = page.Sections.Single(s => s.Heading == "Map").Blocks.Single().MapStrip!.Scene!;
			Assert.Equal(2, scene.Moments.Count);
			List<CWikiMapMarker> Counters(int moment) => scene.Moments[moment].Layers.OfType<CWikiMapItems<CWikiMapMarker>>().SelectMany(l => l.Items).ToList();

			// As it formed: the two found, a stack with its men, beside the German and Hungarian divisions in Berlin - and no
			// figure over it. The caption counts those drawn, their men the figure under their stack, as of the month's turn.
			Assert.Equal("As it formed, 3 Oct 1939: two divisions, 15,000 men as of 1 Oct 1939.", scene.Moments[0].Caption);
			Assert.Equal(new[] { ("10", ""), ("13", "11,000"), ("20", ""), ("21", "15,000") }, Counters(0).Select(m => (m.Link!.Value.Id, m.Label)).ToArray());
			Assert.All(scene.Moments, m => Assert.Empty(m.Layers.OfType<CWikiMapItems<CWikiMapLabel>>()));

			// Its last stand: none of the trapped there, none drawn, and no figure given.
			Assert.Equal("Its last stand, 12 Oct 1939: none of its divisions found in its land.", scene.Moments[1].Caption);
			Assert.Equal(new[] { "10", "13" }, Counters(1).Select(m => m.Link!.Value.Id).ToArray());
			Assert.Contains(scene.Legend, entry => entry.Label == "Poland's side");
			// The rule behind the section's "[?]".
			Assert.StartsWith("Each map draws the trapped divisions found", page.Sections.Single(s => s.Heading == "Map").Hint);

			// As many found as the record counted: its own men at the stage's hour; at its largest, none of its own.
			long hour = At(10, 3);
			Assert.Equal("As it formed, 3 Oct 1939: three divisions, 20,000 men.", CWikiPocketMap.Caption(wiki.Words, CPlaythroughPockets.StageFormed, false, hour, 3, 20_000, hour));
			Assert.Equal("At its largest, 3 Oct 1939: three divisions.", CWikiPocketMap.Caption(wiki.Words, CPlaythroughPockets.StageLargest, false, hour, 3, null, At(10, 1)));
			Assert.Equal("As it stands, 3 Oct 1939: one division, 900 men.", CWikiPocketMap.Caption(wiki.Words, CPlaythroughPockets.StageLast, true, hour, 1, 900, hour + 5));
		}
		finally
		{
			if (System.IO.Directory.Exists(root))
			{
				System.IO.Directory.Delete(root, recursive: true);
			}
		}
	}

	private static void MenInTheField(CGameState state, CWiki wiki)
	{
		CWikiPage campaign = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "101"))!;
		CWikiChart chart = campaign.Statistics.Single(s => s.Heading == "Men in the field").Blocks.First().Chart!;
		int Day(int month) => (int)(At(month, 1) / CGameState.HoursPerDay);

		// The land units in its battles' province, Warszawa, and beside it. 1 September: Germany's 10,000 and Hungary's 2,000
		// in Berlin; Poland's 8,000, not the United Kingdom's 5,000 in London - it joined on 5 October, more than a month
		// after. 1 October: Hungary had left on 20 September; the United Kingdom is counted from the first of the month it
		// joined in, as the war's men under arms count it; Italy's 3,000 in Roma, in the war again, are not beside it.
		Assert.Equal(new[] { (Day(9), new long[] { 12_000, 8_000 }), (Day(10), new long[] { 9_000, 11_000 }) },
			chart.Points.Select(p => (p.Day, p.Values)).ToArray(), new PointComparer());
		CWikiInfoRow start = campaign.Infobox[campaign.Infobox.FindIndex(row => row.Label == "Strength") + 1];
		Assert.Equal(("12,000 men at the start", "8,000 men at the start"), (Says(start.Left!), Says(start.Right!)));

		// The war's own chart, wherever they stood, by the same rule - Italy's 3,000 in its theatre 9 too, but on 1
		// September, out of the war between its two spans.
		CWikiPage war = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		CWikiChart armies = war.Statistics.Single(s => s.Heading == "Men under arms").Blocks.Single().Chart!;
		Assert.Equal(new[] { (Day(9), new long[] { 12_000, 8_000 }), (Day(10), new long[] { 12_000, 11_000 }) },
			armies.Points.Select(p => (p.Day, p.Values)).ToArray(), new PointComparer());
	}

	[Fact]
	public void A_country_that_left_a_war_and_joined_again_is_counted_in_its_spans_alone()
	{
		(CGameState state, CWiki wiki) = Game();
		var record = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(new[] { (At(8, 1), At(8, 31)), (At(10, 5), -1L) }, record.WarSpans(1)["ITA"].Spans.ToArray());

		// In the war in each span alone, on the same side both times: out of it between them, and one row of the war's
		// sides, not two.
		Assert.Equal(new[] { (At(8, 1), At(8, 31), 1), (At(10, 5), -1L, 1) }, record.SideSpans(1)["ITA"].ToArray());
		Assert.Equal(0, record.SideIn(1, "ITA", At(9, 15)));
		Assert.Equal(1, record.SideIn(1, "ITA", At(10, 6)));
		Assert.Equal(new[] { 1 }, record.SidesOf(1, "ITA"));
	}

	[Fact]
	public void A_country_with_no_land_but_divisions_in_the_field_is_not_gone()
	{
		(CGameState state, CWiki wiki) = Game();
		string Row(CWikiPage page, string label) => Says(page.Infobox.Single(row => row.Label == label).Value!);

		// The rebels hold no land of their own, and their division is on the map: no fate, its count, in the present.
		CWikiPage rebels = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "REB"))!;
		Assert.DoesNotContain("Fate", rebels.Infobox.Select(row => row.Label));
		Assert.Equal("one division", Row(rebels, "Order of battle"));
		Assert.Equal("Partisans are the rebels of this playthrough's risings; they hold no land of their own. They have one division in the field.",
			Says(rebels.Lead));

		// A country with none either and a division still in the field.
		CWikiPage czechoslovakia = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "CZE"))!;
		Assert.Equal("Holds no land", Row(czechoslovakia, "Fate"));
		Assert.Equal("Czechoslovakia is a country of this playthrough; it holds no land now. It still has one division in the field.", Says(czechoslovakia.Lead));

		// Its government in exile, its division gone: in exile, still.
		CCountry cze = state.Country(Cze)!;
		cze.InExile = true;
		cze.Units.Clear();
		czechoslovakia = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "CZE"))!;
		Assert.Equal("Government in exile", Row(czechoslovakia, "Fate"));
		Assert.Equal("Czechoslovakia is a country of this playthrough, its government in exile; it holds no land now.", Says(czechoslovakia.Lead));

		// Neither, and once a holder of land - a province it lost in the record: gone, as before, its fate and its lead
		// telling that loss, how not known (WikiCountryLandTests). (One that never held any is not formed: WikiCountryNeverTests.)
		cze.InExile = false;
		CPlaythrough record = state.Playthrough;
		record.TableNamed("province_owner")!.Add(0, 3, record.Texts.Of("CZE"), record.Texts.Of("GER"), 0);
		czechoslovakia = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "CZE"))!;
		Assert.StartsWith("Lost the last of its land to Germany, ", Row(czechoslovakia, "Fate"));
		Assert.StartsWith("Czechoslovakia was a country of this playthrough; it holds no land now. The last of its land passed to Germany on ",
			Says(czechoslovakia.Lead));
	}

	[Fact]
	public void A_risings_pocket_of_an_older_record_is_no_encirclement_and_no_row_is_drawn_empty()
	{
		(CGameState state, CWiki wiki) = Game();

		// The rebels' pocket at Akron, as the record no longer makes one: no page, in no list and no search.
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Pocket, "2")));
		CWikiTable largest = wiki.Page(state, new CWikiAddress(EWikiKind.List, "largest-encirclements"))!.Sections
			.SelectMany(s => s.Blocks).Single(b => b.Table is not null).Table!;
		Assert.Equal(new[] { "Lodz pocket", "Kutno pocket" }, largest.Rows.Select(row => Says(row.Cells[1])).ToArray());
		Assert.DoesNotContain(wiki.Search(state, "Akron"), found => found.Address.Kind == EWikiKind.Pocket);

		// One whose encircler the record could not name: no empty row, and a lead that names nobody.
		CWikiPage kutno = wiki.Page(state, new CWikiAddress(EWikiKind.Pocket, "3"))!;
		Assert.DoesNotContain("Encircled by", kutno.Infobox.Select(row => row.Label));
		Assert.StartsWith("The Kutno pocket formed on 20 September 1939, when one division of Poland, 3,000 men, was cut off from its homeland. ", Says(kutno.Lead));
		Assert.All(kutno.Infobox.Where(row => !row.Band && row.Left is null), row => Assert.NotEqual("", Says(row.Value!).Trim()));
	}

	[Fact]
	public void A_pockets_divisions_lost_are_the_trapped_sides_by_the_records_own_rule()
	{
		(CGameState state, CWiki wiki) = Game();

		// Kutno, of no war: the neutral's and the Hungarian's that had left the war are Poland's side; the German's not.
		CWikiPage kutno = wiki.Page(state, new CWikiAddress(EWikiKind.Pocket, "3"))!;
		CWikiTable lost = kutno.Sections.Single(s => s.Heading == "Divisions lost in it").Blocks.Single().Table!;
		Assert.Equal(new[] { "Division 16", "Division 18" }, lost.Rows.Select(row => Says(row.Cells[0])).ToArray());

		// Lodz: the Hungarian lost while Hungary fought Poland was not in it, on its page and its unit's alike.
		CWikiPage lodz = wiki.Page(state, new CWikiAddress(EWikiKind.Pocket, "1"))!;
		Assert.EndsWith("No division was lost in it.", Says(lodz.Lead));
		var record = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Empty(record.T("pocket_unit").Where(record.T("pocket_unit").ColumnOf("unit"), 17));
		Assert.True(record.AtWarAt("HUN", "POL", At(9, 5)));
		Assert.False(record.AtWarAt("HUN", "POL", At(9, 25)));
		Assert.False(record.AtWarAt("ENG", "GER", At(9, 25)));
		Assert.True(record.AtWarAt("ENG", "GER", At(10, 25)));

		// The record's own rule, the same.
		Assert.True(CPlaythroughPockets.OfTrappedSide(new CCountryTag("SWE"), Pol, _ => false));
		Assert.False(CPlaythroughPockets.OfTrappedSide(Ger, Pol, _ => true));
		Assert.False(CPlaythroughPockets.OfTrappedSide(Reb, Pol, _ => false));
		Assert.True(CPlaythroughPockets.OfTrappedSide(Pol, Pol, _ => true));
	}

	private sealed class PointComparer : IEqualityComparer<(int Day, long[] Values)>
	{
		public bool Equals((int Day, long[] Values) a, (int Day, long[] Values) b) => a.Day == b.Day && a.Values.SequenceEqual(b.Values);

		public int GetHashCode((int Day, long[] Values) point) => point.Day;
	}
}
