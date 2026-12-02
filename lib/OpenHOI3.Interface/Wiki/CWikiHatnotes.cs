using System;
using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The lines under a page's title that send a reader elsewhere (<c>docs/mechanics/wiki.md</c>, section 4): a battle's
/// namesakes at its place, and the name a page was reached by.
/// </summary>
public static class CWikiHatnotes
{
	/// <summary>The other battles a hatnote names one by one; more, and it sends the reader to the place's page.</summary>
	public const int OthersNamed = 8;

	/// <summary>
	/// "For other battles at El Mansûra, see the First, Second, Fourth and Fifth Battles of El Mansûra.": the other battles
	/// of a battle's kind at its place, in the order they began - those of one name by their numbers, each a link - or
	/// null where it is the only one. More than <see cref="OthersNamed"/>, and they are counted, the place's page named.
	/// </summary>
	public static List<CWikiRun>? OtherBattles(CWikiRecord r, int battle)
	{
		CWikiWords w = r.Words;
		battle = r.BattleOf(battle);
		var first = r.Eng(battle);
		var others = r.AllBattles().Where(b => b != battle && r.Eng(b).Province == first.Province && r.Eng(b).Kind == first.Kind)
			.OrderBy(b => r.Eng(b).Start).ThenBy(b => b).ToList();
		if (others.Count == 0)
		{
			return null;
		}
		string place = r.Province(first.Province);
		if (others.Count > OthersNamed)
		{
			return w.Runs("WIKI_HATNOTE_MANY_BATTLES", "For the $N$ other battles at $PLACE$, see $LINK$.", ("N", Plain(CWikiWords.Figure(others.Count))),
				("PLACE", Plain(place)), ("LINK", Province(r, first.Province)));
		}
		var items = new List<List<CWikiRun>>();
		foreach (var name in others.GroupBy(b => r.Numbered(b).Plain, StringComparer.OrdinalIgnoreCase))
		{
			var numbered = name.Where(b => r.Numbered(b).Number > 0).ToList();
			if (numbered.Count >= 2)
			{
				// The battles of a name by their numbers: "the First, Second and Fifth Battles of X", each number a link.
				int n = r.Numbered(numbered[0]).Number;
				string ordinal = w.Ordinal(n), named = r.BattleName(numbered[0]);
				string bare = named.StartsWith(ordinal + " ", StringComparison.Ordinal) ? named[(ordinal.Length + 1)..] : name.Key;
				var ordinals = numbered.Select(b => new List<CWikiRun> { new(w.Ordinal(r.Numbered(b).Number), new CWikiAddress(EWikiKind.Battle, b.ToString())) });
				items.Add(Join(Plain(w.Text("WIKI_THE", "the") + " "), List(w, ordinals), Plain(" " + Plural(bare))));
			}
			else
			{
				items.AddRange(name.Select(b => Join(Plain(w.Text("WIKI_THE", "the") + " "), Battle(r, b))));
			}
		}
		return w.Runs("WIKI_HATNOTE_BATTLES", "For other battles at $PLACE$, see $LIST$.", ("PLACE", Plain(place)), ("LIST", List(w, items)));
	}

	/// <summary>
	/// A battle's name in the plural, its first noun made many: "Battles of X", "air battles over X", "Sieges of X" - an
	/// English rule, as the names are English.
	/// </summary>
	public static string Plural(string name)
	{
		int at = new[] { " of ", " over ", " on ", " in " }.Select(m => name.IndexOf(m, StringComparison.Ordinal)).Where(i => i > 0).DefaultIfEmpty(-1).Min();
		return at > 0 ? name[..at] + "s" + name[at..] : name;
	}

	/// <summary>"(Redirected from Battle of Pinerolo)": the name a page was reached by.</summary>
	public static List<CWikiRun> Redirected(CWikiWords w, string from) =>
		Plain(w.Text("WIKI_REDIRECTED_FROM", "(Redirected from $NAME$)", ("NAME", from)));
}
