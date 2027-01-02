using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the map and the convoy windows say of a country's own convoys: every line a key of the mod's, a key it has no
/// text for shown as it stands. See <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public static class COwnConvoyText
{
	/// <summary>The windows, all the mod's: nothing of this is on the screen of one that declares none.</summary>
	public const string ToolsName = "openhoi_convoy_tools";
	public const string MapName = "openhoi_convoy_map";
	public const string SettingsPartName = "openhoi_convoy_settings";
	public const string DetailsPartName = "openhoi_convoy_own";
	public const string MarkName = "openhoi_convoy_mark";

	private const string Prefix = "OPENHOI_CONVOY_";

	/// <summary>The four goods a resource convoy is for, as the production screen orders them.</summary>
	private static readonly EGoods[] Resources = { EGoods.Energy, EGoods.Metal, EGoods.RareMaterials, EGoods.CrudeOil };

	/// <summary>A control's words, and with <c>_TIP</c> after the name what it says in a tooltip.</summary>
	public static string Say(Func<string, string> localise, string name) => localise(Prefix + name);

	/// <summary>Whether the mod has a text of that name; without one its key comes back as it is.</summary>
	public static bool IsWorded(Func<string, string> localise, string name) => Say(localise, name) is { Length: > 0 } said && said != Prefix + name;

	public static CTooltip Tip(Func<string, string> localise, string name) => new() { Text = Say(localise, name + "_TIP") };

	private static string Number(long number) => number.ToString(CultureInfo.InvariantCulture);

	private static string Fill(Func<string, string> localise, string name, params (string Key, string Value)[] values) =>
		CTextTemplate.Fill(Say(localise, name), values);

	// --- the map ---

	/// <summary>The head of the strip over the map while a convoy is shown.</summary>
	public static string Title(Func<string, string> localise, CGameState state, CConvoyDrawing drawing) =>
		drawing.Shown is { } convoy ? Way(localise, state, convoy.Start, convoy.End) : "";

	/// <summary>The line in the bar of the tools: what a click does now, with a start taken after where from. Nothing where a strip under it speaks.</summary>
	public static string Next(Func<string, string> localise, CGameState state, CConvoyDrawing drawing) => drawing.Stage switch
	{
		EConvoyDrawing.Shown or EConvoyDrawing.Seas => "",
		EConvoyDrawing.PickEnd => Fill(localise, "FROM", ("FROM", state.Province(drawing.Start).Name)) + " " + Hint(localise, state, drawing),
		_ => Hint(localise, state, drawing),
	};

	/// <summary>What to do next, or of a convoy shown how it stands.</summary>
	public static string Hint(Func<string, string> localise, CGameState state, CConvoyDrawing drawing) => drawing.Stage switch
	{
		EConvoyDrawing.PickStart => Say(localise, drawing.Lit.Count == 0 ? "PICK_NOTHING" : "PICK_START"),
		EConvoyDrawing.PickEnd when drawing.Lit.Count == 0 => Say(localise, "PICK_NO_END"),
		EConvoyDrawing.PickEnd => Say(localise, drawing.StartAt(drawing.Start).Supplies ? "PICK_END_SUPPLIES" : "PICK_END_RESOURCES"),
		EConvoyDrawing.Shown when drawing.Shown is { } convoy => Standing(localise, state, convoy),
		EConvoyDrawing.Remove => Say(localise, drawing.Pickable.Count == 0 ? "REMOVE_NOTHING" : "REMOVE_PICK"),
		EConvoyDrawing.Browse => Say(localise, CConvoyDrawing.IsOffered(state) ? "BROWSE" : "BROWSE_SEAS"),
		_ => "",
	};

	/// <summary>
	/// A convoy pointed at: its way, its ships and why it stands still; with the tool that takes convoys away what a click
	/// does; and how many more are at the same place.
	/// </summary>
	public static string AtConvoy(Func<string, string> localise, CGameState state, CConvoyDrawing drawing, CConvoy convoy, int more)
	{
		var lines = new List<string> { "§Y" + Way(localise, state, convoy.Start, convoy.End) + "§!", Say(localise, Kind(convoy)), Standing(localise, state, convoy) };
		if (drawing.Stage == EConvoyDrawing.Remove)
		{
			lines.Add("§R" + Say(localise, "REMOVE_CLICK") + "§!");
			if (CConvoyDrawing.IsSeenTo(state, convoy))
			{
				lines.Add(Say(localise, "REMOVE_AUTOMATIC"));
			}
		}
		if (more > 0)
		{
			lines.Add(Fill(localise, drawing.Stage == EConvoyDrawing.Remove ? "MORE_HERE" : "MORE_HERE_CLICK", ("NUM", Number(more))));
		}
		return string.Join("\n", lines);
	}

	private static string Kind(CConvoy convoy) => convoy.IsTrade || convoy.IsLendLease ? "KIND_TRADE" : convoy.IsSupply ? "KIND_SUPPLIES" : "KIND_RESOURCES";

	/// <summary>The tooltip of the button that takes the convoy shown away: what it does, or why it may not be.</summary>
	public static CTooltip RemovalTip(Func<string, string> localise, CGameState state, CConvoy convoy) => new()
	{
		Text = CConvoyDrawing.MayRemove(state, convoy) switch
		{
			EConvoyRemoval.Anothers => Say(localise, "NO_ANOTHERS"),
			EConvoyRemoval.Automatic => Say(localise, "REMOVE_NOT_OWN"),
			_ => Say(localise, "REMOVE_THIS_TIP") + (CConvoyDrawing.IsSeenTo(state, convoy) ? "\n" + Say(localise, "REMOVE_AUTOMATIC") : ""),
		},
	};

	/// <summary>What is said of a convoy just taken away.</summary>
	public static string Removed(Func<string, string> localise, CGameState state, CConvoy convoy) =>
		"§G" + Fill(localise, "REMOVED", ("WAY", Way(localise, state, convoy.Start, convoy.End))) + "§!";

	/// <summary>A convoy by its two harbours.</summary>
	public static string Way(Func<string, string> localise, CGameState state, int from, int to) =>
		Fill(localise, "WAY", ("FROM", state.Province(from).Name), ("TO", state.Province(to).Name));

	/// <summary>What is said of a convoy just made, over what to do next.</summary>
	public static string Made(Func<string, string> localise, CGameState state, CConvoyLook look) =>
		"§G" + Fill(localise, "MADE", ("WAY", Way(localise, state, look.From, look.To))) + "§!";

	/// <summary>A convoy's ships, whose it is, and why it stands still or sails empty where it does.</summary>
	public static string Standing(Func<string, string> localise, CGameState state, CConvoy convoy)
	{
		string line = Fill(localise, "ON_IT", ("TRA", CConvoyWindowText.TransportsValue(state, convoy)), ("ESC", Number(convoy.Escorts)))
			+ "  " + Whose(localise, state, convoy);
		CConvoyStop stop = CConvoyStop.Of(state, CSupplyNetworks.Refresh(state), convoy);
		return Stopped(localise, state, convoy, stop) is { } stopped ? line + "\n" + Coloured(stop, stopped) : line;
	}

	/// <summary>Why it does not sail in red; why it sails empty, which is nothing wrong with it, in yellow.</summary>
	private static string Coloured(CConvoyStop stop, string why) => (stop.IsEmptyOnly ? "§Y" : "§R") + why + "§!";

	private static string Whose(Func<string, string> localise, CGameState state, CConvoy convoy)
	{
		if (convoy.IsTrade || convoy.IsLendLease)
		{
			return Say(localise, "IS_ANOTHERS");
		}
		return COwnConvoys.IsOwn(state, convoy) ? "§Y" + Say(localise, "IS_OWN") + "§!" : Say(localise, "IS_AUTOMATIC");
	}

	/// <summary>What the pointer says over the map: of a harbour one may start from what would sail, of one it may go to what the convoy would be, and of any other why not.</summary>
	public static string AtPointer(Func<string, string> localise, CGameState state, CCountry country, CConvoyDrawing drawing, int harbour, CConvoyLook? look)
	{
		if (harbour == 0 || drawing.Stage is not (EConvoyDrawing.PickStart or EConvoyDrawing.PickEnd))
		{
			return "";
		}
		CProvince port = state.Province(harbour);
		if (drawing.Stage == EConvoyDrawing.PickStart)
		{
			(bool supplies, EOwnConvoyRefusal refusal) = drawing.StartAt(harbour);
			string head = "§Y" + port.Name + "§!\n";
			if (refusal != EOwnConvoyRefusal.None)
			{
				return head + "§R" + Refusal(localise, state, refusal, harbour, harbour) + "§!";
			}
			return head + (supplies ? Say(localise, "STARTS_SUPPLIES") : Say(localise, "STARTS_RESOURCES") + "\n" + Yield(localise, drawing, harbour));
		}
		if (look is null)
		{
			return "";
		}
		var lines = new List<string> { "§Y" + Way(localise, state, look.From, look.To) + "§!" };
		if (look.Refusal != EOwnConvoyRefusal.None)
		{
			lines.Add("§R" + Refusal(localise, state, look.Refusal, look.From, look.To) + "§!");
			return string.Join("\n", lines);
		}
		if (look.HasNoWay)
		{
			lines.Add("§R" + Say(localise, HasNever(state, country.Tag) ? "NO_WAY_NEVER" : "NO_WAY") + "§!");
			return string.Join("\n", lines);
		}
		lines.Add(look.Supplies
			? Fill(localise, "LANDS", ("VALUE", CNumberText.Format(look.Lands, 1)))
			: Yield(localise, drawing, look.From));
		lines.Add(Ships(localise, "TRANSPORTS", look.Needed, country.Transports + (look.Replaces?.Transports ?? 0)));
		if (look.Escorts > 0)
		{
			lines.Add(Ships(localise, "ESCORTS", look.Escorts, country.Escorts + (look.Replaces?.Escorts ?? 0)));
		}
		lines.Add(Fill(localise, "SEAS", ("NUM", Number(look.Path.Count(id => state.Province(id).IsSea)))));
		if (look.Dangerous > 0)
		{
			lines.Add((look.Danger == EConvoyDanger.High ? "§R" : "§Y")
				+ Fill(localise, "THROUGH_DANGER", ("NUM", Number(look.Dangerous)), ("DANGER", Danger(localise, look.Danger))) + "§!");
		}
		if (look.Avoided > 0)
		{
			lines.Add("§Y" + Fill(localise, "THROUGH_AVOID", ("NUM", Number(look.Avoided))) + "§!");
		}
		if (look.Replaces is { } old)
		{
			lines.Add(Fill(localise, old.Start == look.From && old.End == look.To ? "BECOMES" : "REPLACES",
				("WAY", Way(localise, state, old.Start, old.End)), ("NUM", Number(old.Transports))));
		}
		lines.Add(Say(localise, "CLICK"));
		return string.Join("\n", lines);
	}

	/// <summary>Whether a country closed any sea to its convoys, which may be what stands in the way.</summary>
	private static bool HasNever(CGameState state, CCountryTag country) => CSeaMarks.Of(state, country)?.ContainsValue(ESeaMark.Never) == true;

	private static string Ships(Func<string, string> localise, string name, int needed, int free) =>
		Fill(localise, name, ("NEED", Number(needed)), ("FREE", (free < needed ? "§R" : "§G") + Number(free) + "§!"));

	private static string Yield(Func<string, string> localise, CConvoyDrawing drawing, int harbour)
	{
		CGoodsPool yield = drawing.YieldAt(harbour);
		string goods = string.Join(", ", Resources.Where(good => yield[good].Raw > 0)
			.Select(good => CNumberText.Format(yield[good], 1) + " " + localise(CTradeWindowText.GoodsName(good))));
		return goods.Length == 0 ? Say(localise, "YIELDS_NOTHING") : Fill(localise, "YIELDS", ("GOODS", goods));
	}

	public static string Danger(Func<string, string> localise, EConvoyDanger danger) => Say(localise, danger switch
	{
		EConvoyDanger.High => "DANGER_HIGH",
		EConvoyDanger.Some => "DANGER_SOME",
		_ => "DANGER_NONE",
	});

	/// <summary>Why an order is refused, in a line of its own.</summary>
	public static string Refusal(Func<string, string> localise, CGameState state, EOwnConvoyRefusal refusal, int from, int to)
	{
		bool start = refusal is EOwnConvoyRefusal.StartNotOurs or EOwnConvoyRefusal.StartNoHarbour;
		CProvince there = state.Province(start ? from : to);
		return refusal switch
		{
			EOwnConvoyRefusal.None => "",
			EOwnConvoyRefusal.StartNotOurs or EOwnConvoyRefusal.EndNotOurs =>
				Fill(localise, "NO_NOT_OURS", ("COUNTRY", state.Country(there.Controller)?.Name ?? "")),
			EOwnConvoyRefusal.StartNoHarbour or EOwnConvoyRefusal.EndNoHarbour => Say(localise, "NO_PORT"),
			EOwnConvoyRefusal.EndIsStart => Say(localise, "NO_SAME"),
			EOwnConvoyRefusal.EndTooNearHome => Say(localise, "NO_BY_LAND"),
			EOwnConvoyRefusal.EndNotHome => Say(localise, "NO_NOT_HOME"),
			EOwnConvoyRefusal.HarbourHasOne => Say(localise, "NO_TWICE"),
			EOwnConvoyRefusal.BlockHasOne => Say(localise, "NO_TWICE_LAND"),
			EOwnConvoyRefusal.Arcade => Say(localise, "NO_ARCADE"),
			EOwnConvoyRefusal.ServesAnother => Say(localise, "NO_ANOTHERS"),
			_ => Say(localise, "NO"),
		};
	}

	// --- the list ---

	/// <summary>The list's convoys with the country's own first, each part in the order it was in; the list itself where the game has none.</summary>
	public static List<CConvoy> OwnFirst(CGameState state, List<CConvoy> rows) => CConvoyDrawing.IsOffered(state)
		? rows.OrderBy(convoy => COwnConvoys.IsOwn(state, convoy) ? 0 : 1).ToList()
		: rows;

	/// <summary>What is said of a row before what the original says: whose it is and why it stands still.</summary>
	/// <param name="stopped">Asked only for a convoy of the viewer's: it is dear, and the caller's to keep.</param>
	public static CTooltip RowTooltip(Func<string, string> localise, CGameState state, CConvoy convoy, CTooltip original, CCountryTag viewer, Func<CConvoyStop> stopped)
	{
		// Another country's, shown to the giver of its lend-lease: what stops it is that country's affair to know.
		if (!CConvoyDrawing.IsOffered(state) || convoy.Owner != viewer)
		{
			return original;
		}
		CConvoyStop stop = stopped();
		var head = new List<string>();
		if (!convoy.IsTrade && !convoy.IsLendLease)
		{
			head.Add(Whose(localise, state, convoy));
		}
		if (Stopped(localise, state, convoy, stop) is { } why)
		{
			head.Add(Coloured(stop, why));
			if (Advice(localise, state, convoy, stop) is { Length: > 0 } advice)
			{
				head.Add(advice);
			}
		}
		return head.Count == 0 ? original : original with { Text = string.Join("\n", head) + "\n" + original.Text };
	}

	/// <summary>Why a convoy of any kind does not sail or sails empty, or null where it carries something.</summary>
	public static string? Stopped(Func<string, string> localise, CGameState state, CConvoy convoy) =>
		Stopped(localise, state, convoy, CConvoyStop.Of(state, CSupplyNetworks.Refresh(state), convoy));

	/// <summary>The same for what was found already, the finding being dear.</summary>
	public static string? Stopped(Func<string, string> localise, CGameState state, CConvoy convoy, CConvoyStop stop)
	{
		string first = stop.Provinces.Count > 0 ? state.Province(stop.Provinces[0]).Name : "";
		string holder = state.Country(stop.Holder)?.Name ?? "";
		return stop.Reason switch
		{
			EConvoyStop.None => null,
			EConvoyStop.TradeOver => Say(localise, "STOPPED_TRADE_OVER"),
			EConvoyStop.PortNobodys => Fill(localise, "STOPPED_PORT_NOBODY", ("NAME", first)),
			EConvoyStop.PortLost => Fill(localise, "STOPPED_PORT", ("NAME", first), ("COUNTRY", holder)),
			EConvoyStop.PortEnemys => Fill(localise, "STOPPED_PORT_WAR", ("NAME", first), ("COUNTRY", holder)),
			EConvoyStop.Ends => Say(localise, "STOPPED_CAPITAL"),
			EConvoyStop.SameLand => Fill(localise, "STOPPED_SAME_LAND", ("FROM", state.Province(convoy.Start).Name), ("TO", state.Province(convoy.End).Name)),
			EConvoyStop.WayOpenAgain => stop.Days <= 1 ? Say(localise, "STOPPED_AGAIN_SOON") : Fill(localise, "STOPPED_AGAIN", ("DAYS", Number(stop.Days))),
			EConvoyStop.Never => Fill(localise, stop.MayMove ? "STOPPED_NEVER_ANY" : "STOPPED_NEVER", ("SEAS", Names(localise, state, stop.Provinces))),
			EConvoyStop.ClosedWater => Fill(localise, "STOPPED_CLOSED", ("WATERS", Names(localise, state, stop.Provinces))),
			EConvoyStop.NoWay => Fill(localise, "STOPPED_WAY", ("FROM", state.Province(convoy.Start).Name), ("TO", state.Province(convoy.End).Name)),
			EConvoyStop.NothingToLoad => Fill(localise, "STOPPED_NOTHING", ("NAME", first)),
			EConvoyStop.ShipsByHand => Say(localise, "STOPPED_BY_HAND"),
			EConvoyStop.NoShipsFree => Fill(localise, "STOPPED_NONE_FREE", ("NEED", Number(CConvoyRules.DesiredTransports(state, convoy)))),
			EConvoyStop.NothingThere => Fill(localise, "EMPTY_NOTHING", ("NAME", first)),
			EConvoyStop.LoadedElsewhere => Fill(localise, "EMPTY_ELSEWHERE", ("NAME", first)),
			EConvoyStop.EnoughThere => Fill(localise, "EMPTY_ENOUGH", ("NAME", first)),
			EConvoyStop.JustMade => Say(localise, "EMPTY_NEW"),
			EConvoyStop.CarriedNothing => Say(localise, "EMPTY"),
			_ => Say(localise, "STOPPED_SHIPS"),
		};
	}

	/// <summary>What the player can do about a convoy that does not sail, where that is a simple thing; otherwise nothing.</summary>
	public static string Advice(Func<string, string> localise, CGameState state, CConvoy convoy, CConvoyStop stop)
	{
		bool own = COwnConvoys.IsOwn(state, convoy);
		return stop.Reason switch
		{
			EConvoyStop.PortLost or EConvoyStop.PortEnemys or EConvoyStop.PortNobodys when own =>
				Fill(localise, "ADVICE_PORT", ("NAME", state.Province(stop.Provinces[0]).Name)),
			EConvoyStop.Ends => Say(localise, "ADVICE_CAPITAL"),
			EConvoyStop.Never => Say(localise, stop.MayMove ? "ADVICE_NEVER_ANY" : own ? "ADVICE_NEVER_OWN" : "ADVICE_NEVER"),
			EConvoyStop.ClosedWater => Fill(localise, "ADVICE_CLOSED", ("COUNTRY", state.Country(stop.Holder)?.Name ?? ""), ("NAME", state.Province(stop.ClosedFrom).Name)),
			EConvoyStop.ShipsByHand => Say(localise, "ADVICE_BY_HAND"),
			EConvoyStop.NoShipsFree => Say(localise, "ADVICE_NONE_FREE"),
			_ => "",
		};
	}

	/// <summary>How many seas a line names before it counts the rest.</summary>
	private const int NamedSeas = 2;

	private static string Names(Func<string, string> localise, CGameState state, IReadOnlyList<int> provinces)
	{
		List<string> names = provinces.Take(NamedSeas).Select(id => state.Province(id).Name).ToList();
		if (provinces.Count > NamedSeas)
		{
			names.Add(Fill(localise, "AND_MORE", ("NUM", Number(provinces.Count - NamedSeas))));
		}
		return string.Join(", ", names);
	}

	// --- the details ---

	/// <summary>
	/// The line under a convoy's numbers: why it stands still or sails empty, or else whose it is, which of an own one the tick says.
	/// </summary>
	public static string Note(Func<string, string> localise, CGameState state, CConvoy convoy, CConvoyStop stop)
	{
		if (Stopped(localise, state, convoy, stop) is { } stopped)
		{
			return Coloured(stop, stopped);
		}
		return COwnConvoys.IsOwn(state, convoy) ? "" : Whose(localise, state, convoy);
	}
}
