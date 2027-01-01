using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Ledger;

/// <summary>
/// The Statistics screen's 26 pages, each made from the world as it stands when it is shown: the first six overview, then economy, a page of
/// politicians, and the rest military - tables, and four pages of pies. See <c>docs/mechanics/statistics.md</c>.
/// </summary>
public sealed class CLedgerPages
{
	public const int Count = 26;
	public const int Overview = 0;
	public const int Economy = 6;
	public const int Misc = 12;
	public const int Military = 13;

	private const int FirstPiePage = 22;

	/// <summary>The pie of what reinforcement needs has slices only where all of it added is above this.</summary>
	private const double LeastNeed = 0.1;

	private static readonly CColor LandColour = new(1f, 0f, 0f);
	private static readonly CColor AirColour = new(0f, 1f, 0f);
	private static readonly CColor NavalColour = new(0f, 0f, 1f);

	private static readonly EGoods[] AllGoods = (EGoods[])Enum.GetValues(typeof(EGoods));

	/// <summary>
	/// The original's sixteen colours for the slices of a page by type, in its order: the first type met is white, and
	/// the twelfth and the sixteenth are one colour (<c>statistics.md</c>, section 4).
	/// </summary>
	private static readonly CColor[] TypeColours =
	{
		new(1f, 1f, 1f), new(1f, 0f, 0f), new(1f, 1f, 0f), new(0f, 1f, 1f), new(1f, 0.6f, 0f), new(1f, 0f, 1f), new(1f, 1f, 0.5f),
		new(0f, 1f, 0.5f), new(0.5f, 0.5f, 1f), new(1f, 0f, 0.5f), new(0.2f, 0.2f, 1f), new(1f, 0f, 0.2f), new(1f, 0.2f, 0.2f),
		new(0.6f, 0f, 0.2f), new(0f, 0.5f, 0.5f), new(1f, 0f, 0.2f),
	};

	private static readonly (string Icon, string Stat)[] BrigadeStats =
	{
		("ledger_sort_str", CSubUnitType.MaxStrength), ("ledger_sort_cw", CSubUnitType.CombatWidth), ("ledger_sort_sa", "soft_attack"),
		("ledger_sort_ha", "hard_attack"), ("ledger_sort_def", "defensiveness"), ("ledger_sort_tou", CSubUnitStats.Toughness),
		("ledger_sort_ap", "ap_attack"), ("ledger_sort_arm", "armor_value"), ("ledger_sort_sof", "softness"), ("ledger_sort_aa", "air_attack"),
		("ledger_sort_ad", "air_defence"), ("ledger_sort_sup", "suppression"), ("ledger_sort_sc", "supply_consumption"),
		("ledger_sort_fc", "fuel_consumption"), ("ledger_sort_speed", "maximum_speed"),
	};

	private static readonly (string Icon, string Stat)[] ShipStats =
	{
		("ledger_sort_range", "range"), ("ledger_sort_distance", "distance"), ("ledger_sort_sur_det", "surface_detection"),
		("ledger_sort_air_det", "air_detection"), ("ledger_sort_sub_det", "sub_detection"), ("ledger_sort_visibi", "visibility"),
		("ledger_sort_sea_d", "sea_defence"), ("ledger_sort_ad", "air_defence"), ("ledger_sort_air_a", "air_attack"),
		("ledger_sort_con_a", "convoy_attack"), ("ledger_sort_sea_a", "sea_attack"), ("ledger_sort_sub_a", "sub_attack"),
		("ledger_sort_shore", "shore_bombardment"), ("ledger_sort_hull", "hull"), ("ledger_sort_pos", "positioning"),
		("ledger_sort_trans", "transport_capability"),
	};

	private static readonly (string Icon, string Stat)[] PlaneStats =
	{
		("ledger_sort_str", CSubUnitType.MaxStrength), ("ledger_sort_org", CSubUnitType.DefaultOrganisation), ("ledger_sort_speed", "maximum_speed"),
		("ledger_sort_sc", "supply_consumption"), ("ledger_sort_fc", "fuel_consumption"), ("ledger_sort_sea_d", "surface_defence"),
		("ledger_sort_air_a", "air_attack"), ("ledger_sort_air_d", "air_defence"), ("sort_strat_a", "strategic_attack"), ("ledger_sort_sa", "soft_attack"),
		("ledger_sort_ha", "hard_attack"), ("ledger_sort_trans", "transport_capability"), ("ledger_sort_sea_a", "sea_attack"), ("ledger_sort_range", "range"),
	};

	private readonly CGameState _state;
	private readonly CCountry _player;
	private readonly Func<string, string> _localise;

	public CLedgerPages(CGameState state, CCountry player, Func<string, string> localise)
	{
		_state = state;
		_player = player;
		_localise = localise;
	}

	/// <summary>The group of pages one begins, by the name of the original's key that turns to it - and the pies, which have none; null for any other page.</summary>
	public static string? GroupFrom(int page) => page switch
	{
		Overview => "overview",
		Economy => "economy",
		Misc => "misc",
		Military => "military",
		FirstPiePage => "charts",
		_ => null,
	};

	public static bool IsPies(int page) => page >= FirstPiePage;

	/// <summary>
	/// The column whose words the rows of a page newly made stand in the order of; -1 where they stand in one of their own: the pools of
	/// goods, the resources' provinces, the convoys, and the pies.
	/// </summary>
	public static int OrderedBy(int page) => page switch
	{
		5 => 1,
		8 or 9 or 10 or 11 or >= FirstPiePage => -1,
		_ => 0,
	};

	/// <summary>
	/// Whether a page is a table of how many there are of each of many kinds - the allies' brigades, ships and wings, the buildings of the
	/// provinces -, in which a kind there is none of at all says nothing.
	/// </summary>
	public static bool CountsKinds(int page) => page is 2 or 3 or 4 or 7;

	/// <summary>The page of the ships sunk, and the first of its columns that tell of what sank one: empty where the game has forgotten it.</summary>
	public const int ShipsSunk = 5;
	public const int SinkerColumn = 3;

	/// <summary>Whether a page's columns are lists side by side, the provinces of each strategic resource, whose first names no row.</summary>
	public static bool ListsPlaces(int page) => page is 9 or 10;

	/// <summary>The next page or the one before, going round.</summary>
	public static int Step(int page, bool forward) => (page + (forward ? 1 : Count - 1)) % Count;

	public CLedgerPage Build(int page)
	{
		CLedgerPage built = Make(page);
		built.Spans = CLedgerColumns.Of(page, built.Columns.Count);
		return built;
	}

	/// <summary>
	/// A page's title without the page being made - each title as <see cref="Build"/> gives it - for a mod's window that
	/// lists every page at once.
	/// </summary>
	public string Title(int page) => page switch
	{
		0 => _localise("ELEDGER_NATIONAL_STATISTICS"),
		1 => "Nation Statistics",
		2 => _localise("LEDGER_ALLARMIES_TITLE"),
		3 => _localise("LEDGER_ALLNAVIES_TITLE"),
		4 => _localise("LEDGER_ALLAIR_TITLE"),
		5 => _localise("LEDGER_SUNK_SHIP"),
		6 => _localise("LEDGER_TERRITORIAL_TITLE"),
		7 => _localise("LEDGER_BUILDING_TITLE"),
		8 => _localise("LEDGER_FLOW_TITLE"),
		9 or 10 => _localise("PW_STRAT_RESOURCES"),
		11 => _localise("LEDGER_CONVOYS_TITLE"),
		12 => _localise("LEDGER_POLITICIANS_TITLE"),
		13 => _localise("LEDGER_BRIGADE_TITLE"),
		14 => _localise("LEDGER_SHIP_TITLE"),
		15 => _localise("LEDGER_PLANE_TITLE"),
		16 => _localise("LEDGER_BRIGADE_STATS"),
		17 => _localise("LEDGER_SHIP_STATS"),
		18 => _localise("LEDGER_PLANE_STATS"),
		19 => _localise("LEDGER_LAND_COMMMANDER"),
		20 => _localise("LEDGER_SEA_COMMMANDER"),
		21 => _localise("LEDGER_AIR_COMMMANDER"),
		22 => _localise("LEDGER_PIE_ALL"),
		23 => _localise("LEDGER_PIE_LAND"),
		24 => _localise("LEDGER_PIE_AIR"),
		_ => _localise("LEDGER_PIE_NAVAL"),
	};

	private CLedgerPage Make(int page) => page switch
	{
		0 => NationalStatistics(),
		1 => ProvincesOfValue(),
		2 => Comparison("LEDGER_ALLARMIES_TITLE", EUnitBranch.Land),
		3 => Comparison("LEDGER_ALLNAVIES_TITLE", EUnitBranch.Naval),
		4 => Comparison("LEDGER_ALLAIR_TITLE", EUnitBranch.Air),
		5 => SunkShips(),
		6 => Territory(),
		7 => Buildings(),
		8 => Flows(),
		9 => StrategicResources(0, 9),
		10 => StrategicResources(9, int.MaxValue),
		11 => Convoys(),
		12 => Politicians(),
		13 => Brigades(),
		14 => Fleets("LEDGER_SHIP_TITLE", EUnitKind.Navy, "LEDGER_FLEET"),
		15 => Fleets("LEDGER_PLANE_TITLE", EUnitKind.Air, "LEDGER_WING"),
		16 => UnitStats("LEDGER_BRIGADE_STATS", IsLand, BrigadeStats, withExperience: true),
		17 => UnitStats("LEDGER_SHIP_STATS", unit => unit.Kind == EUnitKind.Navy, ShipStats, withExperience: false),
		18 => UnitStats("LEDGER_PLANE_STATS", unit => unit.Kind == EUnitKind.Air, PlaneStats, withExperience: false),
		19 => Commanders("LEDGER_LAND_COMMMANDER", ELeaderType.Land),
		20 => Commanders("LEDGER_SEA_COMMMANDER", ELeaderType.Sea),
		21 => Commanders("LEDGER_AIR_COMMMANDER", ELeaderType.Air),
		22 => PiesOfAll(),
		23 => PiesOfBranch("LEDGER_PIE_LAND", EUnitBranch.Land, "LEDGER_BRIGADE_TITLE"),
		24 => PiesOfBranch("LEDGER_PIE_AIR", EUnitBranch.Air, "AIRWINGS"),
		_ => PiesOfBranch("LEDGER_PIE_NAVAL", EUnitBranch.Naval, "LEDGER_SHIP_TITLE"),
	};

	private static bool IsLand(CUnit unit) => unit.Kind is not EUnitKind.Navy and not EUnitKind.Air;

	private CLedgerColumn Column(string key) => new(_localise(key), Key: key);

	private string CountryName(CCountryTag? tag) => tag is { } known ? _state.Country(known)?.Name ?? known.Value : "";

	private string FactionName(CCountry country) => country.Faction.Length == 0 ? "" : _localise(country.Faction);

	private IEnumerable<CProvince> Provinces => _state.Provinces.Where(province => province is not null);

	/// <summary>Every country holding land: its faction and victory points. Points off the map are not held here and read nought.</summary>
	private CLedgerPage NationalStatistics()
	{
		var columns = new List<CLedgerColumn>
		{
			Column("LEDGER_COUNTRY"), Column("LEDGER_FACTION"), Column("LEDGER_VP"), Column("LEDGER_OFFMAP_VP"), Column("LEDGER_TOTAL_VP"),
		};
		var rows = new List<CLedgerRow>();
		foreach (CCountry country in _state.Countries.Where(country => CCountryLists.OwnedCount(_state, country.Tag) > 0))
		{
			float points = Provinces.Where(province => province.Controller == country.Tag).Sum(province => (float)province.Points);
			rows.Add(new CLedgerRow(country.Name, new[]
			{
				CLedgerCell.Of(country.Name), CLedgerCell.Of(FactionName(country)), CLedgerCell.Float(points), CLedgerCell.Float(0f), CLedgerCell.Float(points),
			}));
		}
		return new CLedgerPage(_localise("ELEDGER_NATIONAL_STATISTICS"), columns, rows);
	}

	/// <summary>Every province with victory points: who holds it, and its points in the column of the holder's faction.</summary>
	private CLedgerPage ProvincesOfValue()
	{
		var factions = _state.VictoryConditions.Select(entry => entry.Faction).ToList();
		var columns = new List<CLedgerColumn> { Column("LEDGER_PROVINCE"), Column("LEDGER_VALUE"), Column("LEDGER_CONTROLLER"), Column("LEDGER_NEUTRAL") };
		columns.AddRange(factions.Select(Column));
		var rows = new List<CLedgerRow>();
		foreach (CProvince province in Provinces.Where(province => province.Points > 0))
		{
			string faction = province.Controller is { } holder ? _state.Country(holder)?.Faction ?? "" : "";
			var cells = new List<CLedgerCell>
			{
				CLedgerCell.Of(province.Name), CLedgerCell.Int(province.Points), CLedgerCell.Of(CountryName(province.Controller)),
				CLedgerCell.Int(faction.Length == 0 ? province.Points : 0),
			};
			cells.AddRange(factions.Select(each => CLedgerCell.Int(each == faction ? province.Points : 0)));
			rows.Add(new CLedgerRow(province.Name, cells));
		}
		return new CLedgerPage("Nation Statistics", columns, rows);
	}

	/// <summary>The player, the faction's members and allies, and its puppets: how many brigades of each buildable type of the kind each has.</summary>
	private CLedgerPage Comparison(string title, EUnitBranch branch)
	{
		List<CSubUnitType> types = _state.SubUnitTypes.Values.Where(type => type.Branch == branch && CUnitAvailability.IsBuildableType(type)).ToList();
		var columns = new List<CLedgerColumn> { Column("LEDGER_COUNTRY") };
		columns.AddRange(types.Select(type => new CLedgerColumn(_localise(type.Key + "_short"), null, _localise(type.Key))));
		columns.Add(Column("LEDGER_TOTAL"));
		var rows = new List<CLedgerRow>();
		foreach (CCountry country in Compared())
		{
			var counts = new Dictionary<CSubUnitType, int>();
			foreach (CUnit unit in country.AllUnits())
			{
				foreach (CSubUnit brigade in unit.SubUnits)
				{
					counts[brigade.Type] = counts.GetValueOrDefault(brigade.Type) + 1;
				}
			}
			var cells = new List<CLedgerCell> { CLedgerCell.Of(country.Name) };
			cells.AddRange(types.Select(type => CLedgerCell.Int(counts.GetValueOrDefault(type))));
			cells.Add(CLedgerCell.Int(types.Sum(type => counts.GetValueOrDefault(type))));
			rows.Add(new CLedgerRow(country.Name, cells));
		}
		return new CLedgerPage(_localise(title), columns, rows);
	}

	private IEnumerable<CCountry> Compared()
	{
		var seen = new HashSet<CCountry> { _player };
		yield return _player;
		foreach (CCountry ally in CCountryLists.Allies(_state, _player).Where(ally => CCountryLists.OwnedCount(_state, ally.Tag) > 0))
		{
			if (seen.Add(ally))
			{
				yield return ally;
			}
		}
		foreach (CCountry other in _state.Countries.Where(other => other.Overlord == _player.Tag && CCountryLists.OwnedCount(_state, other.Tag) > 0))
		{
			if (seen.Add(other))
			{
				yield return other;
			}
		}
	}

	private CLedgerPage SunkShips()
	{
		var columns = new[] { "LEDGER_OWNER", "LEDGER_SHIP", "LEDGER_TYPE", "LEDGER_SINKER_NAME", "LEDGER_SINKER_TYPE", "LEDGER_SINKER_COUNTRY" }.Select(Column).ToList();
		var rows = new List<CLedgerRow>();
		Dictionary<int, (CSubUnit By, CCountryTag? Owner)> sinkers = Sinkers();
		foreach (CSunkShip sunk in _state.SunkShips)
		{
			(CSubUnit? sinker, CCountryTag? owner) = sunk.Ship.SunkById != 0 && sinkers.TryGetValue(sunk.Ship.SunkById, out var found) ? found : default;
			rows.Add(new CLedgerRow(sunk.Ship.Name, new[]
			{
				CLedgerCell.Of(CountryName(sunk.Owner)), CLedgerCell.Of(sunk.Ship.Name), CLedgerCell.Of(_localise(sunk.Ship.Type.Key)),
				CLedgerCell.Of(sinker?.Name ?? ""), CLedgerCell.Of(sinker is null ? "" : _localise(sinker.Type.Key)), CLedgerCell.Of(CountryName(owner)),
			}));
		}
		return new CLedgerPage(_localise("LEDGER_SUNK_SHIP"), columns, rows);
	}

	/// <summary>
	/// What sank the ships sunk, by its number, and whose it is - a sinker is a ship or a wing and not the fleet it is of -: looked for among
	/// the units there are, then among the ships sunk themselves.
	/// </summary>
	private Dictionary<int, (CSubUnit By, CCountryTag? Owner)> Sinkers()
	{
		var sinkers = new Dictionary<int, (CSubUnit, CCountryTag?)>();
		var wanted = _state.SunkShips.Select(sunk => sunk.Ship.SunkById).Where(id => id != 0).ToHashSet();
		if (wanted.Count == 0)
		{
			return sinkers;
		}
		foreach (CCountry country in _state.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				if (unit.IsRemoved || IsLand(unit))
				{
					continue;
				}
				foreach (CSubUnit subUnit in unit.SubUnits)
				{
					if (wanted.Contains(subUnit.Id))
					{
						sinkers.TryAdd(subUnit.Id, (subUnit, unit.Owner));
					}
				}
			}
		}
		foreach (CSunkShip sunk in _state.SunkShips)
		{
			if (wanted.Contains(sunk.Ship.Id))
			{
				sinkers.TryAdd(sunk.Ship.Id, (sunk.Ship, sunk.Owner));
			}
		}
		return sinkers;
	}

	private IEnumerable<CProvince> Controlled => Provinces.Where(province => province.Controller == _player.Tag);

	private CLedgerPage Territory()
	{
		var columns = new[] { "LEDGER_PROVINCE", "LEDGER_ENERGY", "LEDGER_METAL", "LEDGER_RARE", "LEDGER_OIL", "LEDGER_MP", "LEDGER_LEADER" }.Select(Column).ToList();
		var rows = new List<CLedgerRow>();
		foreach (CProvince province in Controlled)
		{
			rows.Add(new CLedgerRow(province.Name, new[]
			{
				CLedgerCell.Of(province.Name), Figure(province.CurrentProducing[EGoods.Energy]), Figure(province.CurrentProducing[EGoods.Metal]),
				Figure(province.CurrentProducing[EGoods.RareMaterials]), Figure(province.CurrentProducing[EGoods.CrudeOil]), Men(province.Manpower),
				Figure(province.Leadership),
			}));
		}
		return new CLedgerPage(_localise("LEDGER_TERRITORIAL_TITLE"), columns, rows);
	}

	/// <summary>A figure's cell, one for all the rows it stands in: an army's brigades have two dozen figures each and few that differ.</summary>
	private CLedgerCell Figure(CFixedPoint value) =>
		_figures.TryGetValue(value.Raw, out CLedgerCell? cell) ? cell : _figures[value.Raw] = CLedgerCell.Float(value.Raw / 1000f);

	private readonly Dictionary<long, CLedgerCell> _figures = new();

	/// <summary>A cell of manpower, sorted as a figure and written as the theme has it (<see cref="Text.CManpowerText"/>).</summary>
	private CLedgerCell Men(CFixedPoint value) =>
		Text.CManpowerText.Short ? Figure(value) with { Text = Text.CManpowerText.Format(value, 1) } : Figure(value);

	private CLedgerPage Buildings()
	{
		var columns = new List<CLedgerColumn> { Column("LEDGER_PROVINCE") };
		columns.AddRange(_state.Buildings.Select(building => new CLedgerColumn("", building.Key + "_icon", _localise(building.Key))));
		var rows = new List<CLedgerRow>();
		foreach (CProvince province in Controlled)
		{
			var cells = new List<CLedgerCell> { CLedgerCell.Of(province.Name) };
			cells.AddRange(_state.Buildings.Select(building => CLedgerCell.Int(province.BuildingLevel(building).Raw / 1000)));
			rows.Add(new CLedgerRow(province.Name, cells));
		}
		return new CLedgerPage(_localise("LEDGER_BUILDING_TITLE"), columns, rows);
	}

	/// <summary>A row for each of the country's pools that has one here. Those the game does not keep apart read nought.</summary>
	private CLedgerPage Flows()
	{
		var columns = new List<CLedgerColumn> { Column("LEDGER_CATEGORY") };
		columns.AddRange(AllGoods.Select(goods => new CLedgerColumn(_localise(OpenHOI3.Interface.Screens.CTradeWindowText.GoodsName(goods)))));
		(string Key, CGoodsPool? Pool)[] pools =
		{
			("LEDGER_HOME_PRODUCED", _player.HomeProduced), ("LEDGER_CONVOYED_IN", _player.ConvoyedIn), ("LEDGER_CONVOYED_OUT", _player.ConvoyedOut),
			("LEDGER_REPAID_DEBT", null), ("LEDGER_INCOMING_DEBT", null), ("LEDGER_CONVERTED_TO", _player.ConversionMade), ("LEDGER_CONVERTED_FROM", _player.ConversionUsed),
			// The day's tribute, from its puppets and to its overlord - the second held below nought (stockpile.md, section 7).
			// Used by Industry is what a day of the country's IC would cost in resources, a need and not a use, beside what
			// left the stockpile (ic.md, section 4).
			("LEDGER_PUPPET_FROM", _player.TributeReceived), ("LEDGER_PUPPET_TO", _player.TributeSent),
			("LEDGER_USED_INDUSTRY", _player.ResourcesNeeded), ("LEDGER_USED_TROOPS", _player.Usage),
			("Into Network", _player.SentTo), ("LEDGER_STOCKPILE", _player.SentBack), ("LEDGER_FROM_EXILES", _player.ReceivedFromExiles),
			("LEDGER_TRADED_FOR", _player.TradedFor), ("LEDGER_TRADED_AWAY", _player.TradedAway),
		};
		var rows = new List<CLedgerRow>();
		for (int index = 0; index < pools.Length; index++)
		{
			(string key, CGoodsPool? pool) = pools[index];
			var cells = new List<CLedgerCell> { new(_localise(key), Key: key) };
			cells.AddRange(AllGoods.Select(goods => Figure(pool is null ? CFixedPoint.Zero : pool[goods])));
			rows.Add(new CLedgerRow(index.ToString("D2", CultureInfo.InvariantCulture), cells));
		}
		return new CLedgerPage(_localise("LEDGER_FLOW_TITLE"), columns, rows);
	}

	/// <summary>
	/// A column for each strategic resource, its icon and name, in the file's order: the first nine on one page and the rest on the next. Each row is the next province of each
	/// resource, its holder's flag and its name.
	/// </summary>
	private CLedgerPage StrategicResources(int from, int to)
	{
		List<string> all = _state.StrategicResourceNames.ToList();
		List<string> shown = all.Skip(from).Take(to == int.MaxValue ? all.Count : to - from).ToList();
		List<List<CProvince>> byResource = shown.Select(name => Provinces.Where(province => province.StrategicResource == name).ToList()).ToList();
		var columns = shown.Select(name => new CLedgerColumn(_localise(name), "ledger_" + name + "_icon")).ToList();
		var rows = new List<CLedgerRow>();
		int tallest = byResource.Select(list => list.Count).DefaultIfEmpty(0).Max();
		for (int row = 0; row < tallest; row++)
		{
			int index = row;
			rows.Add(new CLedgerRow(row.ToString("D8", CultureInfo.InvariantCulture), byResource.Select(list => index < list.Count ? ResourceCell(list[index]) : CLedgerCell.Of("")).ToList()));
		}
		return new CLedgerPage(_localise("PW_STRAT_RESOURCES"), columns, rows);
	}

	private CLedgerCell ResourceCell(CProvince province)
	{
		string flag = province.Controller is { } holder ? "@" + holder.Value + " " : "";
		return new CLedgerCell(flag + province.Name, Tooltip: ResourceTooltip(province));
	}

	/// <summary>Who holds it, and their faction: green for the player's own, red for another, white where the player has none.</summary>
	private string ResourceTooltip(CProvince province)
	{
		string text = _localise("LEDGER_STRAT_RES_CONTROL_TOOLTIP_1") + " " + CountryName(province.Controller);
		if (province.Controller is { } holder && _state.Country(holder) is { Faction.Length: > 0 } country)
		{
			char colour = _player.Faction.Length == 0 ? 'W' : _player.Faction == country.Faction ? 'G' : 'R';
			text += " (§" + colour + FactionName(country) + "§!)";
		}
		return text + " " + _localise("LEDGER_STRAT_RES_CONTROL_TOOLTIP_2") + " " + province.Name;
	}

	private CLedgerPage Convoys()
	{
		var columns = new[] { "LEDGER_FROM", "LEDGER_TO", "LEDGER_TRANSPORTS", "LEDGER_ESCORTS" }.Select(Column).ToList();
		EGoods[] carried = { EGoods.Metal, EGoods.Energy, EGoods.CrudeOil, EGoods.RareMaterials, EGoods.Supplies };
		columns.AddRange(carried.Select(goods => new CLedgerColumn(_localise(OpenHOI3.Interface.Screens.CTradeWindowText.GoodsName(goods)))));
		var rows = new List<CLedgerRow>();
		foreach (CCountry country in _state.Countries)
		{
			foreach (var convoy in country.Convoys)
			{
				var cells = new List<CLedgerCell>
				{
					CLedgerCell.Of(_state.Province(convoy.Start).Name), CLedgerCell.Of(_state.Province(convoy.End).Name),
					CLedgerCell.Int(convoy.Transports), CLedgerCell.Int(convoy.Escorts),
				};
				cells.AddRange(carried.Select(goods => Figure(convoy.Daily[goods])));
				rows.Add(new CLedgerRow(convoy.Id.ToString("D8", CultureInfo.InvariantCulture), cells));
			}
		}
		return new CLedgerPage(_localise("LEDGER_CONVOYS_TITLE"), columns, rows);
	}

	/// <summary>Each minister in each post open to them, and whether their ideology is one the government has.</summary>
	private CLedgerPage Politicians()
	{
		var columns = new[] { "LEDGER_NAME", "LEDGER_IDEOLOGY", "LEDGER_POSSIBLE", "LEDGER_PERSONALITY", "LEDGER_JOB" }.Select(Column).ToList();
		var rows = new List<CLedgerRow>();
		var government = _state.GovernmentOf(_player);
		foreach (CMinister minister in _player.Ministers.Values)
		{
			foreach (var position in _state.GovernmentPositions.Where(each => minister.MayTake(each.Name)))
			{
				bool possible = government is not null && government.Accepted.Contains(minister.Ideology);
				bool holds = _player.Government.TryGetValue(position.Name, out CMinister? holder) && ReferenceEquals(holder, minister);
				rows.Add(new CLedgerRow(minister.Name + position.Index.ToString("D2", CultureInfo.InvariantCulture), new[]
				{
					CLedgerCell.Of(minister.Name), CLedgerCell.Of(_localise(minister.Ideology)), CLedgerCell.Of(_localise(possible ? "YES" : "NO")),
					CLedgerCell.Of(minister.TypeIn(position.Name) is { } type ? _localise(type.Name) : ""),
					CLedgerCell.Of(holds ? _localise(position.Name) : _localise("LEDGER_NONE")),
				}));
			}
		}
		return new CLedgerPage(_localise("LEDGER_POLITICIANS_TITLE"), columns, rows);
	}

	private IEnumerable<CUnit> PlayerUnits(Func<CUnit, bool> kind) => _player.AllUnits().Where(unit => !unit.IsRemoved && kind(unit));

	private static string Higher(CUnit unit, EUnitKind kind)
	{
		for (CUnit? at = unit; at is not null; at = at.Parent)
		{
			if (at.Kind == kind)
			{
				return at.Name;
			}
		}
		return "";
	}

	/// <summary>The cell of a brigade's type, one for all of the type: its name is looked up once.</summary>
	private Func<CSubUnit, CLedgerCell> TypeCells()
	{
		var cells = new Dictionary<CSubUnitType, CLedgerCell>();
		return brigade => cells.TryGetValue(brigade.Type, out CLedgerCell? cell) ? cell : cells[brigade.Type] = CLedgerCell.Of(_localise(brigade.Type.Key));
	}

	private CLedgerPage Brigades()
	{
		var columns = new[]
		{
			"LEDGER_NAME", "LEDGER_TYPE", "LEDGER_STRENGTH", "LEDGER_ORG", "LEDGER_LOCATION", "LEDGER_DIVISION", "LEDGER_CORP", "LEDGER_ARMY", "LEDGER_ARMYGROUP", "LEDGER_THEATRE", "LEDGER_ORDER",
		}.Select(Column).ToList();
		var rows = new List<CLedgerRow>();
		Func<CSubUnit, CLedgerCell> type = TypeCells();
		foreach (CUnit unit in PlayerUnits(IsLand))
		{
			// Where a unit stands and what is above it is one for all its brigades.
			CLedgerCell where = CLedgerCell.Of(unit.Location > 0 ? _state.Province(unit.Location).Name : ""), division = CLedgerCell.Of(Higher(unit, EUnitKind.Division)),
				corps = CLedgerCell.Of(Higher(unit, EUnitKind.Corps)), army = CLedgerCell.Of(Higher(unit, EUnitKind.Army)),
				group = CLedgerCell.Of(Higher(unit, EUnitKind.ArmyGroup)), theatre = CLedgerCell.Of(Higher(unit, EUnitKind.Theatre)), order = CLedgerCell.Of("");
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				rows.Add(new CLedgerRow(brigade.Name, new[]
				{
					CLedgerCell.Of(brigade.Name), type(brigade), Figure(brigade.Strength), Figure(brigade.Organisation), where, division, corps, army, group, theatre, order,
				}));
			}
		}
		return new CLedgerPage(_localise("LEDGER_BRIGADE_TITLE"), columns, rows);
	}

	private CLedgerPage Fleets(string title, EUnitKind kind, string groupColumn)
	{
		var columns = new[] { "LEDGER_NAME", "LEDGER_TYPE", "LEDGER_STRENGTH", "LEDGER_ORG", "LEDGER_LOCATION", groupColumn, "LEDGER_BASE", "LEDGER_ORDER" }.Select(Column).ToList();
		var rows = new List<CLedgerRow>();
		Func<CSubUnit, CLedgerCell> type = TypeCells();
		foreach (CUnit unit in PlayerUnits(each => each.Kind == kind))
		{
			foreach (CSubUnit ship in unit.SubUnits)
			{
				rows.Add(new CLedgerRow(ship.Name, new[]
				{
					CLedgerCell.Of(ship.Name), type(ship), Figure(ship.Strength), Figure(ship.Organisation),
					CLedgerCell.Of(unit.Location > 0 ? _state.Province(unit.Location).Name : ""), CLedgerCell.Of(unit.Name),
					CLedgerCell.Of(unit.Base > 0 ? _state.Province(unit.Base).Name : ""), CLedgerCell.Of(""),
				}));
			}
		}
		return new CLedgerPage(_localise(title), columns, rows);
	}

	/// <summary>The localisation's key of a figure's name, as the brigade's card has it: its own in capitals, but for the organisation.</summary>
	public static string StatKey(string stat) => stat == CSubUnitType.DefaultOrganisation ? "DEFAULT_ORG" : stat.ToUpperInvariant();

	private CLedgerPage UnitStats(string title, Func<CUnit, bool> kind, (string Icon, string Stat)[] stats, bool withExperience)
	{
		var columns = new List<CLedgerColumn> { Column("LEDGER_NAME"), Column("LEDGER_TYPE"), Column("LEDGER_MODELNAME") };
		columns.AddRange(stats.Select(stat => new CLedgerColumn("", stat.Icon, _localise(StatKey(stat.Stat)))));
		if (withExperience)
		{
			columns.Add(Column("LEDGER_EXPERIENCE2"));
		}
		var rows = new List<CLedgerRow>();
		Func<CSubUnit, CLedgerCell> type = TypeCells();
		foreach (CUnit unit in PlayerUnits(kind))
		{
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				var cells = new List<CLedgerCell> { CLedgerCell.Of(brigade.Name), type(brigade), CLedgerCell.Of("") };
				cells.AddRange(stats.Select(stat => Figure(brigade.Stats[stat.Stat])));
				if (withExperience)
				{
					cells.Add(CLedgerCell.Percent(brigade.Experience.Raw / 1000f / 100f));
				}
				rows.Add(new CLedgerRow(brigade.Name, cells));
			}
		}
		return new CLedgerPage(_localise(title), columns, rows);
	}

	private CLedgerPage Commanders(string title, ELeaderType type)
	{
		var columns = new[]
		{
			"LEDGER_NAME", "LEDGER_RANK", "LEDGER_SKILL", "LEDGER_EXPERIENCE", "LEDGER_COMMISION", "LEDGER_TRAIT1", "LEDGER_TRAIT2", "LEDGER_TRAIT3", "LEDGER_TRAIT4",
		}.Select(Column).ToList();
		var rows = new List<CLedgerRow>();
		foreach (CLeader leader in _player.ActiveLeaders.Where(leader => leader.Type == type))
		{
			var cells = new List<CLedgerCell>
			{
				CLedgerCell.Of(leader.Name), CLedgerCell.Int(leader.Rank), CLedgerCell.Int(leader.Skill), CLedgerCell.Int(leader.Experience.Raw / CFixed15.Scale),
				CLedgerCell.Of(leader.Unit?.Name ?? _localise("LEDGER_NONE")),
			};
			for (int trait = 0; trait < 4; trait++)
			{
				cells.Add(CLedgerCell.Of(trait < leader.Traits.Count ? _localise(leader.Traits[trait].Key) : ""));
			}
			rows.Add(new CLedgerRow(leader.Name, cells, leader.Unit));
		}
		return new CLedgerPage(_localise(title), columns, rows);
	}

	/// <summary>A figure kept in thousandths as the original's pages hold it: a float, the thousandths divided as a double and cut back.</summary>
	private static float Thousandths(long raw) => (float)((float)raw / 1000.0);

	/// <summary>One more added to a sum the way the original adds: as doubles, kept as a float.</summary>
	private static float Add(float sum, float more) => (float)((double)more + sum);

	/// <summary>
	/// What a brigade's reinforcement needs, in IC a day. *Ours* in how: the reinforcement pass's own price for the
	/// brigade; the original's figure is a routine of the ledger's own that was not read through, of the same makings
	/// and written as IC (<c>statistics.md</c>, section 4).
	/// </summary>
	private float Need(CSubUnit brigade) => brigade.Unit is { } unit
		? Thousandths(CReinforcement.DailyCost(_state, _player, unit, brigade, _crowding ??= new CBaseCrowding(_state)).Raw)
		: 0f;

	/// <summary>How crowded the bases are, counted once for a page that asks what reinforcement needs.</summary>
	private CBaseCrowding? _crowding;

	/// <summary>
	/// A slice's whole percent: its figure over the pie's total, times a hundred, cut off toward nought. A total of
	/// nought gives no number at all, which the original's conversion makes its least int: below one, nothing drawn.
	/// </summary>
	public static int Percent(float figure, float total)
	{
		double share = (double)figure / total * 100.0;
		return double.IsNaN(share) || share >= int.MaxValue || share <= int.MinValue ? int.MinValue : (int)share;
	}

	/// <summary>A figure as the pies write it: with no decimals, rounded.</summary>
	private static string Whole(float figure) => Math.Round((double)figure, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);

	/// <summary>A slice: its legend's line - the name, a dash, the figure as it is written and the word for what is counted -, its percent of the whole and its colour.</summary>
	private CLedgerSlice Slice(string name, float figure, string written, string word, float total, CColor colour) =>
		new(name + " - " + written + " " + _localise(word), Percent(figure, total), colour) { Name = name, Figure = figure, Share = total > 0f ? (double)figure / total : 0 };

	private IEnumerable<CSubUnit> PlayerBrigades(EUnitBranch branch) =>
		PlayerUnits(_ => true).SelectMany(unit => unit.SubUnits).Where(brigade => brigade.Type.Branch == branch);

	/// <summary>
	/// Page 22: four pies of land, air and sea. What is used is asked of each unit, by the unit's kind; how many there
	/// are and what they need of each brigade, by the brigade's. **In the pies of supplies, fuel and need the air's
	/// figure stands under the navy's name and the navy's under the air's** - the original's, kept
	/// (<c>statistics.md</c>, *What looks wrong and is built so*). An enhanced game's fix <c>shown_figures</c> puts each
	/// under its own name.
	/// </summary>
	private CLedgerPage PiesOfAll()
	{
		// Land, air, naval - the order of the slices.
		var count = new int[3];
		var supply = new float[3];
		var fuel = new float[3];
		var need = new float[3];
		foreach (CUnit unit in PlayerUnits(_ => true))
		{
			int kind = unit.Kind switch { EUnitKind.Navy => 2, EUnitKind.Air => 1, _ => 0 };
			supply[kind] = Add(supply[kind], Thousandths(CUnitSupply.SupplyConsumption(_state, _player, unit).Raw));
			fuel[kind] = Add(fuel[kind], Thousandths(CUnitSupply.FuelConsumption(_state, _player, unit).Raw));
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				int branch = brigade.Type.Branch switch { EUnitBranch.Land => 0, EUnitBranch.Air => 1, _ => 2 };
				count[branch]++;
				need[branch] = Add(need[branch], Need(brigade));
			}
		}

		string[] names = { _localise("LEDGER_LAND"), _localise("LEDGER_AIR"), _localise("LEDGER_NAVAL") };
		CColor[] colours = { LandColour, AirColour, NavalColour };
		string[] counted = { "LEDGER_BRIGADE_TITLE", "AIRWINGS", "LEDGER_SHIP_TITLE" };
		// The second slice, named for the air, takes the navy's figure, and the third the air's - but with the fix, its own.
		int[] exchanged = _state.Rules.Has(Sim.Rules.EFix.ShownFigures) ? new[] { 0, 1, 2 } : new[] { 0, 2, 1 };

		float all = count[0] + count[1] + count[2];
		var split = new List<CLedgerSlice>();
		for (int slice = 0; slice < 3; slice++)
		{
			split.Add(Slice(names[slice], count[slice], count[slice].ToString(CultureInfo.InvariantCulture), counted[slice], all, colours[slice]));
		}

		List<CLedgerSlice> Of(float[] figures, string word)
		{
			float total = (float)((double)figures[0] + figures[1] + figures[2]);
			var slices = new List<CLedgerSlice>();
			for (int slice = 0; slice < 3; slice++)
			{
				float figure = figures[exchanged[slice]];
				slices.Add(Slice(names[slice], figure, Whole(figure), word, total, colours[slice]));
			}
			return slices;
		}

		float needed = (float)((double)need[0] + need[1] + need[2]);
		var pies = new List<CLedgerPie>
		{
			new(_localise("LEDGER_UNIT_SPLIT"), split, "units"),
			new(_localise("LEDGER_SUPPLY_CONSUMPTION"), Of(supply, "LE_SUPPLIES"), "supplies"),
			new(_localise("LEDGER_FUEL_CONSUMPTION"), Of(fuel, "LE_FUEL"), "fuel"),
			new(_localise("LEDGER_UNIT_REINFORCE_NEED"), needed > LeastNeed ? Of(need, "IC_MOD_TECH") : new List<CLedgerSlice>(), "reinforcement"),
		};
		return new CLedgerPage(_localise("LEDGER_PIE_ALL"), pies);
	}

	/// <summary>
	/// Pages 23 to 25: one kind's brigades by type. A slice for every type the player has a brigade of, in the
	/// database's order, the k-th in the k-th of the sixteen colours and round again; what a type uses is each
	/// brigade's own figure, as its card shows it, and not its unit's.
	/// </summary>
	/// <param name="counted">The word for what the first pie counts.</param>
	private CLedgerPage PiesOfBranch(string title, EUnitBranch branch, string counted)
	{
		var byType = PlayerBrigades(branch).GroupBy(brigade => brigade.Type).OrderBy(group => group.Key.DatabaseIndex).ToList();
		var names = new List<string>();
		var count = new List<int>();
		var supply = new List<float>();
		var fuel = new List<float>();
		var need = new List<float>();
		foreach (IGrouping<CSubUnitType, CSubUnit> type in byType)
		{
			float supplies = 0f, burnt = 0f, lacking = 0f;
			int brigades = 0;
			foreach (CSubUnit brigade in type)
			{
				supplies = Add(supplies, Thousandths(CUnitSupply.SubUnitSupply(_state, _player, brigade).Raw));
				burnt = Add(burnt, Thousandths(CUnitSupply.SubUnitFuel(_state, _player, brigade).Raw));
				lacking = Add(lacking, Need(brigade));
				brigades++;
			}
			names.Add(_localise(type.Key.Key));
			count.Add(brigades);
			supply.Add(supplies);
			fuel.Add(burnt);
			need.Add(lacking);
		}

		List<CLedgerSlice> Of(IReadOnlyList<float> figures, string word)
		{
			float total = 0f;
			foreach (float figure in figures)
			{
				total = Add(total, figure);
			}
			var slices = new List<CLedgerSlice>();
			for (int type = 0; type < figures.Count; type++)
			{
				slices.Add(Slice(names[type], figures[type], Whole(figures[type]), word, total, TypeColours[type % TypeColours.Length]));
			}
			return slices;
		}

		float all = count.Sum();
		var split = new List<CLedgerSlice>();
		for (int type = 0; type < count.Count; type++)
		{
			split.Add(Slice(names[type], count[type], count[type].ToString(CultureInfo.InvariantCulture), counted, all, TypeColours[type % TypeColours.Length]));
		}
		float needed = 0f;
		foreach (float figure in need)
		{
			needed = Add(needed, figure);
		}
		return new CLedgerPage(_localise(title), new List<CLedgerPie>
		{
			new(_localise("LEDGER_UNIT_SPLIT"), split, "units"),
			new(_localise("LEDGER_SUPPLY_CONSUMPTION"), Of(supply, "LE_SUPPLIES"), "supplies"),
			new(_localise("LEDGER_FUEL_CONSUMPTION"), Of(fuel, "LE_FUEL"), "fuel"),
			new(_localise("LEDGER_UNIT_REINFORCE_NEED"), needed > LeastNeed ? Of(need, "IC_MOD_TECH") : new List<CLedgerSlice>(), "reinforcement"),
		});
	}
}
