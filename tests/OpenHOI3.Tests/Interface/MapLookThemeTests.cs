using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Interface;

/// <summary>A mod's map look under each theme of its declared interface, and its lamp (<c>docs/mechanics/mapdraw.md</c>, section 9).</summary>
public class MapLookThemeTests
{
	private const string TwoLooks = """
		map_look = {
			border_cutoff = 3000 tilt_close = 0.6 vignette = 0.35 grade = 0.45 screens_dark = 0.4 day_night = yes
			globe_greenwich = 2758 globe_degree_x = 15.6
			openhoi_counter_motion = { move = 0.3 way = 200 }
			country_colours = { GER = { 10 20 30 } ITA = { 40 50 60 } }
			effect_figures = { OpenhoiInner = 0.4 OpenhoiSeaDeep = { 0.1 0.2 0.3 } }
		}
		map_look = {
			theme = military
			vignette = 0.5 vignette_from = 0.6 grade_shadows = { 1.1 1 0.9 } grade_lights = { 1.2 1 0.8 }
			name_colour = { 0.9 0.8 0.7 } name_colour_lit = { 0.1 0.2 0 } province_name_colour = { 0.5 0.6 0.7 } province_name_colour_lit = { 1 0.9 0.7 }
			province_name_colour_sea = { 0.8 0.9 1 } province_name_edge_sea = { 0.1 0.2 0.3 }
			minimap = { dark = { 0.1 0.1 0 } light = { 1 0.9 0.8 } }
			lamp = { allies = 0.6 spread = 20 nobody = 0.25 }
			openhoi_counter_motion = { move = 0.1 }
			country_colours = { GER = { 100 101 74 } }
			effect_figures = { OpenhoiSeaDeep = { 0 0 0 } OpenhoiDusk = { 0.7 0.7 0.6 } }
		}
		""";

	[Fact]
	public void A_themes_look_is_laid_over_the_plain_one()
	{
		var problems = new List<string>();
		CMapLooks looks = CMapLookReader.ParseAll(TwoLooks, problems.Add);
		Assert.Empty(problems);
		CMapLook look = looks.For(new[] { "military" });

		// What it writes is its own.
		Assert.Equal((0.5f, 0.6f), (look.Vignette, look.VignetteFrom));
		Assert.Equal((new Vector3(1.1f, 1f, 0.9f), new Vector3(1.2f, 1f, 0.8f)), (look.GradeShadows, look.GradeLights));
		Assert.Equal((new Vector3(0.9f, 0.8f, 0.7f), new Vector3(0.1f, 0.2f, 0f)), (look.NameColour, look.NameColourLit));
		Assert.Equal(new Vector3(0.5f, 0.6f, 0.7f), look.ProvinceNameColour);
		Assert.Equal(new Vector3(1f, 0.9f, 0.7f), look.ProvinceNameColourLit);
		Assert.Equal((new Vector3(0.8f, 0.9f, 1f), new Vector3(0.1f, 0.2f, 0.3f)), (look.ProvinceNameColourSea, look.ProvinceNameEdgeSea));
		Assert.Equal((new Vector3(0.1f, 0.1f, 0f), new Vector3(1f, 0.9f, 0.8f)), look.Minimap);
		Assert.Equal(new CMapLampLook(Allies: 0.6f, Spread: 20f, Nobody: 0.25f), look.Lamp);
		// What it does not is the plain one's, inside its blocks too.
		Assert.Equal((3000f, 0.6f, 0.45f, 0.4f, true), (look.BorderCutoff, look.TiltClose, look.Grade, look.ScreensDark, look.DayNight));
		Assert.Equal((2758f, 15.6f), (look.Globe.Greenwich, look.Globe.DegreeX));
		Assert.Equal((0.1f, 200f), (look.CounterMotion!.Move, look.CounterMotion.Way));
		Assert.Equal(new CColor(100 / 255f, 101 / 255f, 74 / 255f), look.CountryColours!["GER"]);
		Assert.Equal(new CColor(40 / 255f, 50 / 255f, 60 / 255f), look.CountryColours["ITA"]);
		Assert.Equal(new[] { 0.4f }, look.EffectFigures["OpenhoiInner"]);
		Assert.Equal(new[] { 0f, 0f, 0f }, look.EffectFigures["OpenhoiSeaDeep"]);
		Assert.Equal(3, look.EffectFigures["OpenhoiDusk"].Count);
	}

	[Fact]
	public void A_theme_with_no_look_of_its_own_changes_nothing()
	{
		CMapLooks looks = CMapLookReader.ParseAll(TwoLooks, _ => { });
		Assert.Same(looks.Plain, looks.For(new[] { "black_ice" }));
		Assert.Same(looks.Plain, looks.For(Array.Empty<string>()));
		// The plain look is what the file's first block alone gives: nothing of the theme's gets into it.
		CMapLook plain = looks.Plain;
		Assert.Equal((0.35f, 0.35f), (plain.Vignette, plain.VignetteFrom));
		Assert.Equal((CMapLook.ColdShadows, CMapLook.WarmLights), (plain.GradeShadows, plain.GradeLights));
		Assert.Null(plain.Lamp);
		Assert.Null(plain.Minimap);
		Assert.Null(plain.NameColour);
		Assert.Null(plain.NameColourLit);
		Assert.Null(plain.ProvinceNameColour);
		Assert.Null(plain.ProvinceNameColourLit);
		Assert.Null(plain.ProvinceNameColourSea);
		Assert.Null(plain.ProvinceNameEdgeSea);
		Assert.Equal(new CColor(10 / 255f, 20 / 255f, 30 / 255f), plain.CountryColours!["GER"]);
		Assert.Equal(new[] { 0.1f, 0.2f, 0.3f }, plain.EffectFigures["OpenhoiSeaDeep"]);
		// And the same theme is the same object, by which who draws can tell that nothing changed.
		Assert.Same(looks.For(new[] { "military" }), looks.For(new[] { "MILITARY", "black_ice" }));
		Assert.Same(CMapLook.None, CMapLooks.None.For(new[] { "military" }));
	}

	[Fact]
	public void A_child_themes_look_is_laid_over_its_parents()
	{
		CMapLooks looks = CMapLookReader.ParseAll("""
			map_look = { theme = night vignette = 0.9 }
			map_look = { vignette = 0.1 grain = 0.1 grade = 0.1 }
			map_look = { theme = military vignette = 0.5 grain = 0.3 }
			""", _ => { });
		// CUiLook.Themes gives the theme first and its forebears after it.
		CMapLook look = looks.For(new[] { "night", "military", "root" });
		Assert.Equal((0.9f, 0.3f, 0.1f), (look.Vignette, look.Grain, look.Grade));
		Assert.True(looks.Any(l => l.Grain > 0.2f));
		Assert.False(looks.Any(l => l.ScreensBlur > 0f));
	}

	[Fact]
	public void What_is_wrong_in_a_themes_look_is_told_once_and_passed_over()
	{
		var problems = new List<string>();
		CMapLooks looks = CMapLookReader.ParseAll("""
			map_look = { vignette = 0.1 }
			map_look = { vignette = 0.2 }
			map_look = {
				theme = military
				glow = 1
				effect_figures = { SeaDeep = 1 OpenhoiTime = 2 OpenhoiA = { 1 2 3 4 5 } OpenhoiB = x OpenhoiC = 1 OpenhoiC = 2 }
			}
			map_look = { theme = military vignette = 0.9 }
			""", problems.Add);
		// The second plain one; glow; SeaDeep, OpenhoiTime, OpenhoiA, OpenhoiB, OpenhoiC again; the second military.
		Assert.Equal(8, problems.Count);
		CMapLook look = looks.For(new[] { "military" });
		Assert.Equal(8, problems.Count);
		Assert.Equal(0.1f, look.Vignette);
		Assert.Equal(new[] { "OpenhoiC" }, look.EffectFigures.Keys);
		Assert.Equal(new[] { 1f }, look.EffectFigures["OpenhoiC"]);
	}

	// ------------------------------------------------------------------------------------------------------- the lamp

	/// <summary>A map of 40 by 8 pixels: province 1 to the left, 2 beside it, the sea 3, and 4 on the other side of it.</summary>
	private static CMapLight Map(out Func<byte[], int, byte> at)
	{
		var raster = new ushort[40 * 8];
		for (int i = 0; i < raster.Length; i++)
		{
			raster[i] = (i % 40) switch { < 12 => 1, < 24 => 2, < 32 => 3, _ => 4 };
		}
		var map = new CMapLight(40, 8, raster, id => id is 1 or 2 or 4);
		at = (light, x) => light[x / CMapLight.Step];
		return map;
	}

	[Fact]
	public void The_light_runs_out_over_the_land_and_not_over_the_sea()
	{
		CMapLight map = Map(out var at);
		Assert.Equal((10, 2), (map.Width, map.Height));
		byte[] hard = map.Soft(new byte[] { 0, 255, 0, 255, 0 }, 0f);
		Assert.Equal((255, 0, 0, 0), (at(hard, 4), at(hard, 16), at(hard, 26), at(hard, 34)));

		byte[] soft = map.Soft(new byte[] { 0, 255, 0, 255, 0 }, 8f);
		// Brightest within, half and half about the border, less farther off; a sea said to be lit lights nothing.
		Assert.True(at(soft, 4) > at(soft, 11) && at(soft, 11) > at(soft, 13) && at(soft, 13) > at(soft, 22));
		Assert.InRange((at(soft, 11) + at(soft, 13)) / 2, 110, 145);
		// The map is round: the last province lies beside the first.
		Assert.True(at(soft, 39) > at(soft, 33));
	}

	[Fact]
	public void An_easing_begins_where_the_last_one_had_come()
	{
		byte[] first = CMapLight.Pairs(null, 0f, new byte[] { 200, 0 });
		Assert.Equal(new byte[] { 200, 200, 0, 0 }, first);
		byte[] second = CMapLight.Pairs(first, 1f, new byte[] { 0, 100 });
		Assert.Equal(new byte[] { 200, 0, 0, 100 }, second);
		Assert.Equal(new byte[] { 100, 255, 50, 255 }, CMapLight.Pairs(second, 0.5f, new byte[] { 255, 255 }));
	}

	private static readonly CMapLampLook Lamp = new(Allies: 0.7f, Seen: 0.35f);

	private static CCountryTag Tag(string tag) => new(tag);

	private static CGameState Countries(params (string Tag, string Faction)[] countries)
	{
		return new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", false) },
			countries.Select(c => new CCountry { Tag = Tag(c.Tag), Name = c.Tag, DefinitionFile = "", Faction = c.Faction }).ToList());
	}

	[Fact]
	public void The_whole_light_lies_on_what_one_holds_and_less_on_friends_and_on_what_is_seen()
	{
		CGameState state = Countries(("GER", "axis"), ("ITA", "axis"), ("FRA", "allies"), ("SPA", ""), ("MAN", ""), ("JAP", ""));
		state.Country(Tag("MAN"))!.Overlord = Tag("JAP");
		float On(string? holder, string? whose, bool seen) =>
			CMapLight.On(state, holder is null ? null : Tag(holder), whose is null ? null : Tag(whose), seen, Lamp);
		Assert.Equal(1f, On("GER", "GER", false));
		Assert.Equal(0.7f, On("ITA", "GER", false));
		Assert.Equal(0.7f, On("ITA", "GER", true));
		Assert.Equal(0f, On("FRA", "GER", false));
		Assert.Equal(0.35f, On("FRA", "GER", true));
		// Two in no faction are no friends for that; a puppet and its overlord are, either way.
		Assert.Equal(0f, On("SPA", "MAN", false));
		Assert.Equal(0.7f, On("MAN", "JAP", false));
		Assert.Equal(0.7f, On("JAP", "MAN", false));
		// Land nobody holds; and nobody's map is lit everywhere.
		Assert.Equal(0f, On(null, "GER", false));
		Assert.Equal(1f, On("FRA", null, false));
		// Unless the look has it otherwise.
		Assert.Equal(0.2f, CMapLight.On(state, Tag("FRA"), null, true, Lamp with { Nobody = 0.2f }));
	}

	/// <summary>The original's border lines over the political map: drawn where nothing is said, left out where a look says so, a theme's word over it.</summary>
	[Fact]
	public void The_political_maps_border_lines_are_drawn_unless_the_look_says_no()
	{
		var problems = new List<string>();
		CMapLooks looks = CMapLookReader.ParseAll("""
			map_look = { border_cutoff = 3000 political_borders = no }
			map_look = { theme = restored political_borders = yes }
			map_look = { theme = military vignette = 0.5 }
			""", problems.Add);
		Assert.Empty(problems);
		Assert.False(looks.Plain.PoliticalBorders);
		Assert.True(looks.For(new[] { "restored" }).PoliticalBorders);
		Assert.False(looks.For(new[] { "military" }).PoliticalBorders);
		Assert.True(CMapLookReader.Parse("map_look = { border_cutoff = 3000 }", problems.Add).PoliticalBorders);
		Assert.True(CMapLook.None.PoliticalBorders);
	}
}
