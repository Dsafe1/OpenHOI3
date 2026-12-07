using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The war in squares (<c>docs/mechanics/wiki.md</c>, section 5, <i>Cards and squares</i>): a war as plain text to copy
/// and paste anywhere, one square a month, a line a year - the shape of a war without what happened in it, for players
/// who began from the same start to set side by side. Seen by one side: the player's where the player's country fought
/// in the war, else the side that began it. A month's square is green where more provinces passed to that side from
/// the other than from it to the other, red where fewer, white where as many or none - a province passing between two
/// countries each of a side while each was in the war (<c>province_controller</c>), as the war's page counts the ground
/// fought over. Under it two figures the war's infobox states, its battles and the men the side lost in land battles,
/// and the rule.
/// </summary>
public static class CWikiWarSquares
{
	public const string Gained = "🟩", Lost = "🟥", Quiet = "⬜";

	/// <summary>A month's square by its net: provinces passed to the side less those passed from it.</summary>
	public static string Square(int net) => net > 0 ? Gained : net < 0 ? Lost : Quiet;

	/// <summary>
	/// The grid: a line a year, its number and then a square for each of its months the war was fought in, in order. The
	/// months are given in order, each its year, month and net.
	/// </summary>
	public static List<string> Grid(IReadOnlyList<(int Year, int Month, int Net)> months)
	{
		var lines = new List<string>();
		var line = new StringBuilder();
		int year = int.MinValue;
		foreach ((int y, _, int net) in months)
		{
			if (y != year)
			{
				if (line.Length > 0)
				{
					lines.Add(line.ToString());
				}
				line.Clear().Append(y.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
				year = y;
			}
			line.Append(Square(net));
		}
		if (line.Length > 0)
		{
			lines.Add(line.ToString());
		}
		return lines;
	}

	/// <summary>
	/// The war's squares as a text to copy, or null where the war is not one the record holds. <paramref name="player"/>
	/// is the country played, or empty in a game watched.
	/// </summary>
	public static string? Text(CWikiRecord r, int war, string player)
	{
		if (war < 1 || war > r.State.Wars.Count)
		{
			return null;
		}
		CWikiWords w = r.Words;
		const long Day = CGameState.HoursPerDay;
		// The sides as the war's page has them and names them (CWikiBelligerents); the player's the side it was on at the
		// page's hour (CWikiRecord.SideAt), kept after it left - one that changed sides seen from the side it was on then.
		CWikiBelligerents sides = CWikiBelligerents.Of(r, war);
		int seen = player.Length > 0 && r.SideAt(war, player, r.Now) is > 0 and int played ? played : 1;
		List<string> ours = sides.Side(seen);

		CPlaythroughTable started = r.T("war_started"), endedWar = r.T("war_ended");
		int startRow = started.Where(CWikiRecord.C(started, "war"), war).FirstOrDefault(-1);
		int endRow = endedWar.Where(CWikiRecord.C(endedWar, "war"), war).FirstOrDefault(-1);
		bool known = startRow >= 0, over = endRow >= 0;
		long from = known ? started.Hours[startRow] : r.Began;
		long to = over ? endedWar.Hours[endRow] : r.Now;

		// Each month the war was fought in, from its first to its last or today, and the net of the provinces passed. A war
		// under way as the record began is drawn from the month the record first saw a country join it: before that no
		// country was of a side, and nothing could pass between them.
		var spans = r.WarSpans(war);
		long gridFrom = from;
		if (!known && spans.Values.SelectMany(m => m.Spans).Where(s => s.From >= 0).Select(s => s.From).DefaultIfEmpty(-1).Min() is long joined and >= 0)
		{
			gridFrom = Math.Max(from, Math.Min(joined, to));
		}
		// A war still going whose month has only just begun - less than a day of it - has no square for it yet.
		long lastHour = !over && to - gridFrom >= Day && CWikiRecord.DateOf(to) is { Day: 1 } today && to - (long)today.DayNumber * Day < Day ? to - Day : to;
		CDate first = CWikiRecord.DateOf(gridFrom), last = CWikiRecord.DateOf(Math.Max(gridFrom, lastHour));
		var months = new List<(int Year, int Month, int Net)>();
		var index = new Dictionary<(int, int), int>();
		for (var month = new CDate(first.Year, first.Month, 1); month.DayNumber <= last.DayNumber; month = month.AddMonths(1))
		{
			index[(month.Year, month.Month)] = months.Count;
			months.Add((month.Year, month.Month, 0));
		}
		int SideAt(string tag, long hour) => r.SideIn(war, tag, hour);
		CPlaythroughTable control = r.T("province_controller");
		for (int row = control.FirstAtOrAfter(from); row < control.Count && control.Hours[row] <= to; row++)
		{
			long hour = control.Hours[row];
			int a = SideAt(r.Text(control[row, CWikiRecord.C(control, "from")]), hour), b = SideAt(r.Text(control[row, CWikiRecord.C(control, "to")]), hour);
			if (a == 0 || b == 0 || a == b)
			{
				continue;
			}
			CDate d = CWikiRecord.DateOf(hour);
			if (index.TryGetValue((d.Year, d.Month), out int i))
			{
				months[i] = (months[i].Year, months[i].Month, months[i].Net + (b == seen ? 1 : -1));
			}
		}

		// The figures under it, as the war's infobox states them: its battles, and the men the side lost in land battles.
		int battles = r.EngagementsOfWar(war).Select(r.BattleOf).Distinct().Count();
		// Each country's losses while on the side, a country that changed sides counting for each with its own.
		var losses = r.WarLossesBySide(war);
		long men = CWikiLosses.Sum(ours.Select(t => losses.TryGetValue((t, seen), out var l) ? l : new CWikiLosses())).Men;
		string side = sides.Text(seen);
		// One the record found over, as its infobox dates it: no day it ended.
		bool unseen = over && !CWikiRecord.EndSeen(endedWar, endRow);
		string dates = unseen ? (!known && to <= r.Began ? w.Text("WIKI_ENDED_BEFORE_RECORD", "Ended before the record began")
				: known ? w.Text("WIKI_SPAN_END_UNRECORDED", "$FROM$ – date not recorded", ("FROM", w.Date(from)))
				: w.Text("WIKI_FROM_START_TO_UNRECORDED", "From the start to a date not recorded"))
			: known
			? (over ? w.Span(from, to) : w.OpenSpan(from))
			: over ? w.Text("WIKI_FROM_START_TO", "From the start to $DATE$", ("DATE", w.Date(to))) : w.Text("WIKI_SINCE_START_CAP", "Since the start");

		var text = new StringBuilder();
		text.Append(w.Text("WIKI_SQUARES_TITLE", "$WAR$, in squares", ("WAR", r.WarName(war)))).Append('\n');
		text.Append(gridFrom > from ? w.Text("WIKI_SQUARES_DATES_FROM", "$DATES$; the squares from $MONTH$, when the record first saw a country join it",
			("DATES", dates), ("MONTH", CWikiWords.MonthYear(w, gridFrom))) : dates).Append('\n');
		foreach (string line in Grid(months))
		{
			text.Append(line).Append('\n');
		}
		// A war whose battles went to an earlier one says where, not "no battles".
		List<int> elsewhere = battles == 0 ? r.WarsTakingBattles(war) : new List<int>();
		text.Append(elsewhere.Count > 0
			? w.Text("WIKI_SQUARES_COUNTED_IN", "Its battles counted in $WARS$", ("WARS", w.And(elsewhere.Select(t => w.Text("WIKI_THE", "the") + " " + r.WarName(t)).ToList())))
			: w.Counted(battles, "WIKI_N_BATTLES", "battle", "battles", none: true));
		// A side that lost no one says nothing of it, as its infobox draws a dash.
		if (men > 0)
		{
			text.Append(" · ").Append(w.Text("WIKI_SQUARES_MEN", "$SIDE$ lost $N$ in land battles",
				("SIDE", CWikiWords.Capital(side)), ("N", CWikiWarPage.MenText(w, men))));
		}
		text.Append('\n');
		text.Append(w.Text("WIKI_SQUARES_RULE", "A square a month: $G$ more provinces passed to $SIDE$ from the other side than from it, $L$ fewer, $Q$ as many or none.",
			("G", Gained), ("SIDE", side), ("L", Lost), ("Q", Quiet)));
		return text.ToString();
	}
}
