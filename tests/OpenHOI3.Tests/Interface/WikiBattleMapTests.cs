using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The maps of battles and campaigns (<c>docs/mechanics/wiki.md</c>, section 5a): a battle's close-up in its infobox - its
/// units as counters where each stood as it began, arrows from where the attack came, the day in the caption - and
/// a campaign's figures over each side's land and its front.
/// </summary>
public sealed class WikiBattleMapTests : IDisposable
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Slo = new("SLO");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"SLO" => "Slovakia",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"SLO_ADJ" => "Slovak",
		"BATTLE_OF" => "Battle of",
		"axis" => "Axis",
		"comintern" => "Comintern",
		"comintern_ADJ" => "Comintern",
		_ => key,
	};

	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-wikimap-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	/// <summary>
	/// A map of three land provinces in a row, four pixels high: Soldau (2) in the west, Mlawa (1) in the middle, Ciechanow
	/// (3) in the east - each two pixels wide, so that Soldau and Ciechanow both border Mlawa and not each other.
	/// </summary>
	private CMap Map()
	{
		void Write(string relative, byte[] content)
		{
			string path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, content);
		}
		Write("map/default.map", Encoding.Latin1.GetBytes("max_provinces = 4\ndefinitions = \"definition.csv\"\nprovinces = \"provinces.bmp\"\n"));
		Write("map/definition.csv", Encoding.Latin1.GetBytes("province;red;green;blue;x;x\n1;10;0;0;Mlawa;x\n2;20;0;0;Soldau;x\n3;30;0;0;Ciechanow;x\n"));
		Write("map/adjacencies.csv", Encoding.Latin1.GetBytes("From;To;Type;Through;Comment\n-1;-1;;-1;-1\n"));
		(byte, byte, byte) a = (10, 0, 0), b = (20, 0, 0), c = (30, 0, 0);
		var row = new[] { b, b, a, a, c, c };
		Write("map/provinces.bmp", TestBitmap.Rgb24(6, new[] { row, row, row, row }));
		return CMap.Load(CDirectorySettings.At(_root), _ => { });
	}

	/// <summary>A German division in Soldau attacking Mlawa, held by two Polish ones; a third Polish one in Ciechanow, in no battle.</summary>
	/// <remarks>
	/// With <paramref name="slovakFaction"/>, a Slovak division in Soldau too - or in <paramref name="slovakAt"/> - in that
	/// faction ("" none) and Germany in <paramref name="germanFaction"/>: it joins the German one in a second engagement at
	/// Mlawa a day later - or <paramref name="againDays"/> - of the same battle - or, <paramref name="germanAgain"/> false,
	/// attacks alone in it. The battle opens on 1 September, or on the day of the month <paramref name="openDay"/>.
	/// </remarks>
	private static (CGameState State, CWiki Wiki) Mlawa(CMap map, string? slovakFaction = null, string germanFaction = "", int slovakAt = 2,
		bool germanAgain = true, int openDay = 1, int againDays = 1)
	{
		var countries = new List<CCountry>
		{
			new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Color = new CColor(0.4f, 0.4f, 0.4f, 1f), Faction = germanFaction },
			new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Color = new CColor(0.8f, 0.3f, 0.3f, 1f) },
		};
		if (slovakFaction is not null)
		{
			countries.Add(new CCountry { Tag = Slo, Name = "Slovakia", DefinitionFile = "", Color = new CColor(0.3f, 0.3f, 0.8f, 1f), Faction = slovakFaction });
		}
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Soldau", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(3, "Ciechanow", isSea: false) { Owner = Pol, Controller = Pol },
			},
			countries.ToArray());
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id, int location, string name)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = location, Name = name };
			for (int i = 0; i < 2; i++)
			{
				unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10 + i, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			}
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Division(Ger, 1, 2, "1. Infanterie-Division");
		CUnit first = Division(Pol, 2, 1, "8 Dywizja Piechoty"), second = Division(Pol, 3, 1, "20 Dywizja Piechoty");
		Division(Pol, 4, 3, "Armia Modlin");
		CUnit? slovak = slovakFaction is null ? null : Division(Slo, 5, slovakAt, "1. pesia divízia");
		state.Playthrough.Start(state);
		state.SetClock(state.TotalHours + (openDay - 1) * 24L);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(german);
		battle.Defender.Add(first);
		battle.Defender.Add(second);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, german.SubUnits[0], 4_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, first.SubUnits[0], 9_000, ELossCause.Combat, battle);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		if (slovak is not null)
		{
			state.SetClock(state.TotalHours + againDays * 24L);
			var again = new CCombat(1, ECombatKind.Land);
			if (germanAgain)
			{
				again.Attacker.Add(german);
			}
			again.Attacker.Add(slovak);
			again.Defender.Add(first);
			again.Defender.Add(second);
			state.Combats.Add(again);
			CStrengthTrace.Lost(state, slovak.SubUnits[0], 2_000, ELossCause.Combat, again);
			CStrengthTrace.Lost(state, second.SubUnits[0], 3_000, ELossCause.Combat, again);
			again.IsConcluded = true;
			state.Playthrough.BattleEnded(state, again);
		}
		return (state, new CWiki(Localise) { Map = map });
	}

	[Theory]
	// Germany and Slovakia in no faction: the battle's camp is "German and Slovak", and so was the engagement shown, its
	// second - the one of the most units - so it says both.
	[InlineData("", "", "German and Slovak side", "Polish side")]
	// Both of a faction with an _ADJ: the faction.
	[InlineData("comintern", "comintern", "Comintern side", "Polish side")]
	// Both of one with none: phrased around the names, the other camp's too.
	[InlineData("axis", "axis", "the Axis' side", "Poland's side")]
	public void A_battle_maps_camps_are_named_as_its_page_names_them_and_its_figures_by_who_fought_the_engagement_shown(
		string slovakFaction, string germanFaction, string key1, string key2)
	{
		CMap map = Map();
		(CGameState state, CWiki wiki) = Mlawa(map, slovakFaction, germanFaction);
		var r = new CWikiRecord(state, wiki.Words) { Map = map };
		Assert.Single(r.EngagementsOf(1).Skip(1));
		Assert.Equal(new[] { "GER", "SLO" }, r.CampCountries(1, CWikiBattleMap.Attacker));
		Assert.Equal(new[] { "GER" }, r.EngagementCountries(r.EngagementsOf(1)[0], CWikiBattleMap.Attacker));

		CWikiMapScene scene = CWikiBattleMap.Scene(r, 1)!;
		Assert.Equal("The map of the battle as of 2 Sep 1939.", scene.Moments[0].Caption);
		Assert.Equal(new[] { key1, key2 }, scene.Legend.Where(e => e.Shade.Role is EWikiMapRole.EncirclerSide or EWikiMapRole.TrappedSide && !e.Shade.Own)
			.Select(e => e.Label));
	}

	[Fact]
	public void A_land_battles_infobox_has_a_close_up_of_its_units_where_each_stood_and_an_arrow_from_where_the_attack_came()
	{
		CMap map = Map();
		(CGameState state, CWiki wiki) = Mlawa(map);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "1"))!;

		CWikiMapScene scene = page.InfoboxMap!;
		Assert.True(page.HasInfobox);
		Assert.Equal(EWikiMapMode.Mixed, scene.Mode);
		CWikiMapMoment moment = Assert.Single(scene.Moments);
		// Its one engagement is its largest: captioned plainly by its day.
		Assert.Equal("The map of the battle as of 1 Sep 1939.", moment.Caption);

		// The defenders stacked in the battle's province, in their order, the attacker beside it; the division in no battle
		// is not drawn. Each a division of two brigades: XX. No month's turn yet, so no stack has figures.
		List<CWikiMapMarker> counters = moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().Single().Items;
		Assert.Equal(new[] { 2, 1, 1 }, counters.Select(m => m.At.Province));
		Assert.All(counters, m => Assert.Equal("infantry_brigade", m.Type));
		Assert.All(counters, m => Assert.Equal(1, m.Size));
		Assert.All(counters, m => Assert.Equal("", m.Label));
		// Each side's counters in its leading country's colour.
		Assert.Equal(CWikiPocketMap.CountryColour(new CWikiRecord(state, wiki.Words), "GER"), counters[0].Shade);
		Assert.Equal(CWikiPocketMap.CountryColour(new CWikiRecord(state, wiki.Words), "POL"), counters[1].Shade);
		Assert.Equal(map.Positions[1], new CMapPosition(counters[1].At.X, counters[1].At.Y));

		// One attack, from Soldau into Mlawa, in the attacker's colour.
		CWikiMapArrow arrow = moment.Layers.OfType<CWikiMapItems<CWikiMapArrow>>().Single().Items.Single();
		Assert.Equal((2, 1, EWikiMapArrowStyle.Attack), (arrow.From.Province, arrow.To.Province, arrow.Style));
		Assert.Equal(counters[0].Shade, arrow.Shade);

		// Each province shaded by its holder's side, and its holder for the political colours.
		var fills = moment.Layers.OfType<CWikiMapFills>().Single().Shades;
		Assert.Equal(EWikiMapRole.TrappedSide, fills[1].Role);
		Assert.Equal(EWikiMapRole.EncirclerSide, fills[2].Role);
		Assert.Equal(EWikiMapRole.TrappedSide, fills[3].Role);
		Assert.Equal("GER", moment.Layers.OfType<CWikiMapBorders>().Single().Holders[2]);
		Assert.True(scene.Countries.ContainsKey("POL"));
	}

	[Fact]
	public void A_battle_map_shows_the_engagement_of_the_most_units_and_an_arrow_from_every_attack_of_the_battle()
	{
		// The Germans attack from Soldau on the 1st, three units in all; the Slovaks alone from Ciechanow on the 2nd, three too.
		CMap map = Map();
		(CGameState state, CWiki wiki) = Mlawa(map, slovakFaction: "", slovakAt: 3, germanAgain: false);
		var r = new CWikiRecord(state, wiki.Words) { Map = map };
		CWikiMapMoment moment = Assert.Single(CWikiBattleMap.Scene(r, 1)!.Moments);

		// As many in each: the first shown, its counters alone - the Germans in Soldau, the Poles in Mlawa.
		Assert.Equal(r.Eng(r.EngagementsOf(1)[0]).Start, moment.Hour);
		Assert.Equal("The map of the battle as of 1 Sep 1939.", moment.Caption);
		Assert.Equal(new[] { 2, 1, 1 }, moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().Single().Items.Select(m => m.At.Province));
		// Both attacks' arrows, the Slovak one from Ciechanow though its counter is not drawn.
		Assert.Equal(new[] { (2, 1), (3, 1) }, moment.Layers.OfType<CWikiMapItems<CWikiMapArrow>>().Single().Items.Select(a => (a.From.Province, a.To.Province)));

		// The Slovaks joined by the Germans on the 2nd: four units, the largest, shown at its own hour with its own figures.
		(state, wiki) = Mlawa(map, slovakFaction: "", slovakAt: 3);
		r = new CWikiRecord(state, wiki.Words) { Map = map };
		moment = CWikiBattleMap.Scene(r, 1)!.Moments[0];
		Assert.Equal(r.Eng(r.EngagementsOf(1)[1]).Start, moment.Hour);
		Assert.Equal("The map of the battle as of 2 Sep 1939.", moment.Caption);
		Assert.Equal(new[] { 2, 3, 1, 1 }, moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().Single().Items.Select(m => m.At.Province));
	}

	[Fact]
	public void A_battle_maps_close_up_leaves_its_nearest_arrow_four_counters_long_and_every_stack_room()
	{
		// Attacks from ten pixels west and thirty north-east of the battle.
		var target = CWikiMapPoint.At(500, 300);
		var sources = new[] { CWikiMapPoint.At(490, 300), CWikiMapPoint.At(520, 322) };
		CWikiMapView view = CWikiBattleMap.Close(target, sources, 2000, 1000);

		// The nearest arrow asks for a view 10 / (4 x 24/340) = 35 pixels wide; the stacks' room, more - the two attacks 23
		// pixels apart north to south, with a counter and a half above and below.
		double counter = CWikiBattleMap.CounterShare * view.Width;
		Assert.True(view.Width >= 35);
		Assert.Equal(Math.Round(view.Width / CWikiMapPainter.Aspect), view.Height);
		foreach (CWikiMapPoint p in sources.Append(target))
		{
			Assert.InRange(p.X, view.X + CWikiBattleMap.EdgeCounters * counter - 1, view.X + view.Width - CWikiBattleMap.EdgeCounters * counter + 1);
			Assert.InRange(p.Y, view.Y + CWikiBattleMap.EdgeCounters * counter - 1, view.Y + view.Height - CWikiBattleMap.EdgeCounters * counter + 1);
		}
		// One attack alone: as near as its arrow asks.
		Assert.Equal(35, CWikiBattleMap.Close(target, sources.Take(1).ToList(), 2000, 1000).Width);
	}

	[Fact]
	public void A_stacks_men_are_its_units_at_the_months_turn_written_on_its_last_counter()
	{
		CMap map = Map();
		(CGameState state, CWiki wiki) = Mlawa(map);
		var r = new CWikiRecord(state, wiki.Words) { Map = map };
		// The month's turn the record wrote before the battle: 2,500 and 3,000 men in the two Polish divisions.
		var months = state.Playthrough.TableNamed("unit_month")!;
		long turn = new CDate(1939, 9, 1).DayNumber * 24L;
		int pol = state.Playthrough.Texts.Of("POL");
		foreach ((int unit, int strength) in new[] { (2, 25_000), (3, 30_000) })
		{
			months.Add(turn, unit, pol, strength, 1, 0, -1, 0, 0);
		}
		CWikiMapMoment moment = CWikiBattleMap.Scene(r, 1)!.Moments[0];

		List<CWikiMapMarker> counters = moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().Single().Items;
		// The German stack has no row that day, so no figure; the Polish stack's sum on its top counter alone.
		Assert.Equal(new[] { "", "", "5,500" }, counters.Select(m => m.Label));
		Assert.Equal("The map of the battle as of 1 Sep 1939.", moment.Caption);
		// When they were counted is behind the caption's "[?]".
		Assert.Contains("on 1 Sep 1939", moment.CaptionHint);
	}

	[Fact]
	public void A_unit_stood_where_its_road_last_took_it_by_the_hour()
	{
		CMap map = Map();
		(CGameState state, CWiki wiki) = Mlawa(map);
		var r = new CWikiRecord(state, wiki.Words) { Map = map };
		long start = r.Eng(1).Start;
		// Made at Soldau as the record began, the battle's own hour: there.
		Assert.Equal(2, CWikiBattleMap.PlaceAt(r, 1, start));
		var moved = state.Playthrough.TableNamed("unit_moved")!;
		moved.Add(start + 5, 1, 1);
		// A move in a later hour is not where it stood before; in its own hour it is - a defender marching in as a battle begins.
		Assert.Equal(2, CWikiBattleMap.PlaceAt(r, 1, start + 4));
		Assert.Equal(1, CWikiBattleMap.PlaceAt(r, 1, start + 5));
		// A unit the record never saw stood nowhere.
		Assert.Equal(0, CWikiBattleMap.PlaceAt(r, 99, start));
	}

	[Fact]
	public void A_road_read_once_for_a_scene_places_a_unit_as_walking_it_does()
	{
		CMap map = Map();
		(CGameState state, CWiki wiki) = Mlawa(map);
		var r = new CWikiRecord(state, wiki.Words) { Map = map };
		long start = r.Eng(1).Start;
		var moved = state.Playthrough.TableNamed("unit_moved")!;
		moved.Add(start + 5, 1, 1);
		moved.Add(start + 9, 1, 3);
		moved.Add(start + 9, 1, 2);
		// The road is read on the first ask and kept: the hours asked in any order, a step's own hour, two steps in one hour.
		var roads = new Dictionary<int, (long[] Latest, int[] Provinces)>();
		foreach (long hour in new[] { start + 9, start, start + 4, start + 5, start + 8, start - 1, start + 100, 0L })
		{
			Assert.Equal(CWikiBattleMap.PlaceAt(r, 1, hour), CWikiBattleMap.PlaceAt(roads, r, 1, hour));
		}
		Assert.Equal(2, CWikiBattleMap.PlaceAt(roads, r, 1, start + 9));
		Assert.Equal(1, CWikiBattleMap.PlaceAt(roads, r, 1, start + 8));
		Assert.Equal(0, CWikiBattleMap.PlaceAt(roads, r, 99, start));
		Assert.Equal(new[] { 1, 99 }, roads.Keys.Order());
	}

	[Fact]
	public void A_campaigns_front_is_stressed_where_the_two_sides_land_meets()
	{
		// 1 and 2 the first side's, 3 the second's, 4 nobody's: 2 meets 3, 1 meets 4.
		var neighbours = new[] { Array.Empty<int>(), new[] { 2, 4 }, new[] { 1, 3 }, new[] { 2, 4 }, new[] { 1, 3 } };
		var borders = new CWikiMapBorders();
		borders.Sides[1] = 1;
		borders.Sides[2] = 1;
		borders.Sides[3] = 2;
		CWikiCampaignMap.Front(neighbours, new[] { 1, 2, 3, 4 }, borders);
		Assert.Equal(new[] { (2, 3) }, borders.Stressed.ToArray());
	}

	[Fact]
	public void A_campaigns_figures_are_written_as_a_videos_armies_each_on_its_own_land_and_never_over_the_other()
	{
		var view = new CWikiMapView(0, 0, 600, 400);
		// The first side's land west of x 200, the second's to x 400, the sea east of it.
		int ProvinceAt(int x, int y) => x < 200 ? 1 : x < 400 ? 3 : 4;
		var borders = new CWikiMapBorders();
		borders.Sides[1] = 1;
		borders.Sides[3] = 2;
		// Both armies' middles just east of the front, the first's on the enemy's land.
		var armies = new[]
		{
			new CWikiVideoArmy(1, 2, 3_137_624, 205, 200, new HashSet<int> { 1 }),
			new CWikiVideoArmy(2, 1, 6_119_398, 215, 200, new HashSet<int> { 2 }),
		};
		List<CWikiMapLabel> labels = CWikiCampaignMap.Labels(view, ProvinceAt, id => id == 4, borders, armies).Items;

		Assert.Equal(new[] { "6,119,398", "3,137,624" }, labels.Select(l => l.Text));
		// Sized as a video's, a million men's capitals 1/26 of the view's height, by the fifth root of the men.
		var placer = new CWikiVideoLabels(view) { HeightShare = CWikiCampaignMap.LabelShare };
		Assert.Equal(new[] { placer.HeightOf(6_119_398), placer.HeightOf(3_137_624) }, labels.Select(l => l.Height));
		// Each on its own side's land, and the two clear of each other.
		Assert.Equal(2, borders.Sides[ProvinceAt(labels[0].At.X, labels[0].At.Y)]);
		Assert.Equal(1, borders.Sides[ProvinceAt(labels[1].At.X, labels[1].At.Y)]);
		(double w0, double h0) = CWikiVideoLabels.SizeOf(labels[0].Text, labels[0].Height);
		(double w1, double h1) = CWikiVideoLabels.SizeOf(labels[1].Text, labels[1].Height);
		Assert.True(Math.Abs(labels[0].At.X - labels[1].At.X) >= (w0 + w1) / 2 - 1 || Math.Abs(labels[0].At.Y - labels[1].At.Y) >= (h0 + h1) / 2 - 1);
	}

	[Fact]
	public void A_saved_page_carries_its_infobox_map_painted_with_its_overlays_over_it_and_its_caption()
	{
		var scene = new CWikiMapScene { View = new CWikiMapView(0, 0, 60, 40), Mode = EWikiMapMode.Mixed };
		var moment = new CWikiMapMoment { Caption = "As it began, 1 Sep 1939" };
		var arrows = new CWikiMapItems<CWikiMapArrow>();
		arrows.Items.Add(new CWikiMapArrow { From = CWikiMapPoint.At(10, 20), To = CWikiMapPoint.At(40, 20), Style = EWikiMapArrowStyle.Attack,
			Shade = CWikiMapShade.Colour(0x66, 0x66, 0x66) });
		var markers = new CWikiMapItems<CWikiMapMarker>();
		markers.Items.Add(new CWikiMapMarker { At = CWikiMapPoint.At(10, 20), Type = "infantry_brigade", Shade = CWikiMapShade.Colour(0x66, 0x66, 0x66) });
		markers.Items.Add(new CWikiMapMarker { At = CWikiMapPoint.At(10, 20), Type = "infantry_brigade", Shade = CWikiMapShade.Colour(0x66, 0x66, 0x66), Label = "18,000" });
		var labels = new CWikiMapItems<CWikiMapLabel>();
		labels.Items.Add(new CWikiMapLabel { At = CWikiMapPoint.At(30, 10), Text = "3,137,624", Height = 5 });
		moment.Layers.Add(arrows);
		moment.Layers.Add(markers);
		moment.Layers.Add(labels);
		scene.Moments.Add(moment);
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Battle, "1"), "Battle of Mlawa") { InfoboxTitle = "Battle of Mlawa", InfoboxMap = scene };
		var painted = new List<EWikiMapMode?>();
		string html = new CWikiHtml(new CWikiWords(Localise), _ => null, (strip, frame) =>
		{
			painted.Add(strip.Scene?.Mode);
			return new byte[] { 1, 2, 3 };
		}).Write(page, "1 January 1940");

		// Painted once, in the scene's own mode; the overlays an SVG of the picture's size over it.
		Assert.Equal(new EWikiMapMode?[] { EWikiMapMode.Mixed }, painted);
		Assert.Contains("<div class=\"mapbox\"><img alt=\"\" src=\"data:image/png;base64,AQID\"><svg viewBox=\"0 0 960 640\"", html);
		Assert.Contains("<polygon fill=\"#666666\"", html);
		// Two counters fanned, the stack's words its top one's, once.
		Assert.Equal(2, html.Split("<rect ").Length - 1);
		Assert.Equal(1, html.Split(">18,000</text>").Length - 1);
		Assert.Contains(">3,137,624</text>", html);
		Assert.Contains("<div class=\"infobox-caption\">As it began, 1 Sep 1939</div>", html);
	}

	[Fact]
	public void The_months_turn_nearest_a_moment_is_taken_the_earlier_of_two_as_near()
	{
		Assert.Null(CWikiMapMen.Nearest(Array.Empty<long>(), 100));
		Assert.Equal(720, CWikiMapMen.Nearest(new long[] { 0, 720, 1464 }, 800));
		Assert.Equal(0, CWikiMapMen.Nearest(new long[] { 0, 720 }, 360));
	}

	[Fact]
	public void A_campaigns_strength_at_the_start_is_never_counted_after_it_opened_when_a_turn_before_is_near_nor_after_it_ended()
	{
		const long day = CGameState.HoursPerDay, reach = 32 * day;
		// The turns of 1 September (day 0) and 1 October (day 30).
		long[] turns = { 0, 30 * day };
		// Fought from 18 to 29 September: 1 October is the nearer turn, but after its end; 1 September, 17 days before, is taken.
		Assert.Equal(0, CWikiMapMen.Opening(turns, 17 * day, 28 * day, reach));
		// A short campaign inside one month, 3 to 9 September: the month's turn before it.
		Assert.Equal(0, CWikiMapMen.Opening(turns, 2 * day, 8 * day, reach));
		// Fought from 18 to 29 September, its turn before out of reach: never 1 October, after its end - no figure.
		Assert.Null(CWikiMapMen.Opening(new long[] { 30 * day }, 17 * day, 28 * day, reach));
		// Opening just after a month's turn: that turn, hours before it.
		Assert.Equal(30 * day, CWikiMapMen.Opening(turns, 30 * day + 5, 31 * day, reach));
		// Its turn before out of reach, the first after it while it was still fought.
		Assert.Equal(30 * day, CWikiMapMen.Opening(new long[] { 30 * day }, 20 * day, 40 * day, reach));
		// A short campaign inside one month, with no turn before it in the record: none.
		Assert.Null(CWikiMapMen.Opening(new long[] { 30 * day }, 3 * day, 9 * day, reach));
		Assert.Null(CWikiMapMen.Opening(Array.Empty<long>(), 0, day, reach));
	}

	[Theory]
	// Fought 28 September to 3 October: its most men at the turn of 1 October, its end's nearest - drawn on 1 October, not 3.
	[InlineData(28, 5, "1,000 men at the start\n3,000 men at most (1 Oct 1939)", "1 Oct 1939")]
	// Fought 10 to 11 September, between two turns: its strength at the start alone, 1 September's - drawn then, not on the 10th.
	[InlineData(10, 1, "1,000 men at the start", "1 Sep 1939")]
	public void A_campaigns_infobox_map_is_drawn_at_its_turn_of_most_men(int openDay, int againDays, string strength, string shown)
	{
		CMap map = Map();
		(CGameState state, CWiki wiki) = Mlawa(map, slovakFaction: "", openDay: openDay, againDays: againDays);
		var months = state.Playthrough.TableNamed("unit_month")!;
		int ger = state.Playthrough.Texts.Of("GER"), pol = state.Playthrough.Texts.Of("POL");
		long september = new CDate(1939, 9, 1).DayNumber * 24L, october = new CDate(1939, 10, 1).DayNumber * 24L;
		foreach ((long turn, int men) in new[] { (september, 10_000), (october, 30_000) })
		{
			months.Add(turn, 1, ger, men, 2, 0, -1, 0, 0);
			months.Add(turn, 2, pol, men, 1, 0, -1, 0, 0);
		}

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "1"))!;

		Assert.Equal((strength, strength), StrengthRow(page));
		CWikiMapMoment moment = Assert.Single(page.InfoboxMap!.Moments);
		Assert.Equal("The campaign map as of " + shown + ".", moment.Caption);
		// Drawn at the turn's own hour: who held what, and the men written over it, that day.
		Assert.Equal(openDay == 28 ? october : september, moment.Hour);
		// The course's strip keeps its own moments: as it opened, and as it ended.
		Assert.Equal(new[] { new CDate(1939, 9, openDay).DayNumber * 24L, new CDate(1939, 9, openDay).DayNumber * 24L + (long)againDays * 24 },
			page.Sections.Single(s => s.Heading == "Course").Blocks.Single(b => b.MapStrip is not null).MapStrip!.Scene!.Moments.Select(m => m.Hour));
	}

	[Fact]
	public void A_campaigns_strength_row_gives_each_side_its_own_most_and_its_own_date()
	{
		CMap map = Map();
		// Fought 28 September to 2 November: the turns of 1 September (its start's), 1 October and 1 November.
		(CGameState state, CWiki wiki) = Mlawa(map, slovakFaction: "", openDay: 28, againDays: 35);
		var months = state.Playthrough.TableNamed("unit_month")!;
		int ger = state.Playthrough.Texts.Of("GER"), pol = state.Playthrough.Texts.Of("POL");
		long Turn(int month) => new CDate(1939, month, 1).DayNumber * 24L;
		// Germany has nobody about it on 1 September and is most on 1 October; Poland is most on 1 November, when both
		// together are most.
		months.Add(Turn(9), 2, pol, 10_000, 1, 0, -1, 0, 0);
		foreach ((int month, int german, int polish) in new[] { (10, 30_000, 5_000), (11, 20_000, 25_000) })
		{
			months.Add(Turn(month), 1, ger, german, 2, 0, -1, 0, 0);
			months.Add(Turn(month), 2, pol, polish, 1, 0, -1, 0, 0);
		}

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "1"))!;

		// Headed as a battle's, no date in it; a side with nobody at the start says so, as a battle's does.
		Assert.True(page.Infobox.Single(row => row.Label == "Strength").Band);
		Assert.Equal(("0 men at the start\n3,000 men at most (1 Oct 1939)", "1,000 men at the start\n2,500 men at most (1 Nov 1939)"), StrengthRow(page));
		// The map is drawn at the turn of most men of both sides together.
		Assert.Equal("The campaign map as of 1 Nov 1939.", Assert.Single(page.InfoboxMap!.Moments).Caption);
	}

	private static (string Left, string Right) StrengthRow(CWikiPage page)
	{
		CWikiInfoRow row = page.Infobox[page.Infobox.FindIndex(r => r.Label == "Strength") + 1];
		return (string.Concat(row.Left!.Select(run => run.Text)), string.Concat(row.Right!.Select(run => run.Text)));
	}
}
