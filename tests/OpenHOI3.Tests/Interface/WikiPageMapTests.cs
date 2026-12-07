using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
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
/// The maps of a unit's, a commander's, a province's, a country's and a war's pages (<c>docs/mechanics/wiki.md</c>, section
/// 5a): what each scene holds - its moments, the land then, the road so far, the marks - and that what is keyed by time is
/// cut at each moment's hour; every figure on them exact for what its words say.
/// </summary>
public class WikiPageMapTests
{
	private static readonly CCountryTag Ger = new("GER"), Pol = new("POL"), Swe = new("SWE");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"SWE" => "Sweden",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	/// <summary>An hour of 1939, a day of the year from 1 January.</summary>
	private static long Day(int day, int hour = 0) => ((long)new CDate(1939, 1, 1).DayNumber + day) * CGameState.HoursPerDay + hour;

	/// <summary>
	/// A strip of eight land provinces from west to east, each 40 pixels square on a map 400 by 300 - 1 to 3 Germany's, 4 to 6
	/// Poland's, 7 and 8 Sweden's - each the neighbour of the next; and 9, a sea zone south of them all.
	/// </summary>
	private static CWikiMapPlaces Places()
	{
		var shapes = new List<CProvinceShape> { default };
		for (int id = 1; id <= 8; id++)
		{
			shapes.Add(new CProvinceShape((id - 1) * 40, 100, id * 40 - 1, 139, 1600));
		}
		shapes.Add(new CProvinceShape(0, 60, 319, 99, 12_800));
		return new CWikiMapPlaces
		{
			Shapes = shapes,
			Width = 400,
			Height = 300,
			IsSea = id => id == 9,
			Position = id => id is >= 1 and <= 8 ? ((id - 1) * 40 + 20, 120) : (0, 0),
			Neighbours = id => id is >= 1 and <= 8 ? new[] { id - 1, id + 1 }.Where(n => n is >= 1 and <= 8).Append(9).ToArray() : Enumerable.Range(1, 8).ToArray(),
		};
	}

	/// <summary>
	/// Germany against Poland from day 10. A division (100) of Germany's, under Guderian (300), raised at 1 on day 0, at 2 on
	/// day 5, 3 on day 15, 4 on day 20 and 5 on day 30, still in service; it wins the battle of 4 (1) on days 18 to 19, and
	/// fights at 5 (2) from day 29, still fought; Germany takes 4 on day 20 and 5 on day 30, and Sweden's 7 and 8 on days 40
	/// and 41. A wing (101) at 1, flying over 2 for three hours on day 3, then based at 3 from day 6. Read on day 50.
	/// </summary>
	private static CWikiRecord Record()
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		string[] names = { "Aachen", "Bonn", "Cottbus", "Danzig", "Elbing", "Frauenburg", "Gotland", "Helsingborg" };
		for (int id = 1; id <= 8; id++)
		{
			CCountryTag holder = id <= 3 ? Ger : id <= 6 ? Pol : Swe;
			// Now: Germany holds 4, 5, 7 and 8 too.
			CCountryTag now = id is 4 or 5 or 7 or 8 ? Ger : holder;
			provinces.Add(new CProvince(id, names[id - 1], isSea: false) { Owner = now, Controller = now });
		}
		provinces.Add(new CProvince(9, "Baltic Sea", isSea: true));
		var state = new CGameState(new CDate(1939, 1, 1), provinces, new[]
		{
			new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
			new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 6 },
			new CCountry { Tag = Swe, Name = "Sweden", DefinitionFile = "", Capital = 8 },
		});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Leaders[300] = new CLeader(300) { Country = Ger, Rank = 2, Type = ELeaderType.Land, Name = "Guderian", Skill = 3 };
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), pol = Of("POL"), swe = Of("SWE");

		Row("unit_created", Day(0), 100, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("1. Infanterie-Division"), 0);
		Row("brigade_created", Day(0), 1000, 100, ger, Of("infantry_brigade"), Of("IR 1"));
		Row("unit_leader", Day(0), 100, 0, 300);
		Row("unit_created", Day(0), 101, ger, (int)EUnitKind.Air, 1, Of("cas"), Of("StG 1"), 0);
		Row("brigade_created", Day(0), 1010, 101, ger, Of("cas"), Of("I./StG 1"));
		Row("unit_moved", Day(3), 101, 2);
		Row("unit_moved", Day(3, 3), 101, 1);
		Row("unit_moved", Day(5), 100, 2);
		Row("unit_moved", Day(6), 101, 3);
		Row("war_started", Day(10), 1, ger, pol);
		Row("war_side", Day(10), 1, ger, 1, 1, 0, 0);
		Row("war_side", Day(10), 1, pol, 0, 1, 0, 0);
		Row("unit_moved", Day(15), 100, 3);
		// The battle of Danzig, won as Germany takes it the day after.
		Row("battle_started", Day(18), 1, (int)ECombatKind.Land, 4, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 100, 100);
		Row("battle_country", Day(19), 1, ger, 1);
		Row("battle_country", Day(19), 1, pol, 2);
		Row("battle_unit", Day(19), 1, 100, ger, 1, 300, 0, 0, 0, 0, 500);
		Row("battle_ended", Day(19), 1, (int)ECombatKind.Land, 4, 300, 0, 1, 0, 0, 1, 0, 0, 0);
		Row("province_controller", Day(20), 4, pol, ger);
		Row("unit_moved", Day(20), 100, 4);
		// The battle of Elbing, days 29 to 31: won as Germany takes it while it is fought.
		Row("battle_started", Day(29), 2, (int)ECombatKind.Land, 5, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 100, 100);
		Row("province_controller", Day(30), 5, pol, ger);
		Row("unit_moved", Day(30), 100, 5);
		Row("battle_country", Day(31), 2, ger, 1);
		Row("battle_country", Day(31), 2, pol, 2);
		Row("battle_unit", Day(31), 2, 100, ger, 1, 300, 0, 0, 0, 0, 500);
		Row("battle_ended", Day(31), 2, (int)ECombatKind.Land, 5, 300, 0, 0, 0, 0, 1, 0, 0, 0);
		Row("province_controller", Day(40), 7, swe, ger);
		Row("province_controller", Day(41), 8, swe, ger);
		state.SetClock(Day(50));
		return new CWikiRecord(state, new CWikiWords(Localise));
	}

	private static List<T> Items<T>(CWikiMapScene scene, CWikiMapMoment moment) =>
		scene.LayersOf(moment).OfType<CWikiMapItems<T>>().SelectMany(layer => layer.Items).ToList();

	[Fact]
	public void A_units_overview_holds_its_whole_road_where_it_began_its_counter_now_and_its_battles()
	{
		CWikiRecord r = Record();
		(CWikiMapScene? overview, _) = CWikiUnitMap.Scenes(r, Places(), 100);
		Assert.NotNull(overview);
		CWikiMapMoment moment = Assert.Single(overview!.Moments);
		Assert.Equal(Day(50), moment.Hour);
		Assert.Equal("Its road and battles, and the land as held on 20 February 1939", moment.Caption);
		CWikiMapPath road = Assert.Single(Items<CWikiMapPath>(overview, moment));
		Assert.Equal(new[] { 1, 2, 3, 4, 5 }, road.Points.Select(p => p.Province));
		Assert.Equal((20, 120), (road.Points[0].X, road.Points[0].Y));
		Assert.False(road.Faint);
		var marks = Items<CWikiMapMarker>(overview, moment);
		Assert.Contains(marks, m => m.At.Province == 1 && m.Shade == CWikiUnitMap.Began);
		Assert.Contains(marks, m => m.At.Province == 5 && m.Type == "infantry_brigade");
		var won = marks.Where(m => m.Shade == CWikiMapBattles.Shade(CWikiMapBattles.Won)).ToList();
		Assert.Equal(new[] { 4, 5 }, won.Select(m => m.At.Province));
		Assert.Equal(new CWikiAddress(EWikiKind.Battle, "1"), won[0].Link);
		Assert.Contains("Battle won", overview.Legend.Select(l => l.Label));
		// The land at the end: Germany's (its own side) dark, nobody against it now in Poland's last 6; Sweden's gone to Germany.
		var colouring = CWikiMapColouring.Of(overview, moment, null);
		Assert.Equal(EWikiMapRole.EncirclerSide, colouring.Shade(4).Role);
		Assert.Equal(EWikiMapRole.TrappedSide, colouring.Shade(6).Role);
		Assert.Equal(("GER", 1), (colouring.Holder(8), colouring.Side(8)));
	}

	[Fact]
	public void A_units_slider_steps_at_each_change_of_province_and_cuts_its_road_counter_battles_and_land_at_each_hour()
	{
		CWikiRecord r = Record();
		(_, CWikiMapScene? service) = CWikiUnitMap.Scenes(r, Places(), 100);
		Assert.NotNull(service);
		Assert.Equal(new[] { Day(0), Day(5), Day(15), Day(20), Day(30) }, service!.Moments.Select(m => m.Hour));
		Assert.Equal("16 January 1939: Cottbus", service.Moments[2].Caption);

		// Before the battle: the road so far, faint, the counter at Cottbus alone, no battle marked.
		CWikiMapMoment third = service.Moments[2];
		CWikiMapPath road = Assert.Single(Items<CWikiMapPath>(service, third));
		Assert.True(road.Faint);
		Assert.Equal(new[] { 1, 2, 3 }, road.Points.Select(p => p.Province));
		var counters = Items<CWikiMapMarker>(service, third).Where(m => m.Type.Length > 0).ToList();
		Assert.Equal(3, Assert.Single(counters).At.Province);
		Assert.DoesNotContain(Items<CWikiMapMarker>(service, third), m => m.At.Province == 4);
		// Danzig is Poland's and its enemy's then; the war began on day 10.
		Assert.Equal(EWikiMapRole.TrappedSide, CWikiMapColouring.Of(service, third, null).Shade(4).Role);
		Assert.Equal(EWikiMapRole.Other, CWikiMapColouring.Of(service, service.Moments[0], null).Shade(4).Role);

		// At Danzig: taken that hour, its battle won the day before; at Elbing, its battle still being fought then.
		CWikiMapMoment fourth = service.Moments[3];
		var atDanzig = CWikiMapColouring.Of(service, fourth, null);
		Assert.Equal(("GER", EWikiMapRole.EncirclerSide), (atDanzig.Holder(4), atDanzig.Shade(4).Role));
		Assert.Contains(Items<CWikiMapMarker>(service, fourth), m => m.At.Province == 4 && m.Shade == CWikiMapBattles.Shade(CWikiMapBattles.Won));
		CWikiMapMoment fifth = service.Moments[4];
		Assert.Contains(Items<CWikiMapMarker>(service, fifth), m => m.At.Province == 5 && m.Shade == CWikiMapBattles.Shade(CWikiMapBattles.Ongoing));
		Assert.Equal(new[] { 1, 2, 3, 4, 5 }, Assert.Single(Items<CWikiMapPath>(service, fifth)).Points.Select(p => p.Province));
		// The land's changes are one layer for every moment, cut at each one's hour.
		CWikiMapChanges changes = Assert.Single(service.Layers.OfType<CWikiMapChanges>());
		Assert.Contains(changes.Items, c => c.Province == 4 && c.Hour == Day(20) && c.Holder == "GER");
		Assert.Contains(changes.Items, c => c.Province == 4 && c.Hour == Day(10) && c.Side == CWikiMapAlignment.Enemy);
	}

	[Fact]
	public void A_wings_map_steps_through_its_bases_its_flights_of_hours_left_out()
	{
		CWikiRecord r = Record();
		Assert.Equal(new[] { (Day(0), 1), (Day(6), 3) }, CWikiUnitMap.Steps(r, 101, air: true, Day(50)));
		Assert.Equal(new[] { (Day(0), 1), (Day(3), 2), (Day(3, 3), 1), (Day(6), 3) }, CWikiUnitMap.Steps(r, 101, air: false, Day(50)));
		(CWikiMapScene? overview, CWikiMapScene? service) = CWikiUnitMap.Scenes(r, Places(), 101);
		Assert.StartsWith("Its bases and battles", overview!.Moments[0].Caption);
		Assert.Equal(2, service!.Moments.Count);
	}

	/// <summary>
	/// <see cref="Places"/> on a map 1000 wide, laid across its seam: 1 to 3 at its eastern edge (880 to 999), 4 to 8 on
	/// from its western (0 to 199), each 40 pixels square, the neighbour of the next as before - the Philippines and the
	/// coast of America, the Pacific between them across the seam; and 9, a sea zone in the middle of the map (400 to 599).
	/// </summary>
	private static CWikiMapPlaces SeamPlaces()
	{
		static int West(int id) => id <= 3 ? 880 + (id - 1) * 40 : (id - 4) * 40;
		var shapes = new List<CProvinceShape> { default };
		for (int id = 1; id <= 8; id++)
		{
			shapes.Add(new CProvinceShape(West(id), 100, West(id) + 39, 139, 1600));
		}
		shapes.Add(new CProvinceShape(400, 60, 599, 99, 8_000));
		CWikiMapPlaces places = Places();
		return new CWikiMapPlaces
		{
			Shapes = shapes,
			Width = 1000,
			Height = 300,
			IsSea = places.IsSea,
			Position = id => id is >= 1 and <= 8 ? (West(id) + 20, 120) : (0, 0),
			Neighbours = places.Neighbours,
		};
	}

	[Fact]
	public void The_shortest_stretch_of_the_map_holding_some_provinces_is_cut_at_their_widest_gap()
	{
		CWikiMapPlaces places = SeamPlaces();
		// Manila to the coast of America: the gap between them is wider than the one across the seam - cut where the east begins.
		Assert.Equal(880, CWikiMapSeam.Cut(places.Shapes, new[] { 1, 4 }, places.Width));
		// The coast of America and the middle of the map: the way across the seam is the longer, and they stand as they are.
		Assert.Equal(0, CWikiMapSeam.Cut(places.Shapes, new[] { 4, 9 }, places.Width));
		Assert.Equal(0, CWikiMapSeam.Cut(places.Shapes, new[] { 4 }, places.Width));
		// Three: the widest of their gaps, from the coast of America to the middle, is wider than the seam's - cut at the middle.
		Assert.Equal(400, CWikiMapSeam.Cut(places.Shapes, new[] { 1, 4, 9 }, places.Width));
		Assert.Equal(1020, CWikiMapSeam.Nearest(20, 980, 1000));
		Assert.Equal(-100, CWikiMapSeam.Nearest(900, 100.5, 1000));
		Assert.Equal(500, CWikiMapSeam.Nearest(500, 700, 1000));
	}

	[Fact]
	public void A_units_road_across_the_maps_seam_is_framed_the_short_way_round()
	{
		CWikiRecord r = Record();
		CWikiMapPlaces places = SeamPlaces();
		(CWikiMapScene? overview, CWikiMapScene? service) = CWikiUnitMap.Scenes(r, places, 100);
		// The road from 880 to 1079 across the seam, 200 wide, made 400 by 267 about its middle at 980: on past the eastern edge.
		Assert.Equal(new CWikiMapView(780, 0, 400, 267), overview!.View);
		Assert.True(CWikiMapSeam.Crosses(overview.View, places.Width));
		Assert.Equal(overview.View, service!.View);
		CWikiMapMoment moment = Assert.Single(overview.Moments);
		// One road, each step 40 east of the last - 4 and 5 at their copies beyond the seam - none drawn back across the map.
		CWikiMapPath road = Assert.Single(Items<CWikiMapPath>(overview, moment));
		Assert.Equal(new[] { 900, 940, 980, 1020, 1060 }, road.Points.Select(p => p.X));
		// Its counter where it stands now, in the view.
		CWikiMapMarker counter = Items<CWikiMapMarker>(overview, moment).Single(m => m.Type.Length > 0);
		Assert.Equal((5, 1060), (counter.At.Province, counter.At.X));
		Assert.Contains(Items<CWikiMapMarker>(overview, moment), m => m.At.Province == 4 && m.At.X == 1020 && m.Shade == CWikiMapBattles.Shade(CWikiMapBattles.Won));
		// The land in the view, by its copy beyond the seam too.
		List<int> inView = places.InView(overview.View);
		Assert.Contains(1, inView);
		Assert.Contains(8, inView);
		Assert.DoesNotContain(9, inView);
		// The slider: its counter at each step at the same copies.
		Assert.Contains(Items<CWikiMapMarker>(service, service.Moments[^1]), m => m.Type.Length > 0 && m.At.X == 1060);
	}

	[Fact]
	public void A_step_across_the_seam_of_a_views_copy_of_the_map_is_drawn_as_two_pieces_off_its_edges()
	{
		CWikiMapPlaces places = SeamPlaces();
		CWikiMapView view = places.View(new[] { 6 });
		Assert.Equal(new CWikiMapView(18, 65, 165, 110), view);
		// From 6 out to the sea in the middle, and on east to Manila: at 900 on the eastern side, at -100 on the view's.
		var paths = places.Paths(view, new[] { 6, 9, 1 }, new long[] { 1, 2, 3 }, CWikiUnitMap.Road, true);
		Assert.Equal(2, paths.Count);
		Assert.Equal(new[] { 100, 500, 900 }, paths[0].Points.Select(p => p.X));
		Assert.Equal(new long[] { 1, 2, 3 }, paths[0].Hours);
		Assert.Equal(new[] { -500, -100 }, paths[1].Points.Select(p => p.X));
		Assert.Equal(new[] { 9, 1 }, paths[1].Points.Select(p => p.Province));
		Assert.Equal(new long[] { 2, 3 }, paths[1].Hours);
		// A path keyed by time drawn at an hour before its step holds its one point alone: no line.
		Assert.Single(paths[1].At(2).Points);
		// A view across the seam grown stays across it.
		CWikiMapView across = places.View(new[] { 3, 4 });
		Assert.True(CWikiMapSeam.Crosses(places.Grown(across, 2), places.Width));
		// A war's view stays inside the map: the box of 3 and 4 is the map's whole width.
		Assert.False(CWikiMapSeam.Crosses(places.ViewInside(new[] { 3, 4 }), places.Width));
	}

	[Fact]
	public void A_commanders_map_marks_his_battles_and_the_road_of_each_command()
	{
		CWikiRecord r = Record();
		CWikiMapScene? scene = CWikiLeaderMap.Scene(r, Places(), 300, new[] { (100, Day(0), -1L) }, -1);
		Assert.NotNull(scene);
		CWikiMapMoment moment = Assert.Single(scene!.Moments);
		Assert.StartsWith("Where Guderian fought, the roads of the commands held", moment.Caption);
		Assert.Equal(new[] { 1, 2, 3, 4, 5 }, Assert.Single(Items<CWikiMapPath>(scene, moment)).Points.Select(p => p.Province));
		Assert.Equal(2, Items<CWikiMapMarker>(scene, moment).Count(m => m.Shade == CWikiMapBattles.Shade(CWikiMapBattles.Won)));
		// A command taken on day 15 and left on day 25: where its unit stood as he took it, and where it went until he left.
		Assert.Equal(new[] { 3, 4 }, CWikiLeaderMap.Road(r, 100, Day(15), Day(25), Day(50)));
	}

	[Fact]
	public void Several_battles_of_one_outcome_at_a_province_are_one_mark_with_their_count()
	{
		CWikiRecord r = Record();
		var layer = new CWikiMapItems<CWikiMapMarker>();
		// The battle of Danzig counted twice over, as two of one outcome at one province would be.
		var outcomes = CWikiMapBattles.Marks(layer, r, Places(), new CWikiMapView(0, 0, 400, 300), new[] { (1, 1), (1, 1), (1, 2) });
		Assert.Equal(new[] { CWikiMapBattles.Won, CWikiMapBattles.Lost }, outcomes);
		Assert.Equal("2", layer.Items.Single(m => m.Shade == CWikiMapBattles.Shade(CWikiMapBattles.Won)).Label);
		Assert.Equal(new CWikiAddress(EWikiKind.Province, "4"), layer.Items[0].Link);
		Assert.Equal("", layer.Items.Single(m => m.Shade == CWikiMapBattles.Shade(CWikiMapBattles.Lost)).Label);
	}

	[Fact]
	public void A_provinces_location_map_shows_it_red_its_holders_land_dark_and_the_rest_light()
	{
		CWikiRecord r = Record();
		CWikiMapScene? scene = CWikiProvinceMap.Scene(r, Places(), 2);
		CWikiMapMoment moment = Assert.Single(scene!.Moments);
		Assert.Equal("Location of Bonn, and the land as held on 20 February 1939", moment.Caption);
		var colouring = CWikiMapColouring.Of(scene, moment, null);
		Assert.Equal(EWikiMapRole.Encircled, colouring.Shade(2).Role);
		Assert.Equal(EWikiMapRole.EncirclerSide, colouring.Shade(1).Role);
		Assert.Equal(EWikiMapRole.Other, colouring.Shade(6).Role);
		Assert.Equal(new[] { 2, 1, 3, 4 }, CWikiProvinceMap.About(Places(), 2, 2));
		// A sea zone is its own subject, over the sea's shade.
		CWikiMapScene sea = CWikiProvinceMap.Scene(r, Places(), 9)!;
		Assert.Equal("Location of Baltic Sea", sea.Moments[0].Caption);
		Assert.Equal(EWikiMapRole.Encircled, CWikiMapColouring.Of(sea, sea.Moments[0], null).Shade(9).Role);
	}

	[Fact]
	public void A_countrys_land_is_counted_exactly_at_its_largest_and_at_its_last()
	{
		CWikiRecord r = Record();
		CWikiMapExtent extent = CWikiMapExtent.Of(r);
		Assert.Equal((3, 7, Day(41), 7, Day(50)), extent.Of("GER", r.Began, Day(50)));
		Assert.Equal((3, 3, r.Began, 1, Day(50)), extent.Of("POL", r.Began, Day(50)));
		// Sweden held its last land in the hour before its last province passed.
		Assert.Equal((2, 2, r.Began, 0, Day(41) - 1), extent.Of("SWE", r.Began, Day(50)));

		// Germany at its largest now: no strip, its land today in the infobox.
		(CWikiMapScene? infobox, CWikiMapScene? largest) = CWikiCountryMap.Scenes(r, Places(), "GER");
		Assert.Null(largest);
		// The infobox's caption names the country, on the page's day; the Territory section's steps count its provinces.
		Assert.Equal("Germany on 20 February 1939.", infobox!.Moments[0].Caption);
		// Poland once held more: its largest beside today's, each counted.
		(_, CWikiMapScene? poland) = CWikiCountryMap.Scenes(r, Places(), "POL");
		Assert.Equal(new[] { "At its largest, 1 January 1939: three provinces", "Its land on 20 February 1939: one province" }, poland!.Moments.Select(m => m.Caption));
		Assert.Equal(EWikiMapRole.Encircled, CWikiMapColouring.Of(poland, poland.Moments[0], null).Shade(4).Role);
		// Sweden, holding nothing: its last land in the infobox.
		(CWikiMapScene? sweden, _) = CWikiCountryMap.Scenes(r, Places(), "SWE");
		Assert.Equal("Its last land, 10 February 1939: one province", sweden!.Moments[0].Caption);
		Assert.Equal(new[] { 8 }, CWikiCountryMap.LandAt(r, "SWE", Day(41) - 1));
	}

	[Fact]
	public void A_wars_fronts_are_shown_at_its_start_each_sides_largest_and_now_with_the_front_stressed()
	{
		CWikiRecord r = Record();
		CWikiMapScene? scene = CWikiWarMap.Scene(r, Places(), 1, "GER", "POL", Day(10), -1);
		Assert.NotNull(scene);
		Assert.Equal(new[]
		{
			"At its start, 11 January 1939; Poland's side at its largest: three provinces",
			"Germany's side at its largest, 11 February 1939: seven provinces",
			"As it stands, 20 February 1939",
		}, scene!.Moments.Select(m => m.Caption));
		CWikiMapBorders start = scene.Moments[0].Layers.OfType<CWikiMapBorders>().Single();
		Assert.Equal(new[] { (3, 4) }, start.Stressed);
		CWikiMapBorders now = scene.Moments[^1].Layers.OfType<CWikiMapBorders>().Single();
		// Now Poland's last 6 is between Germany's 5 and the 7 it took from Sweden.
		Assert.Equal(new[] { (5, 6), (6, 7) }, now.Stressed.OrderBy(pair => pair));
		// The infobox's: its last moment alone.
		Assert.Same(scene.Moments[^1], Assert.Single(CWikiWarMap.Last(scene).Moments));
		// A campaign's: one moment of the scene's, in the mode asked, with the scene's sides and colours.
		CWikiMapScene one = CWikiWarMap.Alone(scene, 1, EWikiMapMode.Mixed);
		Assert.Same(scene.Moments[1], Assert.Single(one.Moments));
		Assert.Equal(EWikiMapMode.Mixed, one.Mode);
		Assert.Equal(scene.Sides, one.Sides);
		Assert.Equal(scene.Countries.Count, one.Countries.Count);
		// A war the record does not see begin is first shown as its first countries joined.
		CWikiMapScene? unseen = CWikiWarMap.Scene(r, Places(), 1, "GER", "POL", r.Began, -1);
		Assert.StartsWith("As its first countries joined, 11 January 1939", unseen!.Moments[0].Caption);
	}

	[Fact]
	public void A_scene_with_nothing_keyed_by_time_is_drawn_from_its_own_layers()
	{
		var scene = new CWikiMapScene();
		var marks = new CWikiMapItems<CWikiMapMarker>();
		marks.Items.Add(new CWikiMapMarker());
		var fills = new CWikiMapFills();
		scene.Layers.Add(fills);
		var moment = new CWikiMapMoment { Hour = 5 };
		moment.Layers.Add(marks);
		scene.Moments.Add(moment);
		Assert.Equal(new CWikiMapLayer[] { fills, marks }, scene.LayersOf(moment));
		// A timed mark stands from its first hour up to its last, that one not included.
		var timed = new CWikiMapMarker { From = 5, To = 6 };
		Assert.True(timed.StandsAt(5));
		Assert.False(timed.StandsAt(6));
		Assert.False(timed.StandsAt(4));
	}

	[Fact]
	public void A_wars_fronts_are_one_slider_its_moments_named_and_the_infobox_keeps_its_own_map()
	{
		CWikiRecord r = Record();
		CWikiMapScene scene = CWikiWarMap.Scene(r, Places(), 1, "GER", "POL", Day(10), -1)!;
		// Each moment's short name, a side at its largest as the war began told with its start.
		Assert.Equal(new[] { "At its start; Poland's side at its largest", "Germany's side at its largest", "As it stands" },
			scene.Moments.Select(m => m.Name));
		CWikiSection fronts = CWikiWarMap.Fronts(r.Words, scene)!;
		Assert.Equal("The fronts", fronts.Heading);
		CWikiMapStrip strip = Assert.Single(fronts.Blocks).MapStrip!;
		// One picture stepped through by the slider, every moment still a frame - a saved page shows them all.
		Assert.Equal(EWikiMapLayout.Slider, strip.Layout);
		Assert.Same(scene, strip.Scene);
		Assert.Equal(scene.Moments, strip.Frames.Select(frame => frame.Moment));
		Assert.Equal(scene.Moments.Select(m => m.Caption), strip.Frames.Select(frame => frame.Caption));
		// A war of one moment has no section of fronts; its infobox's map is its last moment alone.
		var one = CWikiWarMap.Last(scene);
		Assert.Null(CWikiWarMap.Fronts(r.Words, one));
		Assert.Same(scene.Moments[^1], Assert.Single(one.Moments));
		// The other dates' names: a war not seen to begin, one that ended.
		Assert.Equal("As its first countries joined", CWikiWarMap.Scene(r, Places(), 1, "GER", "POL", r.Began, -1)!.Moments[0].Name.Split(';')[0]);
		Assert.Equal("As it ended", CWikiWarMap.Scene(r, Places(), 1, "GER", "POL", Day(10), Day(45))!.Moments[^1].Name);
	}

	[Fact]
	public void Find_in_page_finds_a_maps_captions_and_its_steps_names_the_scene_to_be_stepped_to()
	{
		CWikiRecord r = Record();
		CWikiMapScene scene = CWikiWarMap.Scene(r, Places(), 1, "GER", "POL", Day(10), -1)!;
		var page = new CWikiPage(new CWikiAddress(EWikiKind.War, "1"), "Fall Weiss");
		page.InfoboxMap = CWikiWarMap.Last(scene);
		page.Sections.Add(CWikiWarMap.Fronts(r.Words, scene)!);
		// A moment's caption and its step's name, each with the scene to step to it.
		var largest = CWikiFind.Find(page, "Germany's side at its largest");
		Assert.Contains(largest, m => ReferenceEquals(m.Holder, scene.Moments[1]) && m.In == EWikiFindIn.Caption && ReferenceEquals(m.Opens[^1], scene));
		Assert.Contains(largest, m => ReferenceEquals(m.Holder, scene.Moments[1]) && m.In == EWikiFindIn.StepName && ReferenceEquals(m.Opens[^1], scene));
		// The infobox's caption first, held by its own scene, then the same moment's in the fronts.
		var stands = CWikiFind.Find(page, "As it stands, 20 February").Where(m => m.In == EWikiFindIn.Caption).ToList();
		Assert.Equal(2, stands.Count);
		Assert.Same(page.InfoboxMap, stands[0].Holder);
		Assert.Same(scene.Moments[^1], stands[1].Holder);
	}

	[Fact]
	public void A_wars_map_names_each_side_as_it_stood_at_each_moment_and_dates_its_end_as_the_page_does()
	{
		CWikiRecord before = Record();
		CPlaythrough record = before.State.Playthrough;
		// Poland joins the Allies on day 35, after the war's start and before Germany's side is at its largest.
		record.TableNamed("faction")!.Add(Day(35), record.Texts.Of("POL"), 0, record.Texts.Of("allies"));
		var r = new CWikiRecord(before.State, new CWikiWords(key => key == "allies" ? "Allies" : Localise(key)));
		CWikiMapScene scene = CWikiWarMap.Scene(r, Places(), 1, "GER", "POL", Day(10), -1)!;
		Assert.Equal(new[] { "Poland's side", "The Allies", "The Allies" }, scene.Moments.Select(m => m.SideLabels![1]));
		Assert.All(scene.Moments, m => Assert.Equal("Germany's side", m.SideLabels![0]));
		Assert.Equal("At its start, 11 January 1939; Poland's side at its largest: three provinces", scene.Moments[0].Caption);
		// The key follows the moment shown; where none is, the last.
		Assert.Contains("Poland's side", scene.LegendIn(EWikiMapMode.Factions, scene.Moments[0]).Select(entry => entry.Label));
		Assert.Contains("The Allies", scene.LegendIn(EWikiMapMode.Factions, scene.Moments[^1]).Select(entry => entry.Label));
		Assert.Contains("Poland's side", scene.LegendIn(null, scene.Moments[0]).Select(entry => entry.Label));
		Assert.Equal("The Allies", scene.Sides[1].Label);

		// Of the Allies from before the war: the side at its largest is the most land they held.
		CGameState fresh = Record().State;
		fresh.Playthrough.TableNamed("faction")!.Add(Day(1), fresh.Playthrough.Texts.Of("POL"), 0, fresh.Playthrough.Texts.Of("allies"));
		var early = new CWikiRecord(fresh, new CWikiWords(key => key == "allies" ? "Allies" : Localise(key)));
		CWikiMapScene allies = CWikiWarMap.Scene(early, Places(), 1, "GER", "POL", Day(10), -1)!;
		Assert.Equal("At its start, 11 January 1939; the most held by the Allies: three provinces", allies.Moments[0].Caption);
		Assert.Equal("At its start; most land held by the Allies", allies.Moments[0].Name);

		// "As it ended" is dated by the war's end, the day the page gives, its land the hour before.
		CWikiMapMoment ended = CWikiWarMap.Scene(r, Places(), 1, "GER", "POL", Day(10), Day(45))!.Moments[^1];
		Assert.Equal("As it ended, 15 February 1939", ended.Caption);
		Assert.Equal(Day(45) - 1, ended.Hour);
	}

	[Fact]
	public void A_countrys_territory_is_one_map_switched_between_its_largest_and_today()
	{
		CWikiRecord r = Record();
		(_, CWikiMapScene? poland) = CWikiCountryMap.Scenes(r, Places(), "POL");
		Assert.Equal(new[] { "At its largest", "Today" }, poland!.Moments.Select(m => m.Name));
		CWikiSection territory = CWikiCountryMap.Territory(r.Words, poland);
		Assert.Equal("Territory", territory.Heading);
		CWikiMapStrip strip = Assert.Single(territory.Blocks).MapStrip!;
		Assert.Equal(EWikiMapLayout.Switch, strip.Layout);
		Assert.Equal(new[] { "At its largest, 1 January 1939: three provinces", "Its land on 20 February 1939: one province" }, strip.Frames.Select(f => f.Caption));
		// Sweden, holding nothing: its last land is named so.
		(CWikiMapScene? sweden, _) = CWikiCountryMap.Scenes(r, Places(), "SWE");
		Assert.Equal("Its last land", sweden!.Moments[0].Name);
	}

	[Fact]
	public void A_layer_of_changes_is_cut_at_an_hour_and_applied_in_order()
	{
		var changes = new CWikiMapChanges();
		changes.Items.Add(new CWikiMapChange(10, 1, CWikiMapShade.Of(EWikiMapRole.TrappedSide), "POL", 2));
		changes.Items.Add(new CWikiMapChange(20, 1, CWikiMapShade.Of(EWikiMapRole.EncirclerSide), "GER", 1));
		changes.Items.Add(new CWikiMapChange(20, 2, CWikiMapShade.Of(EWikiMapRole.Other), "", 0));
		Assert.Equal(0, changes.At(9).Applied);
		Assert.Equal(1, changes.At(19).Applied);
		Assert.Equal(3, changes.At(20).Applied);
		var borders = new CWikiMapBorders();
		borders.Holders[2] = "SWE";
		borders.Sides[2] = 1;
		CWikiMapColouring at15 = CWikiMapColouring.Of(new CWikiMapLayer[] { borders, changes.At(15) });
		Assert.Equal(("POL", 2), (at15.Holder(1), at15.Side(1)));
		Assert.Equal(("SWE", 1), (at15.Holder(2), at15.Side(2)));
		CWikiMapColouring at20 = CWikiMapColouring.Of(new CWikiMapLayer[] { borders, changes.At(20) });
		Assert.Equal(("GER", 1, EWikiMapRole.EncirclerSide), (at20.Holder(1), at20.Side(1), at20.Shade(1).Role));
		Assert.Equal(("", 0), (at20.Holder(2), at20.Side(2)));
	}
}
