namespace OpenHOI3.Sim.Weather;

/// <summary>
/// The weather defines a province's hour reads, taken once for a pass over every province rather than looked up for
/// each: thousandths, as <c>common/defines.lua</c>'s <c>weather</c> block gives them - the last six the limits of the
/// pictures - and an enhanced game's share of the way a province of the mod's climates goes toward its target each hour,
/// the cloud its land may hold away from a front before it rains, which the original has at nought, the least
/// warmth its land's humidity gathers by, which the original has at nought, and the temperature its frozen land gathers thaw mud above, which
/// the original has at -5 or warmer, the most mud an hour of rain makes and the mud its cool ground dries by, and its frost: the temperature it thaws
/// above, the frost lost for each degree over it, the frost dry cold gains for each degree under nought; and how far its years
/// stray from the climates' means, in warmth and wetness, and over cells how large; and the cloud its sea holds before it
/// rains, which the original has at a half; and the degrees under nought over which what falls halves, which the
/// original does not; and its spells' warmth, wetness and length, and how far wetness lowers the land's bar for cloud;
/// and the shares of a front's moisture its land takes, the original's all of it, and arid land's where it has one of its own;
/// and the degrees under its summer at which a province's warmth swings twice as far;
/// and the mud its warm ground dries by, which the original has at 0.005 an hour;
/// and the chance of a winter or a summer of the century, how far under or over its climate one stands, and over cells how large;
/// and the infrastructure above which roads no longer keep mud off, which the original does not have.
/// </summary>
public readonly record struct CWeatherDefines(
	long PressureMin, long PressureMax, long PressureDefault, long PressureStep, long MinHumidity, long MaxHumidity,
	long HourlyFrozenIncrease, long HourlyThaw, long TemperatureChangeSpeed, long CloudTemperatureDrop,
	long SnowLimit, long SnowStormLimit, long RainLimit, long StormLimit, long CloudLimit, long PartialCloudLimit,
	long ClimateCatchUp = 0, long LandRainBar = 0, long LandLeastWarmth = 0, long? ThawMudAbove = null, long MudRainGainCap = 0, long MudDryingCool = 0,
	long? ThawAbove = null, long ThawPerDegree = 0, long DryFrostPerDegree = 0,
	long YearWarmth = 0, long YearWetness = 0, long YearCell = 0, long SeaRainBar = 0, long ColdPrecipitationHalf = 0,
	long SpellWarmth = 0, long SpellWetness = 0, long SpellDays = 0, long WetnessCloud = 0,
	long FrontLandHumidity = CFixedPoint.Scale, long? FrontAridHumidity = null, long WinterWarmth = 0, long? MudDryingWarm = null,
	long ExtremeSeasonChance = 0, long HardWinter = 0, long HotSummer = 0, long ExtremeSeasonCell = 0,
	long? MudRoadsFrom = null)
{
	public static CWeatherDefines Of(CGameState state)
	{
		CDefines defines = state.Defines;
		long Get(string name) => defines[CProvinceWeather.Section, name].Raw;
		return new CWeatherDefines(Get(CProvinceWeather.PressureMin), Get(CProvinceWeather.PressureMax),
			Get(CProvinceWeather.PressureDefault), Get(CProvinceWeather.PressureStep), Get(CProvinceWeather.MinHumidity),
			Get(CProvinceWeather.MaxHumidity), Get(CProvinceWeather.HourlyFrozenIncrease), Get(CProvinceWeather.HourlyThaw),
			Get(CProvinceWeather.TemperatureChangeSpeed), Get(CProvinceWeather.CloudTemperatureDrop),
			Get("GFX_SNOW_LIMIT"), Get("GFX_SNOW_STORM_LIMIT"), Get("GFX_RAIN_LIMIT"), Get("GFX_STORM_LIMIT"),
			Get("GFX_CLOUD_LIMIT"), Get("GFX_PARTIAL_CLOUD_LIMIT"), Get(CProvinceWeather.ClimateCatchUp),
			state.Rules.Enhanced ? Get(CProvinceWeather.LandRainBar) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.LandLeastWarmth) : 0,
			state.Rules.Enhanced && defines.Has(CProvinceWeather.Section, CProvinceWeather.ThawMudAbove)
				? Get(CProvinceWeather.ThawMudAbove) : null,
			state.Rules.Enhanced ? Get(CProvinceWeather.MudRainGainCap) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.MudDryingCool) : 0,
			state.Rules.Enhanced && defines.Has(CProvinceWeather.Section, CProvinceWeather.ThawAbove)
				? Get(CProvinceWeather.ThawAbove) : null,
			state.Rules.Enhanced ? Get(CProvinceWeather.ThawPerDegree) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.DryFrostPerDegree) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.YearWarmth) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.YearWetness) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.YearCell) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.SeaRainBar) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.ColdPrecipitationHalf) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.SpellWarmth) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.SpellWetness) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.SpellDays) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.WetnessCloud) : 0,
			state.Rules.Enhanced && defines.Has(CProvinceWeather.Section, CWeatherFronts.FrontLandHumidity)
				? System.Math.Clamp(Get(CWeatherFronts.FrontLandHumidity), 0, CFixedPoint.Scale) : CFixedPoint.Scale,
			state.Rules.Enhanced && defines.Has(CProvinceWeather.Section, CWeatherFronts.FrontAridHumidity)
				? System.Math.Clamp(Get(CWeatherFronts.FrontAridHumidity), 0, CFixedPoint.Scale) : null,
			state.Rules.Enhanced ? Get(CProvinceWeather.WinterWarmth) : 0,
			state.Rules.Enhanced && defines.Has(CProvinceWeather.Section, CProvinceWeather.MudDryingWarm)
				? Get(CProvinceWeather.MudDryingWarm) : null,
			state.Rules.Enhanced ? Get(CProvinceWeather.ExtremeSeasonChance) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.HardWinter) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.HotSummer) : 0,
			state.Rules.Enhanced ? Get(CProvinceWeather.ExtremeSeasonCell) : 0,
			state.Rules.Enhanced ? state.Weather.MudRoadsFrom(defines) : null);
	}
}
