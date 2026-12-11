using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Countries;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The battles between two commanders, two units or two countries, a list article (<c>docs/mechanics/wiki.md</c>,
/// section 4, *The record book*): <c>wiki://versus/leader-230-501</c>, <c>wiki://versus/unit-12-345</c>,
/// <c>wiki://versus/country-GER-FRA</c>. A lead that counts them and says who won how many, then every battle they met
/// in - where they stood in opposing camps (<see cref="CWikiRivals"/>) - with its result, the latest first.
/// </summary>
public static class CWikiVersusPage
{
	public static CWikiAddress Address(char kind, string one, string other) =>
		new(EWikiKind.Versus, $"{(kind == 'L' ? "leader" : kind == 'U' ? "unit" : "country")}-{one}-{other}");

	/// <summary>
	/// What an address names: the kind and the two subjects, each as the record writes it - a tag in capitals, a number
	/// without leading noughts - and two others; null where it names none, or the same twice ("country-ger-GER", "unit-07-7").
	/// </summary>
	public static (char Kind, string One, string Other)? Parse(string id)
	{
		string[] parts = id.Split('-');
		if (parts.Length != 3 || parts[1].Length == 0 || parts[2].Length == 0)
		{
			return null;
		}
		char kind = parts[0].ToLowerInvariant() switch { "leader" => 'L', "unit" => 'U', "country" => 'C', _ => ' ' };
		string? Standard(string part) => kind == 'C' ? part.ToUpperInvariant()
			: int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int n) ? n.ToString(CultureInfo.InvariantCulture) : null;
		if (kind == ' ' || Standard(parts[1]) is not { } one || Standard(parts[2]) is not { } other || one == other)
		{
			return null;
		}
		return (kind, one, other);
	}

	public static CWikiPage? Build(CWikiRecord r, string id, CWikiAccess? access = null)
	{
		if (Parse(id) is not (char kind, string one, string other))
		{
			return null;
		}
		if (kind == 'L' && (!r.State.Leaders.ContainsKey(int.Parse(one, CultureInfo.InvariantCulture)) || !r.State.Leaders.ContainsKey(int.Parse(other, CultureInfo.InvariantCulture)))
			|| kind == 'C' && (r.State.Country(new CCountryTag(one)) is null || r.State.Country(new CCountryTag(other)) is null))
		{
			return null;
		}
		if (access is { FullAccess: false })
		{
			if (kind == 'L' && (!access.IsLeaderVisible(int.Parse(one, CultureInfo.InvariantCulture)) || !access.IsLeaderVisible(int.Parse(other, CultureInfo.InvariantCulture))))
			{
				return null;
			}
			if (kind == 'U' && (!access.IsUnitKnown(int.Parse(one, CultureInfo.InvariantCulture)) || !access.IsUnitKnown(int.Parse(other, CultureInfo.InvariantCulture))))
			{
				return null;
			}
		}
		CWikiWords w = r.Words;
		CWikiRecordBook book = r.Book;
		List<CWikiBout> met = CWikiRivals.Between(book, kind, one, other);
		if (access is { FullAccess: false })
		{
			met = met.Where(x => access.IsBattleVisible(x.Battle)).ToList();
		}
		// Two units that never met: a page only where each has fought, both being units the record knows.
		if (kind == 'U' && met.Count == 0 && (book.UnitBouts(int.Parse(one, CultureInfo.InvariantCulture)).Count == 0
			|| book.UnitBouts(int.Parse(other, CultureInfo.InvariantCulture)).Count == 0))
		{
			return null;
		}
		string a = CWikiRivals.Name(r, kind, one), b = CWikiRivals.Name(r, kind, other);
		var page = new CWikiPage(Address(kind, one, other), Title(r, kind, one, other))
		{
			Kind = w.Text("WIKI_KIND_VERSUS", "List of battles"),		};
		var A = CWikiRivals.Named(r, kind, one);
		var B = CWikiRivals.Named(r, kind, other);
		if (met.Count == 0)
		{
			page.Lead.AddRange(Capitalised(w.Runs("WIKI_VERSUS_NONE_SINCE", "$A$ and $B$ have not met in battle since $START$.", ("A", A), ("B", B), ("START", Plain(w.Date(r.Began))))));
			return page;
		}
		int won = met.Count(x => x.Result > 0), lost = met.Count(x => x.Result < 0), open = met.Count(x => !x.Over && x.Result == 0);
		int undecided = met.Count - won - lost - open;
		bool going = met.Any(x => !x.Over);
		long first = met.Min(x => x.Start), last = met.Max(x => x.End);
		var lead = w.Runs(going ? "WIKI_VERSUS_LEAD_GOING" : "WIKI_VERSUS_LEAD", going ? "$A$ and $B$ have met in $N$, since $FROM$." : "$A$ and $B$ met in $N$, $SPAN$.",
			("A", A), ("B", B), ("N", Plain(w.Counted(met.Count, "WIKI_N_BATTLES", "battle", "battles"))),
			("FROM", Plain(w.Date(first))), ("SPAN", Plain(CWikiRecord.DateOf(first) == CWikiRecord.DateOf(last) ? w.Text("WIKI_ON_DATE", "on $DATE$", ("DATE", w.Date(first)))
				: w.Span(first, last))));
		page.Lead.AddRange(Capitalised(lead));
		var parts = new List<string>();
		if (undecided > 0)
		{
			parts.Add(undecided == 1 ? w.Text("WIKI_VERSUS_UNDECIDED_ONE", "one was not decided")
				: w.Text("WIKI_VERSUS_UNDECIDED", "$N$ were not decided", ("N", w.Count(undecided))));
		}
		if (open > 0)
		{
			parts.Add(open == 1 ? w.Text("WIKI_VERSUS_OPEN_ONE", "one is still being fought")
				: w.Text("WIKI_VERSUS_OPEN", "$N$ are still being fought", ("N", w.Count(open))));
		}
		page.Lead.Add(CWikiRun.Plain(" "));
		page.Lead.AddRange(w.Runs("WIKI_VERSUS_RESULT", "Of these, $A$ won $W$ and $B$ $L$$REST$.", ("A", A), ("B", B),
			("W", Plain(w.CountNone(won))), ("L", Plain(w.CountNone(lost))),
			("REST", Plain(parts.Count == 0 ? "" : "; " + w.And(parts)))));

		bool kinds = met.Select(x => r.Eng(x.Battle).Kind).Distinct().Count() > 1;
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.Add((w.Text("WIKI_COL_BATTLE", "Battle"), false));
		table.Columns.Add((w.Text("WIKI_COL_DATES", "Dates"), false));
		if (kinds)
		{
			table.Columns.Add((w.Text("WIKI_COL_KIND", "Kind"), false));
		}
		table.Columns.Add((w.Text("WIKI_COL_VICTOR", "Victor"), false));
		// The men each lost, where both are men: two commanders of armies, two army units, or two countries.
		bool men = kind switch
		{
			'L' => new[] { one, other }.All(x => r.State.Leaders[int.Parse(x, CultureInfo.InvariantCulture)].Type == OpenHOI3.Sim.Leaders.ELeaderType.Land),
			'U' => new[] { one, other }.All(x => book.GroupOf(int.Parse(x, CultureInfo.InvariantCulture)) == CWikiRecordBook.LandUnits),
			_ => true,
		};
		var theirs = new Dictionary<int, CWikiBout>();
		foreach (CWikiBout y in CWikiRivals.Bouts(book, kind, other))
		{
			theirs.TryAdd(y.Battle, y);
		}
		if (men)
		{
			table.Columns.Add((w.Text("WIKI_COL_CASUALTIES", "Casualties"), true));
		}
		long totalOne = 0, totalOther = 0;
		foreach (CWikiBout x in met.OrderByDescending(x => x.Start).ThenByDescending(x => x.Battle))
		{
			string victor = x.Result > 0 ? a : x.Result < 0 ? b : x.Over ? w.Text("WIKI_INCONCLUSIVE", "Inconclusive") : w.Text("WIKI_ONGOING_CAP", "Ongoing");
			var cells = new List<List<CWikiRun>> { Battle(r, x.Battle), Plain(CWikiUnitPage.Dates(r, x.Battle)) };
			var keys = new List<IComparable> { r.BattleName(x.Battle), x.Start };
			if (kinds)
			{
				string kindName = CWikiWords.Capital(CWikiWarPage.KindName(w, r.Eng(x.Battle).Kind));
				cells.Add(Plain(kindName));
				keys.Add(kindName);
			}
			cells.Add(x.Result == 0 ? new() { new CWikiRun(victor, Muted: true) } : x.Result > 0 ? CWikiRivals.Link(r, kind, one) : CWikiRivals.Link(r, kind, other));
			keys.Add(victor);
			if (men)
			{
				// A battle still being fought has no figure: what it cost is known once it ends.
				bool summaryOnly = access is { FullAccess: false } && access.BattleAccess(x.Battle) == EWikiBattleAccess.PublicSummary;
				CWikiBout? y = theirs.GetValueOrDefault(x.Battle);
				bool showMen = x.Over && !summaryOnly;
				long mine = showMen ? Lost(kind, x) : 0, yours = showMen && y is not null ? Lost(kind, y) : 0;
				totalOne += showMen ? Raw(kind, x) : 0;
				totalOther += showMen && y is not null ? Raw(kind, y) : 0;
				cells.Add(showMen ? Plain(CWikiWords.Figure(mine) + "–" + CWikiWords.Figure(yours)) : new() { new CWikiRun("–", Muted: true) });
				keys.Add(showMen ? mine + yours : -1);
			}
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		if (men)
		{
			// The totals of the exact figures, rounded once.
			var total = new List<List<CWikiRun>> { Plain(w.Text("WIKI_TOTAL", "Total")), Plain("") };
			if (kinds)
			{
				total.Add(Plain(""));
			}
			total.Add(Plain(""));
			total.Add(Plain(CWikiWords.Figure(Men(kind, totalOne)) + "–" + CWikiWords.Figure(Men(kind, totalOther))));
			table.Rows.Add((total, true));
			// A total row is drawn last however the table is sorted: its keys only need to be of its columns' kinds.
			table.Keys.Add(table.Keys[0]);
		}
		// Each named as the title names it, "the" before a country that takes it.
		string Whose(string id, string name) => w.Possessive(kind == 'C' && r.TakesThe(id) ? w.Text("WIKI_THE", "the") + " " + name : name);
		string casualties = !men ? ""
			: " " + w.Text(kind switch { 'L' => "WIKI_NOTE_VERSUS_CASUALTIES_LEADER", 'U' => "WIKI_NOTE_VERSUS_CASUALTIES_UNIT", _ => "WIKI_NOTE_VERSUS_CASUALTIES_COUNTRY" }, kind switch
			{
				'L' => "Casualties: the men $A$ side lost, then those $B$ side lost, in the land engagements of the battle each was in; a point of a brigade's strength is a hundred men. None is given for a battle still being fought; the total is of the exact figures, rounded once.",
				'U' => "Casualties: the men the $NAME_A$ lost, then those the $NAME_B$ lost, over the whole battle; a point of a brigade's strength is a hundred men. None is given for a battle still being fought; the total is of the exact figures, rounded once.",
				_ => "Casualties: the men $A$ army lost, then those $B$ army lost, on land and under air attack; a point of a brigade's strength is a hundred men. None is given for a battle still being fought; the total is of the exact figures, rounded once.",
			}, ("A", Whose(one, a)), ("B", Whose(other, b)), ("NAME_A", a), ("NAME_B", b));
		var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = kind switch
		{
			'L' => w.Text("WIKI_NOTE_VERSUS_LEADER", "The battles the two fought in opposing camps, each having led a side in it or a unit under each having fought there; the victor is the commander whose side won it."),
			'U' => w.Text("WIKI_NOTE_VERSUS_UNIT", "The battles both units fought in, in opposing camps; the victor is the unit whose side won it."),
			_ => w.Text("WIKI_NOTE_VERSUS_COUNTRY", "The battles in which the two stood in opposing camps, a battle of coalitions counted for each pair; the victor is the country whose camp won it."),
		} + casualties });
		page.Sections.Add(section);
		CWikiVersusLinks.AddToVersus(r, page, kind, one, other, first);
		return page;
	}

	/// <summary>A bout's loss as the record book keeps it, in thousandths of strength: a country's, a commander's or a unit's.</summary>
	private static long Raw(char kind, CWikiBout bout) => bout.LostRaw;

	/// <summary>A loss kept as <see cref="Raw"/> keeps it, in men: a sum of bouts' rounded once.</summary>
	private static long Men(char kind, long raw) => CWikiRecord.Men(raw);

	private static long Lost(char kind, CWikiBout bout) => Men(kind, Raw(kind, bout));

	/// <summary>The title of the list of two's battles: "Battles between Rommel and Montgomery", a country with "the" where it takes one.</summary>
	public static string Title(CWikiRecord r, char kind, string one, string other)
	{
		CWikiWords w = r.Words;
		string a = CWikiRivals.Name(r, kind, one), b = CWikiRivals.Name(r, kind, other);
		return w.Text("WIKI_VERSUS_TITLE", "Battles between $A$ and $B$",
			("A", kind == 'C' && r.TakesThe(one) ? w.Text("WIKI_THE", "the") + " " + a : a), ("B", kind == 'C' && r.TakesThe(other) ? w.Text("WIKI_THE", "the") + " " + b : b));
	}
}
