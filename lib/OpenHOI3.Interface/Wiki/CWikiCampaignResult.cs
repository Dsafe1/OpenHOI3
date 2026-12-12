using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A campaign's result, as an encyclopedia's campaign infobox gives one (<c>docs/mechanics/wiki.md</c>, section 4,
/// <i>Campaign</i>): the first that holds, of -
/// <list type="bullet">
/// <item>closed by its land's country surrendering (an invasion, <see cref="CWikiCampaign.Invaded"/>): the other side's
/// victory, "German victory; Poland surrendered" - before "Ongoing", as the surrender closed it to any new battle and a
/// battle of it still in its lull changes nothing of that;</item>
/// <item>still being fought: "Ongoing";</item>
/// <item>begun within <see cref="CWikiCampaignGrouping.GapHours"/> of a record that began at a load: none, the fighting
/// before the record unknown;</item>
/// <item>judged by the ground: of the land provinces its battles were fought in, each taken by a side where its holder's
/// side at its end - two days after its last battle ended, no later than the war's last hour - is that side and not its
/// holder's as it opened, the side that took clearly more of them won - more than the other by a
/// <see cref="ClearShare"/>th of them and by <see cref="ClearLeast"/> at least - "German victory"; else
/// "Inconclusive".</item>
/// </list>
/// A side is named as a battle's camp is (<see cref="CWikiCampName.Pair"/>), at the hour the result was settled, so that a
/// faction with no adjective reads "Axis victory". A campaign at sea is judged by the warships sunk instead
/// (<see cref="JudgeAtSea"/>), by the same clear margin.
/// </summary>
public static class CWikiCampaignResult
{
	/// <summary>A side's net gain wins where it is at least this share of the provinces fought over: a quarter.</summary>
	public const int ClearShare = 4;

	/// <summary>And at least this many provinces: one is never clearly more, on however small a field.</summary>
	public const int ClearLeast = 2;

	/// <summary>
	/// How long after its last battle ended the ground is read at: two days, as a battle's victor is read by the ground
	/// taken during it or two days after (<see cref="CWikiRecord.Victor"/>) - the attackers' units still moving in.
	/// </summary>
	public const long AfterHours = 48;

	/// <summary>
	/// A campaign's result: how it was judged, the winning side of the war (1 or 2; 0 for none), the hour it was settled
	/// at, and for one judged by the ground the provinces fought over and how many each side took of them - held by it at
	/// the end and not at the start; for one at sea the warships of either side sunk, how many each side sank, and the
	/// warships of countries on neither side sunk in its battles, counted for neither.
	/// </summary>
	public sealed record COutcome(EWikiCampaignResult Kind, int Winner, long Hour, int Fought = 0, int Gained1 = 0, int Gained2 = 0, int Neither = 0);

	public static COutcome Judge(CWikiRecord r, CWikiCampaign c)
	{
		if (c.AtSea)
		{
			return JudgeAtSea(r, c);
		}
		if (c.Invaded.Length > 0 && c.Surrendered >= 0 && c.Surrendered <= r.Now && r.SideAt(c.War, c.Invaded, c.Surrendered) is int lost and (1 or 2))
		{
			return new COutcome(EWikiCampaignResult.Surrendered, 3 - lost, c.Surrendered);
		}
		if (!c.Battles.All(r.BattleOver))
		{
			return new COutcome(EWikiCampaignResult.Ongoing, 0, r.Now);
		}
		// Its ground is read two days after its last battle ended, and no later than the war's last hour fought: as the war
		// ends its countries leave it, and their land is no side's.
		long from = c.Engagements[0].Start, to = Math.Min(c.Engagements.Max(e => e.End) + AfterHours, r.Now);
		if (r.WarEndHour(c.War) is long warEnd and >= 0)
		{
			to = Math.Max(from, Math.Min(to, warEnd - 1));
		}
		// A campaign opened soon after a record began at a load may have been fought before it: who held its ground as it
		// opened is unknown.
		if (r.BeganLate && from < r.Began + CWikiCampaignGrouping.GapHours)
		{
			return new COutcome(EWikiCampaignResult.Unknown, 0, to);
		}
		// Each holder on the side it was on at the hour while it was in the war, as the campaign's maps shade its land
		// (from a month before it joined: a country invaded as the campaign opened is on its side the hour before).
		var spans = r.WarSpans(c.War);
		int SideAt(string holder, long hour) => holder.Length > 0 && spans.TryGetValue(holder, out var member) && CWikiRecord.InWarAt(member.Spans, hour)
			? r.SideAt(c.War, holder, hour) : 0;
		var fields = c.Engagements.Where(e => e.Kind == ECombatKind.Land && e.Province > 0 && e.Province < r.State.Provinces.Count && !r.State.Province(e.Province).IsSea)
			.Select(e => e.Province).Distinct().ToList();
		int gained1 = 0, gained2 = 0;
		foreach (int province in fields)
		{
			int before = SideAt(CWikiPocketMap.HolderAt(r, province, from - 1), from - 1), after = SideAt(CWikiPocketMap.HolderAt(r, province, to), to);
			if (after != before)
			{
				gained1 += after == 1 ? 1 : 0;
				gained2 += after == 2 ? 1 : 0;
			}
		}
		int net = gained1 - gained2;
		return Math.Abs(net) >= ClearLeast && Math.Abs(net) * ClearShare >= fields.Count
			? new COutcome(EWikiCampaignResult.Gained, net > 0 ? 1 : 2, to, fields.Count, gained1, gained2)
			: new COutcome(EWikiCampaignResult.Inconclusive, 0, to, fields.Count, gained1, gained2);
	}

	/// <summary>
	/// A campaign at sea's result: "Ongoing" while a battle of it is still being fought; else judged by the warships sunk in
	/// its battles - the side that sank clearly more won, more than the other by a <see cref="ClearShare"/>th of all sunk and
	/// by <see cref="ClearLeast"/> at least; else inconclusive. Its convoy ships lost are told, and decide nothing: raids sink
	/// far more of them than battles sink warships, and would make nearly every campaign the raiders'. Its figures: the
	/// warships sunk, and how many each side sank.
	/// </summary>
	private static COutcome JudgeAtSea(CWikiRecord r, CWikiCampaign c)
	{
		if (!c.Battles.All(r.BattleOver))
		{
			return new COutcome(EWikiCampaignResult.Ongoing, 0, r.Now);
		}
		long to = c.Engagements.Max(e => e.End);
		(int lost1, int lost2, int neither) = Sunk(r, c, c.Battles);
		int net = lost2 - lost1;
		return Math.Abs(net) >= ClearLeast && Math.Abs(net) * ClearShare >= lost1 + lost2
			? new COutcome(EWikiCampaignResult.Sunk, net > 0 ? 1 : 2, to, lost1 + lost2, lost2, lost1, neither)
			: new COutcome(EWikiCampaignResult.Inconclusive, 0, to, lost1 + lost2, lost2, lost1, neither);
	}

	/// <summary>
	/// The engagements of a war in some battles, in the battles' order: what a campaign counts of its battles. A battle can
	/// hold engagements of two wars, placed in each war's campaigns by its own, and a campaign counts its war's alone.
	/// </summary>
	public static IEnumerable<int> Own(CWikiRecord r, int war, IEnumerable<int> battles) => battles.SelectMany(r.EngagementsOf).Where(n => r.Eng(n).War == war);

	/// <summary>
	/// The side of its war a country's losses in a campaign are counted on: the side it was on as the campaign opened (the
	/// side it first joined, for one that joined after), as the campaign's page lists its belligerents; 0 for one never in it.
	/// </summary>
	public static int SideOf(CWikiRecord r, CWikiCampaign c, string tag) => r.SideAt(c.War, tag, c.Engagements[0].Start);

	/// <summary>
	/// The warships each side of a campaign's war lost in some of its battles (<c>ship_sunk</c>), in their engagements of
	/// that war (<see cref="Own"/>), each credited to the side its owner is counted on in the campaign (<see cref="SideOf"/>);
	/// a ship of a country on neither is counted for none. What its Result, its infobox, its casualties and its war's page
	/// all count.
	/// </summary>
	public static (int Side1, int Side2) ShipsLost(CWikiRecord r, CWikiCampaign c, IEnumerable<int> battles)
	{
		(int lost1, int lost2, _) = Sunk(r, c, battles);
		return (lost1, lost2);
	}

	/// <summary>
	/// <see cref="ShipsLost"/>, and the warships of countries on neither side sunk in the same engagements - a country not in
	/// the war whose ships fought beside one of its sides - which the battles' own counts hold and neither side's does.
	/// </summary>
	private static (int Side1, int Side2, int Neither) Sunk(CWikiRecord r, CWikiCampaign c, IEnumerable<int> battles)
	{
		var sunk = r.T("ship_sunk");
		int battleColumn = CWikiRecord.C(sunk, "battle"), ownerColumn = CWikiRecord.C(sunk, "owner");
		int lost1 = 0, lost2 = 0, neither = 0;
		foreach (int engagement in Own(r, c.War, battles))
		{
			foreach (int row in sunk.Where(battleColumn, engagement))
			{
				switch (SideOf(r, c, r.Text(sunk[row, ownerColumn])))
				{
					case 1: lost1++; break;
					case 2: lost2++; break;
					default: neither++; break;
				}
			}
		}
		return (lost1, lost2, neither);
	}

	/// <summary>
	/// The divisions lost at sea in some battles of a war: each a division gone down with the fleet carrying it
	/// (<see cref="CWikiSeaAirLists.AtSea"/>) whose engagement - its own, else the one its carrier lost its last ship in - is
	/// one of theirs of that war (<see cref="Own"/>). Exact: a division the record ties to no engagement is counted in no
	/// campaign, never placed by its zone and hour. Only those <paramref name="access"/> lets the reader know
	/// of (<see cref="CWikiSeaAirLists.AtSea"/>).
	/// </summary>
	public static List<CWikiLoss> LostAtSea(CWikiRecord r, int war, IEnumerable<int> battles, CWikiAccess access)
	{
		var engagements = new HashSet<int>(Own(r, war, battles));
		return engagements.Count == 0 ? new() : CWikiSeaAirLists.AtSea(r, access).Where(l => l.Engagement != 0 && engagements.Contains(l.Engagement)).ToList();
	}

	/// <summary>
	/// Divisions lost at sea (<see cref="LostAtSea"/>) by the side of a war their country was on at an hour: a campaign's by
	/// the hour it opened, the side each is counted on in it (<see cref="SideOf"/>).
	/// </summary>
	public static (int Side1, int Side2) DivisionsLost(CWikiRecord r, int war, long opened, IEnumerable<CWikiLoss> lost)
	{
		int lost1 = 0, lost2 = 0;
		foreach (CWikiLoss loss in lost)
		{
			switch (r.SideAt(war, loss.Owner, opened))
			{
				case 1: lost1++; break;
				case 2: lost2++; break;
			}
		}
		return (lost1, lost2);
	}

	/// <summary>
	/// The convoy ships - escorts and transports - each side of a campaign at sea's war lost to the convoy raids counted in
	/// it (<see cref="CWikiCampaign.Raids"/>), rows of <c>convoy_raid</c>, each credited to the side the convoy's country is
	/// counted on in the campaign (<see cref="SideOf"/>), as its page's casualties count them.
	/// </summary>
	public static (int Side1, int Side2) ConvoyLost(CWikiRecord r, CWikiCampaign c)
	{
		var table = r.T("convoy_raid");
		int lost1 = 0, lost2 = 0;
		foreach (int row in c.Raids)
		{
			int ships = table[row, CWikiRecord.C(table, "escorts_before")] - table[row, CWikiRecord.C(table, "escorts_after")]
				+ table[row, CWikiRecord.C(table, "transports_before")] - table[row, CWikiRecord.C(table, "transports_after")];
			switch (SideOf(r, c, r.Text(table[row, CWikiRecord.C(table, "convoy")])))
			{
				case 1: lost1 += ships; break;
				case 2: lost2 += ships; break;
			}
		}
		return (lost1, lost2);
	}

	/// <summary>
	/// The infobox's Result, its sides the war's sides 1 and 2 as the page lists and names them (<see cref="CWikiCampaignSides"/>);
	/// null where the record cannot tell. A result judged by the ground has its figures behind a "[?]".
	/// </summary>
	public static List<CWikiRun>? Text(CWikiRecord r, CWikiCampaign c, COutcome o, CWikiCampaignSides sides)
	{
		List<string> side1 = sides.Side1, side2 = sides.Side2;
		CWikiWords w = r.Words;
		switch (o.Kind)
		{
			case EWikiCampaignResult.Unknown:
				return null;
			case EWikiCampaignResult.Ongoing:
				return Plain(w.Text("WIKI_ONGOING_CAP", "Ongoing"));
		}
		var runs = new List<CWikiRun>();
		if (o.Kind == EWikiCampaignResult.Inconclusive)
		{
			runs.AddRange(Plain(w.Text("WIKI_INCONCLUSIVE", "Inconclusive")));
		}
		else
		{
			(CWikiCamp one, CWikiCamp other) = CWikiCampName.Pair(r, side1, side2, o.Hour);
			string victory = Victory(w, o.Winner == 1 ? one : other);
			runs.AddRange(o.Kind == EWikiCampaignResult.Surrendered
				? w.Runs("WIKI_CAMPAIGN_RESULT_SURRENDERED", "$RESULT$; $COUNTRY$ surrendered", ("RESULT", Plain(victory)), ("COUNTRY", CWikiWarPage.Named(r, c.Invaded)))
				: Plain(victory));
		}
		if (c.AtSea)
		{
			// None of either side's sunk: said so, never "of the none sunk".
			string judged = o.Fought == 0
				? w.Text("WIKI_NOTE_CAMPAIGN_RESULT_SEA_NONE",
					"Judged by the warships sunk in its battles, and no warship of either side was sunk in them. A side wins where it sank more than the other by a quarter of them, and by two at least; else the campaign is inconclusive. Convoy ships lost to convoy attacks are not counted.")
				: w.Text("WIKI_NOTE_CAMPAIGN_RESULT_SEA",
					"Judged by the warships sunk in its battles: of the $N$ sunk, $A$ sank $X$ and $B$ $Y$. A side wins where it sank more than the other by a quarter of them, and by two at least; else the campaign is inconclusive. Convoy ships lost to convoy attacks are not counted.",
					("N", w.CountNone(o.Fought)), ("A", sides.Text(1)), ("X", w.CountNone(o.Gained1)), ("B", sides.Text(2)), ("Y", w.CountNone(o.Gained2)));
			// The warships of countries on neither side sunk in its battles, which its battles' counts hold: told, so that the
			// figures add up.
			if (o.Neither > 0)
			{
				judged += " " + w.Text("WIKI_NOTE_CAMPAIGN_RESULT_SEA_NEITHER", "Besides, $N$ of countries on neither side of the war, counted for neither.",
					("N", w.Counted(o.Neither, "WIKI_N_WARSHIPS_WERE_SUNK", "warship was sunk", "warships were sunk")));
			}
			runs.Add(CWikiRun.HintMark(judged));
			return runs;
		}
		if (o.Kind is EWikiCampaignResult.Gained or EWikiCampaignResult.Inconclusive)
		{
			// Read two days after its last battle ended, else - earlier - at the war's last hour, else now.
			string until = o.Hour >= c.Engagements.Max(e => e.End) + AfterHours
				? w.Text("WIKI_CAMPAIGN_RESULT_UNTIL", "two days after its last battle ended")
				: r.WarEndHour(c.War) >= 0 && o.Hour < r.Now
					? w.Text("WIKI_CAMPAIGN_RESULT_UNTIL_WAR", "the war's end")
					: w.Text("WIKI_CAMPAIGN_RESULT_UNTIL_NOW", "now");
			runs.Add(CWikiRun.HintMark(w.Text("WIKI_NOTE_CAMPAIGN_RESULT",
				"Judged by the ground: of the $N$ provinces its battles were fought in, $A$ took $X$ and $B$ $Y$ between its opening and $UNTIL$. A side wins where it took more than the other by a quarter of them, and by two at least; else the campaign is inconclusive.",
				("N", w.Count(o.Fought)), ("A", sides.Text(1)), ("X", w.CountNone(o.Gained1)), ("B", sides.Text(2)), ("Y", w.CountNone(o.Gained2)),
				("UNTIL", until))));
		}
		return runs;
	}

	/// <summary>A side's victory, ungraded, as a battle's result line words one: "German victory", "Axis victory".</summary>
	public static string Victory(CWikiWords w, CWikiCamp camp) => w.Text("WIKI_VICTORY", "$ADJ$ victory", ("ADJ", camp.Victor));
}
