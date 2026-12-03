using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// How a war ended and what changed hands in it, read from the record (<c>war_ended</c>, <c>war_side</c>,
/// <c>province_owner</c>, <c>surrender</c>, <c>annexed</c>; <c>docs/mechanics/playthrough.md</c>): for a war's result, its
/// territorial changes and its aftermath (<c>docs/mechanics/wiki.md</c>, section 4).
/// </summary>
public static class CWikiSettlement
{
	/// <summary>A war's end: how, the country whose leaving ended it, and to whom - who annexed it, the other party of a peace.</summary>
	public sealed record CEnding(long Hour, ESettlement How, string Country, string By);

	/// <summary>A province that changed owner while a war was fought: its owner before and after, the last change's hour and how.</summary>
	public sealed record CChange(int Province, string From, string To, long Hour, ESettlement How, bool AtEnd);

	/// <summary>A settling step of a war: a country leaving it how, to whom, and the hour.</summary>
	public sealed record CStep(long Hour, ESettlement How, string Country, string By);

	/// <summary>The war's end as the record tells it, or null for one going on.</summary>
	public static CEnding? Ending(CWikiRecord r, int war)
	{
		CPlaythroughTable ended = r.T("war_ended");
		int row = ended.Where(CWikiRecord.C(ended, "war"), war).FirstOrDefault(-1);
		if (row < 0)
		{
			return null;
		}
		return new CEnding(ended.Hours[row], (ESettlement)ended[row, CWikiRecord.C(ended, "how")],
			r.Text(ended[row, CWikiRecord.C(ended, "country")]), r.Text(ended[row, CWikiRecord.C(ended, "by")]));
	}

	/// <summary>Each country's leaving of a war where the record says how - a peace, a capitulation, an annexation, a puppet, an event - in order.</summary>
	public static List<CStep> Steps(CWikiRecord r, int war)
	{
		CPlaythroughTable sides = r.T("war_side");
		var steps = new List<CStep>();
		foreach (int row in sides.Where(CWikiRecord.C(sides, "war"), war))
		{
			var how = (ESettlement)sides[row, CWikiRecord.C(sides, "how")];
			if (sides[row, CWikiRecord.C(sides, "joined")] == 0 && how != ESettlement.Unknown)
			{
				steps.Add(new CStep(sides.Hours[row], how, r.Text(sides[row, CWikiRecord.C(sides, "country")]), r.Text(sides[row, CWikiRecord.C(sides, "by")])));
			}
		}
		return steps;
	}

	/// <summary>The surrenders of a war: who, to whom, when, and the share of its victory points occupied, in thousandths.</summary>
	public static List<(long Hour, string Country, string To, int Occupied)> Surrenders(CWikiRecord r, int war)
	{
		CPlaythroughTable surrender = r.T("surrender");
		return surrender.Where(CWikiRecord.C(surrender, "war"), war).Select(row => ((long)surrender.Hours[row],
			r.Text(surrender[row, CWikiRecord.C(surrender, "country")]), r.Text(surrender[row, CWikiRecord.C(surrender, "to")]),
			surrender[row, CWikiRecord.C(surrender, "occupied")])).ToList();
	}

	/// <summary>
	/// The provinces that changed owner in a war, from <paramref name="from"/> to its end (-1: going on), each once - its
	/// owner before the first change and after the last, one that came back to its owner left out: those a country of the
	/// war lost while in it to another of its countries, or gave a released country. A change in the war's last day is at
	/// its end. Only a gain from the other side is one: a province that went from a country to an ally of its in the war -
	/// Italy's Yugoslav provinces handed to Croatia, Bulgaria and Hungary in a war against the Soviet Union - is left out,
	/// as is a country one of its side released from its own land; a province taken from the enemy and handed on to an
	/// ally is the ally's gain from the enemy.
	/// </summary>
	public static List<CChange> Changes(CWikiRecord r, int war, IReadOnlyDictionary<string, (int Side, long Joined, long Left)> members, long from, long end)
	{
		CPlaythroughTable owners = r.T("province_owner");
		int province = CWikiRecord.C(owners, "province"), was = CWikiRecord.C(owners, "from"), now = CWikiRecord.C(owners, "to"), how = CWikiRecord.C(owners, "how");
		var first = new Dictionary<int, (string Owner, long Hour)>();
		var last = new Dictionary<int, (string To, long Hour, ESettlement How)>();
		long to = end < 0 ? long.MaxValue : end + 1;
		for (int row = owners.FirstAtOrAfter(from); row < owners.Count && owners.Hours[row] < to; row++)
		{
			string loser = r.Text(owners[row, was]), gainer = r.Text(owners[row, now]);
			var settled = (ESettlement)owners[row, how];
			long hour = owners.Hours[row];
			if (!members.TryGetValue(loser, out var m) || (m.Joined >= 0 && hour < m.Joined) || (m.Left >= 0 && hour > m.Left)
				|| !(members.ContainsKey(gainer) || settled == ESettlement.Release))
			{
				continue;
			}
			int p = owners[row, province];
			first.TryAdd(p, (loser, hour));
			last[p] = (gainer, hour, settled);
		}
		// Each on the side it was on as the province changed hands: the first owner as it lost it, the last as it gained it - a
		// country conquered on one side that joined the other after is still a loser of the first.
		bool Allies(string loser, long lost, string gainer, long gained) =>
			r.SideAt(war, loser, lost) is var a and > 0 && r.SideAt(war, gainer, gained) == a;
		return last.Where(pair => pair.Value.To != first[pair.Key].Owner && !Allies(first[pair.Key].Owner, first[pair.Key].Hour, pair.Value.To, pair.Value.Hour))
			.Select(pair => new CChange(pair.Key, first[pair.Key].Owner, pair.Value.To, pair.Value.Hour, pair.Value.How,
				end >= 0 && pair.Value.Hour >= end - CGameState.HoursPerDay))
			.OrderBy(c => c.Hour).ThenBy(c => c.Province).ToList();
	}

	/// <summary>Of some provinces, the one of most victory points - the first of equals by number - or 0 where none has any.</summary>
	public static int MostValuable(CWikiRecord r, IEnumerable<int> provinces) => provinces
		.Where(p => p > 0 && p < r.State.Provinces.Count && r.State.Province(p).Points > 0)
		.OrderByDescending(p => r.State.Province(p).Points).ThenBy(p => p).FirstOrDefault();
}
