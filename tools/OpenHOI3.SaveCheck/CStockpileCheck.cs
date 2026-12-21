using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;

/// <summary>
/// Every country's stockpile and usage of supplies and fuel beside a later save of the same game, after a save loaded was
/// run on to it: how many countries hold the save's figure, how far the rest are off as a share of the save's, and the
/// save's player's own figures - the country no AI moved in either game, so the one whose day of supplies should be the
/// save's. A stockpile shared by two countries with one seat is left out, as the first days' check leaves it. See
/// <c>docs/mechanics/supply.md</c>, section 19, for what it measured of the Arcade game mode.
/// </summary>
internal static class CStockpileCheck
{
	private static readonly EGoods[] Kept = { EGoods.Supplies, EGoods.Fuel };

	public static void Report(CGameState state, ClausewitzNode later, string indent)
	{
		string player = later.GetString("player");
		foreach (EGoods goods in Kept)
		{
			string key = CGoodsPool.KeyOf(goods);
			int counted = 0;
			int same = 0;
			int near = 0;
			var worst = new List<(decimal Share, string Text)>();
			foreach (ClausewitzNode node in later.Children)
			{
				if (node.Key is null || !node.IsBlock || !CCountryTag.TryParse(node.Key, out CCountryTag tag)
					|| state.Country(tag) is not { } country || !(CResources.HoldsCapital(state, country) || country.InExile))
				{
					continue;
				}
				bool shared = !country.InExile && state.Countries.Any(other => other != country && !other.InExile
					&& other.ActingCapital == country.ActingCapital && CResources.HoldsCapital(state, other));
				ClausewitzNode? pool = node.GetBool("government_in_exile")
					? node.Get("pool")
					: later.Get(node.GetString("acting_capital") is { Length: > 0 } seat ? seat
						: country.ActingCapital.ToString(CultureInfo.InvariantCulture))?.Get("pool");
				if (shared || pool is null || state.Stockpile(country) is not { } stockpile)
				{
					continue;
				}
				decimal saved = Number(pool.GetString(key));
				decimal ours = stockpile[goods].Raw / (decimal)CFixedPoint.Scale;
				decimal used = Number(node.Get("usage")?.GetString(key) ?? "");
				decimal oursUsed = country.Usage[goods].Raw / (decimal)CFixedPoint.Scale;
				counted++;
				decimal off = ours - saved;
				decimal share = saved == 0 ? (off == 0 ? 0 : 1) : Math.Abs(off) / Math.Abs(saved);
				if (off == 0)
				{
					same++;
				}
				else if (share < 0.01m)
				{
					near++;
				}
				string line = $"{tag}: the save {saved:0.000}, ours {ours:0.000} (off by {off:0.000}); usage the save {used:0.000}, ours {oursUsed:0.000}";
				if (tag.Value == player)
				{
					Console.WriteLine($"{indent}the stockpile's {key}, the player's {line}");
				}
				worst.Add((share, line));
			}
			Console.WriteLine($"{indent}the stockpile's {key}: {same} of {counted} the save's, {near} more within a hundredth of it; the furthest off:");
			foreach ((decimal _, string text) in worst.OrderByDescending(entry => entry.Share).Take(4))
			{
				Console.WriteLine($"{indent}  {text}");
			}
		}
	}

	private static decimal Number(string text) =>
		decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal value) ? value : 0;
}
