using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The pacts between countries and what a war's end gave, read from the record (<c>pact</c>, <c>war_goal</c>,
/// <c>peace</c>, <c>exile</c>; <c>docs/mechanics/playthrough.md</c>, section 3): each pact's span, from the hour it was
/// made - or the record's first, where it stood then - to the hour it ended, and the sentence each telling of one says.
/// For a country's foreign relations, a war's course and aftermath, a day's and a year's events and the papers
/// (<c>docs/mechanics/wiki.md</c>, section 4).
/// </summary>
public static class CWikiPacts
{
	/// <summary>
	/// A pact's span: its kind and its two countries; the hour it was told made, or standing as the record began keeping
	/// pacts (<see cref="Standing"/>); its own start as the game kept it, an hour, 0 where it kept none; the hour it ended,
	/// -1 where it stands.
	/// </summary>
	public sealed record CSpan(EPact Kind, string Country, string Other, long From, bool Standing, long Since, long To);

	/// <summary>The kinds a day's and a year's page, a war's course and the papers tell: not trade, influence or debts, which come and go by the hundred.</summary>
	public static bool Told(EPact kind) => kind is EPact.Alliance or EPact.NonAggression or EPact.Guarantee or EPact.MilitaryAccess
		or EPact.Embargo or EPact.LendLease or EPact.Align or EPact.TechnologySharing;

	/// <summary>
	/// The hour from which the record keeps pacts and what wars' ends gave (<see cref="CPlaythroughPacts.KeptFrom"/>): the
	/// game's start, or the load of a save recorded before they were kept, whether or not a pact stood then; -1 where it
	/// keeps none - a save of an older engine's - or a page as of a day before it, whose pages say so and guess nothing.
	/// </summary>
	public static long RecordedSince(CWikiRecord r)
	{
		long kept = r.Record.Pacts.KeptFrom;
		return kept < 0 || kept > r.Now ? -1 : kept;
	}

	/// <summary>Whether a war goal's sentence tells a country's annexation at an hour: the war's page's test, a day's and a year's.</summary>
	public static bool AnnexedByGoal(List<CGoal> goals, string country, long hour) =>
		goals.Any(g => g.Annexed && g.Country == country && g.Hour == hour);

	/// <summary>
	/// Whether an alliance made at an hour is an overlord's with the puppet it made: a war goal that made one the other's
	/// puppet that hour, or the next day's turn telling one the other's overlord (<c>overlord</c>, written at a day's turn).
	/// The game makes that alliance with the puppet (<c>CPuppets.Make</c>); a page tells the puppet, not a treaty.
	/// </summary>
	public static bool PuppetsAlliance(CWikiRecord r, List<CGoal> goals, long hour, string a, string b)
	{
		if (goals.Any(g => g.Puppet && g.Hour == hour && (g.Actor == a && g.Country == b || g.Actor == b && g.Country == a)))
		{
			return true;
		}
		CPlaythroughTable overlord = r.Full("overlord");
		int country = CWikiRecord.C(overlord, "country"), to = CWikiRecord.C(overlord, "to");
		for (int row = overlord.FirstAtOrAfter(hour); row < overlord.Count && overlord.Hours[row] <= hour + CGameState.HoursPerDay; row++)
		{
			string c = r.Text(overlord[row, country]), o = r.Text(overlord[row, to]);
			if (c == a && o == b || c == b && o == a)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Whether an alliance that ended at an hour was folded into a faction: one of the two joining the faction the other was
	/// in, which takes away its alliances with the faction's members (<c>CFactionOffers</c>) - told by the next day's turn
	/// (<c>faction</c>, written at a day's turn). Not an alliance ended, but the two in one faction.
	/// </summary>
	public static bool IntoFaction(CWikiRecord r, long hour, string a, string b)
	{
		CPlaythroughTable faction = r.Full("faction");
		int country = CWikiRecord.C(faction, "country"), to = CWikiRecord.C(faction, "to");
		for (int row = faction.FirstAtOrAfter(hour); row < faction.Count && faction.Hours[row] <= hour + CGameState.HoursPerDay; row++)
		{
			string joiner = r.Text(faction[row, country]), joined = r.Text(faction[row, to]);
			if (joined.Length > 0 && (joiner == a && FactionAt(r, b, faction.Hours[row]) == joined || joiner == b && FactionAt(r, a, faction.Hours[row]) == joined))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The faction a country was in at an hour, by the record's <c>faction</c> rows: "" where it was in none.</summary>
	private static string FactionAt(CWikiRecord r, string tag, long hour)
	{
		CPlaythroughTable faction = r.Full("faction");
		int code = r.Record.Texts.Find(tag);
		if (code == 0)
		{
			return "";
		}
		List<int> rows = faction.Where(CWikiRecord.C(faction, "country"), code, 0, hour + 1);
		return rows.Count == 0 ? "" : r.Text(faction[rows[^1], CWikiRecord.C(faction, "to")]);
	}

	/// <summary>Whether two countries were set on opposite sides of a war that broke out at an hour: a pact between them its outbreak ended.</summary>
	public static bool WarBetween(CWikiRecord r, long hour, string a, string b)
	{
		CPlaythroughTable started = r.T("war_started"), sides = r.T("war_side");
		(int first, int end) = started.Between(hour, hour + 1);
		for (int row = first; row < end; row++)
		{
			int war = started[row, CWikiRecord.C(started, "war")];
			string attacker = r.Text(started[row, CWikiRecord.C(started, "attacker")]), defender = r.Text(started[row, CWikiRecord.C(started, "defender")]);
			int Side(string tag)
			{
				if (tag == attacker)
				{
					return 1;
				}
				if (tag == defender)
				{
					return 2;
				}
				foreach (int s in sides.Where(CWikiRecord.C(sides, "war"), war))
				{
					if (sides.Hours[s] == hour && r.Text(sides[s, CWikiRecord.C(sides, "country")]) == tag)
					{
						return sides[s, CWikiRecord.C(sides, "attacking")] == 1 ? 1 : 2;
					}
				}
				return 0;
			}
			int sa = Side(a), sb = Side(b);
			if (sa > 0 && sb > 0 && sa != sb)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Every span of a country's pacts, either party, in the order they were told; all of them where <paramref name="tag"/> is null.</summary>
	public static List<CSpan> Spans(CWikiRecord r, string? tag)
	{
		CPlaythroughTable pact = r.T("pact");
		int country = CWikiRecord.C(pact, "country"), other = CWikiRecord.C(pact, "other"), kind = CWikiRecord.C(pact, "pact"),
			made = CWikiRecord.C(pact, "made"), since = CWikiRecord.C(pact, "since");
		IEnumerable<int> rows;
		if (tag is null)
		{
			rows = Enumerable.Range(0, pact.Count);
		}
		else
		{
			int code = r.Record.Texts.Find(tag);
			if (code == 0)
			{
				return new List<CSpan>();
			}
			rows = pact.Where(country, code).Concat(pact.Where(other, code)).Distinct().OrderBy(row => row);
		}
		var spans = new List<CSpan>();
		var open = new Dictionary<(EPact, string, string), int>();
		foreach (int row in rows)
		{
			var key = ((EPact)pact[row, kind], r.Text(pact[row, country]), r.Text(pact[row, other]));
			int figure = pact[row, made];
			if (figure == 0)
			{
				if (open.Remove(key, out int at))
				{
					spans[at] = spans[at] with { To = pact.Hours[row] };
				}
				continue;
			}
			if (!open.ContainsKey(key))
			{
				open[key] = spans.Count;
				spans.Add(new CSpan(key.Item1, key.Item2, key.Item3, pact.Hours[row], figure == CPlaythroughPacts.Standing, pact[row, since], -1));
			}
		}
		return spans;
	}

	/// <summary>A pact's kind in a table's cell: "Non-aggression pact".</summary>
	public static string Name(CWikiWords w, EPact kind) => kind switch
	{
		EPact.Alliance => w.Text("WIKI_PACT_ALLIANCE", "Alliance"),
		EPact.NonAggression => w.Text("WIKI_PACT_NAP", "Non-aggression pact"),
		EPact.Guarantee => w.Text("WIKI_PACT_GUARANTEE", "Guarantee"),
		EPact.MilitaryAccess => w.Text("WIKI_PACT_ACCESS", "Military access"),
		EPact.Embargo => w.Text("WIKI_PACT_EMBARGO", "Embargo"),
		EPact.Influence => w.Text("WIKI_PACT_INFLUENCE", "Influence"),
		EPact.Align => w.Text("WIKI_PACT_ALIGN", "Alignment"),
		EPact.Trade => w.Text("WIKI_PACT_TRADE", "Trade"),
		EPact.LendLease => w.Text("WIKI_PACT_LEND_LEASE", "Lend-lease"),
		EPact.TechnologySharing => w.Text("WIKI_PACT_TECHNOLOGY", "Technology shared"),
		_ => w.Text("WIKI_PACT_DEBT", "Leave to run a debt"),
	};

	/// <summary>
	/// What a pact's making or ending says, a sentence: "Germany and the Soviet Union signed a non-aggression pact.", "The
	/// alliance between Poland and Romania ended."
	/// </summary>
	public static List<CWikiRun> Sentence(CWikiRecord r, EPact kind, string country, string other, bool made)
	{
		CWikiWords w = r.Words;
		var a = ("A", (IReadOnlyList<CWikiRun>)Prose(r, country));
		var b = ("B", (IReadOnlyList<CWikiRun>)Prose(r, other));
		return Capitalised(kind switch
		{
			EPact.Alliance => made ? w.Runs("WIKI_PACT_ALLIANCE_MADE", "$A$ and $B$ concluded an alliance.", a, b)
				: w.Runs("WIKI_PACT_ALLIANCE_ENDED", "The alliance between $A$ and $B$ ended.", a, b),
			EPact.NonAggression => made ? w.Runs("WIKI_PACT_NAP_MADE", "$A$ and $B$ signed a non-aggression pact.", a, b)
				: w.Runs("WIKI_PACT_NAP_ENDED", "The non-aggression pact between $A$ and $B$ ended.", a, b),
			EPact.Guarantee => made ? w.Runs("WIKI_PACT_GUARANTEE_MADE", "$A$ guaranteed the independence of $B$.", a, b)
				: w.Runs("WIKI_PACT_GUARANTEE_ENDED", "$A$'s guarantee of $B$ ended.", a, b),
			EPact.MilitaryAccess => made ? w.Runs("WIKI_PACT_ACCESS_MADE", "$B$ granted $A$ military access.", a, b)
				: w.Runs("WIKI_PACT_ACCESS_ENDED", "$A$'s military access to $B$ ended.", a, b),
			EPact.Embargo => made ? w.Runs("WIKI_PACT_EMBARGO_MADE", "$A$ placed an embargo on $B$.", a, b)
				: w.Runs("WIKI_PACT_EMBARGO_ENDED", "$A$'s embargo on $B$ ended.", a, b),
			EPact.Influence => made ? w.Runs("WIKI_PACT_INFLUENCE_MADE", "$A$ began to influence $B$.", a, b)
				: w.Runs("WIKI_PACT_INFLUENCE_ENDED", "$A$ stopped influencing $B$.", a, b),
			EPact.Align => made ? w.Runs("WIKI_PACT_ALIGN_MADE", "$A$ began to align towards $B$'s faction.", a, b)
				: w.Runs("WIKI_PACT_ALIGN_ENDED", "$A$ stopped aligning towards $B$'s faction.", a, b),
			EPact.Trade => made ? w.Runs("WIKI_PACT_TRADE_MADE", "$A$ began to send goods to $B$.", a, b)
				: w.Runs("WIKI_PACT_TRADE_ENDED", "$A$ stopped sending goods to $B$.", a, b),
			EPact.LendLease => made ? w.Runs("WIKI_PACT_LEND_LEASE_MADE", "$A$ began to send lend-lease to $B$.", a, b)
				: w.Runs("WIKI_PACT_LEND_LEASE_ENDED", "$A$'s lend-lease to $B$ ended.", a, b),
			EPact.TechnologySharing => made ? w.Runs("WIKI_PACT_TECHNOLOGY_MADE", "$A$ began to share technology with $B$.", a, b)
				: w.Runs("WIKI_PACT_TECHNOLOGY_ENDED", "$A$ stopped sharing technology with $B$.", a, b),
			_ => made ? w.Runs("WIKI_PACT_DEBT_MADE", "$B$ let $A$ run a debt with it.", a, b)
				: w.Runs("WIKI_PACT_DEBT_ENDED", "$A$'s leave to run a debt with $B$ ended.", a, b),
		});
	}

	/// <summary>A sentence without its full stop, for a timeline's entry.</summary>
	public static List<CWikiRun> Unstopped(List<CWikiRun> runs)
	{
		var copy = runs.ToList();
		if (copy.Count > 0 && copy[^1].Text.EndsWith('.'))
		{
			copy[^1] = copy[^1] with { Text = copy[^1].Text[..^1] };
		}
		return copy;
	}

	/// <summary>
	/// The pacts that ended at an hour between two countries of a war's two sides, in the record's order: those a war's
	/// declaration broke, told at the hour it broke out (<c>war.md</c>, section 5). The kinds a page tells alone.
	/// </summary>
	public static List<(EPact Kind, string Country, string Other)> EndedBetween(CWikiRecord r, long hour, Func<string, int> side)
	{
		return Between(r, hour, hour).Where(p => !p.Made && side(p.Country) is var a and > 0 && side(p.Other) is var b and > 0 && a != b)
			.Select(p => (p.Kind, p.Country, p.Other)).ToList();
	}

	/// <summary>A war goal enforced at a capitulation, as the record tells it (<c>war_goal</c>).</summary>
	public sealed record CGoal(long Hour, int War, string Actor, string Country, string Type, bool Unasked, bool Peace, bool Annexed,
		bool Exiled, bool Puppet, int Provinces, string Region, string Third);

	/// <summary>The war goals enforced, of a war, or of every war where <paramref name="war"/> is 0, in order.</summary>
	public static List<CGoal> Goals(CWikiRecord r, int war = 0)
	{
		CPlaythroughTable goals = r.T("war_goal");
		int F(int row, string column) => goals[row, CWikiRecord.C(goals, column)];
		string S(int row, string column) => r.Text(F(row, column));
		IEnumerable<int> rows = war > 0 ? goals.Where(CWikiRecord.C(goals, "war"), war) : Enumerable.Range(0, goals.Count);
		return rows.Select(row => new CGoal(goals.Hours[row], F(row, "war"), S(row, "actor"), S(row, "country"), S(row, "type"), F(row, "unasked") == 1,
			F(row, "peace") == 1, F(row, "annexed") == 1, F(row, "exiled") == 1, F(row, "puppet") == 1, F(row, "provinces"), S(row, "region"), S(row, "third"))).ToList();
	}

	/// <summary>A war goal's type by the game's name for it, or its key where the game has none.</summary>
	public static string GoalName(CWikiWords w, string type) => w.Has(type) ? w.Game(type) : type;

	/// <summary>
	/// A goal enforced, a sentence of what it did: "Germany enforced its war goal “Conquer” on Poland, which was annexed." A
	/// goal the capitulation made up, none of the war's passing, is imposed: "Germany imposed the war goal “Conquer” on Poland".
	/// </summary>
	public static List<CWikiRun> GoalSentence(CWikiRecord r, CGoal goal, bool period = true, Func<string, bool, List<CWikiRun>>? named = null)
	{
		CWikiWords w = r.Words;
		named ??= (tag, _) => Prose(r, tag);
		var actor = ("A", (IReadOnlyList<CWikiRun>)named(goal.Actor, true));
		var country = ("C", (IReadOnlyList<CWikiRun>)named(goal.Country, false));
		var type = ("G", (IReadOnlyList<CWikiRun>)Plain(GoalName(w, goal.Type)));
		List<CWikiRun> head = goal.Unasked
			? w.Runs("WIKI_GOAL_IMPOSED", "$A$ imposed the war goal “$G$” on $C$", actor, type, country)
			: w.Runs("WIKI_GOAL_ENFORCED", "$A$ enforced its war goal “$G$” on $C$", actor, type, country);
		var what = new List<string>();
		if (goal.Annexed)
		{
			what.Add(w.Text("WIKI_GOAL_DID_ANNEXED", "which was annexed"));
		}
		else if (goal.Exiled)
		{
			what.Add(w.Text("WIKI_GOAL_DID_EXILED", "whose government went into exile"));
		}
		else if (goal.Puppet)
		{
			what.Add(w.Text("WIKI_GOAL_DID_PUPPET", "which was made its puppet"));
		}
		else if (goal.Provinces > 0)
		{
			what.Add(w.Text("WIKI_GOAL_DID_CEDED", "which ceded $N$", ("N", w.Counted(goal.Provinces, "WIKI_N_PROVINCES", "province", "provinces"))));
		}
		var said = Capitalised(head);
		if (what.Count > 0)
		{
			said.Add(CWikiRun.Plain(", " + what[0]));
		}
		if (period)
		{
			said.Add(CWikiRun.Plain("."));
		}
		return said;
	}

	/// <summary>The peaces of a war accepted (<c>peace</c>): when, who offered it, who accepted, the provinces that changed owner by it.</summary>
	public static List<(long Hour, string Actor, string Recipient, int Provinces)> Peaces(CWikiRecord r, int war)
	{
		CPlaythroughTable peace = r.T("peace");
		return peace.Where(CWikiRecord.C(peace, "war"), war).Select(row => ((long)peace.Hours[row], r.Text(peace[row, CWikiRecord.C(peace, "actor")]),
			r.Text(peace[row, CWikiRecord.C(peace, "recipient")]), peace[row, CWikiRecord.C(peace, "provinces")])).ToList();
	}

	/// <summary>A country's exiles, in order: when it went (true) or came home (false).</summary>
	public static List<(long Hour, bool Entered)> Exiles(CWikiRecord r, string tag)
	{
		CPlaythroughTable exile = r.T("exile");
		int code = r.Record.Texts.Find(tag);
		return code == 0 ? new() : exile.Where(CWikiRecord.C(exile, "country"), code)
			.Select(row => ((long)exile.Hours[row], exile[row, CWikiRecord.C(exile, "entered")] == 1)).ToList();
	}

	/// <summary>A government's going into exile or coming home, a sentence.</summary>
	public static List<CWikiRun> ExileSentence(CWikiRecord r, string tag, bool entered) => Capitalised(entered
		? r.Words.Runs("WIKI_EXILE_ENTERED", "The government of $C$ went into exile.", ("C", Prose(r, tag)))
		: r.Words.Runs("WIKI_EXILE_LEFT", "The government of $C$ came home from exile.", ("C", Prose(r, tag))));

	/// <summary>
	/// What the record tells of diplomacy in some hours, a sentence each with its hour, in order: the pacts made and ended
	/// (<see cref="Told"/>; for a year, alliances, non-aggression pacts and guarantees alone), the war goals enforced and
	/// the governments that went into exile or came home.
	/// </summary>
	public static List<(long Hour, List<CWikiRun> Runs)> Happenings(CWikiRecord r, long from, long to, bool year)
	{
		// Within an hour, what a goal did before the pacts it made or ended: a puppet's alliance after the goal that made it.
		var found = new List<(long Hour, List<CWikiRun> Runs)>();
		var goals = Goals(r).Where(g => g.Hour >= from && g.Hour <= to).ToList();
		foreach (CGoal goal in goals)
		{
			found.Add((goal.Hour, GoalSentence(r, goal)));
		}
		// An exile a goal sent it into is that goal's sentence.
		CPlaythroughTable exile = r.T("exile");
		for (int row = exile.FirstAtOrAfter(from); row < exile.Count && exile.Hours[row] <= to; row++)
		{
			string tag = r.Text(exile[row, CWikiRecord.C(exile, "country")]);
			bool entered = exile[row, CWikiRecord.C(exile, "entered")] == 1;
			if (!(entered && goals.Any(g => g.Exiled && g.Country == tag && g.Hour == exile.Hours[row])))
			{
				found.Add((exile.Hours[row], ExileSentence(r, tag, entered)));
			}
		}
		foreach (var (hour, kind, country, other, made) in Between(r, from, to))
		{
			// A puppet's alliance with its overlord is the puppet's making, and an alliance taken away as one of the two joined
			// the other's faction is no alliance ended: neither is told as a pact.
			if (kind == EPact.Alliance && (made ? PuppetsAlliance(r, goals, hour, country, other) : IntoFaction(r, hour, country, other)))
			{
				continue;
			}
			if (!year || kind is EPact.Alliance or EPact.NonAggression or EPact.Guarantee)
			{
				found.Add((hour, Sentence(r, kind, country, other, made)));
			}
		}
		return found.OrderBy(f => f.Hour).ToList();
	}

	/// <summary>The pact rows of some hours, made or ended - none standing - of the kinds pages tell, in order.</summary>
	public static List<(long Hour, EPact Kind, string Country, string Other, bool Made)> Between(CWikiRecord r, long from, long to)
	{
		CPlaythroughTable pact = r.T("pact");
		var found = new List<(long, EPact, string, string, bool)>();
		for (int row = pact.FirstAtOrAfter(from); row < pact.Count && pact.Hours[row] <= to; row++)
		{
			var kind = (EPact)pact[row, CWikiRecord.C(pact, "pact")];
			int made = pact[row, CWikiRecord.C(pact, "made")];
			if (made != CPlaythroughPacts.Standing && Told(kind))
			{
				found.Add((pact.Hours[row], kind, r.Text(pact[row, CWikiRecord.C(pact, "country")]), r.Text(pact[row, CWikiRecord.C(pact, "other")]), made == 1));
			}
		}
		return found;
	}
}
