using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The maps drawn as the war's video is (<c>docs/mechanics/wiki.md</c>, section 5a): a campaign's and a war's sides in their
/// factions' colours, the factions' mode preferred, its legend and its kept shades; the units standing in a pocket's land at
/// an hour, and its figure kept clear of its counters.
/// </summary>
public class WikiMapLookTests
{
	private static readonly CCountryTag Ger = new("GER"), Pol = new("POL"), Ita = new("ITA");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"ITA" => "Italy",
		"axis" => "Axis",
		_ => key,
	};

	private static long Day(int day) => ((long)new CDate(1939, 1, 1).DayNumber + day) * CGameState.HoursPerDay;

	/// <summary>
	/// Four land provinces in a row, 1 and 2 Germany's, 3 and 4 Poland's; Germany and Italy in the Axis, Poland in no
	/// faction. Germany at war with Poland from day 10. A division (100) of Germany's made at 1 on day 0, at 2 on day 5, at 3
	/// on day 20; another (101) made at 2 on day 0 and handed to Italy on day 8, removed on day 15; read on day 30.
	/// </summary>
	private static CWikiRecord Record()
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int id = 1; id <= 4; id++)
		{
			CCountryTag holder = id <= 2 ? Ger : Pol;
			provinces.Add(new CProvince(id, "P" + id, isSea: false) { Owner = holder, Controller = holder });
		}
		var state = new CGameState(new CDate(1939, 1, 1), provinces, new[]
		{
			new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1, Faction = "axis" },
			new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 4 },
			new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Capital = 0, Faction = "axis" },
		});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.Start(state);
		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), pol = Of("POL"), ita = Of("ITA");
		Row("unit_created", Day(0), 100, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("1. Infanterie-Division"), 0);
		Row("unit_created", Day(0), 101, ger, (int)EUnitKind.Division, 2, Of("infantry_brigade"), Of("2. Infanterie-Division"), 0);
		Row("unit_moved", Day(5), 100, 2);
		Row("unit_owner", Day(8), 101, ger, ita);
		Row("war_started", Day(10), 1, ger, pol);
		Row("war_side", Day(10), 1, ger, 1, 1, 0, 0);
		Row("war_side", Day(10), 1, pol, 0, 1, 0, 0);
		Row("unit_removed", Day(15), 101, ita, 2, 0, 0);
		Row("unit_moved", Day(20), 100, 3);
		state.SetClock(Day(30));
		return new CWikiRecord(state, new CWikiWords(Localise));
	}

	[Fact]
	public void Two_sides_take_their_leading_countries_faction_colours_as_the_video_gives_them_and_are_told_apart()
	{
		CWikiRecord r = Record();
		// Germany's the Axis grey; Poland, in no faction and with no fellow in one beside it, the others' at war amber.
		(CWikiMapShade ger, CWikiMapShade pol) = CWikiMapFactions.Of(r, "GER", "POL", new[] { Day(30) });
		Assert.Equal(((byte)132, (byte)132, (byte)138), CWikiMapPainter.Colour(ger));
		Assert.Equal(CWikiVideoSides.OthersColour, CWikiMapPainter.Colour(pol));
		Assert.True(ger.Own && pol.Own);
		// Two of the Axis: the second the first colour the first has not taken.
		(CWikiMapShade first, CWikiMapShade second) = CWikiMapFactions.Of(r, "GER", "ITA", new[] { Day(30) });
		Assert.Equal(((byte)132, (byte)132, (byte)138), CWikiMapPainter.Colour(first));
		Assert.NotEqual(CWikiMapPainter.Colour(first), CWikiMapPainter.Colour(second));
		// Before the war Poland stood on no side: the next hour given is asked.
		(_, CWikiMapShade later) = CWikiMapFactions.Of(r, "GER", "POL", new[] { Day(5), Day(30) });
		Assert.Equal(CWikiVideoSides.OthersColour, CWikiMapPainter.Colour(later));
	}

	[Fact]
	public void The_factions_legend_is_the_sides_then_the_pale_land_of_no_side_then_the_shades_the_mode_keeps()
	{
		var scene = new CWikiMapScene { Prefers = EWikiMapMode.Factions };
		scene.Sides.Add((CWikiMapShade.Colour(132, 132, 138), "Germany's side"));
		scene.Sides.Add((CWikiMapShade.Colour(196, 32, 32), "Soviet Union's side"));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Encircled), "Encircled"));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), "Germany's side"));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Other), "Others"));
		var legend = scene.LegendIn(EWikiMapMode.Factions).ToList();
		Assert.Equal(new[] { "Germany's side", "Soviet Union's side", "Encircled", "Others" }, legend.Select(l => l.Label));
		Assert.Equal(CWikiMapColouring.Pale, CWikiMapPainter.Colour(legend[^1].Shade));
		// The mixed mode's is as before: the kept shade alone.
		Assert.Equal(new[] { "Encircled" }, scene.LegendIn(EWikiMapMode.Mixed).Select(l => l.Label));
	}

	[Fact]
	public void The_factions_mode_keeps_the_pages_subject_in_its_own_shade_and_tells_a_stressed_pair()
	{
		var scene = new CWikiMapScene();
		scene.Sides.Add((CWikiMapShade.Colour(132, 132, 138), "Germany's side"));
		scene.Sides.Add((CWikiMapShade.Colour(196, 32, 32), "Soviet Union's side"));
		var moment = new CWikiMapMoment();
		var fills = new CWikiMapFills();
		fills.Shades[1] = CWikiMapShade.Of(EWikiMapRole.EncirclerSide);
		fills.Shades[2] = CWikiMapShade.Of(EWikiMapRole.Encircled);
		var borders = new CWikiMapBorders();
		borders.Holders[1] = "GER";
		borders.Holders[2] = "SOV";
		borders.Sides[1] = 1;
		borders.Sides[2] = 2;
		borders.Stress(2, 1);
		moment.Layers.Add(fills);
		moment.Layers.Add(borders);
		CWikiMapColouring colouring = CWikiMapColouring.Of(scene, moment, EWikiMapMode.Factions);
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Encircled), colouring.Colour(2));
		Assert.NotEqual(CWikiMapPainter.Colour(EWikiMapRole.EncirclerSide), colouring.Colour(1));
		Assert.True(colouring.Stressed(1, 2));
		Assert.True(colouring.Stressed(2, 1));
	}

	[Fact]
	public void The_units_standing_in_some_land_at_an_hour_are_read_along_their_roads_with_their_owner_then()
	{
		CWikiRecord r = Record();
		var two = new HashSet<int> { 2 };
		// Before the first division marched in, the second alone, Germany's.
		Assert.Equal(new[] { (101, "GER", 2) }, CWikiMapMen.StandingIn(r, two, Day(4)));
		// In the hour it marched in, both; the second handed to Italy since.
		Assert.Equal(new[] { (100, "GER", 2), (101, "GER", 2) }, CWikiMapMen.StandingIn(r, two, Day(5)));
		Assert.Equal(new[] { (100, "GER", 2), (101, "ITA", 2) }, CWikiMapMen.StandingIn(r, two, Day(9)));
		// The second removed, the first gone on to 3.
		Assert.Equal(new[] { (100, "GER", 2) }, CWikiMapMen.StandingIn(r, two, Day(16)));
		Assert.Empty(CWikiMapMen.StandingIn(r, two, Day(20)));
		Assert.Equal(new[] { (100, "GER", 3) }, CWikiMapMen.StandingIn(r, new HashSet<int> { 3, 4 }, Day(20)));
	}

	[Fact]
	public void A_pockets_figure_stands_north_of_it_and_is_moved_clear_of_a_stack_of_counters()
	{
		var view = new CWikiMapView(0, 0, 165, 110);
		(int, int, int, int) box = (70, 40, 90, 60);
		CWikiMapLabel free = CWikiPocketMap.Label(view, box, "30,162", Array.Empty<(int, int)>());
		int height = 110 / CWikiPocketMap.LabelShare;
		Assert.Equal(height, free.Height);
		Assert.Equal(80, free.At.X);
		Assert.True(free.At.Y > 60, $"{free.At.Y}");
		// A stack just north of the pocket, where the figure would stand: the figure moved off it.
		var stacks = new[] { (80, free.At.Y) };
		CWikiMapLabel moved = CWikiPocketMap.Label(view, box, "30,162", stacks);
		(double w, double t) = CWikiVideoLabels.SizeOf("30,162", height);
		double counter = 110 / 20.0;
		Assert.True(Math.Abs(moved.At.X - 80) >= (w + 2.4 * counter) / 2 - 1 || Math.Abs(moved.At.Y - (free.At.Y - 0.3 * counter)) >= (t + 2.6 * counter) / 2 - 1,
			$"{moved.At.X},{moved.At.Y}");
		Assert.InRange(moved.At.X, 0, 165);
		Assert.InRange(moved.At.Y, 0, 110);
	}
}
