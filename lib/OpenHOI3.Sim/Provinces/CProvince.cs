using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Sim.Provinces;

/// <summary>
/// One province: what it is, and who holds it.
///
/// Id 0 is a real entry and means "no province" - it is what a point on the map that
/// belongs to nothing resolves to - so a province array is indexed by id directly, with
/// nothing subtracted. See <c>docs/mechanics/map.md</c>, section 2.
/// </summary>
public sealed class CProvince
{
	private CFixedPoint[] _buildingLevels = System.Array.Empty<CFixedPoint>();
	private CFixedPoint[] _buildingMaxLevels = System.Array.Empty<CFixedPoint>();
	private CCountryTag? _owner;
	private CCountryTag? _controller;
	private CHandChanges? _handChanges;

	public CProvince(int id, string name, bool isSea)
	{
		Id = id;
		Name = name;
		IsSea = isSea;
	}

	public int Id { get; }

	/// <summary>
	/// Localised name; falls back to the localisation key when it is missing. Script may give it
	/// another (<c>docs/mechanics/effects.md</c>, section 5).
	/// </summary>
	public string Name { get; private set; }

	/// <summary>
	/// Whether a script has given it its name, which then no localisation has: what a save has to hold for the name to
	/// outlast it (<see cref="Rules.EFix.SavedProvinceNames"/>).
	/// </summary>
	public bool IsRenamed { get; private set; }

	/// <summary>Gives it another name, as <c>change_province_name</c> does and a save that holds one.</summary>
	public void Rename(string name)
	{
		Name = name;
		IsRenamed = true;
	}

	public bool IsSea { get; }

	/// <summary>
	/// The country it belongs to, or null: every sea province, and unclaimed land. A change counts in
	/// the game's <see cref="CHandChanges"/>.
	/// </summary>
	public CCountryTag? Owner
	{
		get => _owner;
		set
		{
			if (_owner != value)
			{
				_owner = value;
				_handChanges?.Add();
			}
		}
	}

	/// <summary>
	/// The country whose forces hold it, which differs from the owner under occupation. A change
	/// counts in the game's <see cref="CHandChanges"/>.
	/// </summary>
	public CCountryTag? Controller
	{
		get => _controller;
		set
		{
			if (_controller != value)
			{
				_controller = value;
				ControllerChanged = true;
				if (_handChanges is { } changes)
				{
					changes.Add();
					ControlOrder = InGameControlOrder + changes.Count;
				}
			}
		}
	}

	/// <summary>Where the places a game's own changes of controller give begin, past every place the history gives.</summary>
	public const long InGameControlOrder = 1L << 40;

	/// <summary>
	/// Its place in its controller's list of the provinces it controls, the least first: the original's country keeps that
	/// list and puts a province on its end as it takes it, so its areas, theatres and every walk of "the provinces a
	/// country controls" go in the order the land was taken (<c>docs/mechanics/supply.md</c>, section 2). The history
	/// gives a province its place by the pass of the history's replay it last changed hands in, and its number within it;
	/// a change in the game, the next place after every other. Equal places - a
	/// game loaded from a save - fall back on the province's number.
	/// </summary>
	public long ControlOrder { get; set; }

	/// <summary>
	/// Its controller changed since its days out of supply were last counted for it: the hour's end counts them, as the
	/// original counts them at the change (<see cref="Supply.COutOfSupplyDays"/>).
	/// </summary>
	public bool ControllerChanged { get; set; }

	/// <summary>Where a change of owner or controller is counted from now on: the game's, as it is made.</summary>
	internal void CountChangesIn(CHandChanges changes)
	{
		_handChanges = changes;
	}

	/// <summary>
	/// The countries that claim it as rightfully theirs, in the order the claims were made. Changed through
	/// <see cref="AddCore"/> and <see cref="RemoveCore"/>, which keep <see cref="CorePlaces"/> with it.
	/// </summary>
	public List<CCountryTag> Cores { get; } = new();

	/// <summary>
	/// The place of each of its cores in its country's list of core provinces, the least first: the original's country keeps
	/// that list and puts a province on its end as the core is added, so a script's <c>GetCoreProvinces</c> walks the cores
	/// in the order they came (<c>docs/mechanics/lua.md</c>, section 4.8). A core the history's first pass adds, or a save
	/// gives, is at nought and has no entry - equal places fall back on the province's number, which is the order the
	/// original's first pass reaches the provinces in and the order its list is made again in as a save loads; one a later
	/// pass of the history adds, its pass and the province's number within it; one added in play, the next place after
	/// every other. So the entries are only the cores out of their provinces' order.
	/// </summary>
	public Dictionary<CCountryTag, long> CorePlaces { get; } = new();

	/// <summary>Where the places the game's own cores take begin, past every place the history gives.</summary>
	public const long InGameCorePlace = InGameControlOrder;

	/// <summary>
	/// Its core for the country where it has none, on the end of its claims and at <paramref name="place"/> in the country's
	/// list - or, given none, the next place in play where the game counts its changes, else nought. Whether one was added.
	/// </summary>
	public bool AddCore(CCountryTag tag, long? place = null)
	{
		if (Cores.Contains(tag))
		{
			return false;
		}
		Cores.Add(tag);
		if (place is null && _handChanges is { } changes)
		{
			changes.AddCore();
			place = InGameCorePlace + changes.CoreCount;
		}
		if (place is { } given && given != 0)
		{
			CorePlaces[tag] = given;
		}
		else
		{
			CorePlaces.Remove(tag);
		}
		return true;
	}

	/// <summary>Its core for the country taken away, and its place with it. Whether it had one.</summary>
	public bool RemoveCore(CCountryTag tag)
	{
		CorePlaces.Remove(tag);
		return Cores.Remove(tag);
	}

	/// <summary>The changes made to it in play, in order, each at its hour (<see cref="CProvinceHistory"/>).</summary>
	public List<CProvinceChange> History { get; } = new();

	/// <summary>What the province could yield in a day. Only resources are ever set.</summary>
	public CGoodsPool MaxProducing { get; } = new();

	/// <summary>
	/// What it yields in a day now. The same as the most it could until something
	/// damages it.
	/// </summary>
	public CGoodsPool CurrentProducing { get; } = new();

	/// <summary>
	/// What is lying in the province. In a capital this is the country's stockpile: see
	/// <c>docs/mechanics/stockpile.md</c>, section 1.
	/// </summary>
	public CGoodsPool Pool { get; } = new();

	/// <summary>
	/// The pool as the day's supply pass left it when it came to this province. A
	/// province further out is offered no more than this, so what reaches a province
	/// today can go one province further tomorrow. See <c>docs/mechanics/supply.md</c>,
	/// section 12.
	/// </summary>
	public CGoodsPool LastPool { get; } = new();

	/// <summary>The supplies and the fuel the units drawing here ask for in a day, as the day's supply pass counted them.</summary>
	public CGoodsPool SupplyNeed { get; } = new();

	/// <summary>What was asked of the province today: its own shortfall, and everything passed inward from further out.</summary>
	public CGoodsPool SupplyDrawn { get; private set; } = new();

	/// <summary>What was asked of it yesterday.</summary>
	public CGoodsPool LastSupplyDrawn { get; private set; } = new();

	/// <summary>What was taken out of the province today for provinces further out.</summary>
	public CGoodsPool SupplyThroughput { get; private set; } = new();

	/// <summary>What was taken out of it yesterday.</summary>
	public CGoodsPool LastSupplyThroughput { get; private set; } = new();

	/// <summary>A day begins: today's figures become yesterday's and today's start from nothing.</summary>
	public void BeginSupplyDay()
	{
		(SupplyDrawn, LastSupplyDrawn) = (LastSupplyDrawn, SupplyDrawn);
		(SupplyThroughput, LastSupplyThroughput) = (LastSupplyThroughput, SupplyThroughput);
		SupplyDrawn.Clear();
		SupplyThroughput.Clear();
		SupplyNeed.Clear();
	}

	public CFixedPoint Manpower { get; set; }

	public CFixedPoint Leadership { get; set; }

	/// <summary>Victory points.</summary>
	public int Points { get; set; }

	/// <summary>
	/// What the ground is. The map gives every province one, and its history file may
	/// replace it. Null only for the "no province" entry or a map with no terrain data.
	/// </summary>
	public CTerrain? Terrain { get; set; }

	/// <summary>
	/// The strategic resource found here, by name, or an empty string. Whoever controls
	/// the province has what the resource is worth: see <see cref="CCountryModifiers"/>.
	/// </summary>
	public string StrategicResource { get; set; } = "";

	/// <summary>The continent it is on, by the name the map gives it. Empty for the sea.</summary>
	public string Continent { get; init; } = "";

	/// <summary>
	/// The regions that list it, as numbers into <see cref="CGameState.Regions"/>, in
	/// the order the map gives them: the first is its region where only one is asked for.
	/// </summary>
	public List<int> Regions { get; } = new();

	/// <summary>
	/// The centre of its bounding box on the map, in pixels. A route is searched
	/// towards it: see <c>docs/mechanics/movement.md</c>, section 3.
	/// </summary>
	public int CentreX { get; init; }

	public int CentreY { get; init; }

	/// <summary>
	/// How well each country knows it, 0 to 9, by the country's index: rebuilt each day and raised each hour, and never
	/// saved. See <c>docs/mechanics/intelligence.md</c>, section 2.
	/// </summary>
	public byte[] Intel { get; internal set; } = System.Array.Empty<byte>();

	/// <summary>
	/// The width of its bounding box on the map and the height, added together, in
	/// pixels. It is how big the province counts as when supplies cross it: see
	/// <c>docs/mechanics/supply.md</c>, section 6.
	/// </summary>
	public int Span { get; init; }

	/// <summary>
	/// The one point that stands for the province, in pixels with y counting north:
	/// where it is on the clock and which half of the world it is in. See
	/// <c>docs/mechanics/map.md</c>, section 4.
	/// </summary>
	public int PositionX { get; init; }

	public int PositionY { get; init; }

	/// <summary>
	/// The sea province its port opens onto, or 0 for a province with no port. A fleet
	/// goes between the land and the sea here and nowhere else: see
	/// <c>docs/mechanics/fleetsandair.md</c>, section 2.
	/// </summary>
	public int PortSea { get; init; }

	/// <summary>
	/// Its number in the table of distances by sea, or -1: every port has one, and every
	/// sea province that is not a lake.
	/// </summary>
	public int SeaIndex { get; init; } = -1;

	/// <summary>
	/// The sum of everything that currently applies to the province. Rebuilt, never
	/// adjusted: see <see cref="CProvinceModifiers"/>.
	/// </summary>
	public CModifier Modifier { get; } = new();

	/// <summary>
	/// What <see cref="Modifier"/> was summed from, in the order each was added - its buildings left out, the scaled
	/// ones as their copies: what a tooltip lists as where a figure comes from. Rebuilt with it
	/// (<c>docs/mechanics/modifiers.md</c>, section 3).
	/// </summary>
	public List<CModifierSource> ModifierSources { get; } = new();

	/// <summary>
	/// Its nationalism: the years, in thousandths, since it last changed owner counted down from
	/// <c>YEARS_OF_NATIONALISM</c> (<c>docs/mechanics/occupation.md</c>, section 5).
	/// </summary>
	public CFixedPoint Nationalism { get; set; }

	/// <summary>
	/// The modifiers events and decisions have given it, each to its hour: step 12 of its
	/// modifier. See <c>docs/mechanics/effects.md</c>, section 6.
	/// </summary>
	public List<CTimedModifier> EventModifiers { get; } = new();

	/// <summary>The flags script has set on it: <c>docs/mechanics/effects.md</c>, section 3.</summary>
	public Script.CFlags Flags { get; } = new();

	/// <summary>The weather over it, made again every hour: <c>docs/mechanics/weather.md</c>.</summary>
	public CWeather Weather { get; } = new();

	/// <summary>
	/// The temperature its weather starts from: <c>climate.bmp</c>'s palette index under its unit point, less 100, by
	/// 0.150 of a degree, and its map terrain's <c>temperature</c> (<c>weather.md</c>, section 1).
	/// </summary>
	public CFixedPoint BaseTemperature { get; set; }

	/// <summary>
	/// <c>climate.bmp</c>'s palette index under its unit point, which <see cref="BaseTemperature"/> is made from and which
	/// names its climate in an enhanced game's <c>map/openhoi_climates.txt</c> (<c>weather.md</c>, section 1a).
	/// </summary>
	public int ClimateIndex { get; set; }

	/// <summary>
	/// In an enhanced game whose mod blends its climates, the temperatures it is pulled toward, blended from the climates
	/// about it; made at load and never saved (<see cref="Weather.CClimateBlend"/>). None for its own climate's.
	/// </summary>
	public Weather.CClimateTemperatures? ClimateTemperatures { get; set; }

	/// <summary>Its climate's figures of the day, kept by <see cref="Weather.CClimateDays"/>; never saved.</summary>
	internal Weather.CClimateDayKept? ClimateDay { get; set; }

	/// <summary>Whether its unit point is in the northern half of the map, which decides its seasons and which way its fronts curve.</summary>
	public bool IsNorthern { get; init; }

	/// <summary>Its season, 1 to 5, made again each day; 3 all year south of about 19 degrees north (<c>weather.md</c>, section 1).</summary>
	public int Climate { get; set; }

	/// <summary>Whether it was night here when its weather was last made.</summary>
	public bool IsNight { get; set; }

	/// <summary>The weather front over it this hour, or none.</summary>
	public CWeatherFront? WeatherFront { get; set; }

	/// <summary>Which of the original's seven pictures its weather shows: <c>weather.md</c>, section 6.</summary>
	public EWeatherPicture WeatherPicture { get; set; }

	/// <summary>What <see cref="LastConvoyAttackHour"/> is for water no convoy was attacked in.</summary>
	public const long NoConvoyAttack = long.MinValue;

	/// <summary>
	/// A sea province: the hour a raid last fought a convoy here. For a day after, a
	/// fleet here is the easier to sight. See <c>docs/mechanics/navalmissions.md</c>,
	/// section 9.
	/// </summary>
	public long LastConvoyAttackHour { get; set; } = NoConvoyAttack;

	/// <summary>
	/// The days in a row it has drawn on no depot - counted up each day it draws on none, a province nobody owns among
	/// them, and set to nought on a day it draws on one; <c>on_encirclement</c> and the condition of the name read it. See
	/// <c>docs/mechanics/supply.md</c>, section 18.
	/// </summary>
	public int OutOfSupplyDays { get; set; }

	/// <summary>
	/// The days in a row its holder has had it encircled, on no supply depot and with no working port in its area, in an enhanced game:
	/// see <see cref="CCutOffProvinces"/>. Unlike <see cref="OutOfSupplyDays"/> it begins again with every new holder, and a
	/// load leaves it as it was.
	/// </summary>
	public int DaysEncircled { get; set; }

	/// <summary>The days in a row its holder has had it sieged, in an enhanced game: see <see cref="CCutOffProvinces"/>.</summary>
	public int DaysSieged { get; set; }

	/// <summary>
	/// How much of a building there is here that is in working order: its current level,
	/// which is under its maximum only while it is damaged. It is what the province's
	/// modifier is made from. See <c>docs/mechanics/bombing.md</c>, sections 7 and 11.
	/// </summary>
	public CFixedPoint BuildingLevel(CBuilding building)
	{
		return building.Index < _buildingLevels.Length ? _buildingLevels[building.Index] : CFixedPoint.Zero;
	}

	/// <summary>How much of a building has been built here, damaged or not: what repair brings it back to.</summary>
	public CFixedPoint BuildingMaxLevel(CBuilding building)
	{
		return building.Index < _buildingMaxLevels.Length ? _buildingMaxLevels[building.Index] : CFixedPoint.Zero;
	}

	/// <summary>Sets how much of a building has been built here, all of it in working order.</summary>
	public void SetBuildingLevel(CBuilding building, CFixedPoint level)
	{
		if (building.Index >= _buildingLevels.Length)
		{
			System.Array.Resize(ref _buildingLevels, building.Index + 1);
		}
		if (building.Index >= _buildingMaxLevels.Length)
		{
			System.Array.Resize(ref _buildingMaxLevels, building.Index + 1);
		}
		_buildingLevels[building.Index] = level;
		_buildingMaxLevels[building.Index] = level;
		// What is built here counts in the game's changes (CCountryFacts asks whether a country has a harbour).
		_handChanges?.AddBuilt(building.Index);
	}

	/// <summary>
	/// Sets how much of a building has been built here and leaves what works of it, held to what is built now - as a
	/// finished building line raises it (<c>docs/mechanics/buildinglines.md</c>, section 5).
	/// </summary>
	public void SetBuildingMaxLevel(CBuilding building, CFixedPoint level)
	{
		CFixedPoint working = BuildingLevel(building);
		SetBuildingLevel(building, level);
		_buildingLevels[building.Index] = working > level ? level : working;
	}

	/// <summary>
	/// Sets how much of a building is in working order, between nothing and what has
	/// been built. Damage and repair go through here, and where the level moves the
	/// province is marked for its modifier to be made again within the hour.
	/// </summary>
	public void SetBuildingCurrentLevel(CBuilding building, CFixedPoint level)
	{
		CFixedPoint most = BuildingMaxLevel(building);
		if (building.Index >= _buildingLevels.Length)
		{
			System.Array.Resize(ref _buildingLevels, building.Index + 1);
		}
		CFixedPoint set = level < CFixedPoint.Zero ? CFixedPoint.Zero : level > most ? most : level;
		if (set != _buildingLevels[building.Index])
		{
			BuildingMoved = true;
		}
		_buildingLevels[building.Index] = set;
	}

	/// <summary>
	/// Whether a building's working level has moved since its modifier was last made: the original's "changed" byte on
	/// each building, which the hour's look at the province asks and the rebuild clears
	/// (<c>docs/mechanics/modifiers.md</c>, section 3).
	/// </summary>
	public bool BuildingMoved { get; set; }

	/// <summary>
	/// Whether its port is blockaded: an enemy unit, neither fighting nor falling back, in the port's sea province as its
	/// controller was last set - worked out then and at no other time, and not saved (<c>docs/mechanics/modifiers.md</c>,
	/// section 3; <see cref="CBlockade"/>). A change counts in the game's <see cref="CHandChanges.BlockadeCount"/>.
	/// </summary>
	public bool Blockaded
	{
		get => _blockaded;
		set
		{
			if (_blockaded != value)
			{
				_blockaded = value;
				_handChanges?.AddBlockade();
			}
		}
	}

	private bool _blockaded;

	/// <summary>
	/// The <c>radar_level</c> of its modifier as its radar was last told to its controller's list of radar provinces,
	/// by the rebuild's step 13 or a change of controller; nought on a new or loaded game, and not saved
	/// (<c>docs/mechanics/modifiers.md</c>, section 3; <see cref="Intelligence.CRadarProvinces"/>).
	/// </summary>
	public CFixedPoint RadarLevelApplied { get; set; }

	/// <summary>Every province within two edges, as <see cref="CNearProvinces"/> worked it out; null until asked for.</summary>
	internal List<int>? NearProvinces { get; set; }

	/// <summary>
	/// Its revolt risk, the accumulator, in thousandths of a point: moved by the day's step while its holder is at war
	/// with its owner, never below nought (<c>docs/mechanics/revolt.md</c>, section 3).
	/// </summary>
	public CFixedPoint RevoltRisk { get; set; }

	/// <summary>The suppression in and around it, worked out once a day (<c>docs/mechanics/revolt.md</c>, section 2).</summary>
	public CFixedPoint Suppression { get; set; }

	/// <summary>
	/// The last day the rebels took it with a capture's consequences, as its history keeps it - what a faction's
	/// independence counts from - or none (<c>docs/mechanics/rebels.md</c>, section 12).
	/// </summary>
	public CDate? RebelsTook { get; set; }

	/// <summary>
	/// The rebel type and size its history's <c>revolt</c> gives it, carried out as a new game is entered; none
	/// (<c>docs/mechanics/rebels.md</c>, section 8).
	/// </summary>
	public string? RevoltType { get; set; }

	public int RevoltSize { get; set; }

	/// <summary>Whose its underground is, where it has one (<c>docs/mechanics/undergrounds.md</c>, section 1).</summary>
	public CCountryTag? UndergroundOwner
	{
		get => _undergroundOwner;
		set
		{
			_undergroundOwner = value;
			_handChanges?.AddUnderground();
		}
	}

	private CCountryTag? _undergroundOwner;

	/// <summary>
	/// What its underground does: 0 raise partisans, 1 spread, 2 build up strength - 2 until set, and never reset, so a
	/// new underground takes up the last action set here.
	/// </summary>
	public int UndergroundAction { get; set; } = Revolts.CUndergrounds.BuildUp;

	/// <summary>
	/// The number of the theatre it was last put in, its holder's AI's; 0 for none. A theatre since dropped leaves it
	/// naming nothing (<c>docs/mechanics/theatres.md</c>).
	/// </summary>
	public int TheatreId { get; set; }

	/// <summary>Ids of the provinces this one touches, ascending. Filled from the map.</summary>
	public IReadOnlyList<int> Neighbours { get; set; } = System.Array.Empty<int>();

	/// <summary>
	/// The ways out of the province, in the order the original holds them, which is the
	/// order a route is searched in. Filled from the map, and never changed after.
	///
	/// An array and not a read-only list because a <c>foreach</c> over an interface makes an enumerator each time, and
	/// this is walked in nearly every pass: it was a tenth of everything the simulation allocated (2026-11-04).
	/// </summary>
	public CProvinceEdge[] Edges { get; set; } = System.Array.Empty<CProvinceEdge>();

	/// <summary>The way to a neighbour, or null when the two are not joined.</summary>
	public CProvinceEdge? EdgeTo(int neighbour)
	{
		foreach (CProvinceEdge edge in Edges)
		{
			if (edge.To == neighbour)
			{
				return edge;
			}
		}
		return null;
	}

	public override string ToString()
	{
		return $"{Id} ({Name})";
	}
}
