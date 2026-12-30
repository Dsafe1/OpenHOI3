using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;

/// <summary>
/// For <c>headless ... refining=BUILDING</c>: what every country refined, as a month's daily averages, a line for each
/// country that had crude oil coming in or a level of the building - so that two runs' refining may be set side by side.
/// </summary>
internal sealed class CRefiningTally
{
	private static readonly string[] Columns =
	{
		"ic", "levels", "capacity", "crude_home", "crude_bought", "crude_sold", "refined", "fuel_made", "fuel_used",
		"fuel_bought", "fuel_sold",
	};

	private readonly CBuilding _refinery;
	private readonly Dictionary<CCountryTag, double[]> _sums = new();
	private readonly Dictionary<CCountryTag, int> _dry = new();
	private int _days;

	private CRefiningTally(CBuilding refinery)
	{
		_refinery = refinery;
		Console.WriteLine($"REFINING month tag {string.Join(" ", Columns)} crude_held fuel_held days_without_fuel");
	}

	/// <summary>The tally of a game's building by its key; nothing, and a line saying so, where the game has none of the name.</summary>
	public static CRefiningTally? Of(CGameState state, string building)
	{
		CBuilding? refinery = state.Buildings.FirstOrDefault(each => each.Key == building);
		if (refinery is null)
		{
			Console.Error.WriteLine($"refining=: no building '{building}'");
			return null;
		}
		return new CRefiningTally(refinery);
	}

	/// <summary>Adds the day the midnight just passed worked out, and on a month's first day prints the month before it.</summary>
	public void Midnight(CGameState state)
	{
		var levels = new Dictionary<CCountryTag, double>();
		foreach (CProvince province in state.Provinces)
		{
			double level = Number(province.BuildingLevel(_refinery));
			if (level > 0 && province.Controller is { } holder)
			{
				levels[holder] = levels.GetValueOrDefault(holder) + level;
			}
		}
		_days++;
		foreach (CCountry country in state.Countries)
		{
			if (state.Stockpile(country) is not { } held)
			{
				continue;
			}
			double[] today =
			{
				country.TotalIc, levels.GetValueOrDefault(country.Tag), Number(CConversions.CrudeOilCapacity(state, country)),
				Number(country.HomeProduced[EGoods.CrudeOil] + country.ConvoyedIn[EGoods.CrudeOil] + country.ConversionMade[EGoods.CrudeOil]),
				Number(country.TradedFor[EGoods.CrudeOil]), Number(country.TradedAway[EGoods.CrudeOil]),
				Number(country.ConversionUsed[EGoods.CrudeOil]), Number(country.ConversionMade[EGoods.Fuel]),
				Number(country.Usage[EGoods.Fuel]), Number(country.TradedFor[EGoods.Fuel]), Number(country.TradedAway[EGoods.Fuel]),
			};
			if (!_sums.TryGetValue(country.Tag, out double[]? sums))
			{
				_sums[country.Tag] = sums = new double[Columns.Length];
			}
			for (int i = 0; i < sums.Length; i++)
			{
				sums[i] += today[i];
			}
			if (held[EGoods.Fuel] < CFixedPoint.One)
			{
				_dry[country.Tag] = _dry.GetValueOrDefault(country.Tag) + 1;
			}
		}
		if (state.Date.Day != 1)
		{
			return;
		}
		foreach ((CCountryTag tag, double[] sums) in _sums.OrderByDescending(pair => pair.Value[0]))
		{
			if (sums[1] + sums[3] + sums[4] > 0 && state.Country(tag) is { } country && state.Stockpile(country) is { } held)
			{
				Console.WriteLine($"REFINING {state.Date} {tag.Value} " + string.Join(" ", sums.Select(sum => Text(sum / _days)))
					+ $" {Text(Number(held[EGoods.CrudeOil]))} {Text(Number(held[EGoods.Fuel]))} {_dry.GetValueOrDefault(tag)}");
			}
		}
		_sums.Clear();
		_dry.Clear();
		_days = 0;
	}

	private static double Number(CFixedPoint figure) => figure.Raw / (double)CFixedPoint.Scale;

	private static string Text(double figure) => figure.ToString("0.0", CultureInfo.InvariantCulture);
}
