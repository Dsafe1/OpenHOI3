using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The seas a country marked for its convoys, which of them a player did, what it knows of the danger there and the hour its last war began or ended,
/// in an enhanced game's save, both ways (<c>docs/mechanics/savegame.md</c>, section 39). Each is a line of one quoted text
/// and never a block, which a reader that does not know the key steps over as one value; and a long list is several lines
/// of the same key, a text of any length being more than a reader can be trusted with. What there is none of is not written.
/// </summary>
public static class CSaveSeaMarks
{
	public const string AvoidKey = "openhoi_sea_avoid";
	public const string NeverKey = "openhoi_sea_never";
	public const string ByHandKey = "openhoi_sea_by_hand";
	public const string DangerKey = "openhoi_convoy_danger";
	public const string WarChangeKey = "openhoi_last_war_change";

	/// <summary>The most numbers in one line: an even one, the danger's going two by two.</summary>
	private const int NumbersToALine = 16;

	public static void Write(CSaveTextWriter writer, CGameState state, CCountry country)
	{
		if (!state.Rules.Enhanced)
		{
			return;
		}
		Write(writer, AvoidKey, country.SeaMarks.Where(mark => mark.Value == ESeaMark.Avoid).Select(mark => mark.Key));
		Write(writer, NeverKey, country.SeaMarks.Where(mark => mark.Value == ESeaMark.Never).Select(mark => mark.Key));
		Write(writer, ByHandKey, country.SeaMarksByHand);
		Write(writer, DangerKey, country.ConvoyDanger.SelectMany(danger => new[] { danger.Key, danger.Value }));
		if (CConvoyLookAgain.IsWarChangeFresh(state, country))
		{
			writer.Date(WarChangeKey, country.LastWarChangeHour);
		}
	}

	private static void Write(CSaveTextWriter writer, string key, IEnumerable<int> numbers)
	{
		foreach (int[] line in numbers.Chunk(NumbersToALine))
		{
			writer.Quoted(key, string.Join(" ", line.Select(number => number.ToString(CultureInfo.InvariantCulture))));
		}
	}

	/// <summary>
	/// A country's lines read back, in place of whatever it held. A province this map has no sea at - a mod's newer map -
	/// and a line that is no such list are left out and reported.
	/// </summary>
	public static void Read(CGameState state, CCountry country, ClausewitzNode node, CSaveReport report)
	{
		country.SeaMarks.Clear();
		country.SeaMarksByHand.Clear();
		country.ConvoyDanger.Clear();
		country.LastWarChangeHour = CCountry.NoWarChange;
		foreach ((string key, ESeaMark mark) in new[] { (AvoidKey, ESeaMark.Avoid), (NeverKey, ESeaMark.Never) })
		{
			foreach (int province in Numbers(node, key, together: 1, report))
			{
				if (IsSea(state, province, key, report))
				{
					country.SeaMarks[province] = mark;
				}
			}
		}
		// Those a player made. A save of before this was kept has none, and its marks are the AI's to change where it plays.
		foreach (int province in Numbers(node, ByHandKey, together: 1, report))
		{
			if (country.SeaMarks.ContainsKey(province))
			{
				country.SeaMarksByHand.Add(province);
			}
			else
			{
				report.Unread("country", ByHandKey);
			}
		}
		List<int> danger = Numbers(node, DangerKey, together: 2, report);
		for (int at = 0; at < danger.Count; at += 2)
		{
			if (danger[at + 1] > 0 && IsSea(state, danger[at], DangerKey, report))
			{
				country.ConvoyDanger[danger[at]] = danger[at + 1];
			}
		}
		if (node.Get(WarChangeKey) is { } change)
		{
			country.LastWarChangeHour = CSaveOrders.Hour(change.Value) ?? CCountry.NoWarChange;
		}
	}

	private static List<int> Numbers(ClausewitzNode node, string key, int together, CSaveReport report)
	{
		var numbers = new List<int>();
		foreach (ClausewitzNode line in node.All(key))
		{
			var read = new List<int>();
			foreach (string part in (line.Value ?? "").Trim('"').Split(' '))
			{
				if (int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
				{
					read.Add(number);
				}
				else
				{
					read.Clear();
					break;
				}
			}
			if (read.Count == 0 || read.Count % together != 0)
			{
				report.Unread("country", key);
				continue;
			}
			numbers.AddRange(read);
		}
		return numbers;
	}

	private static bool IsSea(CGameState state, int province, string key, CSaveReport report)
	{
		if (province > 0 && province < state.Provinces.Count && CSeaMarks.CanMark(state.Province(province)))
		{
			return true;
		}
		report.Unread("country", key);
		return false;
	}
}
