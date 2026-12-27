using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// An enhanced game's button that sends the selected units to the stockpile (<c>docs/mechanics/unitstockpile.md</c>,
/// section 9): a window the mod declares for each of the two panels, which the engine puts into the status of a single
/// unit and into the panel of several. What it says of them, and which of them may go.
/// </summary>
public sealed class CStockpileSendButton
{
	/// <summary>Put into <c>sup_unit_status</c>, its corner measured from that window's.</summary>
	public const string SingleWindowName = "openhoi_stockpile_send";

	/// <summary>Put into <c>multi_unitpanel</c>.</summary>
	public const string SeveralWindowName = "openhoi_stockpile_send_all";

	/// <summary>The button in either.</summary>
	public const string ButtonName = "send_to_stockpile";

	/// <summary>What a press does with one unit, and with several: <c>$NUM$</c> of <c>$ALL$</c> may go.</summary>
	public const string SingleTipKey = "OPENHOI_STOCKPILE_SEND";
	public const string SeveralTipKey = "OPENHOI_STOCKPILE_SEND_ALL";

	/// <summary>Which units may go, said of several where some may not.</summary>
	public const string RulesKey = "OPENHOI_STOCKPILE_RULES";

	private static readonly Dictionary<EStockpileRefusal, string> Refusals = new()
	{
		[EStockpileRefusal.Kind] = "OPENHOI_STOCKPILE_NOT_KIND",
		[EStockpileRefusal.Theatre] = "OPENHOI_STOCKPILE_NOT_THEATRE",
		[EStockpileRefusal.Type] = "OPENHOI_STOCKPILE_NOT_TYPE",
		[EStockpileRefusal.Fighting] = "OPENHOI_STOCKPILE_NOT_FIGHTING",
		[EStockpileRefusal.Aboard] = "OPENHOI_STOCKPILE_NOT_ABOARD",
		[EStockpileRefusal.Carrying] = "OPENHOI_STOCKPILE_NOT_CARRYING",
		[EStockpileRefusal.Agent] = "OPENHOI_STOCKPILE_NOT_AI",
		[EStockpileRefusal.Place] = "OPENHOI_STOCKPILE_NOT_PLACE",
		[EStockpileRefusal.AirGroups] = "OPENHOI_STOCKPILE_NOT_AIR_GROUPS",
	};

	/// <summary>Said in the place of <see cref="EStockpileRefusal.Place"/>'s where the country has no depot of the service.</summary>
	public const string NoDepotKey = "OPENHOI_STOCKPILE_NO_DEPOTS";

	private readonly Func<string, string> _localise;
	private readonly CGameState _state;
	private readonly CCountry _country;

	public CStockpileSendButton(Func<string, string> localise, CGameState state, CCountry country)
	{
		_localise = localise;
		_state = state;
		_country = country;
	}

	/// <summary>Why a unit may not go, or that it may.</summary>
	public EStockpileRefusal WhyNot(CUnit unit) => CUnitStockpile.WhyNot(unit, _state);

	/// <summary>Those of several units that may go, in their order.</summary>
	public List<CUnit> Sendable(IEnumerable<CUnit> units)
	{
		var sendable = new List<CUnit>();
		foreach (CUnit unit in units)
		{
			if (unit.Owner == _country.Tag && WhyNot(unit) == EStockpileRefusal.None)
			{
				sendable.Add(unit);
			}
		}
		return sendable;
	}

	public CTooltip Tooltip(CUnit unit)
	{
		EStockpileRefusal why = WhyNot(unit);
		return new CTooltip { Text = _localise(SingleTipKey) + (why == EStockpileRefusal.None ? "" : "\n\n" + Refusal(unit, why)) };
	}

	/// <summary>Why it may not go; of a type refused with <c>$BRIGADE$</c>, the first of it, and of the wrong place with
	/// <c>$DEPOTS$</c>, the depots it could go from.</summary>
	private string Refusal(CUnit unit, EStockpileRefusal why)
	{
		if (why == EStockpileRefusal.Type)
		{
			return CTextTemplate.Fill(_localise(Refusals[why]), ("BRIGADE", CUnitDepots.Refused(_state, unit)!.Name));
		}
		if (why != EStockpileRefusal.Place)
		{
			return _localise(Refusals[why]);
		}
		List<int> depots = CUnitDepots.Usable(_state, _country, CUnitDepots.Service(unit.Kind));
		return depots.Count == 0 ? _localise(NoDepotKey)
			: CTextTemplate.Fill(_localise(Refusals[why]), ("DEPOTS", string.Join(", ", depots.ConvertAll(province => _state.Province(province).Name))));
	}

	public CTooltip Tooltip(IReadOnlyCollection<CUnit> units)
	{
		int may = Sendable(units).Count;
		return new CTooltip
		{
			Text = CTextTemplate.Fill(_localise(SeveralTipKey), ("NUM", may.ToString(CultureInfo.InvariantCulture)),
				("ALL", units.Count.ToString(CultureInfo.InvariantCulture))) + (may == units.Count ? "" : "\n\n" + _localise(RulesKey)),
		};
	}
}
