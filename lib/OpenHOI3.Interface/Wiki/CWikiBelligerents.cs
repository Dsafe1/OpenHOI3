using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A war's two sides as its pages list and name them (<c>docs/mechanics/wiki.md</c>, section 4, the war page): each the
/// countries that were ever on it - a country that changed sides on both, its figures parted by the side it was on at each
/// hour (<see cref="CWikiRecord.SideAt"/>) - its leading country, the game's first of it, else the first to join it; and
/// the side's name for a statement about the whole war, by the rule of <see cref="Whole"/>.
/// </summary>
public sealed class CWikiBelligerents
{
	private readonly CWikiRecord _r;

	public int War { get; }

	/// <summary>The game's first attacker and defender, else the first to join each side: whose heads of state the infobox names.</summary>
	public string Lead1 { get; }
	public string Lead2 { get; }

	/// <summary>The countries ever on each side, its leading country first, then in the order they first joined it.</summary>
	public List<string> Side1 { get; }
	public List<string> Side2 { get; }

	/// <summary>Each side as a statement about the whole war names it (<see cref="Whole"/>).</summary>
	public (string Leader, string Faction) Whole1 { get; }
	public (string Leader, string Faction) Whole2 { get; }

	private CWikiBelligerents(CWikiRecord r, int war)
	{
		_r = r;
		War = war;
		var members = r.WarMembers(war);
		var spans = r.SideSpans(war);
		long JoinedSide(string tag, int side) => spans.TryGetValue(tag, out var list) && list.FindIndex(s => s.Side == side) is >= 0 and int i ? list[i].From : long.MaxValue;
		bool On(string tag, int side) => r.SidesOf(war, tag).Contains(side);
		var game = war >= 1 && war <= r.State.Wars.Count ? r.State.Wars[war - 1] : null;
		string Lead(int side, IReadOnlyList<OpenHOI3.Sim.Countries.CCountryTag>? tags) => tags is { Count: > 0 } ? tags[0].Value
			: members.Keys.Where(t => On(t, side)).OrderBy(t => JoinedSide(t, side)).FirstOrDefault() ?? "";
		Lead1 = Lead(1, game?.Attackers);
		Lead2 = Lead(2, game?.Defenders);
		List<string> Of(int side, string lead) => members.Keys.Where(t => On(t, side)).OrderBy(t => t != lead).ThenBy(t => JoinedSide(t, side)).ToList();
		Side1 = Of(1, Lead1);
		Side2 = Of(2, Lead2);
		CPlaythroughTable started = r.T("war_started");
		int startRow = started.Where(CWikiRecord.C(started, "war"), war).FirstOrDefault(-1);
		long from = startRow >= 0 ? started.Hours[startRow] : r.Began;
		long end = r.WarEndHour(war), to = end >= 0 ? System.Math.Max(from, end - 1) : r.Now;
		(Whole1, Whole2) = Whole(r, war, from, to, Lead1, Lead2);
	}

	/// <summary>A war's sides, made once for the record read.</summary>
	public static CWikiBelligerents Of(CWikiRecord r, int war) => r.Belligerents(war, () => new CWikiBelligerents(r, war));

	public List<string> Side(int side) => side == 1 ? Side1 : Side2;

	/// <summary>Whether a country was on both sides of the war, one after the other.</summary>
	public bool Changed(string tag) => Side1.Contains(tag) && Side2.Contains(tag);

	/// <summary>
	/// The names of a war's two sides for a statement about the whole of it: a side's faction (<see cref="CWikiWarSide.At"/>,
	/// as its map and course name it at an hour) where that faction named it at more than half of the war's hours looked
	/// at - its first hour, and the first hour of each month after it up to its last hour fought, or today - else the
	/// country that began it or that it was begun against (<see cref="CWikiWarPage.Openers"/>). Where both would be named
	/// by one faction, neither is.
	/// </summary>
	public static ((string Leader, string Faction), (string Leader, string Faction)) Whole(CWikiRecord r, int war, long from, long to, string lead1, string lead2)
	{
		(string opener1, string opener2) = CWikiWarPage.Openers(r, war, lead1, lead2);
		var hours = new List<long> { from };
		CDate first = CWikiRecord.DateOf(from);
		for (var month = new CDate(first.Year, first.Month, 1).AddMonths(1); (long)month.DayNumber * CGameState.HoursPerDay <= to; month = month.AddMonths(1))
		{
			hours.Add((long)month.DayNumber * CGameState.HoursPerDay);
		}
		string Faction(int side)
		{
			var named = new Dictionary<string, int>();
			foreach (long hour in hours)
			{
				if (CWikiWarSide.At(r, war, side, hour).Faction is { Length: > 0 } faction)
				{
					named[faction] = named.GetValueOrDefault(faction) + 1;
				}
			}
			return named.Where(p => p.Value * 2 > hours.Count).Select(p => p.Key).FirstOrDefault() ?? "";
		}
		string f1 = Faction(1), f2 = Faction(2);
		if (f1.Length > 0 && f1 == f2)
		{
			f1 = f2 = "";
		}
		return ((opener1, f1), (opener2, f2));
	}

	private (string Leader, string Faction) WholeOf(int side) => side == 1 ? Whole1 : Whole2;

	/// <summary>
	/// A side in running text, for the whole war: "the Allies' side", "Germany's side", or the country alone where it fought
	/// alone - "Finland". A side, not "the Allies": a sentence goes on to say "it", and a faction's name may be plural.
	/// </summary>
	public List<CWikiRun> Name(int side, bool capital = false)
	{
		var whole = WholeOf(side);
		List<string> countries = Side(side);
		if (countries.Count <= 1)
		{
			return CWikiWarPage.Named(_r, countries.FirstOrDefault() ?? whole.Leader, capital);
		}
		if (whole.Faction.Length > 0)
		{
			List<CWikiRun> runs = CWikiWarSide.Possessive(_r, whole);
			return capital ? CWikiLinks.Capitalised(runs) : runs;
		}
		return _r.Words.Runs("WIKI_COUNTRYS_SIDE", "$C$'s side", ("C", CWikiWarPage.Named(_r, whole.Leader, capital)));
	}

	/// <summary>The same as plain text: for a note.</summary>
	public string Text(int side) => string.Concat(Name(side).Select(run => run.Text));

	/// <summary>A side one was on, for the whole war: as <see cref="Name"/>.</summary>
	public List<CWikiRun> On(int side) => Name(side);

	/// <summary>A side as a chart's legend or a table's total names it: "Allies", "Germany and allies", or the country alone.</summary>
	public string Label(int side)
	{
		var whole = WholeOf(side);
		List<string> countries = Side(side);
		if (countries.Count <= 1)
		{
			return _r.Country(countries.FirstOrDefault() ?? whole.Leader);
		}
		return whole.Faction.Length > 0 ? CWikiWords.Capital(CWikiWarSide.FactionName(_r.Words, whole.Faction))
			: _r.Words.Text("WIKI_SIDE_AND_ALLIES", "$C$ and allies", ("C", _r.Country(whole.Leader)));
	}

	/// <summary>
	/// When a country that changed sides was on a side, for its name in a list of the side: "to 19 Jun 1950", "from 19 Jun
	/// 1950", or both dates; empty for one that never changed.
	/// </summary>
	public string When(string tag, int side)
	{
		if (!Changed(tag) || !_r.SideSpans(War).TryGetValue(tag, out var spans))
		{
			return "";
		}
		var on = spans.Where(s => s.Side == side).ToList();
		long from = on[0].From, to = on[^1].To;
		CWikiWords w = _r.Words;
		return from < 0 ? w.Text("WIKI_SIDE_TO", "to $DATE$", ("DATE", w.ShortDate(to)))
			: to < 0 ? w.Text("WIKI_SIDE_FROM", "from $DATE$", ("DATE", w.ShortDate(from)))
			: w.ShortSpan(from, to);
	}

	/// <summary>A country in a list of a side: a link, and for one that changed sides when it was on this one, muted.</summary>
	public List<CWikiRun> Member(string tag, int side)
	{
		List<CWikiRun> runs = Country(_r, tag);
		if (When(tag, side) is { Length: > 0 } when)
		{
			runs.Add(new CWikiRun(" (" + when + ")", Muted: true));
		}
		return runs;
	}
}
