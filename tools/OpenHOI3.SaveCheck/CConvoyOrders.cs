using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Supply;

/// <summary>
/// For <c>headless ... convoyorders=FILE</c>, and <c>twomachines</c> and <c>joinmachines</c>: orders about convoys a player would give, each on its day, posted as the
/// commands a player's click posts. A line an order, in any order of days, and what follows a # left out:
///
///     1941.1.5 ENG own supplies 1964 5359 [transports escorts]     an own convoy made; the numbers it keeps, -1 as needed
///     1941.1.5 ENG keep supplies 1964 5359 9 4                     what the convoy between those two keeps
///     1941.1.5 ENG mark supplies 1964 5359                         that convoy made the country's own
///     1941.1.5 ENG automatic supplies 1964 5359                    and given back
///     1941.1.5 ENG end supplies 1964 5359                          and ended
///     1941.1.5 ENG avoid 10583 10584                               seas its convoys avoid; never, and clear for no mark
///     1941.1.5 ENG list [province]                                 the country's convoys written out, or those with an end there
///
/// with <c>resources</c> in the place of <c>supplies</c> for the other kind. Each says what became of it, a refused one why.
/// </summary>
internal sealed class CConvoyOrders
{
	private readonly record struct COrder(CDate Day, CCountryTag Country, string Verb, string[] Rest, string Line);

	private readonly List<COrder> _orders;
	private int _next;

	private CConvoyOrders(List<COrder> orders)
	{
		_orders = orders;
	}

	/// <summary>The orders of a file; nothing, and what is wrong with it said, where a line cannot be read.</summary>
	public static CConvoyOrders? Read(string path)
	{
		var orders = new List<COrder>();
		int number = 0;
		foreach (string line in File.ReadLines(path))
		{
			number++;
			string[] words = line.Split('#')[0].Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			if (words.Length == 0)
			{
				continue;
			}
			if (words.Length < 3 || !CDate.TryParse(words[0], out CDate day) || !CCountryTag.TryParse(words[1], out CCountryTag country)
				|| !IsSound(words[2], words[3..]))
			{
				Console.Error.WriteLine($"convoyorders=: line {number} of '{path}' is no order: {line}");
				return null;
			}
			orders.Add(new COrder(day, country, words[2], words[3..], string.Join(" ", words)));
		}
		return new CConvoyOrders(orders.OrderBy(order => order.Day).ToList());
	}

	private static bool IsSound(string verb, string[] rest)
	{
		bool whole = rest.Skip(verb == "list" || IsMark(verb) ? 0 : 1).All(word => int.TryParse(word, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _));
		return whole && verb switch
		{
			"list" => rest.Length <= 1,
			"avoid" or "never" or "clear" => rest.Length > 0,
			"own" => rest.Length is 3 or 5 && IsKind(rest[0]),
			"keep" => rest.Length == 5 && IsKind(rest[0]),
			"mark" or "automatic" or "end" => rest.Length == 3 && IsKind(rest[0]),
			_ => false,
		};
	}

	private static bool IsMark(string verb) => verb is "avoid" or "never" or "clear";

	private static bool IsKind(string word) => word is "supplies" or "resources";

	/// <summary>
	/// Gives the orders whose day has come, one after the other, each run before the next is looked at - but on a game that
	/// follows another's, whose orders go to that one and run as they come back.
	/// </summary>
	public void Give(CSimulation simulation)
	{
		while (_next < _orders.Count && _orders[_next].Day <= simulation.State.Date)
		{
			COrder order = _orders[_next++];
			Console.WriteLine($"ORDER {simulation.State.Date}: {order.Line}: {Give(simulation, order)}");
		}
	}

	private static string Give(CSimulation simulation, COrder order)
	{
		CGameState state = simulation.State;
		if (state.Country(order.Country) is not { } country)
		{
			return "no such country";
		}
		int[] numbers = order.Rest.Skip(order.Verb == "list" || IsMark(order.Verb) ? 0 : 1).Select(word => int.Parse(word, CultureInfo.InvariantCulture)).ToArray();
		if (order.Verb == "list")
		{
			return List(state, country, numbers.Length == 1 ? numbers[0] : 0);
		}
		if (IsMark(order.Verb))
		{
			var seas = new CMarkSeasCommand(order.Country, numbers,
				order.Verb == "avoid" ? ESeaMark.Avoid : order.Verb == "never" ? ESeaMark.Never : ESeaMark.None);
			bool may = seas.MayExecute(state);
			string taken = Run(simulation, seas, EOwnConvoyRefusal.None);
			return may ? taken : "refused";
		}
		bool supplies = order.Rest[0] == "supplies";
		if (order.Verb == "own")
		{
			var make = new COwnConvoyCommand(order.Country, numbers[0], numbers[1], supplies,
				numbers.Length > 2 ? numbers[2] : CConvoy.AsNeeded, numbers.Length > 2 ? numbers[3] : CConvoy.AsNeeded);
			return Run(simulation, make, make.Refusal(state));
		}
		if (country.Convoys.Find(convoy => convoy.IsSupply == supplies && !convoy.IsTrade && !convoy.IsLendLease
			&& convoy.Start == numbers[0] && convoy.End == numbers[1]) is not { } found)
		{
			return "no such convoy";
		}
		switch (order.Verb)
		{
			case "keep":
				var keep = new CKeepConvoyShipsCommand(order.Country, found.Id, numbers[2], numbers[3]);
				return Run(simulation, keep, keep.Refusal(state));
			case "end":
				return Run(simulation, new CCancelConvoyCommand(order.Country, found.Id), EOwnConvoyRefusal.None);
			default:
				var own = new CSetConvoyOwnCommand(order.Country, found.Id, order.Verb == "mark");
				return Run(simulation, own, own.Refusal(state));
		}
	}

	private static string Run(CSimulation simulation, CCommand command, EOwnConvoyRefusal refusal)
	{
		if (!simulation.Post(command))
		{
			return "not taken by the game";
		}
		if (simulation.ToHost is not null)
		{
			return refusal == EOwnConvoyRefusal.None ? "sent to the host" : $"sent to the host, which should refuse it, {refusal}";
		}
		simulation.Pump();
		return refusal == EOwnConvoyRefusal.None ? "done" : $"refused, {refusal}";
	}

	private static string List(CGameState state, CCountry country, int end)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		List<CConvoy> convoys = country.Convoys.Where(convoy => !convoy.IsTrade && !convoy.IsLendLease
			&& (end == 0 || convoy.Start == end || convoy.End == end)).ToList();
		return $"{convoys.Count} convoys, {country.Transports} transports and {country.Escorts} escorts free, {country.TransportsNeeded} needed"
			+ string.Concat(convoys.Select(convoy => "\n      " + Tell(state, network, convoy)));
	}

	private static string Tell(CGameState state, CSupplyNetwork network, CConvoy convoy)
	{
		string Place(int id) => $"{id} {state.Province(id).Name} ({state.Province(id).Controller})";
		string own = !COwnConvoys.IsOwn(state, convoy) ? "automatic" : $"own, keeps {convoy.KeepTransports} {convoy.KeepEscorts}";
		string stands = convoy.Path.Count < 2 ? ", no way" : !CConvoyRules.IsRouteUsable(state, network, convoy) ? ", cannot sail" : "";
		string load = string.Join(" ", Enum.GetValues<EGoods>().Where(goods => convoy.Daily[goods].Raw != 0)
			.Select(goods => $"{goods} {convoy.Daily[goods]}"));
		return $"{(convoy.IsSupply ? "supplies" : "resources")} {Place(convoy.Start)} -> {Place(convoy.End)}: {own}, "
			+ $"{convoy.Transports}/{CConvoyRules.DesiredTransports(state, convoy)} transports, {convoy.Escorts} escorts, "
			+ $"way {convoy.Path.Count}{stands}; last carried {(load.Length == 0 ? "nothing" : load)}"
			+ (convoy.LastAttackHour == CConvoy.NeverAttacked ? ""
				: $"; a ship last sunk {CDate.FromDayNumber((int)(convoy.LastAttackHour / CGameState.HoursPerDay))}");
	}
}
