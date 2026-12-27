using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The window of a country's stockpile of units and the button that brings it up, both declared by a mod: the names of
/// their elements, and what their lines and tooltips say. See <c>docs/mechanics/unitstockpile.md</c>, section 10.
/// </summary>
public static class CStockpileText
{
	/// <summary>The button on the screen, a window of its own at the place its file gives it.</summary>
	public const string ButtonWindowName = "openhoi_stockpile_button";
	public const string OpenButton = "open_stockpile";
	public const string OpenTipKey = "OPENHOI_STOCKPILE_OPEN";

	public const string WindowName = "openhoi_stockpile_window";
	public const string CloseButton = "closebutton";

	/// <summary>The three services: the button of each, and the mark shown on the one that is up.</summary>
	public static readonly (EUnitKind Kind, string Button, string Mark, string Key)[] Tabs =
	{
		(EUnitKind.Division, "tab_land", "tab_land_mark", "OPENHOI_STOCKPILE_LAND"),
		(EUnitKind.Air, "tab_air", "tab_air_mark", "OPENHOI_STOCKPILE_AIR"),
		(EUnitKind.Navy, "tab_naval", "tab_naval_mark", "OPENHOI_STOCKPILE_NAVAL"),
	};

	/// <summary>The service's depots, over its categories; one is always the one shown.</summary>
	public const string DepotList = "depot_list";
	public const string DepotEntryName = "openhoi_stockpile_depot";
	public const string DepotTipKey = "OPENHOI_STOCKPILE_DEPOT_TIP";

	/// <summary>Said of units in no depot the country may use: they wait for one.</summary>
	public const string NoDepotKey = "OPENHOI_STOCKPILE_NO_DEPOT";
	public const string NoDepotTipKey = "OPENHOI_STOCKPILE_NO_DEPOT_TIP";

	/// <summary>What the months take, as the country's script has set it, <c>$STRENGTH$</c> and <c>$EXPERIENCE$</c>; or that they take nothing.</summary>
	public const string LossText = "monthly_loss";
	public const string LossKey = "OPENHOI_STOCKPILE_LOSS";
	public const string NoLossKey = "OPENHOI_STOCKPILE_NO_LOSS";

	public const string CategoryList = "category_list";
	public const string UnitList = "unit_list";
	public const string ChosenList = "chosen_list";

	/// <summary>Shown over the middle list while the depot has nothing stored, or the service no depot.</summary>
	public const string EmptyText = "empty";
	public const string EmptyKey = "OPENHOI_STOCKPILE_EMPTY";

	/// <summary>How many are chosen, over the most a division may have for brigades.</summary>
	public const string ChosenCount = "chosen_count";

	/// <summary>The tick that deploys the brigades as one division, its words, and what both say; none of it for ships and aircraft.</summary>
	public const string DivisionTick = "as_division";
	public const string DivisionLabel = "as_division_label";
	public const string DivisionTipKey = "OPENHOI_STOCKPILE_AS_DIVISION_TIP";

	public const string DeployButton = "deploy";
	public const string DeployTipKey = "OPENHOI_STOCKPILE_DEPLOY_TIP";

	/// <summary>Said with units chosen that their depot cannot give out now.</summary>
	public const string DeployNotKey = "OPENHOI_STOCKPILE_DEPLOY_NOT";

	/// <summary>A line of the left list: its button, its text, and the mark of the one the middle list is narrowed to.</summary>
	public const string CategoryEntryName = "openhoi_stockpile_category";
	public const string CategoryMark = "selected_mark";
	public const string CategoryTipKey = "OPENHOI_STOCKPILE_CATEGORY_TIP";

	/// <summary>A line of the middle list and of the right one.</summary>
	public const string UnitEntryName = "openhoi_stockpile_unit";
	public const string ChosenEntryName = "openhoi_stockpile_chosen";
	public const string AddTipKey = "OPENHOI_STOCKPILE_ADD_TIP";
	public const string RemoveTipKey = "OPENHOI_STOCKPILE_REMOVE_TIP";

	/// <summary>In every line.</summary>
	public const string SelectButton = "select";
	public const string NameText = "name";
	public const string StrengthText = "strength";

	/// <summary>What the mouse over a unit says, its figures put in.</summary>
	public const string UnitTipKey = "OPENHOI_STOCKPILE_UNIT";

	/// <summary>
	/// The variables of an event's text that tell of the player's own depots and of what the months take, so that a mod's guide
	/// can show both (<see cref="Events.CEventText"/>).
	/// </summary>
	public const string DepotsVariable = "OPENHOI_STOCKPILE_DEPOTS";
	public const string LossVariable = "OPENHOI_STOCKPILE_LOSS";

	/// <summary>The variable of the port strikes on the player's stored ships he is being told of: each depot, by whom, and the ships hit.</summary>
	public const string RaidVariable = "OPENHOI_STOCKPILE_RAID";

	/// <summary>The most ships a report names for one depot, the rest being counted: an event's window has room for no more.</summary>
	public const int MostShipsNamed = 12;

	private static readonly (EUnitKind Kind, string Key)[] DepotHeads =
	{
		(EUnitKind.Division, "OPENHOI_STOCKPILE_DEPOTS_LAND"), (EUnitKind.Air, "OPENHOI_STOCKPILE_DEPOTS_AIR"),
		(EUnitKind.Navy, "OPENHOI_STOCKPILE_DEPOTS_NAVAL"),
	};

	/// <summary>A depot's line: its province with how many units of the service it has.</summary>
	public static string Depot(Func<string, string> localise, CGameState state, int province, int count)
	{
		return (province == 0 ? localise(NoDepotKey) : state.Province(province).Name) + " (" + count.ToString(CultureInfo.InvariantCulture) + ")";
	}

	/// <summary>What the months take from a country's stored units.</summary>
	public static string Loss(Func<string, string> localise, CCountry country)
	{
		CFixedPoint strength = CUnitStockpile.StrengthLost(country), experience = CUnitStockpile.ExperienceLost(country);
		return strength == CFixedPoint.Zero && experience == CFixedPoint.Zero ? localise(NoLossKey)
			: CTextTemplate.Fill(localise(LossKey), ("STRENGTH", Figure(strength)), ("EXPERIENCE", Figure(experience)));
	}

	private static string Figure(CFixedPoint value) => CNumberText.Format(value, value.Raw % CFixedPoint.Scale == 0 ? 0 : 1);

	/// <summary>
	/// Every depot of a country by its service, under a head for each: its province, its region and how many units are in it,
	/// or who holds it; and that there is none.
	/// </summary>
	public static string Depots(Func<string, string> localise, CGameState state, CCountry country)
	{
		var text = new StringBuilder();
		foreach ((EUnitKind kind, string head) in DepotHeads)
		{
			text.Append(text.Length == 0 ? "" : "\n").Append(localise(head)).Append('\n');
			bool any = false;
			EUnitBranch service = CUnitDepots.Service(kind);
			foreach ((int id, CCountryTag made) in state.UnitDepots)
			{
				CProvince province = state.Province(id);
				if (made != country.Tag || !CUnitDepots.IsBuilt(state, province, service))
				{
					continue;
				}
				any = true;
				bool ours = province.Controller == country.Tag;
				int count = country.StoredUnits.Count(unit => CUnitDepots.Service(unit.Kind) == service && unit.Location == id);
				text.Append(CTextTemplate.Fill(localise(ours ? "OPENHOI_STOCKPILE_DEPOT_LINE" : "OPENHOI_STOCKPILE_DEPOT_LOST"),
					("DEPOT", province.Name), ("NUM", count.ToString(CultureInfo.InvariantCulture)),
					("REGION", province.Regions.Count > 0 && province.Regions[0] < state.Regions.Count ? localise(state.Regions[province.Regions[0]].Name) : ""),
					("COUNTRY", state.Country(province.Controller)?.Name ?? ""))).Append('\n');
			}
			if (!any)
			{
				text.Append(localise("OPENHOI_STOCKPILE_DEPOTS_NONE")).Append('\n');
			}
		}
		return text.ToString().TrimEnd('\n');
	}

	/// <summary>
	/// The raids on a country's depots it was told of last: under each depot with the bombers' countries the ships hit, those
	/// that lost the most first, with their strength before and after or that they are sunk.
	/// </summary>
	public static string Raids(Func<string, string> localise, CGameState state, CCountry country)
	{
		var text = new StringBuilder();
		foreach (CDepotRaid raid in CDepotRaids.Told(state, country.Tag))
		{
			text.Append(text.Length == 0 ? "" : "\n").Append(CTextTemplate.Fill(localise("OPENHOI_STOCKPILE_RAID_PLACE"),
				("DEPOT", state.Province(raid.Province).Name),
				("COUNTRY", string.Join(", ", raid.Attackers.Select(tag => state.Country(tag)?.Name ?? tag.Value))))).Append('\n');
			foreach (CDepotRaidHit hit in raid.Hits.OrderBy(hit => !hit.IsSunk).ThenByDescending(hit => Share(hit.Ship, hit.Before - hit.After).Raw)
				.Take(MostShipsNamed))
			{
				text.Append(CTextTemplate.Fill(localise(hit.IsSunk ? "OPENHOI_STOCKPILE_RAID_SUNK" : "OPENHOI_STOCKPILE_RAID_SHIP"),
					("NAME", hit.Ship.Name), ("TYPE", localise(hit.Ship.Type.Key)),
					("BEFORE", CNumberText.Format(Share(hit.Ship, hit.Before), 1) + "%"),
					("AFTER", CNumberText.Format(Share(hit.Ship, hit.After), 1) + "%"))).Append('\n');
			}
			if (raid.Hits.Count > MostShipsNamed)
			{
				text.Append(CTextTemplate.Fill(localise("OPENHOI_STOCKPILE_RAID_MORE"),
					("NUM", (raid.Hits.Count - MostShipsNamed).ToString(CultureInfo.InvariantCulture)))).Append('\n');
			}
		}
		return text.ToString().TrimEnd('\n');
	}

	/// <summary>A strength in per cent of the ship's full one.</summary>
	private static CFixedPoint Share(CSubUnit ship, CFixedPoint strength)
	{
		long full = ship.Stats[CSubUnitType.MaxStrength].Raw;
		return full <= 0 ? CFixedPoint.Zero : new CFixedPoint(strength.Raw * 100 * CFixedPoint.Scale / full);
	}

	/// <summary>The deploy button's tooltip, <c>$DEPOT$</c> the province; and why it is not possible, with units chosen that cannot come.</summary>
	public static CTooltip DeployTooltip(Func<string, string> localise, CGameState state, CStockpileDesign design)
	{
		string depot = design.Depot == 0 ? localise(NoDepotKey) : state.Province(design.Depot).Name;
		return new CTooltip
		{
			Text = CTextTemplate.Fill(localise(DeployTipKey), ("DEPOT", depot))
				+ (design.Chosen().Count > 0 && !design.MayDeploy ? "\n\n" + localise(DeployNotKey) : ""),
		};
	}

	/// <summary>
	/// The province view's part that tells which depots a province has, put into <c>province_view</c>: a sign for each
	/// service, shown where there is such a depot.
	/// </summary>
	public const string SignsWindowName = "openhoi_province_depots";
	public static readonly (EUnitBranch Service, string Sign)[] DepotSigns =
	{
		(EUnitBranch.Land, "depot_land"), (EUnitBranch.Air, "depot_air"), (EUnitBranch.Naval, "depot_naval"),
	};

	/// <summary>A sign's tooltip: the depot, whose it is, and how many units its country stores there, for that country alone.</summary>
	public static CTooltip DepotSign(Func<string, string> localise, CGameState state, CCountry viewer, CProvince province, EUnitBranch service)
	{
		CBuilding? depot = null;
		foreach (CBuilding building in state.Buildings)
		{
			if (building.Stores == service && province.BuildingMaxLevel(building) > CFixedPoint.Zero)
			{
				depot = building;
			}
		}
		if (depot is null || !state.UnitDepots.TryGetValue(province.Id, out CCountryTag made) || state.Country(made) is not { } country)
		{
			return CTooltip.Empty;
		}
		string text = CTextTemplate.Fill(localise("OPENHOI_STOCKPILE_DEPOT_OF"), ("DEPOT", localise(depot.Key)), ("COUNTRY", country.Name));
		if (country == viewer)
		{
			int count = country.StoredUnits.Count(unit => unit.Location == province.Id && CUnitDepots.Service(unit.Kind) == service);
			text += "\n" + CTextTemplate.Fill(localise("OPENHOI_STOCKPILE_DEPOT_COUNT"), ("NUM", count.ToString(CultureInfo.InvariantCulture)));
		}
		return new CTooltip { Text = text };
	}

	/// <summary>A category's line, <c>7 Medium Artillery</c>.</summary>
	public static string Category(Func<string, string> localise, CSubUnitType type, int count)
	{
		return count.ToString(CultureInfo.InvariantCulture) + " " + localise(type.Key);
	}

	/// <summary>A tab's words with how many of its service are stored.</summary>
	public static string Tab(Func<string, string> localise, string key, int count)
	{
		return CTextTemplate.Fill(localise(key), ("NUM", count.ToString(CultureInfo.InvariantCulture)));
	}

	/// <summary>How many are chosen: <c>3/5</c> for brigades, <c>3</c> for ships and wings.</summary>
	public static string Chosen(CStockpileDesign design)
	{
		string chosen = design.Chosen().Count.ToString(CultureInfo.InvariantCulture);
		return design.Kind == EUnitKind.Division ? chosen + "/" + design.MostBrigades.ToString(CultureInfo.InvariantCulture) : chosen;
	}

	/// <summary>What a stored unit is called: a headquarters by its own name, which it comes back with, any other by its brigade's.</summary>
	public static string Name(CSubUnit brigade)
	{
		return brigade.Unit is { } unit && CUnitStockpile.IsHeadquarters(unit) && unit.Name.Length > 0 ? unit.Name : brigade.Name;
	}

	/// <summary>What is left of a stored brigade's equipment, as a share of all of it.</summary>
	public static string Strength(CSubUnit brigade)
	{
		long full = brigade.Stats[CSubUnitType.MaxStrength].Raw;
		return (full <= 0 ? 0 : brigade.Strength.Raw * 100 / full).ToString(CultureInfo.InvariantCulture) + "%";
	}

	/// <summary>The tooltip of the division's tick, <c>$MAX$</c> the most brigades a division may have.</summary>
	public static CTooltip DivisionTooltip(Func<string, string> localise, CStockpileDesign design)
	{
		return new CTooltip { Text = CTextTemplate.Fill(localise(DivisionTipKey), ("MAX", design.MostBrigades.ToString(CultureInfo.InvariantCulture))) };
	}

	/// <summary>
	/// A stored unit: its name, type and model, what it keeps of its strength and experience, the figures its card has of
	/// its type but for those that are nought, and the technologies it has; and what a press does.
	/// </summary>
	public static CTooltip Unit(Func<string, string> localise, Func<string, string?> find, CGameState state, CCountry country, CSubUnit brigade,
		string pressKey)
	{
		var stats = new StringBuilder();
		// The card's own first three lines are a title, the strength in men and the experience.
		foreach ((string label, string value) in CBrigadeCardText.Rows(localise, find, state, country, brigade).Skip(3))
		{
			if (label.Length == 0)
			{
				break;
			}
			if (value.Any(letter => letter is >= '1' and <= '9'))
			{
				stats.Append(label.TrimEnd(':', ' ')).Append(": §Y").Append(value).Append("§W\n");
			}
		}
		string none = "§Y" + localise("NO") + "§W";
		IEnumerable<string> equipment = CBrigadeTooltips.Equipment(localise, find, state, country, brigade)
			.Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(line => !line.EndsWith(none, StringComparison.Ordinal));
		string type = localise(brigade.Type.Key);
		string? model = CBrigadeTooltips.ModelLabel(localise, find, state, country, brigade);
		return new CTooltip
		{
			Text = CTextTemplate.Fill(localise(UnitTipKey), ("NAME", Name(brigade)), ("TYPE", model is null || model == type ? type : type + " (" + model + ")"),
				("STRENGTH", Strength(brigade)), ("EXPERIENCE", CNumberText.Format(CBrigadeCardText.Experience(state, brigade), 1)),
				("LOSS", Loss(localise, country)), ("STATS", stats.ToString().TrimEnd('\n')), ("EQUIPMENT", string.Join('\n', equipment)))
				+ "\n\n" + localise(pressKey),
		};
	}
}
