using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim.Playthrough;
using Ship = OpenHOI3.Sim.Playthrough.CPlaythroughShipDamage.CShip;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The playthrough record's ships in the battles at sea being fought (<see cref="CPlaythroughShipDamage"/>), in its block of
/// the save (<see cref="CSavePlaythrough"/>; <c>docs/mechanics/playthrough.md</c>, section 5): that they are kept, the
/// battles that keep none, and for each ship its battle's number, its fleet, owner and side, its strength and
/// organisation at its first settling and its last, and what the battle took off it - so a battle saved half fought
/// writes each ship whole at its end after a load. A save from before has none, and its open battles at sea write none.
/// </summary>
public static class CSaveShipDamage
{
	/// <summary>That the open part keeps the ships (2026-12-07).</summary>
	public const string KeptKey = "ships_kept";

	/// <summary>Battle, ship, fleet, owner, side, strength and organisation at the start, now, and taken - eleven words a ship.</summary>
	public const string OpenKey = "open_battle_ships";

	/// <summary>The battles at sea being fought that keep no ships, a save from before having had them open: written where there are any.</summary>
	public const string PartialKey = "partial_ships";

	private const int Words = 11;

	public static void Write(CSaveTextWriter writer, CPlaythrough playthrough)
	{
		writer.Bool(KeptKey, true);
		var partial = playthrough.OpenPartialShips();
		if (partial.Count > 0)
		{
			writer.Numbers(PartialKey, partial.Select(n => (long)n));
		}
		var open = playthrough.OpenShips();
		if (open.Count > 0)
		{
			writer.Words(OpenKey, open.SelectMany(s => new[] { Whole(s.Battle), Whole(s.Ship), Whole(s.Figures.Unit), Quote(s.Owner),
				Whole(s.Figures.Side), Whole(s.Figures.StrengthStart), Whole(s.Figures.OrganisationStart), Whole(s.Figures.Strength),
				Whole(s.Figures.Organisation), Whole(s.Figures.StrengthTaken), Whole(s.Figures.OrganisationTaken) }));
		}
	}

	/// <summary>The ships of a save's <see cref="OpenKey"/> list; an entry that does not read is reported and passed over.</summary>
	public static List<(int Battle, int Ship, Ship Figures, string Owner)> Read(ClausewitzNode node, CSaveReport report)
	{
		var read = new List<(int, int, Ship, string)>();
		List<string> words = node.Children.Select(entry => entry.Value ?? "").ToList();
		for (int i = 0; i + Words - 1 < words.Count; i += Words)
		{
			var n = new List<long>();
			foreach (int at in new[] { 0, 1, 2, 4, 5, 6, 7, 8, 9, 10 })
			{
				if (long.TryParse(words[i + at], NumberStyles.Integer, CultureInfo.InvariantCulture, out long number))
				{
					n.Add(number);
				}
			}
			if (n.Count != 10 || n[3] is < 1 or > 2)
			{
				report.Unread(CSavePlaythrough.Key, $"{OpenKey}, a ship");
				continue;
			}
			read.Add(((int)n[0], (int)n[1], new Ship((int)n[2], 0, (int)n[3], n[4], n[5], n[6], n[7], n[8], n[9]), words[i + 3]));
		}
		if (words.Count % Words != 0)
		{
			report.Unread(CSavePlaythrough.Key, $"{OpenKey}, a ship");
		}
		return read;
	}

	private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

	private static string Whole(long value) => value.ToString(CultureInfo.InvariantCulture);
}
