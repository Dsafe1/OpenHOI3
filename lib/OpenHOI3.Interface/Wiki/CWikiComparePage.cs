using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page compared between two days (<c>docs/mechanics/wiki.md</c>, section 9),
/// <c>wiki://compare/1939-09-01/1940-09-01/country/GER</c>: its lines as an encyclopedia's difference between revisions
/// shows them, side by side - a line the earlier page had and the later has not on red, one the later has that the
/// earlier had not on green, a line of each part kept around them for its place - part by part, and how many of each.
/// A later day not before today's is the page as it stands, made by a past page's rules, so that what those leave out is
/// left out of both sides and not counted as new.
/// </summary>
public static class CWikiComparePage
{
	/// <summary>Lines kept around each change, for its place.</summary>
	public const int Context = 1;

	public static CWikiAddress Address(int fromDay, int toDay, CWikiAddress page) =>
		new(EWikiKind.Compare, $"{CWikiAsOf.DayText(fromDay)}/{CWikiAsOf.DayText(toDay)}/{page.Present.ToString()[CWikiAddress.Scheme.Length..]}");

	/// <summary>What a comparison's address names: its two days, the earlier first, and the page; null where it names none.</summary>
	public static (int From, int To, CWikiAddress Page)? Parse(string id)
	{
		string[] parts = id.Split('/', 3);
		if (parts.Length < 3 || CWikiAsOf.Split("x@" + parts[0]) is not (_, int from) || CWikiAsOf.Split("x@" + parts[1]) is not (_, int to)
			|| CWikiAddress.Parse(parts[2]) is not { } page || !CWikiAsOf.Kept(page.Kind) || page.Kind == EWikiKind.Redirect)
		{
			return null;
		}
		return from <= to ? (from, to, page.Present) : (to, from, page.Present);
	}

	/// <summary>
	/// The comparison's page. <paramref name="fromLabel"/> and <paramref name="toLabel"/> name its two sides where they are
	/// no days - two revisions of a page of the player's notes (section 8.1), "Revision 2 (1 May 1940)" - else each is its day.
	/// </summary>
	public static CWikiPage Build(CWikiWords w, CWikiAddress self, CWikiPage before, CWikiPage after, int fromDay, int toDay, CDate today,
		string? fromLabel = null, string? toLabel = null)
	{
		string name = after.Title;
		long fromHour = (long)fromDay * CGameState.HoursPerDay, toHour = (long)toDay * CGameState.HoursPerDay;
		var page = new CWikiPage(self, w.Text("WIKI_COMPARE_TITLE", "$NAME$: Difference between revisions", ("NAME", name)))
		{
			Kind = w.Text("WIKI_KIND_COMPARE", "Page comparison"),
			From = Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(today)))),
		};
		var a = CWikiPageText.Lines(before, w);
		var b = CWikiPageText.Lines(after, w);
		var ops = Grouped(CWikiDiff.Lines(a.Select(x => x.Part + "\u0001" + x.Line).ToList(), b.Select(x => x.Part + "\u0001" + x.Line).ToList()), a, b);
		int removed = ops.Count(o => o.Change < 0), added = ops.Count(o => o.Change > 0);
		var older = new List<CWikiRun> { new(fromLabel ?? w.Date(fromHour), before.Address) };
		var newer = new List<CWikiRun> { new(toLabel ?? (toDay >= today.DayNumber ? w.Text("WIKI_COMPARE_NOW", "today") : w.Date(toHour)), after.Address) };
		// "one line it had is gone", "two lines it had are gone": the verb as the count asks.
		string lost = w.Counted(removed, "WIKI_N_LINES", "line", "lines", none: true), news = w.Counted(added, "WIKI_N_LINES", "line", "lines", none: true);
		string goneText = removed == 1 ? w.Text("WIKI_COMPARE_GONE_ONE", "$N$ it had is gone", ("N", lost)) : w.Text("WIKI_COMPARE_GONE", "$N$ it had are gone", ("N", lost));
		string newText = added == 1 ? w.Text("WIKI_COMPARE_NEW_ONE", "$N$ is new", ("N", news)) : w.Text("WIKI_COMPARE_NEW", "$N$ are new", ("N", news));
		page.Lead.AddRange(fromLabel is null
			? w.Runs("WIKI_COMPARE_LEAD_PARTS", "The page $PAGE$ as it read on $FROM$, against $TO$: $GONE$, and $NEW$.",
				("PAGE", new List<CWikiRun> { new(name, after.Address) }), ("FROM", older), ("TO", newer), ("GONE", Plain(goneText)), ("NEW", Plain(newText)))
			: w.Runs("WIKI_COMPARE_LEAD_REVISIONS", "The page $PAGE$, $FROM$ against $TO$: $GONE$, and $NEW$.",
				("PAGE", new List<CWikiRun> { new(name, after.Address) }), ("FROM", older), ("TO", newer), ("GONE", Plain(goneText)), ("NEW", Plain(newText))));
		if (removed + added == 0)
		{
			page.Lead.AddRange(Plain(" " + w.Text("WIKI_COMPARE_SAME", "The two read the same.")));
			return page;
		}
		// Which lines are shown: the changed ones, and those of the same part kept beside them.
		var shown = new bool[ops.Count];
		string PartOf(int i) => ops[i].A >= 0 ? a[ops[i].A].Part : b[ops[i].B].Part;
		for (int i = 0; i < ops.Count; i++)
		{
			if (ops[i].Change == 0)
			{
				continue;
			}
			for (int j = System.Math.Max(0, i - Context); j <= System.Math.Min(ops.Count - 1, i + Context); j++)
			{
				shown[j] |= PartOf(j) == PartOf(i);
			}
		}
		CWikiSection? section = null;
		var sections = new Dictionary<string, CWikiSection>();
		CWikiTable? table = null;
		string part = "";
		for (int i = 0; i < ops.Count; i++)
		{
			if (!shown[i])
			{
				table = null;
				continue;
			}
			if (section is null || PartOf(i) != part)
			{
				// A part met again further down goes on under its own heading, never under a second one of the same name.
				part = PartOf(i);
				if (!sections.TryGetValue(part, out section))
				{
					section = new CWikiSection(part);
					sections.Add(part, section);
					page.Sections.Add(section);
				}
				table = null;
			}
			if (table is null)
			{
				table = new CWikiTable();
				table.Columns.Add((fromLabel ?? w.Text("WIKI_COMPARE_BEFORE", "As of $DATE$", ("DATE", w.Date(fromHour))), false));
				table.Columns.Add((toLabel ?? (toDay >= today.DayNumber ? w.Text("WIKI_COMPARE_AS_NOW", "As it stands") : w.Text("WIKI_COMPARE_BEFORE", "As of $DATE$", ("DATE", w.Date(toHour)))), false));
				section.Blocks.Add(new CWikiBlock { Table = table });
			}
			var (change, ia, ib) = ops[i];
			if (change == 0)
			{
				var kept = new List<CWikiRun> { new(a[ia].Line, Muted: true) };
				table.Rows.Add((new List<List<CWikiRun>> { kept, kept }, false));
			}
			else if (change < 0)
			{
				// Lines removed and those added after them in their place: side by side, the first gone beside the first new.
				int gone = i, lastNew;
				while (gone + 1 < ops.Count && ops[gone + 1].Change < 0 && PartOf(gone + 1) == part)
				{
					gone++;
				}
				lastNew = gone;
				while (lastNew + 1 < ops.Count && ops[lastNew + 1].Change > 0 && PartOf(lastNew + 1) == part)
				{
					lastNew++;
				}
				int removedCount = gone - i + 1, addedCount = lastNew - gone;
				for (int k = 0; k < System.Math.Max(removedCount, addedCount); k++)
				{
					table.Rows.Add((new List<List<CWikiRun>>
					{
						k < removedCount ? Changed("− " + a[ops[i + k].A].Line, -1) : new(),
						k < addedCount ? Changed("+ " + b[ops[gone + 1 + k].B].Line, 1) : new(),
					}, false));
				}
				i = lastNew;
			}
			else
			{
				table.Rows.Add(change < 0
					? (new List<List<CWikiRun>> { Changed("− " + a[ia].Line, -1), new() }, false)
					: (new List<List<CWikiRun>> { new(), Changed("+ " + b[ib].Line, 1) }, false));
			}
		}
		return page;
	}

	private static List<CWikiRun> Changed(string line, int change) => new() { new CWikiRun(line) { Change = change } };

	/// <summary>
	/// The changes between two lines both pages hold, each part's together in the order the parts stand in the later page,
	/// its lines gone before those new: a longest common subsequence may leave one part's lines on both sides of another's.
	/// </summary>
	private static List<(int Change, int A, int B)> Grouped(List<(int Change, int A, int B)> ops, List<(string Part, string Line)> a, List<(string Part, string Line)> b)
	{
		var rank = new Dictionary<string, int>();
		foreach (string part in b.Select(x => x.Part).Concat(a.Select(x => x.Part)))
		{
			rank.TryAdd(part, rank.Count);
		}
		int Rank((int Change, int A, int B) op) => rank[op.A >= 0 ? a[op.A].Part : b[op.B].Part];
		var grouped = new List<(int Change, int A, int B)>();
		for (int i = 0; i < ops.Count;)
		{
			if (ops[i].Change == 0)
			{
				grouped.Add(ops[i++]);
				continue;
			}
			int end = i;
			while (end < ops.Count && ops[end].Change != 0)
			{
				end++;
			}
			grouped.AddRange(ops.Skip(i).Take(end - i).OrderBy(Rank).ThenBy(op => op.Change));
			i = end;
		}
		return grouped;
	}
}
