using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

/// <summary>
/// For <c>headless ... convoys=FILE</c>: how each country's convoys did, a line a month for every country that had one,
/// as comma-separated values (<c>docs/mechanics/ownconvoys.md</c>, section 10) - so that two runs may be set side by side.
/// It only looks: a run with it and one without come out the same.
/// </summary>
internal sealed class CConvoyFigures : IDisposable
{
	/// <summary>The supplies a unit gets, in thousandths of what it asks, under which it is counted as badly supplied.</summary>
	private const long Badly = 800;

	private static readonly EGoods[] Resources = { EGoods.CrudeOil, EGoods.Metal, EGoods.Energy, EGoods.RareMaterials };

	/// <summary>A country's month so far: what is summed day by day, and the ships it began with.</summary>
	private sealed class CMonth
	{
		public int TransportsSunk, EscortsSunk, TransportsBefore, EscortsBefore;
		public long Supplies, Fuel;
		public readonly long[] Home = new long[Resources.Length];
		public long ConvoyDays, NoWay, Shut, NoShips;
		public long Overseas, OverseasBadly, AtHome, AtHomeBadly;
		public bool HadConvoys;
	}

	private readonly StreamWriter _to;
	private readonly StreamWriter? _raids;
	private readonly StreamWriter? _watch;
	private readonly HashSet<int> _watched = new();
	private int _raidsTold;
	private readonly CMonth[] _months;
	private int _days;

	/// <param name="raidsPath">
	/// With <c>convoyraids=FILE</c>: where each raid is written, a line a raid, one that sank nothing or was beaten off too.
	/// </param>
	/// <param name="watch">
	/// With <c>convoywatch=PROVINCE,...</c>: the harbours whose supply convoys are written out every day, beside
	/// <paramref name="path"/> with <c>.days.csv</c> after its name.
	/// </param>
	public CConvoyFigures(CGameState state, string path, string? raidsPath = null, string? watch = null)
	{
		if (watch is not null)
		{
			_watched.UnionWith(watch.Split(',').Select(text => int.Parse(text, CultureInfo.InvariantCulture)));
			_watch = new StreamWriter(path + ".days.csv") { AutoFlush = true };
			_watch.WriteLine("date,country,from,to,own,transports,wanted,escorts,way,can_sail,supplies,fuel,lands_a_good,transports_free");
		}
		_raidsTold = state.Playthrough.TableNamed("convoy_raid")?.Count ?? 0;
		_raids = raidsPath is null ? null : new StreamWriter(raidsPath) { AutoFlush = true };
		_raids?.WriteLine("date,country,from,to,sea,transports,escorts,transports_before,escorts_before,raider,kind,beaten_off");
		_to = new StreamWriter(path) { AutoFlush = true };
		_to.WriteLine("month,country,convoys,own,transports_on,transports_free,transports_wanted,transports_sunk,transports_gained," +
			"escorts_on,escorts_free,escorts_wanted,escorts_sunk,escorts_gained,supplies_landed,fuel_landed,crude_home,metal_home," +
			"energy_home,rare_home,convoy_days,days_no_way,days_shut,days_no_ships,overseas_units,overseas_badly,home_units,home_badly," +
			"way_length,seas_avoid,seas_never");
		_months = state.Countries.Select(country => Begin(country)).ToArray();
		state.ConvoyRaidMessaged += message =>
		{
			if (message.Type == CConvoyRaidMessage.Lost && state.Country(message.Told) is { } owner)
			{
				_months[owner.Index].TransportsSunk += message.Transports;
				_months[owner.Index].EscortsSunk += message.Escorts;
			}
		};
	}

	private static CMonth Begin(CCountry country) => new()
	{
		TransportsBefore = country.Transports + country.Convoys.Sum(convoy => convoy.Transports),
		EscortsBefore = country.Escorts + country.Convoys.Sum(convoy => convoy.Escorts),
	};

	/// <summary>Counts a day that has just been run, and on a month's first day writes the month before.</summary>
	public void Midnight(CGameState state)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		_days++;
		TellRaids(state);
		Watch(state, network);
		foreach (CCountry country in state.Countries)
		{
			CMonth month = _months[country.Index];
			List<CConvoy> convoys = Counted(country);
			if (convoys.Count == 0)
			{
				continue;
			}
			month.HadConvoys = true;
			month.Supplies += country.ConvoyedIn[EGoods.Supplies].Raw;
			month.Fuel += country.ConvoyedIn[EGoods.Fuel].Raw;
			for (int i = 0; i < Resources.Length; i++)
			{
				month.Home[i] += country.ConvoyedIn[Resources[i]].Raw;
			}
			foreach (CConvoy convoy in convoys)
			{
				month.ConvoyDays++;
				if (convoy.Path.Count < 2)
				{
					month.NoWay++;
				}
				else if (!CConvoyRules.IsRouteUsable(state, network, convoy))
				{
					month.Shut++;
				}
				else if (convoy.Transports == 0)
				{
					month.NoShips++;
				}
			}
			CSupplyArea? home = network.AreaOf(country.ActingCapital);
			foreach (CUnit unit in country.AllUnits())
			{
				if (unit.Kind is EUnitKind.Navy or EUnitKind.Air || unit.SubUnits.Count == 0 || network.AreaOf(unit.Location) is not { } area)
				{
					continue;
				}
				bool badly = unit.SuppliesReceived.Raw < Badly;
				if (area == home)
				{
					month.AtHome++;
					month.AtHomeBadly += badly ? 1 : 0;
				}
				else
				{
					month.Overseas++;
					month.OverseasBadly += badly ? 1 : 0;
				}
			}
		}
		if (state.Date.Day == 1)
		{
			Write(state);
		}
	}

	/// <summary>The raids of the day, from the playthrough's record, which holds those that came to nothing too.</summary>
	private void TellRaids(CGameState state)
	{
		if (_raids is null || state.Playthrough.TableNamed("convoy_raid") is not { } table)
		{
			return;
		}
		int Column(string called) => Array.FindIndex(table.Columns, column => column.TrimStart('*', '$') == called);
		for (; _raidsTold < table.Count; _raidsTold++)
		{
			int At(string called) => table[_raidsTold, Column(called)];
			string raider = state.Playthrough.Texts.Text(At("raider"));
			string kind = state.Countries.SelectMany(country => country.AllUnits()).FirstOrDefault(unit => unit.Id == At("unit"))?.Kind.ToString() ?? "gone";
			_raids.WriteLine($"{CDate.FromDayNumber((int)(table.Hours[_raidsTold] / CGameState.HoursPerDay))},{state.Playthrough.Texts.Text(At("convoy"))},"
				+ $"{At("start")},{At("end")},{At("province")},{At("transports_before") - At("transports_after")},{At("escorts_before") - At("escorts_after")},"
				+ $"{At("transports_before")},{At("escorts_before")},{raider},{kind},{At("beaten_off")}");
		}
	}

	/// <summary>The watched harbours' supply convoys as the day's sharing left them, with what each landed that day.</summary>
	private void Watch(CGameState state, CSupplyNetwork network)
	{
		if (_watch is null)
		{
			return;
		}
		foreach (CCountry country in state.Countries)
		{
			foreach (CConvoy convoy in country.Convoys.Where(convoy => convoy.IsSupply && _watched.Contains(convoy.End)))
			{
				_watch.WriteLine($"{state.Date},{country.Tag},{convoy.Start},{convoy.End},{(COwnConvoys.IsOwn(state, convoy) ? 1 : 0)},{convoy.Transports},"
					+ $"{CConvoyRules.DesiredTransports(state, convoy)},{convoy.Escorts},{convoy.Path.Count},{(COwnConvoys.CanSail(state, network, convoy) ? 1 : 0)},"
					+ $"{convoy.Daily[EGoods.Supplies]},{convoy.Daily[EGoods.Fuel]},{new CFixedPoint(CConvoyRules.PortCapacity(state, state.Province(convoy.End)))},{country.Transports}");
			}
		}
	}

	/// <summary>The convoys the upkeep or the player runs: a trade or a lend-lease one is its route's business.</summary>
	private static List<CConvoy> Counted(CCountry country) => country.Convoys.Where(convoy => !convoy.IsTrade && !convoy.IsLendLease).ToList();

	/// <summary>A month's line for each country that had a convoy on a day of it, and the next month begun.</summary>
	private void Write(CGameState state)
	{
		CDate month = CDate.FromDayNumber(state.Date.DayNumber - 1);
		foreach (CCountry country in state.Countries)
		{
			CMonth sums = _months[country.Index];
			if (sums.HadConvoys)
			{
				List<CConvoy> convoys = Counted(country);
				int transports = country.Convoys.Sum(convoy => convoy.Transports);
				int escorts = country.Convoys.Sum(convoy => convoy.Escorts);
				List<CConvoy> under = convoys.Where(convoy => convoy.Path.Count >= 2).ToList();
				var values = new List<string>
				{
					$"{month.Year}-{month.Month:00}", country.Tag.Value, Text(convoys.Count), Text(convoys.Count(convoy => COwnConvoys.IsOwn(state, convoy))),
					Text(transports), Text(country.Transports), Text(country.TransportsNeeded), Text(sums.TransportsSunk),
					Text(country.Transports + transports - sums.TransportsBefore + sums.TransportsSunk),
					Text(escorts), Text(country.Escorts), Text(under.Sum(convoy => convoy.EscortsWanted)), Text(sums.EscortsSunk),
					Text(country.Escorts + escorts - sums.EscortsBefore + sums.EscortsSunk),
					Whole(sums.Supplies), Whole(sums.Fuel),
				};
				values.AddRange(sums.Home.Select(Whole));
				values.AddRange(new[] { sums.ConvoyDays, sums.NoWay, sums.Shut, sums.NoShips }.Select(Text));
				// The units as the average of the month's days.
				values.AddRange(new[] { sums.Overseas, sums.OverseasBadly, sums.AtHome, sums.AtHomeBadly }.Select(Daily));
				values.Add(under.Count == 0 ? "" : under.Average(convoy => convoy.Path.Count).ToString("0.0", CultureInfo.InvariantCulture));
				values.Add(Text(country.SeaMarks.Count(mark => mark.Value == ESeaMark.Avoid)));
				values.Add(Text(country.SeaMarks.Count(mark => mark.Value == ESeaMark.Never)));
				_to.WriteLine(string.Join(",", values));
			}
			_months[country.Index] = Begin(country);
		}
		_days = 0;
	}

	private string Daily(long sum) => ((double)sum / _days).ToString("0.0", CultureInfo.InvariantCulture);

	private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);

	private static string Text(long value) => value.ToString(CultureInfo.InvariantCulture);

	private static string Whole(long thousandths) => Text(thousandths / CFixedPoint.Scale);

	public void Dispose()
	{
		_to.Dispose();
		_raids?.Dispose();
		_watch?.Dispose();
	}
}
