using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Lua;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

/// <summary>
/// What the AI would do for its convoys today, country by country, said in words: a save loaded, the three convoy choices
/// turned on, one look taken for each country and its commands run - the seas it marks by their names, the convoys it
/// turns and what that takes - and how long each look and each run of its commands took
/// (<c>docs/mechanics/ownconvoys.md</c>, section 9; <c>docs/savecheck.md</c>, <c>convoylook</c>).
///   OpenHOI3.SaveCheck convoylook &lt;install folder&gt; save=FILE [tags=TAG,TAG] [raids | raiders] [losses] [ways] [never=SEA,SEA] [dump=PREFIX] [define=NAME:VALUE ...]
/// </summary>
public static class CConvoyAiLook
{
	public static int Run(string[] args)
	{
		string? Option(string name) => args.FirstOrDefault(a => a.StartsWith(name, StringComparison.Ordinal))?[name.Length..];
		if (Option("save=") is not { } save)
		{
			Console.Error.WriteLine("usage: convoylook <install folder> save=FILE [tags=TAG,TAG] [raids | raiders] [losses] [ways] [never=SEA,SEA] [dump=PREFIX] [define=NAME:VALUE ...]");
			return 2;
		}
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		using var scripts = new CAiScripts(directories);
		(CGameState state, _) = OpenHOI3.Content.Saves.CSaveLoader.Load(directories, map, localisation, countries, save, null,
			scripts, warnings.Add);
		state.Rules.CopyFrom(new CRules(state.Rules.Without, state.Rules.With.Concat(new[] { EChoice.OwnConvoys, EChoice.ConvoySeaMarks, EChoice.ConvoyAi })));
		SetDefines(state, args);
		string Name(int id) => state.Province(id).Name.Length > 0 ? state.Province(id).Name : id.ToString(CultureInfo.InvariantCulture);
		string[] tags = Option("tags=")?.Split(',') ?? Array.Empty<string>();
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		Console.WriteLine($"loaded {state.Date}; the danger kept: {state.Countries.Sum(country => country.ConvoyDanger.Count)} figures");

		if (args.Contains("raiders"))
		{
			Raiders(state);
			return 0;
		}
		if (args.Contains("losses"))
		{
			Remember(state);
		}
		if (Option("never=") is { } closed)
		{
			int[] seas = closed.Split(',').Select(id => int.Parse(id, CultureInfo.InvariantCulture)).ToArray();
			foreach (string tag in tags)
			{
				Close(state, state.Country(new CCountryTag(tag))!, seas, Name);
			}
			return 0;
		}
		if (Option("dump=") is { } dump)
		{
			Dump(state, dump);
			return 0;
		}
		if (args.Contains("raids"))
		{
			Raids(state, tags, Name);
			return 0;
		}
		var times = new List<(string Tag, double Look, double Run, int Commands)>();
		for (int warm = 0; warm < 3; warm++)
		{
			foreach (CCountry country in state.Countries.Where(country => country.Convoys.Count > 0))
			{
				CConvoyAi.Look(state, network, country);
			}
		}
		foreach (CCountry country in state.Countries.Where(country => country.Convoys.Count > 0))
		{
			if (tags.Contains(country.Tag.Value))
			{
				var told = new List<string>();
				state.AiTrace = (country.Tag, told.Add);
				CConvoyAi.Look(state, network, country);
				state.AiTrace = null;
				Console.WriteLine($"-- {country.Tag} weighs: " + string.Concat(told.Select(line => "\n  " + line)));
				if (args.Contains("ways"))
				{
					Dictionary<int, int> of = CConvoyDanger.Known(state, country);
					foreach (CConvoy convoy in country.Convoys.Where(convoy => !convoy.IsTrade && !convoy.IsLendLease))
					{
						Console.WriteLine($"     way {(convoy.IsSupply ? "supplies" : "resources")} {convoy.Start} {Name(convoy.Start)} - {convoy.End} {Name(convoy.End)}, {convoy.Transports} of {CConvoyRules.DesiredTransports(state, convoy)}: "
							+ string.Join(", ", convoy.Path.Where(id => state.Province(id).IsSea).Select(id => $"{id} {Name(id)}{(of.TryGetValue(id, out int danger) ? $" [{danger}]" : "")}")));
					}
				}
			}
			long start = Stopwatch.GetTimestamp();
			List<CCommand> commands = CConvoyAi.Look(state, network, country);
			double look = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
			Dictionary<int, int> known = CConvoyDanger.Known(state, country);
			Dictionary<int, List<int>> before = country.Convoys.ToDictionary(convoy => convoy.Id, convoy => convoy.Path.ToList());
			start = Stopwatch.GetTimestamp();
			foreach (CCommand command in commands)
			{
				if (command.MayExecute(state))
				{
					command.Execute(state);
				}
				else
				{
					Console.WriteLine($"REFUSED {country.Tag}: {command}");
				}
			}
			times.Add((country.Tag.Value, look, Stopwatch.GetElapsedTime(start).TotalMilliseconds, commands.Count));
			if (!tags.Contains(country.Tag.Value))
			{
				continue;
			}
			int escorts = country.Escorts + country.Convoys.Sum(convoy => convoy.Escorts);
			Console.WriteLine($"== {country.Tag}: {country.Convoys.Count} convoys, {country.Convoys.Sum(c => c.Transports)} transports on them and {country.Transports} free, {escorts} escorts; "
				+ $"{known.Count} seas dangerous, {country.Convoys.Count(c => before.GetValueOrDefault(c.Id, c.Path).Exists(known.ContainsKey))} convoys through one");
			long Risked(Func<CConvoy, IReadOnlyCollection<int>> way) => country.Convoys.Sum(c => CConvoyRules.DesiredTransports(state, c, way(c).Count) * CConvoyDanger.Exposure(known, way(c))) / 1000;
			Console.WriteLine($"   transports wanted {country.Convoys.Sum(c => CConvoyRules.DesiredTransports(state, c, before.GetValueOrDefault(c.Id, c.Path).Count))} before and {country.Convoys.Sum(c => CConvoyRules.DesiredTransports(state, c))} after; ships at risk {Risked(c => before.GetValueOrDefault(c.Id, c.Path))} before, "
				+ $"{Risked(c => CConvoyRoute.Find(state, c.Start, c.End, country.Tag) ?? new List<int>())} with every way looked for afresh, {Risked(c => c.Path)} after");
			foreach (ESeaMark mark in new[] { ESeaMark.Avoid, ESeaMark.Never })
			{
				Console.WriteLine($"   {mark}: {string.Join(", ", country.SeaMarks.Where(m => m.Value == mark).Select(m => $"{Name(m.Key)} {known.GetValueOrDefault(m.Key)}"))}");
			}
			foreach (CConvoy convoy in country.Convoys)
			{
				List<int> was = before.GetValueOrDefault(convoy.Id, new List<int>());
				bool turned = !was.SequenceEqual(convoy.Path);
				if (!turned && !convoy.IsOwn)
				{
					continue;
				}
				Console.WriteLine($"   {(convoy.IsTrade ? "trade" : convoy.IsSupply ? "supplies" : "resources")} {Name(convoy.Start)} - {Name(convoy.End)}"
					+ (turned && was.Count > 0 ? $": from {Name(was[0])} - {Name(was[^1])}, {was.Count} provinces and danger {CConvoyDanger.Exposure(known, was)}, to {convoy.Path.Count} and {CConvoyDanger.Exposure(known, convoy.Path)}" : $": {convoy.Path.Count} provinces, danger {CConvoyDanger.Exposure(known, convoy.Path)}")
					+ $", wants {CConvoyRules.DesiredTransports(state, convoy)} transports" + (convoy.IsOwn ? $", {(convoy.IsByHand ? "a player's" : "the AI's")} own, keeps {convoy.KeepTransports} {convoy.KeepEscorts}" : ""));
			}
			if (CConvoyAi.Look(state, network, country) is { Count: > 0 } again)
			{
				Console.WriteLine($"   AND LOOKING AGAIN AT ONCE: {string.Join("; ", again)}");
			}
		}
		Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"the looks: all {times.Sum(t => t.Look):0.0} ms, their commands {times.Sum(t => t.Run):0.0} ms"));
		foreach ((string tag, double look, double run, int count) in times.OrderByDescending(t => t.Look + t.Run).Take(8))
		{
			Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"   {tag} the look {look:0.0} ms, its {count} commands {run:0.0} ms"));
		}
		return 0;
	}

	/// <summary>
	/// <c>raids</c>: what the save's record has of raids on those countries' convoys, year by year - how many, what they
	/// sank, how many were beaten off, by the escorts to a province of the way - and where most of them were fought, with how
	/// many provinces that is from the nearest harbour of a country at war with the convoy's today.
	/// </summary>
	private static void Raids(CGameState state, string[] tags, Func<int, string> name)
	{
		OpenHOI3.Sim.Playthrough.CPlaythroughTable table = state.Playthrough.TableNamed("convoy_raid")!;
		int Column(string called) => Array.FindIndex(table.Columns, column => column.TrimStart('*', '$') == called);
		int owner = Column("convoy"), at = Column("province"), start = Column("start"), end = Column("end"), escortsBefore = Column("escorts_before"),
			escortsAfter = Column("escorts_after"), before = Column("transports_before"), after = Column("transports_after"), off = Column("beaten_off");
		foreach (string tag in tags)
		{
			CCountry country = state.Country(new CCountryTag(tag))!;
			Dictionary<int, int> far = Steps(state, country);
			var rows = Enumerable.Range(0, table.Count).Where(row => state.Playthrough.Texts.Text(table[row, owner]) == tag).Select(row =>
			{
				int length = CConvoyRoute.Find(state, (int)table[row, start], (int)table[row, end], country.Tag)?.Count ?? 0;
				return (Year: CDate.FromDayNumber((int)(table.Hours[row] / 24)).Year, At: (int)table[row, at], Escorts: table[row, escortsBefore],
					SunkE: table[row, escortsBefore] - table[row, escortsAfter], Had: table[row, before], Sunk: table[row, before] - table[row, after], Off: table[row, off] != 0, Length: length);
			}).ToList();
			Console.WriteLine($"== {tag}: {rows.Count} raids");
			foreach (var year in rows.GroupBy(row => row.Year))
			{
				Console.WriteLine($"   {year.Key}: {year.Count()} raids, {year.Count(r => r.Off)} beaten off, {year.Sum(r => r.Sunk)} transports and {year.Sum(r => r.SunkE)} escorts sunk, {year.Average(r => r.Had):0.0} transports and {year.Average(r => r.Escorts):0.0} escorts on the convoy, way {year.Average(r => r.Length):0}");
			}
			foreach (var thick in rows.Where(r => r.Length > 0).GroupBy(r => Math.Min((int)(5 * r.Escorts / r.Length), 20)).OrderBy(g => g.Key))
			{
				Console.WriteLine($"   defence {thick.Key}: {thick.Count()} raids, {thick.Count(r => r.Off)} beaten off, {thick.Sum(r => r.Sunk) / (double)thick.Count():0.00} transports and {thick.Sum(r => r.SunkE) / (double)thick.Count():0.00} escorts a raid");
			}
			Console.WriteLine("   by steps from the nearest enemy harbour of today: " + string.Join(", ", rows.GroupBy(r => far.GetValueOrDefault(r.At, 99)).OrderBy(g => g.Key).Select(g => $"{g.Key}: {g.Count()}")));
			Console.WriteLine("   most at: " + string.Join(", ", rows.GroupBy(r => r.At).OrderByDescending(g => g.Count()).Take(15).Select(g => $"{name(g.Key)} {g.Count()}")));
		}
	}

	/// <summary>
	/// <c>never=SEA,SEA</c>: what the map would say before those countries mark the seas as never to be entered, and what each
	/// of their convoys through them does as they are, and as the marks come off again.
	/// </summary>
	private static void Close(CGameState state, CCountry country, int[] seas, Func<int, string> name)
	{
		string Run(CConvoy convoy) => $"{(convoy.IsTrade ? "trade" : convoy.IsLendLease ? "lend-lease" : convoy.IsSupply ? "supplies" : "resources")} {convoy.Id} "
			+ $"{name(convoy.Start)} - {name(convoy.End)}, {convoy.Transports} transports, {(convoy.Path.Count == 0 ? "NO WAY" : $"{convoy.Path.Count} provinces by {string.Join(", ", convoy.Path.Where((_, at) => at % 6 == 1).Select(name))}")}";
		List<int> through = country.Convoys.Where(convoy => convoy.Path.Exists(seas.Contains)).Select(convoy => convoy.Id).ToList();
		Dictionary<int, string> before = country.Convoys.ToDictionary(convoy => convoy.Id, Run);
		long start = Stopwatch.GetTimestamp();
		(List<CConvoy> stopped, List<CConvoy> elsewhere) = CSeaMarkLook.Of(state, country, seas);
		Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"== {country.Tag} closes {string.Join(", ", seas.Select(name))}: {through.Count} convoys go there, {stopped.Count} would stop, {elsewhere.Count} sail between other harbours; asked in {Stopwatch.GetElapsedTime(start).TotalMilliseconds:0.0} ms"));
		new CMarkSeasCommand(country.Tag, seas, ESeaMark.Never).Execute(state);
		Dictionary<int, string> after = country.Convoys.ToDictionary(convoy => convoy.Id, Run);
		new CMarkSeasCommand(country.Tag, seas, ESeaMark.None).Execute(state);
		foreach (int id in through)
		{
			Console.WriteLine($"   {before[id]}\n      closed: {after[id]}\n      open again: {Run(country.Convoys.Single(convoy => convoy.Id == id))}");
		}
		Console.WriteLine($"   routes whose convoy is not on a list: {state.TradeRoutes.Count(route => route.Convoy is { } convoy && !state.Country(convoy.Owner)!.Convoys.Contains(convoy))}");
	}

	/// <summary>
	/// <c>dump=PREFIX</c>: for every country, each sea its convoys' ways go through with the transports going through it, the
	/// danger of ships lost there and the steps to the nearest enemy harbour (PREFIX-seas.csv), and every raid of the record
	/// (PREFIX-raids.csv): whether what a country knows today says where the next raids of the same game are, a later save's
	/// record set beside an earlier save's seas.
	/// </summary>
	private static void Dump(CGameState state, string prefix)
	{
		using var seas = new System.IO.StreamWriter(prefix + "-seas.csv");
		seas.WriteLine("country,sea,convoys,transports,danger,steps");
		foreach (CCountry country in state.Countries.Where(country => country.Convoys.Count > 0 && state.IsAtWar(country.Tag)))
		{
			Dictionary<int, int> steps = Steps(state, country);
			foreach (var sea in country.Convoys.Where(convoy => convoy.Transports > 0).SelectMany(convoy => convoy.Path.Select(id => (Id: id, convoy.Transports)))
				.Where(at => state.Province(at.Id).IsSea).GroupBy(at => at.Id).OrderBy(group => group.Key))
			{
				seas.WriteLine($"{country.Tag},{sea.Key},{sea.Count()},{sea.Sum(at => at.Transports)},{country.ConvoyDanger.GetValueOrDefault(sea.Key)},{steps.GetValueOrDefault(sea.Key, 99)}");
			}
		}
		OpenHOI3.Sim.Playthrough.CPlaythroughTable table = state.Playthrough.TableNamed("convoy_raid")!;
		int Column(string called) => Array.FindIndex(table.Columns, column => column.TrimStart('*', '$') == called);
		using var raids = new System.IO.StreamWriter(prefix + "-raids.csv");
		raids.WriteLine("day,country,sea,transports,escorts");
		for (int row = 0; row < table.Count; row++)
		{
			raids.WriteLine($"{table.Hours[row] / 24},{state.Playthrough.Texts.Text(table[row, Column("convoy")])},{table[row, Column("province")]},"
				+ $"{table[row, Column("transports_before")] - table[row, Column("transports_after")]},{table[row, Column("escorts_before")] - table[row, Column("escorts_after")]}");
		}
		Console.WriteLine($"today is day {state.TotalHours / 24}");
	}

	/// <summary><c>raiders</c>: how strong the fleets and wings are that raid or patrol today, country by country, against a convoy's escorts.</summary>
	private static void Raiders(CGameState state)
	{
		foreach (CCountry country in state.Countries)
		{
			List<long> attacks = country.AllUnits().Where(unit => unit.Kind is OpenHOI3.Sim.Units.EUnitKind.Navy or OpenHOI3.Sim.Units.EUnitKind.Air
				&& unit.Order is OpenHOI3.Sim.Units.EUnitOrder.ConvoyRaid or OpenHOI3.Sim.Units.EUnitOrder.AirConvoyRaid or OpenHOI3.Sim.Units.EUnitOrder.Patrol)
				.Select(unit => OpenHOI3.Sim.Combat.CConvoyRaid.Attack(unit) * (unit.Kind == OpenHOI3.Sim.Units.EUnitKind.Air ? 5 : 1) / 1000).Where(attack => attack > 0).OrderBy(attack => attack).ToList();
			if (attacks.Count > 0)
			{
				Console.WriteLine($"   {country.Tag}: {attacks.Count} raiders, attack {string.Join(" ", attacks)}");
			}
		}
	}

	/// <summary>
	/// <c>losses</c>: the danger filled from the save's record of raids, as it would stand had it been kept - the ships sunk of
	/// each country's convoys, faded by the days since. The fleets seen are not in the record.
	/// </summary>
	public static void Remember(CGameState state)
	{
		OpenHOI3.Sim.Playthrough.CPlaythroughTable table = state.Playthrough.TableNamed("convoy_raid")!;
		int Column(string called) => Array.FindIndex(table.Columns, column => column.TrimStart('*', '$') == called);
		long today = state.TotalHours / 24;
		long left = 1000 - state.Defines[CConvoyRules.MilitarySection, CConvoyDanger.FadeDefine].Raw / 1000;
		left = left == 1000 ? 970 : left;
		long day = today - 150;
		void Fade()
		{
			foreach (CCountry country in state.Countries)
			{
				foreach ((int sea, int danger) in country.ConvoyDanger.ToList())
				{
					if (danger * left / 1000 is > 0 and long kept)
					{
						country.ConvoyDanger[sea] = (int)kept;
					}
					else
					{
						country.ConvoyDanger.Remove(sea);
					}
				}
			}
		}
		foreach (int row in Enumerable.Range(0, table.Count).Where(row => table.Hours[row] / 24 >= day))
		{
			for (; day < table.Hours[row] / 24; day++)
			{
				Fade();
			}
			CConvoyDanger.NoteLoss(state, new CCountryTag(state.Playthrough.Texts.Text(table[row, Column("convoy")])), (int)table[row, Column("province")],
				(int)(table[row, Column("escorts_before")] - table[row, Column("escorts_after")] + table[row, Column("transports_before")] - table[row, Column("transports_after")]));
		}
		for (; day < today; day++)
		{
			Fade();
		}
		Console.WriteLine($"the danger remembered from the record: {state.Countries.Sum(country => country.ConvoyDanger.Count)} figures");
	}

	private static Dictionary<int, int> Steps(CGameState state, CCountry country)
	{
		var steps = new Dictionary<int, int>();
		var open = new Queue<int>();
		foreach (OpenHOI3.Sim.Provinces.CProvince port in state.Provinces.Where(p => !p.IsSea && p.PortSea > 0 && p.Controller is { } holder
			&& CConvoyRules.IsHarbour(state, p) && CCountryLists.AtWar(state, country.Tag, holder)))
		{
			if (steps.TryAdd(port.PortSea, 0))
			{
				open.Enqueue(port.PortSea);
			}
		}
		while (open.TryDequeue(out int sea))
		{
			foreach (OpenHOI3.Sim.Provinces.CProvinceEdge edge in state.Province(sea).Edges)
			{
				if (CSeaMarks.CanMark(state.Province(edge.To)) && steps.TryAdd(edge.To, steps[sea] + 1))
				{
					open.Enqueue(edge.To);
				}
			}
		}
		return steps;
	}

	/// <summary><c>define=NAME:VALUE</c>: a figure of the <c>military</c> defines for this run, in place of the mod's or the engine's own.</summary>
	public static void SetDefines(CGameState state, IReadOnlyList<string> args)
	{
		foreach (string argument in args.Where(a => a.StartsWith("define=", StringComparison.Ordinal)))
		{
			string[] parts = argument["define=".Length..].Split(':');
			state.Defines.Set(CConvoyRules.MilitarySection, parts[0], CFixedPoint.Parse(parts[1]));
			Console.WriteLine($"define: {parts[0]} = {parts[1]}");
		}
	}
}
