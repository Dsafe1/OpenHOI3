using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Units;

/// <summary>
/// Sets a new game as this project makes it - the two days run that the original runs
/// before a game's first hour - beside a savegame the original wrote on the start date
/// with nothing touched:
///
///   OpenHOI3.SaveCheck firstdays &lt;install folder&gt; &lt;start-date savegame&gt; [examples]
///
/// Nothing is given to the game from the save: not its laws, not its shares. So this is
/// what a player starts from here against what he starts from there, and where the two
/// differ for a country nobody plays it is mostly the original's AI, which has already
/// changed laws and moved shares by the first screen. The country the save's player has
/// is told apart, the AI having less of a hand in it. The like-for-like, with the save's
/// laws given, is <c>supplypass ... countries</c>, which ends in <see cref="Compare"/> too.
/// See <c>docs/mechanics/tick.md</c>, section 6.
/// </summary>
internal static class CFirstDaysCheck
{
	private static readonly HashSet<string> UnitKeywords = new(StringComparer.OrdinalIgnoreCase)
	{
		"theatre", "armygroup", "army", "corps", "division", "navy", "air",
	};

	private static readonly HashSet<string> SubUnitKeywords = new(StringComparer.OrdinalIgnoreCase)
	{
		"regiment", "ship", "wing",
	};

	private static void Look(CGameState state, string where, string[] tags)
	{
		// A pass of the filling: with OPENHOI3_PASS_PROVINCES naming provinces ("4896,5281"), their supplies and fuel at
		// its head, as the fact base's probe hoifillpasses.lua writes them of the running game.
		if (where.StartsWith("pass ", StringComparison.Ordinal))
		{
			if (Environment.GetEnvironmentVariable("OPENHOI3_PASS_PROVINCES") is { Length: > 0 } list)
			{
				Console.WriteLine(where + " : " + string.Join(" | ", list.Split(',').Select(int.Parse).Select(id =>
					$"{id} {state.Province(id).Pool[OpenHOI3.Sim.Economy.EGoods.Supplies].Raw} {state.Province(id).Pool[OpenHOI3.Sim.Economy.EGoods.Fuel].Raw}")));
			}
			return;
		}
		foreach (string tag in tags)
		{
			if (!CCountryTag.TryParse(tag, out CCountryTag asked) || state.Country(asked) is not { } country)
			{
				continue;
			}
			long supplies = 0, fuel = 0;
			int holding = 0;
			foreach (var province in state.Provinces)
			{
				if (province.Controller != country.Tag || province.Id == country.ActingCapital)
				{
					continue;
				}
				long s = province.Pool[OpenHOI3.Sim.Economy.EGoods.Supplies].Raw, f = province.Pool[OpenHOI3.Sim.Economy.EGoods.Fuel].Raw;
				if (s != 0 || f != 0)
				{
					supplies += s;
					fuel += f;
					holding++;
				}
			}
			// With OPENHOI3_POINTS_DUMP naming a folder, every such province to a file there: "id supplies fuel".
			if (Environment.GetEnvironmentVariable("OPENHOI3_POINTS_DUMP") is { Length: > 0 } folder)
			{
				var lines = new List<string>();
				foreach (var province in state.Provinces)
				{
					long s = province.Pool[OpenHOI3.Sim.Economy.EGoods.Supplies].Raw, f = province.Pool[OpenHOI3.Sim.Economy.EGoods.Fuel].Raw;
					if (province.Controller == country.Tag && (s != 0 || f != 0))
					{
						lines.Add($"{province.Id} {s} {f}");
					}
				}
				System.IO.File.WriteAllLines(System.IO.Path.Combine(folder, $"{tag}_{where.Replace(' ', '_')}.txt"), lines);
			}
			var pool = state.Province(country.ActingCapital).Pool;
			Console.WriteLine($"{where} : {tag} pool {pool[OpenHOI3.Sim.Economy.EGoods.Supplies].Raw} {pool[OpenHOI3.Sim.Economy.EGoods.Fuel].Raw} "
				+ $"{pool[OpenHOI3.Sim.Economy.EGoods.Money].Raw} ; provinces {holding} supplies {supplies} fuel {fuel}");
		}
	}

	public static int Run(string[] args)
	{
		if (args.Length < 3)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck firstdays <install folder> <start-date savegame> [examples]");
			return 2;
		}
		int examples = args.Length > 3 && int.TryParse(args[3], out int wanted) ? wanted : 3;
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		// As a player gets it: the install's Lua looks at every other country's laws (politics.md, section 12).
		ClausewitzNode save = OpenHOI3.Content.Saves.CSaveArchive.Parse(args[2]);
		using var scripts = new OpenHOI3.Lua.CAiScripts(directories, warnings.Add);
		var clock = System.Diagnostics.Stopwatch.StartNew();
		// "points=TAG,TAG": those countries' goods at the four points of the two days, as the fact base's probe
		// hoientrydays.lua writes them of the running game - the capital's pool, and the supplies and fuel lying in every
		// other province the country holds.
		string[] points = args.Skip(3).FirstOrDefault(a => a.StartsWith("points=", StringComparison.Ordinal))?["points=".Length..]
			.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();
		CGameState state = CGameStateLoader.LoadStart(directories, map, localisation, countries, warnings.Add, aiScripts: scripts,
			played: new[] { new CCountryTag(save.GetString("player")) },
			beforeFirstDays: points.Length == 0 ? null : made => made.FirstDaysLook = where => Look(made, where, points),
			date: CStartSave.Date(args[2]), gameMode: CToolGameMode.OfSave(save));
		Console.WriteLine($"a new game, its two days run: made in {clock.ElapsedMilliseconds} ms; the save's game mode, "
			+ (state.GamePlay.IsArcade ? "Arcade" : "Normal"));

		Console.WriteLine($"savegame: date {save.GetString("date")}, player {save.GetString("player")}");
		Console.WriteLine($"ours:     date {state.Date}.{state.Hour}");
		Console.WriteLine();
		Compare(state, save, examples);
		Console.WriteLine();
		// One country's day of goods beside the save's, for looking into: "country=<tag>" after the save.
		foreach (string argument in args.Skip(3))
		{
			if (argument.StartsWith("country=", StringComparison.Ordinal)
				&& CCountryTag.TryParse(argument["country=".Length..], out CCountryTag asked) && state.Country(asked) is { } country)
			{
				Ledger(state, save, country, localisation.Localise);
			}
		}
		CStrategicResourceLook.Print(state);
		Console.WriteLine();

		// What a day costs as the game is played, the comparison being done.
		clock.Restart();
		CTick.RunDailyPass(state);
		Console.WriteLine($"a day's pass then takes {clock.ElapsedMilliseconds} ms");
		Console.WriteLine($"{warnings.Count} warnings while loading");
		return 0;
	}

	/// <summary>
	/// Sets a game that has run its two days beside the save, country by country: the
	/// stockpile, manpower, officers and influence, what it knows, its build queue, and
	/// every brigade's strength and organisation.
	/// </summary>
	/// <param name="heldByLaw">
	/// Take a country's brigades to have been held to the running game's ceiling on their
	/// organisation wherever the save shows one below what the two days left it. That is
	/// what a change of law does, and the original's AI changes laws once the days are run
	/// (<c>docs/mechanics/organisation.md</c>, section 7).
	/// </param>
	public static void Compare(CGameState state, ClausewitzNode save, int examples, bool heldByLaw = false)
	{
		string player = save.GetString("player");
		var agreed = new SortedDictionary<string, (int Agree, int All)>(StringComparer.Ordinal);
		var faults = new Dictionary<string, List<string>>();
		void Compare(string what, bool isPlayers, bool agrees, Func<string> detail)
		{
			string key = what + (isPlayers ? ", the player's country" : ", the others");
			(int agree, int all) = agreed.GetValueOrDefault(key);
			agreed[key] = (agree + (agrees ? 1 : 0), all + 1);
			if (!agrees)
			{
				if (!faults.TryGetValue(key, out List<string>? list))
				{
					faults[key] = list = new List<string>();
				}
				list.Add(detail());
			}
		}

		foreach (ClausewitzNode node in save.Children)
		{
			if (node.Key is null || !node.IsBlock || !CCountryTag.TryParse(node.Key, out CCountryTag tag)
				|| state.Country(tag) is not { } country || !(CResources.HoldsCapital(state, country) || country.InExile))
			{
				continue;
			}
			bool isPlayers = tag.Value == player;
			string who = tag.Value;

			// The stockpile, where it is the country's own and nobody shares its seat: the pool of the province its
			// government sits in, the save's acting capital, or an exile's own pool (stockpile.md, section 1).
			bool shared = !country.InExile && state.Countries.Any(other => other != country && !other.InExile
				&& other.ActingCapital == country.ActingCapital && CResources.HoldsCapital(state, other));
			ClausewitzNode? pool = node.GetBool("government_in_exile")
				? node.Get("pool")
				: save.Get(node.GetString("acting_capital") is { Length: > 0 } seat ? seat
					: country.ActingCapital.ToString(CultureInfo.InvariantCulture))?.Get("pool");
			if (!shared && pool is not null && state.Stockpile(country) is { } stockpile)
			{
				foreach (EGoods goods in Enum.GetValues<EGoods>())
				{
					string key = CGoodsPool.KeyOf(goods);
					CFixedPoint saved = Number(pool.GetString(key));
					Compare("the stockpile: " + key, isPlayers, saved == stockpile[goods],
						() => $"{who}: save {saved}, ours {stockpile[goods]}  (off by {saved - stockpile[goods]})");
				}
			}

			// In the Arcade game mode, what the entry's last rebuild leaves as the country's usage - what its units use of
			// supplies and fuel and nothing else - and its free transports, which that mode's filling never gives
			// (supply.md, section 19).
			if (state.GamePlay.IsArcade)
			{
				ClausewitzNode? usage = node.Get("usage");
				foreach (EGoods goods in Enum.GetValues<EGoods>())
				{
					string key = CGoodsPool.KeyOf(goods);
					CFixedPoint saved = Number(usage?.GetString(key) ?? "");
					Compare("arcade: the usage of " + (goods is EGoods.Supplies or EGoods.Fuel ? key : "every other good"), isPlayers,
						saved == country.Usage[goods], () => $"{who}: {key} save {saved}, ours {country.Usage[goods]}");
				}
				int transports = node.GetInt("convoys");
				Compare("arcade: free transports", isPlayers, transports == country.Transports,
					() => $"{who}: save {transports}, ours {country.Transports}");
			}

			// The occupation policy towards each country, where either side has one: the save writes none for no_occupation
			// (occupation.md, section 6).
			foreach (ClausewitzNode pair in node.Children)
			{
				if (!pair.IsBlock || pair.GetString("value").Length == 0 || pair.Key is null
					|| !CCountryTag.TryParse(pair.Key, out CCountryTag otherTag) || state.Country(otherTag) is not { } other)
				{
					continue;
				}
				string saved = pair.GetString("occupation_policy");
				OpenHOI3.Sim.Occupation.COccupationPolicy ours = OpenHOI3.Sim.Occupation.COccupationPolicies.Of(state, country, other);
				if (saved.Length > 0 || ours.IsReal)
				{
					Compare("occupation policies", isPlayers, saved == (ours.IsReal ? ours.Name : ""),
						() => $"{who}->{other.Tag}: save '{saved}', ours '{ours.Name}'");
				}
			}

			Compare("manpower", isPlayers, Number(node.GetString("manpower")) == country.Manpower,
				() => $"{who}: save {node.GetString("manpower")}, ours {country.Manpower}");
			Compare("officers", isPlayers, Number(node.GetString("officers")) == country.Officers,
				() => $"{who}: save {node.GetString("officers")}, ours {country.Officers}");
			Compare("diplomatic influence", isPlayers, Number(node.GetString("diplo_influence")) == country.DiplomaticInfluence,
				() => $"{who}: save {node.GetString("diplo_influence")}, ours {country.DiplomaticInfluence}");

			foreach (CTechnologyCategory category in state.TechnologyCategories)
			{
				CFixedPoint saved = Number(node.GetString(category.Name));
				CFixedPoint ours = country.Ability(category.Name);
				if (saved != CFixedPoint.Zero || ours != CFixedPoint.Zero)
				{
					Compare("abilities", isPlayers, saved == ours, () => $"{who} {category.Name}: save {saved}, ours {ours}");
				}
			}
			// A technology declared twice is saved twice under its name, and its name finds the later (research.md, section 1).
			foreach (ClausewitzNode entry in (node.Get("technology")?.Children ?? new List<ClausewitzNode>())
				.GroupBy(entry => entry.Key ?? "").Select(group => group.Last()))
			{
				if (entry.Key is null || !entry.IsBlock || entry.Children.Count == 0 || !state.Technologies.ContainsKey(entry.Key))
				{
					continue;
				}
				int saved = (int)Number(entry.Children[0].Value).ToInt();
				int ours = country.TechnologyLevels.GetValueOrDefault(entry.Key);
				Compare("technology levels", isPlayers, saved == ours, () => $"{who} {entry.Key}: save {saved}, ours {ours}");
			}

			// The build queue: how far each line has got.
			Dictionary<int, ClausewitzNode> lines = CBuildQueueCheck.Collect(node);
			foreach (var construction in country.Constructions)
			{
				if (!lines.TryGetValue(construction.Id, out ClausewitzNode? line))
				{
					continue;
				}
				CFixedPoint saved = Number(line.GetString("progress"));
				Compare("the build queue: how far each line has got", isPlayers, saved == construction.Progress,
					() => $"{who} {construction.Id}: save {saved}, ours {construction.Progress}");
				// And its price, which the production need counts: a day's cost and the days it takes.
				CFixedPoint cost = Number(line.GetString("cost")), days = Number(line.GetString("duration"));
				Compare("the build queue: each line's price", isPlayers, cost == construction.Cost && days == construction.Duration,
					() => $"{who} {construction.Id}: save {cost} a day for {days}, ours {construction.Cost} for {construction.Duration}");
			}

			// Every brigade, ship and wing: what it has left of its strength and its organisation.
			var savedSubUnits = new Dictionary<int, ClausewitzNode>();
			Collect(node, savedSubUnits);
			bool held = heldByLaw && country.AllUnits().Any(unit => unit.SubUnits.Any(subUnit =>
				savedSubUnits.TryGetValue(subUnit.Id, out ClausewitzNode? found)
				&& Number(found.GetString("organisation")) < subUnit.Organisation));
			// Held with the ratio the save's own figures give: its officers over what its
			// brigades call for, those of the headquarters the original's AI added among them.
			CFixedPoint ratio = country.OfficerRatio;
			if (held)
			{
				country.OfficerRatio = COfficers.Ratio(state, Number(node.GetString("officers")), COrganisationCheck.Needed(node, state));
			}
			foreach (CUnit unit in country.AllUnits())
			{
				// A commander adds to what his army's brigades may have, by his reach.
				bool commanded = COrganisation.ArmyAbove(unit) is { } army && HasLeader(node, army.Id);
				foreach (CSubUnit subUnit in unit.SubUnits)
				{
					if (!savedSubUnits.TryGetValue(subUnit.Id, out ClausewitzNode? found))
					{
						continue;
					}
					CFixedPoint strength = Number(found.GetString("strength"));
					CFixedPoint organisation = Number(found.GetString("organisation"));
					CFixedPoint ours = held
						? CFixedPoint.Min(subUnit.Organisation, COrganisation.Ceiling(state, country, subUnit))
						: subUnit.Organisation;
					Compare("brigades: strength", isPlayers, strength == subUnit.Strength,
						() => $"{who} {subUnit.Id} '{subUnit.Name}' {subUnit.Type.Key}: save {strength}, ours {subUnit.Strength}");
					Compare("brigades: organisation" + (held && commanded ? ", under an army with a commander" : ""),
						isPlayers, organisation == ours,
						() => $"{who} {subUnit.Id} '{subUnit.Name}' {subUnit.Type.Key}: save {organisation}, ours {ours}" +
							(held ? $"  (as the two days left it {subUnit.Organisation})" : ""));
				}
			}
			country.OfficerRatio = ratio;
		}

		// Every province's nationalism, where either has any: the save writes none at nought (occupation.md, section 6).
		foreach (OpenHOI3.Sim.Provinces.CProvince province in state.Provinces)
		{
			if (province.Id == 0)
			{
				continue;
			}
			CFixedPoint saved = Number(save.Get(province.Id.ToString(CultureInfo.InvariantCulture))?.GetString("nationalism"));
			if (saved != CFixedPoint.Zero || province.Nationalism != CFixedPoint.Zero)
			{
				Compare("provinces: nationalism", false, saved == province.Nationalism,
					() => $"{province.Id} {province.Name}: save {saved}, ours {province.Nationalism}");
			}
		}

		foreach ((string what, (int agree, int all)) in agreed)
		{
			Console.WriteLine($"{(agree == all ? "agree   " : "DISAGREE")}  {what}: {agree} of {all}");
			if (faults.TryGetValue(what, out List<string>? list))
			{
				foreach (string line in list.Take(examples))
				{
					Console.WriteLine("            " + line);
				}
			}
		}
	}

	/// <summary>Whether the save gives a leader to the unit of this number, somewhere in a country's block.</summary>
	private static bool HasLeader(ClausewitzNode node, int id)
	{
		foreach (ClausewitzNode child in node.Children)
		{
			if (child.Key is null || !child.IsBlock || !UnitKeywords.Contains(child.Key))
			{
				continue;
			}
			if (child.Get("id") is { IsBlock: true } own && own.GetInt("id") == id)
			{
				return child.Get("leader") is not null;
			}
			if (HasLeader(child, id))
			{
				return true;
			}
		}
		return false;
	}

	private static void Collect(ClausewitzNode node, Dictionary<int, ClausewitzNode> subUnits)
	{
		foreach (ClausewitzNode child in node.Children)
		{
			if (child.Key is null || !child.IsBlock)
			{
				continue;
			}
			bool isUnit = UnitKeywords.Contains(child.Key);
			if (!isUnit && !SubUnitKeywords.Contains(child.Key))
			{
				continue;
			}
			if (!isUnit && child.Get("id") is { IsBlock: true } id)
			{
				subUnits.TryAdd(id.GetInt("id"), child);
			}
			Collect(child, subUnits);                         // a carrier's air group is written inside the ship
		}
	}

	/// <summary>
	/// The second day's counts of a country's goods, ours beside the save's, each good the save or ours has a figure of:
	/// what was made at home, what was used - by industry, and the supplies and fuel the network and the units took out of
	/// the capital - what was made away from the capital and what came back, what was paid and was paid for friends'
	/// units, the day's expense, and the stockpile itself.
	/// </summary>
	private static void Ledger(CGameState state, ClausewitzNode save, CCountry country, Func<string, string> localise)
	{
		ClausewitzNode? node = save.Get(country.Tag.Value);
		Console.WriteLine($"{country.Tag}: ours / the save's");
		Console.WriteLine($"   {"the seat",-30} acting capital {country.ActingCapital} / {node?.GetString("acting_capital")}"
			+ $"   capital {country.Capital} / {node?.GetString("capital")}   in exile {country.InExile} / {node?.GetBool("government_in_exile")}"
			+ $"   its holder {state.Province(country.ActingCapital).Controller}");
		foreach ((string name, CGoodsPool? ours, string key) in new (string, CGoodsPool?, string)[]
		{
			("made", country.HomeProduced, "home"), ("used", country.Usage, "usage"), ("turned into another", country.ConversionUsed, "-"),
			("made by turning", country.ConversionMade, "-"),
			("made away from the capital", country.SentTo, "to"), ("come back", country.SentBack, "back"),
			("convoyed out", country.ConvoyedOut, "convoyed_out"),
			("paid for its units", country.TradedAway, "traded_away"), ("paid it for friends'", country.TradedFor, "traded_for"),
			("the stockpile", state.Stockpile(country), "pool"),
		})
		{
			ClausewitzNode? saved = key == "pool" && !country.InExile
				? save.Get(node?.GetString("acting_capital") ?? country.ActingCapital.ToString(CultureInfo.InvariantCulture))?.Get("pool")
				: node?.Get(key);
			var parts = new List<string>();
			foreach (EGoods goods in Enum.GetValues<EGoods>())
			{
				CFixedPoint mine = ours?[goods] ?? CFixedPoint.Zero;
				CFixedPoint theirs = Number(saved?.GetString(CGoodsPool.KeyOf(goods)));
				if (mine != CFixedPoint.Zero || theirs != CFixedPoint.Zero)
				{
					parts.Add($"{CGoodsPool.KeyOf(goods)} {mine} / {theirs}");
				}
			}
			Console.WriteLine($"   {name,-30} {string.Join("   ", parts)}");
		}
		// The day's expense, the Lua's GetDailyExpense, beside the four of its pools the save keeps - what converting used,
		// debt repaid and tribute sent it does not keep.
		// The balance of supplies likewise, the Lua's GetDailyBalance, beside the save's home, back and traded_for less
		// those four - what exiles handed over and tribute received it does not keep either.
		var expense = new List<string>();
		var balance = new List<string>();
		foreach (EGoods goods in new[] { EGoods.Supplies, EGoods.Fuel })
		{
			string key = CGoodsPool.KeyOf(goods);
			CFixedPoint theirs = CFixedPoint.Zero;
			foreach (string pool in new[] { "usage", "to", "convoyed_out", "traded_away" })
			{
				theirs += Number(node?.Get(pool)?.GetString(key));
			}
			CFixedPoint theirsIn = CFixedPoint.Zero;
			foreach (string pool in new[] { "home", "back", "traded_for" })
			{
				theirsIn += Number(node?.Get(pool)?.GetString(key));
			}
			expense.Add($"{key} {new CFixedPoint(CDailyLedger.Expense(country, goods))} / {theirs}");
			// Fuel's balance has the refining in it, which the save does not keep.
			if (goods == EGoods.Supplies)
			{
				balance.Add($"{key} {new CFixedPoint(CDailyLedger.Net(country, goods))} / {theirsIn - theirs}");
			}
		}
		Console.WriteLine($"   {"the day's expense",-30} {string.Join("   ", expense)}");
		Console.WriteLine($"   {"the day's balance",-30} {string.Join("   ", balance)}");
		// What the provinces beside the capital took out of it, the rest of the usage being what units in it were given.
		if (country.ActingCapital != 0)
		{
			OpenHOI3.Sim.Provinces.CProvince capital = state.Province(country.ActingCapital);
			ClausewitzNode? passed = save.Get(country.ActingCapital.ToString(CultureInfo.InvariantCulture))?.Get("throughput");
			Console.WriteLine($"   {"passed by the capital",-30} supplies {capital.SupplyThroughput[EGoods.Supplies]} / "
				+ $"{Number(passed?.GetString("supplies"))}   fuel {capital.SupplyThroughput[EGoods.Fuel]} / {Number(passed?.GetString("fuel"))}");
		}
		// What the first screen shows of supplies: the top bar's figure, its ledger tooltip and the production screen's line.
		Console.WriteLine($"   {"top bar, supplies",-30} {OpenHOI3.Interface.Screens.CTopBarText.Goods(state, country, EGoods.Supplies)}");
		Console.WriteLine($"   {"its tooltip",-30} "
			+ OpenHOI3.Interface.Tooltips.CTopBarTooltips.Ledger(localise, country, EGoods.Supplies).TrimEnd('\n').Replace("\n", " | "));
		Console.WriteLine($"   {"production screen, supplies",-30} {OpenHOI3.Interface.Screens.CProductionScreenText.Goods(state, country, EGoods.Supplies)}");
		// What the units asked for and the three sliders' needs the first screen shows, which a save does not keep
		// (supply.md, section 11; sliders.md).
		Needs(state, country);
		Console.WriteLine();
	}

	/// <summary>
	/// What the units asked for, the sliders' needs and the resources a day of the IC needs, as the first screen shows
	/// them - none of which a save keeps (supply.md, section 11; sliders.md; ic.md, section 4).
	/// </summary>
	public static void Needs(CGameState state, CCountry country)
	{
		Console.WriteLine($"   {"the units asked for",-30} supplies {country.UnitDemand[EGoods.Supplies]}   fuel {country.UnitDemand[EGoods.Fuel]}");
		Console.WriteLine($"   {"the sliders' needs",-30} supplies {CProduction.Needed(state, country, EProductionCategory.Supplies)}"
			+ $"   reinforcement {CProduction.Needed(state, country, EProductionCategory.Reinforcement)}"
			+ $" (men {country.ReinforcementManpowerNeeded})"
			+ $"   upgrades {CProduction.Needed(state, country, EProductionCategory.Upgrades)} ({country.SubUnitsUpgrading} brigades)");
		Console.WriteLine($"   {"",-30} production {CProduction.Needed(state, country, EProductionCategory.Production)}"
			+ $" (the queue at today's prices {QueueCost(country)})"
			+ $"   consumer goods {CProduction.Needed(state, country, EProductionCategory.ConsumerGoods)}"
			+ $"   research {CLeadership.Needed(state, country, ELeadershipCategory.Research)}"
			+ $"   diplomacy {CLeadership.Needed(state, country, ELeadershipCategory.Diplomacy)}");
		Console.WriteLine($"   {"used by industry",-30} metal {country.ResourcesNeeded[EGoods.Metal]}"
			+ $"   energy {country.ResourcesNeeded[EGoods.Energy]}   rare materials {country.ResourcesNeeded[EGoods.RareMaterials]}"
			+ $"   (IC {country.IcBeforeCap}, {country.TotalIc} after the cap and lend-lease)");
	}

	/// <summary>A full day of every line of the queue at its price now - what the production need is when it is counted.</summary>
	private static CFixedPoint QueueCost(CCountry country)
	{
		long cost = 0;
		foreach (OpenHOI3.Sim.Construction.CConstruction construction in country.Constructions)
		{
			cost += CFixed15.FromThousandths(construction.Cost).Raw;
		}
		return new CFixed15(cost).ToThousandths();
	}

	private static CFixedPoint Number(string? text)
	{
		return CFixedPoint.TryParse(text, out CFixedPoint value) ? value : CFixedPoint.Zero;
	}
}
