using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Rivals and comrades (<c>docs/mechanics/wiki.md</c>, section 4, *The record book*), in a page's trivia: the enemy that
/// beat a commander, a unit or a country most often, whom it fought beside most, and - for a commander or a unit - its
/// head-to-head with those it met most, each a link to the list of their battles (<see cref="CWikiVersusPage"/>). Two
/// "met" where they stood in opposing camps of one battle - a commander by the battles his page counts, a unit by its
/// rows, a country by its camp - and a battle of many counts for each pair.
/// </summary>
public static class CWikiRivals
{
	/// <summary>The fewest battles a nemesis must have won, or a comrade shared, to be told.</summary>
	public const int Told = 2;

	/// <summary>The most names a sentence gives for a tie: more, and it says nothing.</summary>
	public const int TieNamed = 3;

	/// <summary>The rows of the head-to-head table drawn before "Show all".</summary>
	public const int Shown = 10;

	/// <summary>A subject's bouts: 'L' a commander's, 'U' a unit's, 'C' a country's.</summary>
	public static IReadOnlyList<CWikiBout> Bouts(CWikiRecordBook book, char kind, string id) => kind switch
	{
		'L' => book.LeaderBouts(int.Parse(id, CultureInfo.InvariantCulture)),
		'U' => book.UnitBouts(int.Parse(id, CultureInfo.InvariantCulture)),
		_ => book.CountryBouts(id),
	};

	/// <summary>Those of a kind in a battle, each with its camp: its commanders, its units, or the countries of one camp alone.</summary>
	public static IEnumerable<(string Id, int Camp)> In(CWikiRecordBook book, char kind, int battle)
	{
		switch (kind)
		{
			case 'L':
				return book.LeadersIn(battle).Select(p => (p.Key.ToString(CultureInfo.InvariantCulture), p.Value));
			case 'U':
				return book.UnitsIn(battle).Select(p => (p.Key.ToString(CultureInfo.InvariantCulture), p.Value));
			default:
				List<string> one = book.R.CampCountries(battle, 1), two = book.R.CampCountries(battle, 2);
				return one.Where(t => !two.Contains(t)).Select(t => (t, 1)).Concat(two.Where(t => !one.Contains(t)).Select(t => (t, 2)));
		}
	}

	/// <summary>Those a subject met in opposing camps, with what its camp won and lost against them; the most met first.</summary>
	public static List<CWikiRival> Opponents(CWikiRecordBook book, char kind, string id) => Tally(book, kind, id, enemies: true);

	/// <summary>Those a subject fought beside, in one camp, with how often; the most often first.</summary>
	public static List<CWikiRival> Comrades(CWikiRecordBook book, char kind, string id) => Tally(book, kind, id, enemies: false);

	private static List<CWikiRival> Tally(CWikiRecordBook book, char kind, string id, bool enemies)
	{
		if (kind is 'L' or 'U')
		{
			return TallyByNumber(book, kind, id, enemies);
		}
		var met = new Dictionary<string, (int Met, int Won, int Lost)>();
		foreach (CWikiBout b in Bouts(book, kind, id))
		{
			foreach ((string other, int camp) in In(book, kind, b.Battle))
			{
				if (other == id || (camp != b.Camp) != enemies)
				{
					continue;
				}
				(int m, int won, int lost) = met.GetValueOrDefault(other);
				met[other] = (m + 1, won + (b.Result > 0 ? 1 : 0), lost + (b.Result < 0 ? 1 : 0));
			}
		}
		return met.Select(p => new CWikiRival(p.Key, p.Value.Met, p.Value.Won, p.Value.Lost))
			.OrderByDescending(x => x.Met).ThenByDescending(x => x.Won).ThenBy(x => x.Id, StringComparer.Ordinal).ToList();
	}

	/// <summary>The battles two met in, opposing camps, by when each began: each with the first's camp and its result.</summary>
	public static List<CWikiBout> Between(CWikiRecordBook book, char kind, string one, string other)
	{
		var list = new List<CWikiBout>();
		foreach (CWikiBout b in Bouts(book, kind, one))
		{
			if (In(book, kind, b.Battle).Any(x => x.Id == other && x.Camp != b.Camp))
			{
				list.Add(b);
			}
		}
		return list;
	}

	/// <summary>A subject's name as a sentence gives it: a commander's, "the" and a unit's, a country's with "the" where it takes one.</summary>
	public static List<CWikiRun> Named(CWikiRecord r, char kind, string id) => kind switch
	{
		'L' => Leader(r, int.Parse(id, CultureInfo.InvariantCulture)),
		'U' => Join(Plain(r.Words.Text("WIKI_THE", "the") + " "), Unit(r, int.Parse(id, CultureInfo.InvariantCulture))),
		_ => Prose(r, id),
	};

	/// <summary>A subject's name alone, for a table: a link.</summary>
	public static List<CWikiRun> Link(CWikiRecord r, char kind, string id) => kind switch
	{
		'L' => Leader(r, int.Parse(id, CultureInfo.InvariantCulture)),
		'U' => Unit(r, int.Parse(id, CultureInfo.InvariantCulture)),
		_ => Country(r, id),
	};

	/// <summary>A subject's name as plain words.</summary>
	public static string Name(CWikiRecord r, char kind, string id) => kind switch
	{
		'L' => r.Leader(int.Parse(id, CultureInfo.InvariantCulture)),
		'U' => r.UnitName(int.Parse(id, CultureInfo.InvariantCulture)),
		_ => r.Country(id),
	};

	/// <summary>
	/// The trivia's "Rivals": the enemy that beat the subject most often and in how many of their meetings, whom it fought
	/// beside most, and - for a commander or a unit - a table of those it met most, each with a link to their battles.
	/// </summary>
	public static void Add(CWikiRecord r, CWikiPage page, char kind, string id)
	{
		CWikiWords w = r.Words;
		CWikiRecordBook book = r.Book;
		if (Bouts(book, kind, id).Count == 0)
		{
			return;
		}
		var section = new CWikiSection(w.Text("WIKI_TRIVIA_RIVALS", "Rivals"));
		var opponents = Opponents(book, kind, id);
		var told = new List<CWikiRun>();
		foreach (List<CWikiRun> sentence in Sentences(r, kind, id, opponents))
		{
			if (told.Count > 0)
			{
				told.Add(CWikiRun.Plain(" "));
			}
			told.AddRange(sentence);
		}
		if (told.Count > 0)
		{
			section.Text(told);
		}

		// The head-to-head, a commander's or a unit's: those met twice or more, the most met first.
		if (kind != 'C')
		{
			var rows = opponents.Where(o => o.Met >= Told).ToList();
			if (rows.Count > 0)
			{
				var table = new CWikiTable { Fit = true, Cap = Shown, Sortable = true };
				table.Columns.AddRange(new[] { (w.Text("WIKI_COL_OPPONENT", "Opponent"), false),
					(w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_MET", "Met"), true), (w.Text("WIKI_COL_WON", "Won"), true),
					(w.Text("WIKI_COL_LOST", "Lost"), true) });
				foreach (CWikiRival o in rows)
				{
					int oid = int.Parse(o.Id, CultureInfo.InvariantCulture);
					string tag = kind == 'L' ? CWikiRecordsPage.LeaderCountry(r, oid) : CWikiRecordsPage.UnitCountry(r, oid);
					table.Rows.Add((new List<List<CWikiRun>>
					{
						Link(r, kind, o.Id),
						tag.Length > 0 ? new() { new CWikiRun(r.Country(tag), new CWikiAddress(EWikiKind.Country, tag), Flag: tag, FlagOnly: true) } : Plain("–"),
						Versus(r, kind, id, o.Id, CWikiWords.Figure(o.Met)),
						Plain(o.Won > 0 ? CWikiWords.Figure(o.Won) : "–"), Plain(o.Lost > 0 ? CWikiWords.Figure(o.Lost) : "–"),
					}, false));
					table.Keys.Add(new IComparable[] { Name(r, kind, o.Id), tag.Length > 0 ? r.Country(tag) : "", o.Met, o.Won, o.Lost });
				}
				section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_TRIVIA_HEAD_TO_HEAD", "Head-to-head"), Table = table });
			}
		}
		if (section.Blocks.Count == 0)
		{
			return;
		}
		section.Explain(Note(w, kind));
		CWikiTrivia.Add(page, section);
	}

	/// <summary>
	/// The rivals' sentences, each whole: the enemy that beat the subject most often, and whom it fought beside most - none
	/// where it has neither to tell.
	/// </summary>
	public static List<List<CWikiRun>> Sentences(CWikiRecord r, char kind, string id) =>
		Bouts(r.Book, kind, id).Count == 0 ? new() : Sentences(r, kind, id, Opponents(r.Book, kind, id));

	private static List<List<CWikiRun>> Sentences(CWikiRecord r, char kind, string id, List<CWikiRival> opponents)
	{
		CWikiWords w = r.Words;
		CWikiRecordBook book = r.Book;
		var sentences = new List<List<CWikiRun>>();
		var subject = Named(r, kind, id);

		// The nemesis: the most defeats at one enemy's hands, ties named together.
		int most = opponents.Count == 0 ? 0 : opponents.Max(o => o.Lost);
		var nemeses = opponents.Where(o => o.Lost == most).ToList();
		if (most >= Told && nemeses.Count <= TieNamed)
		{
			(string key, string english) = (kind, nemeses.Count == 1) switch
			{
				('L', true) => ("WIKI_NEMESIS_COMMANDER", "The enemy commander who beat $NAME$ most often was"),
				('L', false) => ("WIKI_NEMESIS_COMMANDERS", "The enemy commanders who beat $NAME$ most often were"),
				('U', true) => ("WIKI_NEMESIS_UNIT", "The enemy unit that beat $NAME$ most often was"),
				('U', false) => ("WIKI_NEMESIS_UNITS", "The enemy units that beat $NAME$ most often were"),
				(_, true) => ("WIKI_NEMESIS_COUNTRY", "The enemy that beat $NAME$ most often was"),
				_ => ("WIKI_NEMESIS_COUNTRIES", "The enemies that beat $NAME$ most often were"),
			};
			var nemesis = w.Runs(key, english, ("NAME", subject));
			nemesis.Add(CWikiRun.Plain(" "));
			if (nemeses.Count == 1)
			{
				CWikiRival o = nemeses[0];
				// Every meeting lost reads as such, not "in two of their two meetings".
				(string oneKey, string oneEnglish) = o.Lost != o.Met || o.Met < 2 ? ("WIKI_NEMESIS_ONE", "$WHO$, in $LOST$ of their $MET$.")
					: o.Met == 2 ? ("WIKI_NEMESIS_ONE_BOTH", "$WHO$, in both of their $MET$.") : ("WIKI_NEMESIS_ONE_ALL", "$WHO$, in every one of their $MET$.");
				nemesis.AddRange(w.Runs(oneKey, oneEnglish, ("WHO", Named(r, kind, o.Id)),
					("LOST", Plain(w.Count(o.Lost))), ("MET", Versus(r, kind, id, o.Id, w.Counted(o.Met, kind == 'C' ? "WIKI_N_BATTLES" : "WIKI_N_MEETINGS",
						kind == 'C' ? "battle" : "meeting", kind == 'C' ? "battles" : "meetings")))));
			}
			else
			{
				nemesis.AddRange(w.Runs("WIKI_NEMESIS_TIED", "$WHO$, $N$ each.", ("WHO", List(w, nemeses.Select(o => Named(r, kind, o.Id)))),
					("N", Plain(w.Times(most)))));
			}
			sentences.Add(nemesis);
		}

		// A commander's or a unit's most met enemy, one alone, where the nemesis is not it: the way to the two's battles.
		var mostMet = opponents.Where(o => o.Met == opponents[0].Met).ToList();
		if (kind is 'L' or 'U' && mostMet.Count == 1 && mostMet[0].Met >= Told
			&& !(most >= Told && nemeses.Count == 1 && nemeses[0].Id == mostMet[0].Id))
		{
			sentences.Add(w.Runs(kind == 'L' ? "WIKI_MET_MOST_COMMANDER" : "WIKI_MET_MOST_UNIT",
				kind == 'L' ? "Of the enemy's commanders, $NAME$ met $WHO$ most often, in $N$." : "Of the enemy's units, $NAME$ met $WHO$ most often, in $N$.",
				("NAME", subject), ("WHO", Named(r, kind, mostMet[0].Id)),
				("N", Versus(r, kind, id, mostMet[0].Id, w.Counted(mostMet[0].Met, "WIKI_N_BATTLES", "battle", "battles")))));
		}

		// The comrades: the most battles in one camp with another, ties named together.
		var comrades = Comrades(book, kind, id);
		int together = comrades.Count == 0 ? 0 : comrades.Max(c => c.Met);
		var closest = comrades.Where(c => c.Met == together).ToList();
		if (together >= Told && closest.Count <= TieNamed)
		{
			var beside = Capitalised(w.Runs(closest.Count == 1 ? "WIKI_COMRADE_ONE" : "WIKI_COMRADES",
				closest.Count == 1 ? "$NAME$ fought most often beside $WHO$, in $N$." : "$NAME$ fought most often beside $WHO$, in $N$ each.",
				("NAME", subject), ("WHO", List(w, closest.Select(c => Named(r, kind, c.Id)))),
				("N", Plain(w.Counted(together, "WIKI_N_BATTLES", "battle", "battles")))));
			sentences.Add(beside);
		}
		return sentences;
	}

	/// <summary>The rule behind the rivals' figures, for a commander, a unit or a country.</summary>
	public static string Note(CWikiWords w, char kind) => kind switch
	{
		'L' => w.Text("WIKI_NOTE_RIVALS_LEADER", "Two commanders met where they fought in opposing camps of one battle, each having led a side in it or a unit under each having fought there; won and lost are the battle's results for this commander's side. A battle of many commanders counts for each pair, and fighting beside one another is counted the same way in one camp. Ties are named together."),
		'U' => w.Text("WIKI_NOTE_RIVALS_UNIT", "Two units met where both fought in one battle in opposing camps; won and lost are the battle's results for this unit's side. A battle of many units counts for each pair, and fighting beside one another is counted the same way in one camp. Ties are named together."),
		_ => w.Text("WIKI_NOTE_RIVALS_COUNTRY", "Two countries met where they stood in opposing camps of one battle; a battle of coalitions counts for each pair, and fighting beside one another is counted the same way in one camp. Ties are named together."),
	};

	/// <summary>Words that lead to the list of two subjects' battles.</summary>
	public static List<CWikiRun> Versus(CWikiRecord r, char kind, string one, string other, string text) =>
		new() { new CWikiRun(text, CWikiVersusPage.Address(kind, one, other)) };

	/// <summary>
	/// <see cref="Tally"/> for a commander or a unit, counted by number and named once at the end: a battle of many is met
	/// by each of its own, so naming each one each time was most of the stories' sifting. The subject is left out as the
	/// words of its address name it - "0508" names Keppler's bouts but not Keppler, as before.
	/// </summary>
	private static List<CWikiRival> TallyByNumber(CWikiRecordBook book, char kind, string id, bool enemies)
	{
		int self = int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n.ToString(CultureInfo.InvariantCulture) == id ? n : 0;
		bool selfNamed = self != 0 || id == "0";
		var met = new Dictionary<int, (int Met, int Won, int Lost)>();
		foreach (CWikiBout b in Bouts(book, kind, id))
		{
			// The book's own dictionary walked as itself, not through its interface: a battle of a corps has scores in it.
			var them = kind == 'L' ? book.LeadersIn(b.Battle) : book.UnitsIn(b.Battle);
			int won = b.Result > 0 ? 1 : 0, lost = b.Result < 0 ? 1 : 0;
			foreach ((int other, int camp) in them as Dictionary<int, int> ?? new Dictionary<int, int>(them))
			{
				if (selfNamed && other == self || (camp != b.Camp) != enemies)
				{
					continue;
				}
				ref var tally = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(met, other, out _);
				tally = (tally.Met + 1, tally.Won + won, tally.Lost + lost);
			}
		}
		return met.Select(p => new CWikiRival(p.Key.ToString(CultureInfo.InvariantCulture), p.Value.Met, p.Value.Won, p.Value.Lost))
			.OrderByDescending(x => x.Met).ThenByDescending(x => x.Won).ThenBy(x => x.Id, StringComparer.Ordinal).ToList();
	}
}
