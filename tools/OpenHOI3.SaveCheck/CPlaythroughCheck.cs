using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;

/// <summary>
/// <c>OpenHOI3.SaveCheck playthrough &lt;install&gt; &lt;save.hoi3&gt;</c>: an enhanced save's playthrough record
/// (<c>docs/mechanics/playthrough.md</c>) - its size in the save and table by table, the time to read it back and to load
/// the whole save, what it holds in memory, whether it is written again exactly as it was read (its open battles and month
/// kept) and where not, table by table, whether its rows came back (<see cref="CPlaythroughTableCompare"/>), and how long each of the questions a mod's pages ask takes: the same lookups as <c>OpenHOI3.Playthrough</c>'s
/// <c>Unit</c>, <c>UnitMoves</c>, <c>Battle</c>, <c>Leader</c>, <c>Country</c> and <c>Province</c>, over a sample of the
/// game's own units, battles, leaders, countries and provinces.
/// </summary>
internal static class CPlaythroughCheck
{
	public static int Run(string[] args)
	{
		if (args.Length < 3)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck playthrough <install folder> <save.hoi3>");
			return 2;
		}
		string text = OpenHOI3.Content.Saves.CSaveArchive.ReadText(args[2]);
		string? block = Block(text);
		Console.WriteLine($"save {args[2]}: {text.Length / 1e6:0.00} MB; the playthrough block {(block?.Length ?? 0) / 1e6:0.00} MB" +
			(block is null ? " - none, so not an enhanced save written since the record" : $" ({100.0 * block.Length / text.Length:0.0}% of the save)"));
		if (block is null)
		{
			return 1;
		}

		// The block alone, read into a record of its own: what unpacking it and making its indexes cost.
		var alone = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) }, Array.Empty<CCountry>());
		GC.Collect();
		long heapBefore = GC.GetTotalMemory(forceFullCollection: true);
		var reading = Stopwatch.StartNew();
		ClausewitzNode node = ClausewitzParser.Parse(block).Children.Single();
		long parsed = reading.ElapsedMilliseconds;
		var readReport = new CSaveReport();
		CSavePlaythrough.Read(alone, node, readReport);
		reading.Stop();
		node = null!;
		long heapAfter = GC.GetTotalMemory(forceFullCollection: true);
		CPlaythrough record = alone.Playthrough;
		Console.WriteLine($"read back alone in {reading.ElapsedMilliseconds} ms ({parsed} ms of it parsing the text); {record.Rows:N0} rows; " +
			$"in memory {record.MemoryBytes() / 1e6:0.0} MB by the layout, {(heapAfter - heapBefore) / 1e6:0.0} MB by the heap; " +
			$"unread {readReport.UnreadKeys.Count}");
		Console.WriteLine();
		Console.WriteLine("| table | rows | in the save |");
		Console.WriteLine("| --- | --- | --- |");
		foreach (ClausewitzNode table in ClausewitzParser.Parse(block).Children.Single().Children.Where(child => child.IsBlock && record.TableNamed(child.Key) is not null))
		{
			long letters = table.Children.Where(year => year.IsBlock).Sum(year => (long)(year.Children.ElementAtOrDefault(2)?.Value?.Length ?? 0));
			int rows = record.TableNamed(table.Key)?.Count ?? 0;
			Console.WriteLine($"| {table.Key} | {rows:N0} | {letters / 1e3:N0} kB |");
		}
		Console.WriteLine();
		UnitRecord(record);
		Console.WriteLine();

		// The whole save loaded as a game: the time, and the record written again beside the block it came from.
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		var loading = Stopwatch.StartNew();
		(CGameState state, _) = CSaveLoader.Load(directories, map, localisation, countries, args[2], null, null, warnings.Add);
		Console.WriteLine($"the whole save loaded in {loading.ElapsedMilliseconds} ms, {state.Date}");
		var again = new CSaveTextWriter();
		CSavePlaythrough.Write(again, state);
		// Set beside each other word for word: inside a save the block is indented, written alone it is not.
		string written = System.Text.RegularExpressions.Regex.Replace(again.Text, @"\s+", " ").Trim();
		string original = System.Text.RegularExpressions.Regex.Replace(block, @"\s+", " ").Trim();
		if (written == original)
		{
			Console.WriteLine("written again: the same, word for word - its rows, its open battles and its month's losses kept");
		}
		else
		{
			int at = Enumerable.Range(0, Math.Min(written.Length, original.Length)).FirstOrDefault(i => written[i] != original[i]);
			Console.WriteLine($"written again: not word for word, {written.Length} against {original.Length} characters, first at {at}: " +
				$"'{Excerpt(original, at)}' became '{Excerpt(written, at)}' - table by table:");
		}
		// Key by key: each table word for word, row for row, or not. A save from an older engine is not written word for word -
		// its years of fewer columns are written of them all, and keys and rows it did not keep yet are added - but its rows
		// come back.
		written = original = null!;
		int notBack = CPlaythroughTableCompare.Run(block, again.Text, state.TotalHours);
		Console.WriteLine(notBack == 0 ? "every table comes back row for row, and every key of the open part kept"
			: $"{notBack} tables or keys do NOT come back row for row");
		// What the hour's look at the pacts costs on this game: the look and its setting beside the last, as each hour makes it.
		var looking = Stopwatch.StartNew();
		const int Looks = 200;
		for (int i = 0; i < Looks; i++)
		{
			state.Playthrough.Pacts.Open(state, new CPlaythroughOpenHour());
		}
		Console.WriteLine($"the pacts' look of an hour: {looking.Elapsed.TotalMilliseconds / Looks:N3} ms on average over {Looks}, {state.Countries.Count} countries");
		Console.WriteLine();
		Steps(state);
		Console.WriteLine();
		Conservation(state.Playthrough, args.FirstOrDefault(a => a.StartsWith("unit=", StringComparison.Ordinal)) is { } u && int.TryParse(u[5..], out int unit) ? unit : 0);
		Console.WriteLine();
		LossesAgainstStrength(state.Playthrough);
		Console.WriteLine();

		Questions(state.Playthrough);
		Console.WriteLine();
		WarCasualties(state, localisation.Localise);
		return 0;
	}

	/// <summary>
	/// Each war's countries and what each lost in its battles, as a war's page would show it: men in land battles (a
	/// strength point a hundred men, the game's own rule), ships sunk, air strength lost, and strength lost to bombing.
	/// And whether each land battle's units' losses add up to the side's own count - a hundred men a point - which says
	/// whether every loss in it found its unit.
	/// </summary>
	private static void WarCasualties(CGameState state, Func<string, string> localise)
	{
		CPlaythrough record = state.Playthrough;
		CPlaythroughTable ended = record.TableNamed("battle_ended")!, units = record.TableNamed("battle_unit")!;
		CPlaythroughTable sunk = record.TableNamed("ship_sunk")!;
		int eBattle = ended.ColumnOf("battle"), eKind = ended.ColumnOf("kind"), eWar = ended.ColumnOf("war");
		int eAttacker = ended.ColumnOf("attacker_losses"), eDefender = ended.ColumnOf("defender_losses");
		int uBattle = units.ColumnOf("battle"), uOwner = units.ColumnOf("owner"), uSide = units.ColumnOf("side"), uLost = units.ColumnOf("strength_lost");
		var kindOf = new Dictionary<int, int>();
		var warOf = new Dictionary<int, int>();
		for (int row = 0; row < ended.Count; row++)
		{
			kindOf[ended[row, eBattle]] = ended[row, eKind];
			warOf[ended[row, eBattle]] = ended[row, eWar];
		}
		// (war, country) -> men, air, bombing; and each side's sum per land battle.
		var losses = new Dictionary<(int War, string Country), (long Men, long Air, long Bombing, int Ships)>();
		var sideSums = new Dictionary<(int Battle, int Side), long>();
		for (int row = 0; row < units.Count; row++)
		{
			int battle = units[row, uBattle];
			if (!kindOf.TryGetValue(battle, out int kind))
			{
				continue;
			}
			var key = (warOf[battle], record.Texts.Text(units[row, uOwner]));
			var was = losses.GetValueOrDefault(key);
			long lost = units[row, uLost];
			losses[key] = kind switch
			{
				(int)OpenHOI3.Sim.Combat.ECombatKind.Land => (was.Men + lost / 10, was.Air, was.Bombing, was.Ships),
				(int)OpenHOI3.Sim.Combat.ECombatKind.Air => (was.Men, was.Air + lost, was.Bombing, was.Ships),
				(int)OpenHOI3.Sim.Combat.ECombatKind.Naval => was,
				_ => (was.Men, was.Air, was.Bombing + lost, was.Ships),
			};
			if (kind == (int)OpenHOI3.Sim.Combat.ECombatKind.Land)
			{
				sideSums[(battle, units[row, uSide])] = sideSums.GetValueOrDefault((battle, units[row, uSide])) + lost;
			}
		}
		int sBattle = sunk.ColumnOf("battle"), sOwner = sunk.ColumnOf("owner");
		int sunkInBattle = 0;
		for (int row = 0; row < sunk.Count; row++)
		{
			int battle = sunk[row, sBattle];
			if (battle == 0 || !warOf.TryGetValue(battle, out int war))
			{
				continue;
			}
			sunkInBattle++;
			var key = (war, record.Texts.Text(sunk[row, sOwner]));
			var was = losses.GetValueOrDefault(key);
			losses[key] = (was.Men, was.Air, was.Bombing, was.Ships + 1);
		}

		// Land battles: the side's count against its units' sum.
		int land = 0, matching = 0;
		for (int row = 0; row < ended.Count; row++)
		{
			if (ended[row, eKind] != (int)OpenHOI3.Sim.Combat.ECombatKind.Land)
			{
				continue;
			}
			int battle = ended[row, eBattle];
			land++;
			// The side counts men in thousandths, a hundred men a point of strength, which is kept in thousandths too.
			if (ended[row, eAttacker] == sideSums.GetValueOrDefault((battle, 1)) * 100
				&& ended[row, eDefender] == sideSums.GetValueOrDefault((battle, 2)) * 100)
			{
				matching++;
			}
		}
		// The ships gone with no battle: sunk by fire (a firer named) in an hour and province of a convoy raid, sunk by fire
		// otherwise, or gone with nobody firing - disbanded, merged, lost with a fleet taken out of the game.
		CPlaythroughTable raids = record.TableNamed("convoy_raid")!;
		var raidHours = new HashSet<long>(Enumerable.Range(0, raids.Count).Select(row => (long)raids.Hours[row]));
		int sBy = sunk.ColumnOf("by");
		int firedInRaid = 0, firedElsewhere = 0, notFired = 0;
		for (int row = 0; row < sunk.Count; row++)
		{
			if (sunk[row, sBattle] != 0)
			{
				continue;
			}
			if (sunk[row, sBy] == 0)
			{
				notFired++;
			}
			else if (raidHours.Contains(sunk.Hours[row]))
			{
				firedInRaid++;
			}
			else
			{
				firedElsewhere++;
			}
		}
		int raidsInWar = Enumerable.Range(0, raids.Count).Count(row => raids[row, raids.ColumnOf("war")] != 0);
		Console.WriteLine($"convoy raids in a war: {raidsInWar} of {raids.Count}");
		Console.WriteLine($"ships gone with no battle: {firedInRaid} sunk by fire in an hour of a convoy raid, {firedElsewhere} sunk by fire " +
			$"otherwise, {notFired} with no firer");
		int inWar = Enumerable.Range(0, ended.Count).Count(row => ended[row, eWar] != 0);
		Console.WriteLine($"battles in a war: {inWar} of {ended.Count}; land battles whose units' losses add up to the side's own count: " +
			$"{matching} of {land}; ships sunk in a battle: {sunkInBattle} of {sunk.Count}");
		Console.WriteLine();
		Console.WriteLine("| war | country | men lost in land battles | ships sunk | air strength lost | strength lost to bombing |");
		Console.WriteLine("| --- | --- | --- | --- | --- | --- |");
		// A war's name is the war's own, as its page names it: the record keeps none (playthrough.md, section 3).
		var names = Enumerable.Range(1, state.Wars.Count).ToDictionary(war => war, war => OpenHOI3.Interface.Screens.CWarText.Name(localise, state.Wars[war - 1]));
		foreach (var group in losses.Where(pair => pair.Key.War != 0).GroupBy(pair => pair.Key.War).OrderBy(g => g.Key))
		{
			foreach (var pair in group.OrderByDescending(pair => pair.Value.Men).Take(8))
			{
				string war = names.TryGetValue(group.Key, out string? name) ? $"{group.Key} {name}" : $"{group.Key}";
				Console.WriteLine($"| {war} | {pair.Key.Country} | {pair.Value.Men:N0} | {pair.Value.Ships:N0} | {pair.Value.Air / 1000.0:N1} | {pair.Value.Bombing / 1000.0:N1} |");
			}
		}
	}

	/// <summary>The questions a mod's pages ask, timed over a sample of what the record holds.</summary>
	private static void Questions(CPlaythrough record)
	{
		var random = new Random(1);
		List<int> Sample(string table, string column, int count)
		{
			CPlaythroughTable t = record.TableNamed(table)!;
			int c = t.ColumnOf(column);
			List<int> values = Enumerable.Range(0, t.Count).Select(row => t[row, c]).Where(v => v != 0).Distinct().ToList();
			return values.OrderBy(_ => random.Next()).Take(count).ToList();
		}
		var questions = new List<(string Name, (string Table, string Column)[] Lookups, List<int> Values)>
		{
			("Unit(id) - a unit's page, its route apart", new[]
			{
				("unit_created", "unit"), ("unit_removed", "unit"), ("unit_renamed", "unit"), ("unit_owner", "unit"), ("unit_parent", "unit"),
				("unit_parent", "to"), ("unit_leader", "unit"), ("brigade_created", "unit"), ("brigade_moved", "to"), ("brigade_moved", "from"),
				("battle_unit", "unit"), ("unit_month", "unit"), ("losses", "unit"), ("convoy_raid", "unit"),
			}, Sample("unit_month", "unit", 300)),
			("UnitMoves(id) - a unit's whole route", new[] { ("unit_moved", "unit") }, Sample("unit_moved", "unit", 300)),
			("Battle(n)", new[] { ("battle_started", "battle"), ("battle_ended", "battle"), ("battle_country", "battle"), ("battle_unit", "battle") },
				Sample("battle_started", "battle", 300)),
			("Leader(id)", new[]
			{
				("leader_rank", "leader"), ("leader_skill", "leader"), ("leader_trait", "leader"), ("leader_left", "leader"), ("unit_leader", "to"),
				("unit_leader", "from"), ("battle_ended", "attacker_leader"), ("battle_ended", "defender_leader"), ("battle_unit", "leader"),
				("unit_removed", "leader"),
			}, Sample("unit_leader", "to", 300)),
			("Country(tag) - the whole game", new[]
			{
				("country_month", "country"), ("minister", "country"), ("law", "country"), ("technology", "country"), ("faction", "country"),
				("overlord", "country"), ("annexed", "country"), ("annexed", "by"), ("event", "country"), ("decision", "country"),
				("war_side", "country"), ("battle_country", "country"), ("unit_created", "owner"), ("unit_removed", "owner"), ("losses", "owner"),
				("front_month", "country"), ("convoy_raid", "raider"), ("convoy_raid", "convoy"),
			}, new[] { "GER", "ENG", "FRA", "SOV", "USA", "ITA", "JAP", "CHI" }.Select(record.Texts.Find).Where(t => t != 0).ToList()),
			("Province(p)", new[]
			{
				("battle_started", "province"), ("convoy_raid", "province"), ("unit_month", "province"), ("front_province", "province"), ("event", "province"),
			}, Sample("unit_month", "province", 300)),
		};
		Console.WriteLine("| question | asked | rows found, on average | time, on average | longest |");
		Console.WriteLine("| --- | --- | --- | --- | --- |");
		foreach ((string name, (string Table, string Column)[] lookups, List<int> values) in questions)
		{
			var times = new List<double>();
			long rows = 0;
			long touched = 0;
			foreach (int value in values)
			{
				var clock = Stopwatch.StartNew();
				foreach ((string tableName, string columnName) in lookups)
				{
					CPlaythroughTable table = record.TableNamed(tableName)!;
					foreach (int row in table.Where(table.ColumnOf(columnName), value))
					{
						rows++;
						// Every figure of the row read, as the page's answer reads them.
						for (int column = 0; column < table.Columns.Length; column++)
						{
							touched += table[row, column];
						}
					}
				}
				times.Add(clock.Elapsed.TotalMilliseconds);
			}
			Console.WriteLine($"| {name} | {values.Count} | {(double)rows / Math.Max(1, values.Count):N0} | {times.Average():0.000} ms | {times.Max():0.000} ms |" +
				(touched == long.MinValue ? "" : ""));
		}
	}

	/// <summary>
	/// The units' recorded moves set beside the map (2026-12-04): by the kind of unit, how many of the hour's steps
	/// (<c>unit_moved</c>) went to a province beside the one before, and how many further - provinces crossed within the
	/// hour, which a road counted in provinces would miss.
	/// </summary>
	private static void Steps(CGameState state)
	{
		CPlaythroughTable moved = state.Playthrough.TableNamed("unit_moved")!, created = state.Playthrough.TableNamed("unit_created")!;
		var last = new Dictionary<int, int>();
		var kinds = new Dictionary<int, OpenHOI3.Sim.Units.EUnitKind>();
		for (int row = 0; row < created.Count; row++)
		{
			int unit = created[row, created.ColumnOf("unit")];
			kinds[unit] = (OpenHOI3.Sim.Units.EUnitKind)created[row, created.ColumnOf("kind")];
			last[unit] = created[row, created.ColumnOf("province")];
		}
		var steps = new Dictionary<string, (int Beside, int Further)>();
		for (int row = 0; row < moved.Count; row++)
		{
			int unit = moved[row, moved.ColumnOf("unit")], to = moved[row, moved.ColumnOf("province")];
			if (last.TryGetValue(unit, out int from) && from > 0 && from < state.Provinces.Count && to > 0 && to < state.Provinces.Count)
			{
				string kind = kinds.TryGetValue(unit, out var k) ? (k is OpenHOI3.Sim.Units.EUnitKind.Navy or OpenHOI3.Sim.Units.EUnitKind.Air ? k.ToString() : "Land") : "?";
				var was = steps.GetValueOrDefault(kind);
				steps[kind] = state.Province(from).Neighbours.Contains(to) ? (was.Beside + 1, was.Further) : (was.Beside, was.Further + 1);
			}
			last[unit] = to;
		}
		Console.WriteLine("the hour's steps by the kind of unit, to a province beside the one before or further: "
			+ string.Join("; ", steps.OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value.Beside:N0} beside, {p.Value.Further:N0} further ({100.0 * p.Value.Further / Math.Max(1, p.Value.Beside + p.Value.Further):0.00}%)")));
	}

	/// <summary>
	/// What units dealt set beside what the other side took (2026-12-04): for each engagement, by its kind, each side's
	/// strength and organisation dealt (<c>battle_unit</c>, a land battle's <c>CBattleDamage.Fine</c> times finer) against the
	/// other side's taken - so that every point dealt is a point some enemy lost, and none counted twice. A target in two
	/// battles in one hour is settled once, in one of them, its taken told there; so an engagement's two figures part where
	/// its units fought another battle that hour, and the whole game's must agree. With <c>unit=ID</c>, that unit's land
	/// engagements one by one.
	/// </summary>
	private static void Conservation(CPlaythrough record, int focus)
	{
		CPlaythroughTable units = record.TableNamed("battle_unit")!, started = record.TableNamed("battle_started")!;
		var kinds = new Dictionary<int, OpenHOI3.Sim.Combat.ECombatKind>();
		for (int row = 0; row < started.Count; row++)
		{
			kinds[started[row, started.ColumnOf("battle")]] = (OpenHOI3.Sim.Combat.ECombatKind)started[row, started.ColumnOf("kind")];
		}
		var engagements = new Dictionary<int, long[]>();
		int battle = units.ColumnOf("battle"), side = units.ColumnOf("side"), sd = units.ColumnOf("strength_dealt"), st = units.ColumnOf("strength_taken");
		int od = units.ColumnOf("organisation_dealt"), ot = units.ColumnOf("organisation_taken"), sl = units.ColumnOf("strength_lost");
		for (int row = 0; row < units.Count; row++)
		{
			int n = units[row, battle];
			long fine = kinds.GetValueOrDefault(n) == OpenHOI3.Sim.Combat.ECombatKind.Land ? OpenHOI3.Sim.Combat.CBattleDamage.Fine : 1;
			var e = engagements.TryGetValue(n, out var was) ? was : engagements[n] = new long[10];
			int s = units[row, side] == 1 ? 0 : 1;
			e[s * 5 + 0] += (long)units[row, sd] * 1000 / fine;  // dealt, in millionths
			e[s * 5 + 1] += units[row, st];
			e[s * 5 + 2] += units[row, od];
			e[s * 5 + 3] += units[row, ot];
			e[s * 5 + 4] += units[row, sl];
		}
		// Only engagements that have ended: one still fought has the rows of the units that left it alone.
		CPlaythroughTable ended = record.TableNamed("battle_ended")!;
		var over = new HashSet<int>(Enumerable.Range(0, ended.Count).Select(row => ended[row, ended.ColumnOf("battle")]));
		Console.WriteLine($"engagements still fought, left out: {engagements.Keys.Count(n => !over.Contains(n)):N0}");
		foreach (var group in engagements.Where(p => over.Contains(p.Key)).GroupBy(p => kinds.GetValueOrDefault(p.Key)).OrderBy(g => g.Key))
		{
			// Dealt by a side against what the other side took: to a thousandth (dealt is kept to a millionth, a row cut).
			int exact = 0, off = 0;
			long dealtAll = 0, takenAll = 0;
			var worst = new List<(int Battle, long Dealt, long Taken)>();
			foreach ((int n, long[] e) in group)
			{
				for (int s = 0; s < 2; s++)
				{
					long dealt = e[s * 5], taken = e[(1 - s) * 5 + 1] * 1000;
					dealtAll += dealt;
					takenAll += taken;
					if (Math.Abs(taken - dealt) < 1000 * 4)
					{
						exact++;
					}
					else
					{
						off++;
						worst.Add((n, dealt / 1000, taken / 1000));
					}
				}
			}
			// Whatever the sides - a unit may change sides within an engagement, a fleet changing hands - no engagement may have
			// more dealt in it than was taken in it: that would be a point counted twice.
			var more = group.Where(p => p.Value[0] + p.Value[5] > (p.Value[1] + p.Value[6]) * 1000 + 4000).ToList();
			Console.WriteLine($"  {group.Key}: engagements with more dealt than taken, both sides together: {more.Count:N0}"
				+ (more.Count == 0 ? "" : " - " + string.Join(", ", more.Take(5).Select(p => $"battle {p.Key} dealt {(p.Value[0] + p.Value[5]) / 1e6:N3} taken {(p.Value[1] + p.Value[6]) / 1e3:N3}"))));
			Console.WriteLine($"{group.Key}: {group.Count():N0} engagements, {exact:N0} sides' dealt equal to what the other side took (to a few thousandths), {off:N0} not;"
				+ $" in all {dealtAll / 1e6:N3} points dealt against {takenAll / 1e6:N3} taken"
				+ (worst.Count == 0 ? "" : "; most apart: " + string.Join(", ", worst.OrderByDescending(x => Math.Abs(x.Taken - x.Dealt)).Take(5)
					.Select(x => $"battle {x.Battle} dealt {x.Dealt / 1000.0:N3} taken {x.Taken / 1000.0:N3}"))));
		}
		// A battle named with a minus (unit=-N): its rows one by one.
		if (focus < 0)
		{
			foreach (int row in units.Where(battle, -focus))
			{
				Console.WriteLine($"  battle {-focus} hour {units.Hours[row]}: unit {units[row, units.ColumnOf("unit")]} side {units[row, side]} dealt {units[row, sd]} taken {units[row, st]} lost {units[row, sl]}");
			}
			return;
		}
		if (focus == 0)
		{
			return;
		}
		Console.WriteLine($"unit {focus}'s engagements: battle, kind, its side, its dealt, its taken, its lost; the other side's taken and lost; units on each side");
		foreach (int row in units.Where(units.ColumnOf("unit"), focus))
		{
			int n = units[row, battle];
			long fine = kinds.GetValueOrDefault(n) == OpenHOI3.Sim.Combat.ECombatKind.Land ? OpenHOI3.Sim.Combat.CBattleDamage.Fine : 1;
			int s = units[row, side] == 1 ? 0 : 1;
			var e = engagements[n];
			var others = units.Where(battle, n).Select(r => (Unit: units[r, units.ColumnOf("unit")], Side: units[r, side])).ToList();
			int start = Enumerable.Range(0, started.Count).FirstOrDefault(r => started[r, started.ColumnOf("battle")] == n, -1);
			int end = Enumerable.Range(0, ended.Count).FirstOrDefault(r => ended[r, ended.ColumnOf("battle")] == n, -1);
			Console.Write($"  [{(start >= 0 ? CWikiRecordDate(started.Hours[start]) : "?")} - {(end >= 0 ? CWikiRecordDate(ended.Hours[end]) : "open")}, left {CWikiRecordDate(units.Hours[row])}]");
			Console.WriteLine($"  {n} {kinds.GetValueOrDefault(n)} side {s + 1}: dealt {units[row, sd] / (double)fine / 1000:N3}, taken {units[row, st] / 1000.0:N3}, lost {units[row, sl] / 1000.0:N3};"
				+ $" its side dealt {e[s * 5] / 1e6:N3}; the other side took {e[(1 - s) * 5 + 1] / 1000.0:N3}, lost {e[(1 - s) * 5 + 4] / 1000.0:N3};"
				+ $" units {others.Count(o => o.Side == s + 1)} against {others.Count(o => o.Side != s + 1)}");
		}
	}

	/// <summary>
	/// Whether a division's battle losses fit its strength (2026-12-04): each <c>battle_unit</c> row - one stint of a
	/// division in an engagement, from joining to leaving or the end - set beside the most the division ever held at a
	/// month's turn (<c>unit_month</c>), and each month's refill - the next turn's strength less this one's, plus the month's
	/// losses of every cause (<c>losses</c>) - beside the same. A loss counted twice, or a whole unit counted at each
	/// engagement, would show as stints losing more than the unit held, or months refilled faster than reinforcement can
	/// (a sixtieth of a brigade a day, twice that mobilised: <c>upkeep.md</c>, section 4).
	/// </summary>
	private static void LossesAgainstStrength(CPlaythrough record)
	{
		CPlaythroughTable created = record.TableNamed("unit_created")!, months = record.TableNamed("unit_month")!;
		CPlaythroughTable losses = record.TableNamed("losses")!, units = record.TableNamed("battle_unit")!;
		var divisions = new HashSet<int>();
		for (int row = 0; row < created.Count; row++)
		{
			if (created[row, created.ColumnOf("kind")] == (int)OpenHOI3.Sim.Units.EUnitKind.Division)
			{
				divisions.Add(created[row, created.ColumnOf("unit")]);
			}
		}
		var most = new Dictionary<int, long>();
		var turns = new Dictionary<int, List<(long Hour, long Strength)>>();
		for (int row = 0; row < months.Count; row++)
		{
			int unit = months[row, months.ColumnOf("unit")];
			long strength = months[row, months.ColumnOf("strength")];
			most[unit] = Math.Max(most.GetValueOrDefault(unit), strength);
			if (!turns.TryGetValue(unit, out var list))
			{
				turns[unit] = list = new List<(long, long)>();
			}
			list.Add((months.Hours[row], strength));
		}
		int stints = 0, over = 0;
		var shares = new List<double>();
		for (int row = 0; row < units.Count; row++)
		{
			int unit = units[row, units.ColumnOf("unit")];
			if (!divisions.Contains(unit) || most.GetValueOrDefault(unit) <= 0)
			{
				continue;
			}
			double share = units[row, units.ColumnOf("strength_lost")] / (double)most[unit];
			stints++;
			shares.Add(share);
			if (share > 1)
			{
				over++;
			}
		}
		Console.WriteLine($"divisions' stints in battle: {stints:N0}; losing more than the division ever held at a month's turn {over:N0};"
			+ $" over a tenth of it {shares.Count(s => s > 0.1):N0}, a quarter {shares.Count(s => s > 0.25):N0}, a half {shares.Count(s => s > 0.5):N0}");
		var lost = new Dictionary<(int, long), long>();
		for (int row = 0; row < losses.Count; row++)
		{
			var key = (losses[row, losses.ColumnOf("unit")], (long)losses.Hours[row]);
			lost[key] = lost.GetValueOrDefault(key) + losses[row, losses.ColumnOf("strength")];
		}
		int pairs = 0, fast = 0;
		foreach ((int unit, var list) in turns)
		{
			if (!divisions.Contains(unit))
			{
				continue;
			}
			for (int i = 0; i + 1 < list.Count; i++)
			{
				if (list[i + 1].Hour - list[i].Hour > 31 * CGameState.HoursPerDay)
				{
					continue;
				}
				long refill = list[i + 1].Strength - list[i].Strength + lost.GetValueOrDefault((unit, list[i + 1].Hour));
				pairs++;
				if (refill * 10 > most[unit] * 12)
				{
					fast++;
				}
			}
		}
		Console.WriteLine($"divisions' months: {pairs:N0}; refilled by more than 1.2 times the most the division held {fast:N0}");
	}

	/// <summary>An hour of the game as its date and hour: "1936.5.3 14h".</summary>
	private static string CWikiRecordDate(long hour) => $"{CDate.FromDayNumber((int)(hour / CGameState.HoursPerDay))} {hour % CGameState.HoursPerDay}h";

	/// <summary>The save's <c>openhoi_playthrough</c> block, from its key to its closing brace, or null.</summary>
	private static string? Block(string text)
	{
		int start = text.IndexOf("\n" + CSavePlaythrough.Key + "=", StringComparison.Ordinal);
		if (start < 0)
		{
			return null;
		}
		start++;
		int open = text.IndexOf('{', start);
		int depth = 0;
		for (int i = open; i < text.Length; i++)
		{
			if (text[i] == '{')
			{
				depth++;
			}
			else if (text[i] == '}' && --depth == 0)
			{
				return text[start..(i + 1)];
			}
		}
		return null;
	}

	private static string Excerpt(string text, int at) => text.Substring(Math.Max(0, at - 30), Math.Min(60, text.Length - Math.Max(0, at - 30))).Replace("\n", "\\n");

	/// <summary>
	/// What the record keeps of units beyond land battles (<c>playthrough.md</c>, section 3; 2026-12-03): the orders kept,
	/// by the kind of unit; the units dealing damage, by the kind of battle, and what they dealt; the bombs' rows by what
	/// they took; and the passengers boarding, getting off and landing on an enemy's ground.
	/// </summary>
	private static void UnitRecord(CPlaythrough record)
	{
		CPlaythroughTable created = record.TableNamed("unit_created")!, missions = record.TableNamed("unit_mission")!;
		CPlaythroughTable units = record.TableNamed("battle_unit")!, started = record.TableNamed("battle_started")!;
		CPlaythroughTable bombing = record.TableNamed("bombing")!, carried = record.TableNamed("unit_carried")!;
		var kinds = new Dictionary<int, int>();
		for (int row = 0; row < created.Count; row++)
		{
			kinds[created[row, created.ColumnOf("unit")]] = created[row, created.ColumnOf("kind")];
		}
		string Kind(int unit) => kinds.TryGetValue(unit, out int kind) ? ((OpenHOI3.Sim.Units.EUnitKind)kind).ToString() : "not made in the record";
		var byKind = Enumerable.Range(0, missions.Count).GroupBy(row => Kind(missions[row, missions.ColumnOf("unit")]))
			.Select(g => $"{g.Key} {g.Count():N0} ({g.Select(row => missions[row, missions.ColumnOf("unit")]).Distinct().Count():N0} units)");
		Console.WriteLine($"orders kept (unit_mission): {missions.Count:N0} - {string.Join(", ", byKind)}");
		// How many are a change of province alone, the order's kind the same as the unit's row before, and how many an end.
		var last = new Dictionary<int, int>();
		int sameKind = 0, ended = 0;
		for (int row = 0; row < missions.Count; row++)
		{
			int unit = missions[row, missions.ColumnOf("unit")], order = missions[row, missions.ColumnOf("order")];
			sameKind += last.TryGetValue(unit, out int before) && before == order ? 1 : 0;
			ended += order == 0 ? 1 : 0;
			last[unit] = order;
		}
		Console.WriteLine($"  of them {sameKind:N0} a change of province alone, {ended:N0} an order ended (none)");
		var battleKinds = new Dictionary<int, int>();
		for (int row = 0; row < started.Count; row++)
		{
			battleKinds[started[row, started.ColumnOf("battle")]] = started[row, started.ColumnOf("kind")];
		}
		var dealing = Enumerable.Range(0, units.Count).Where(row => units[row, units.ColumnOf("strength_dealt")] > 0)
			.GroupBy(row => battleKinds.TryGetValue(units[row, units.ColumnOf("battle")], out int kind) ? ((OpenHOI3.Sim.Combat.ECombatKind)kind).ToString() : "?")
			.Select(g => $"{g.Key} {g.Count():N0} rows, {g.Sum(row => (long)units[row, units.ColumnOf("strength_dealt")]):N0} dealt");
		Console.WriteLine($"battle_unit rows with strength dealt, by the battle's kind: {string.Join("; ", dealing)}");
		// The units that dealt most beyond land, each kind of battle - pages worth looking at.
		var most = Enumerable.Range(0, units.Count)
			.Where(row => battleKinds.TryGetValue(units[row, units.ColumnOf("battle")], out int kind) && kind != (int)OpenHOI3.Sim.Combat.ECombatKind.Land)
			.GroupBy(row => ((OpenHOI3.Sim.Combat.ECombatKind)battleKinds[units[row, units.ColumnOf("battle")]], units[row, units.ColumnOf("unit")]))
			.Select(g => (g.Key.Item1, Unit: g.Key.Item2, Dealt: g.Sum(row => (long)units[row, units.ColumnOf("strength_dealt")])))
			.GroupBy(t => t.Item1).Select(g => $"{g.Key}: " + string.Join(", ", g.OrderByDescending(t => t.Dealt).Take(3).Select(t => $"unit {t.Unit} {t.Dealt:N0}")));
		Console.WriteLine($"  dealing most: {string.Join("; ", most)}");
		var bombs = Enumerable.Range(0, bombing.Count).GroupBy(row => ((EBombingDamage)bombing[row, bombing.ColumnOf("kind")]).ToString()
			+ " " + record.Texts.Text(bombing[row, bombing.ColumnOf("target")]))
			.OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count():N0} rows, {g.Sum(row => (long)bombing[row, bombing.ColumnOf("damage")]) / 1000.0:N1}");
		Console.WriteLine($"bombing rows by what they took: {string.Join("; ", bombs)}");
		var bombers = Enumerable.Range(0, bombing.Count).GroupBy(row => bombing[row, bombing.ColumnOf("unit")]).OrderByDescending(g => g.Count()).Take(3)
			.Select(g => $"unit {g.Key} {g.Count():N0} rows");
		Console.WriteLine($"  bombing most: {string.Join(", ", bombers)}");
		var carriers = Enumerable.Range(0, carried.Count).Where(row => carried[row, carried.ColumnOf("landing")] == 1)
			.GroupBy(row => carried[row, carried.ColumnOf("carrier")]).OrderByDescending(g => g.Count()).Take(3)
			.Select(g => $"unit {g.Key} landed {g.Count():N0} (first unit {carried[g.First(), carried.ColumnOf("unit")]})");
		Console.WriteLine($"  landing most: {string.Join(", ", carriers)}");
		// The ships hit (ship_hit): rows, and the units that hit the most different ships.
		CPlaythroughTable hit = record.TableNamed("ship_hit")!;
		var hitting = Enumerable.Range(0, hit.Count).GroupBy(row => hit[row, hit.ColumnOf("unit")])
			.Select(g => (Unit: g.Key, Ships: g.Select(row => hit[row, hit.ColumnOf("ship")]).Distinct().Count(), Rows: g.Count()))
			.OrderByDescending(x => x.Ships).Take(3).Select(x => $"unit {x.Unit} {x.Ships} ships in {x.Rows} rows");
		Console.WriteLine($"ships hit (ship_hit): {hit.Count:N0} rows, {Enumerable.Range(0, hit.Count).Select(row => hit[row, hit.ColumnOf("ship")]).Distinct().Count():N0} different ships; hitting most: {string.Join(", ", hitting)}");
		int boarded = Enumerable.Range(0, carried.Count).Count(row => carried[row, carried.ColumnOf("boarded")] == 1);
		int landings = Enumerable.Range(0, carried.Count).Count(row => carried[row, carried.ColumnOf("landing")] == 1);
		Console.WriteLine($"passengers (unit_carried): {boarded:N0} boardings, {carried.Count - boarded:N0} gettings off, {landings:N0} of them landings on an enemy's ground");
		// The pacts (pact) by kind: standing as the record began, made, ended; and what wars' ends gave.
		CPlaythroughTable pact = record.TableNamed("pact")!;
		var pactKinds = Enumerable.Range(0, pact.Count).GroupBy(row => (EPact)pact[row, pact.ColumnOf("pact")]).OrderBy(g => g.Key)
			.Select(g => $"{g.Key} {g.Count(row => pact[row, pact.ColumnOf("made")] == CPlaythroughPacts.Standing):N0}/"
				+ $"{g.Count(row => pact[row, pact.ColumnOf("made")] == 1):N0}/{g.Count(row => pact[row, pact.ColumnOf("made")] == 0):N0}");
		Console.WriteLine($"pacts (pact), standing/made/ended: {string.Join("; ", pactKinds)}");
		CPlaythroughTable goals = record.TableNamed("war_goal")!, peace = record.TableNamed("peace")!, exile = record.TableNamed("exile")!;
		var types = Enumerable.Range(0, goals.Count).GroupBy(row => record.Texts.Text(goals[row, goals.ColumnOf("type")]))
			.OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}");
		Console.WriteLine($"war goals enforced (war_goal): {goals.Count:N0} - {string.Join(", ", types)}; annexed "
			+ $"{Enumerable.Range(0, goals.Count).Count(row => goals[row, goals.ColumnOf("annexed")] == 1)}, exiled "
			+ $"{Enumerable.Range(0, goals.Count).Count(row => goals[row, goals.ColumnOf("exiled")] == 1)}, puppets "
			+ $"{Enumerable.Range(0, goals.Count).Count(row => goals[row, goals.ColumnOf("puppet")] == 1)}, unasked "
			+ $"{Enumerable.Range(0, goals.Count).Count(row => goals[row, goals.ColumnOf("unasked")] == 1)}, provinces "
			+ $"{Enumerable.Range(0, goals.Count).Sum(row => goals[row, goals.ColumnOf("provinces")])}; peaces (peace) {peace.Count:N0}, "
			+ $"provinces {Enumerable.Range(0, peace.Count).Sum(row => peace[row, peace.ColumnOf("provinces")])}; exiles (exile) "
			+ $"{Enumerable.Range(0, exile.Count).Count(row => exile[row, exile.ColumnOf("entered")] == 1)} in, "
			+ $"{Enumerable.Range(0, exile.Count).Count(row => exile[row, exile.ColumnOf("entered")] == 0)} home");
		// Each goal enforced, a line, the first 40: when, its war, who on whom, its type and what it did.
		string T(CPlaythroughTable t, int row, string column) => record.Texts.Text(t[row, t.ColumnOf(column)]);
		int F(CPlaythroughTable t, int row, string column) => t[row, t.ColumnOf(column)];
		for (int row = 0; row < goals.Count && row < 40; row++)
		{
			var did = new[] { "annexed", "exiled", "puppet" }.Where(c => F(goals, row, c) == 1).ToList();
			Console.WriteLine($"  {OpenHOI3.Interface.Wiki.CWikiRecord.DateOf(goals.Hours[row])} war {F(goals, row, "war")}: {T(goals, row, "actor")} on "
				+ $"{T(goals, row, "country")}, {T(goals, row, "type")}{(F(goals, row, "unasked") == 1 ? " (made up)" : "")}, "
				+ $"{(did.Count > 0 ? string.Join(" ", did) : "-")}, {F(goals, row, "provinces")} provinces{(F(goals, row, "peace") == 1 ? ", peace" : "")}");
		}
		for (int row = 0; row < peace.Count && row < 40; row++)
		{
			Console.WriteLine($"  {OpenHOI3.Interface.Wiki.CWikiRecord.DateOf(peace.Hours[row])} war {F(peace, row, "war")}: peace offered by "
				+ $"{T(peace, row, "actor")}, accepted by {T(peace, row, "recipient")}, {F(peace, row, "provinces")} provinces");
		}
		for (int row = 0; row < exile.Count && row < 40; row++)
		{
			Console.WriteLine($"  {OpenHOI3.Interface.Wiki.CWikiRecord.DateOf(exile.Hours[row])} {T(exile, row, "country")} {(F(exile, row, "entered") == 1 ? "into exile" : "home")}");
		}
	}
}
