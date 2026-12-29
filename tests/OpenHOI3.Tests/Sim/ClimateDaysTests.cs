using System;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A province's climate figures kept for the day (<c>docs/performance.md</c>, section 46): the pass that keeps them gives
/// the weather that working them out every hour gives, through the days and past everything they are made from changing.
/// </summary>
public class ClimateDaysTests
{
	private static CGameState World()
	{
		var months = new long?[12];
		months[9] = 14000;
		var climate = new CClimateSeason("temperate", 120, CFixedPoint.FromInt(20), CFixedPoint.FromInt(12), CFixedPoint.FromInt(-4),
			CFixedPoint.FromInt(-9), new CClimateFigure(300, 900, 500, 200), new CClimateFigure(9000, 15000), new CClimateFigure(3000, 8000),
			SeaPrecipitation: new CClimateFigure(20000, 30000), Swing: new CClimateFigure(700, 1200), RainBar: new CClimateFigure(800, 600),
			Day: new CClimateFigure(20000, -4000, Months: months));
		var table = new CClimateSeason?[256];
		table[climate.Index] = climate;
		var ground = new CTerrain("plains", false, CColor.Gray);
		var ocean = new CTerrain("ocean", true, CColor.Gray);
		CProvince Made(int id, int x, int y, int index, bool sea = false) => new(id, "p" + id, isSea: sea)
		{
			CentreX = x, CentreY = y, PositionX = x, PositionY = y, IsNorthern = y >= 500, Terrain = sea ? ocean : ground, ClimateIndex = index,
		};
		var state = new CGameState(new CDate(1936, 10, 14), new[]
		{
			new CProvince(0, "", isSea: false), Made(1, 100, 850, 120), Made(2, 620, 300, 120), Made(3, 400, 900, 120, sea: true), Made(4, 900, 700, 7),
		}, Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			MapWidth = 1000, MapHeight = 1000, ClimateSeasons = table,
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), new[] { EChoice.SmoothSeasons, EChoice.SouthernSeasons }));
		state.Seed = 12345;
		void Set(string name, string value) => state.Defines.Set(CProvinceWeather.Section, name, CFixedPoint.Parse(value));
		Set("PRESSUREMIN", "870");
		Set("PRESSUREMAX", "1090");
		Set("PRESSUREDEFAULT", "1013");
		Set("MAXHUMIDITY", "100");
		Set(CProvinceWeather.ClimateCatchUp, "0.333");
		Set(CProvinceWeather.YearWarmth, "6");
		Set(CProvinceWeather.YearWetness, "0.5");
		Set(CProvinceWeather.YearCell, "300");
		Set(CProvinceWeather.SpellWarmth, "5");
		Set(CProvinceWeather.SpellWetness, "0.6");
		Set(CProvinceWeather.SpellDays, "42");
		Set(CProvinceWeather.WetnessCloud, "8");
		Set(CProvinceWeather.ExtremeSeasonChance, "0.2");
		Set(CProvinceWeather.HardWinter, "3");
		Set(CProvinceWeather.HotSummer, "3");
		Set(CProvinceWeather.ExtremeSeasonCell, "300");
		return state;
	}

	private static void AssertSame(CGameState kept, CGameState fresh)
	{
		for (int id = 1; id < kept.Provinces.Count; id++)
		{
			CWeather a = kept.Province(id).Weather, b = fresh.Province(id).Weather;
			Assert.Equal((b.Temperature, b.Humidity, b.CloudCoverage, b.WindSpeed), (a.Temperature, a.Humidity, a.CloudCoverage, a.WindSpeed));
		}
	}

	[Fact]
	public void The_pass_gives_what_working_the_climate_out_every_hour_gives()
	{
		CGameState kept = World(), fresh = World();
		void Both(Action<CGameState> change)
		{
			change(kept);
			change(fresh);
		}
		for (int hour = 0; hour < 96; hour++)
		{
			// In the middle of a day, each of the things the figures are made from changes.
			switch (hour)
			{
				case 30: Both(s => s.Defines.Set(CProvinceWeather.Section, CProvinceWeather.YearWarmth, CFixedPoint.FromInt(-6))); break;
				case 35: Both(s => s.Seed = 54321); break;
				case 40: Both(s => s.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), Array.Empty<EChoice>()))); break;
			}
			CWeatherPass.RunHourly(kept);
			foreach (CProvince province in fresh.Provinces)
			{
				if (province.Id != 0)
				{
					province.IsNight = CDaylight.IsNight(fresh, province);
					CProvinceWeather.Update(fresh, province);
				}
			}
			AssertSame(kept, fresh);
			Both(s => s.AdvanceOneHour());
		}
	}

	[Fact]
	public void A_kept_day_that_no_longer_holds_is_told_where_it_is_checked()
	{
		CGameState state = World();
		CClimateDays days = state.Weather.Climates;
		days.Begin(state);
		Assert.True(days.Of(state, state.Province(1)).HasClimate);
		state.CheckKept = true;
		Assert.True(days.Of(state, state.Province(1)).HasClimate);
		state.Province(1).ClimateIndex = 7;
		Assert.Throws<InvalidOperationException>(() => days.Of(state, state.Province(1)).HasClimate);
		// Until the climates are said to have changed.
		days.Forget();
		days.Begin(state);
		Assert.False(days.Of(state, state.Province(1)).HasClimate);
	}
}
