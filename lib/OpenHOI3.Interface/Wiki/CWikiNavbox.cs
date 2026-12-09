using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Navigation boxes (<c>docs/mechanics/wiki.md</c>, section 4, <i>Navigation boxes</i>): at the foot of a war's, a
/// campaign's, a battle's and an encirclement's page, a folded box of its war - the sides, the theatres, the campaigns,
/// the battles in order, the encirclements, the commanders - and on a campaign's and a battle's a box of the campaign
/// above it. Each row capped, so that a war of thousands of battles keeps a box one can read; what is left out is on the
/// war's list of battles, a link at the row's end.
/// </summary>
public static class CWikiNavbox
{
	/// <summary>The most battles a year's row names: its bloodiest on land, in the order they began.</summary>
	public const int BattlesAYear = 12;

	/// <summary>The most a row of campaigns, encirclements, theatres or one side's commanders names.</summary>
	public const int RowCap = 12;

	/// <summary>Runs one after another with " · " between them, as a navigation box's row lists its links.</summary>
	public static List<CWikiRun> Dotted(IEnumerable<List<CWikiRun>> items)
	{
		var runs = new List<CWikiRun>();
		foreach (var item in items)
		{
			if (runs.Count > 0)
			{
				runs.Add(CWikiRun.Plain(" · "));
			}
			runs.AddRange(item);
		}
		return runs;
	}

	/// <summary>A row's links, the first <paramref name="cap"/> of them, then "and N more" - a link where a page lists them all.</summary>
	private static List<CWikiRun> Capped(CWikiWords w, List<List<CWikiRun>> items, int cap, CWikiAddress? all)
	{
		var runs = Dotted(items.Take(cap));
		if (items.Count > cap)
		{
			string more = w.Text("WIKI_NAV_MORE", "and $N$ more", ("N", CWikiWords.Figure(items.Count - cap)));
			runs.Add(CWikiRun.Plain(" · "));
			runs.Add(all is { } address ? new CWikiRun(more, address) : new CWikiRun(more, Muted: true));
		}
		return runs;
	}

	/// <summary>A box: a fold of a table of two columns, each row a label and its links, folded as a page first shows it.</summary>
	private static CWikiBlock Box(string label, CWikiAddress link, List<(string Label, List<CWikiRun> Items)> rows)
	{
		var table = new CWikiTable();
		table.Columns.AddRange(new[] { ("", false), ("", false) });
		foreach (var (name, items) in rows.Where(row => row.Items.Count > 0))
		{
			table.Rows.Add((new List<List<CWikiRun>> { new() { new CWikiRun(name, Bold: true) }, items }, false));
		}
		var fold = new CWikiFold { Label = label, Link = link };
		fold.Blocks.Add(new CWikiBlock { Table = table });
		return new CWikiBlock { Fold = fold };
	}

	/// <summary>The war's box at the foot of a page; nothing for a war the game does not hold.</summary>
	public static void AddWar(CWikiRecord r, CWikiPage page, int war)
	{
		if (war < 1 || war > r.State.Wars.Count)
		{
			return;
		}
		CWikiWords w = r.Words;
		var members = r.WarMembers(war);
		// The sides as the war's page lists and names them: a country that changed sides on both.
		CWikiBelligerents sides = CWikiBelligerents.Of(r, war);
		List<string> side1 = sides.Side1, side2 = sides.Side2;
		var rows = new List<(string, List<CWikiRun>)>();
		rows.Add((sides.Label(1), Dotted(side1.Select(t => Country(r, t)))));
		rows.Add((sides.Label(2), Dotted(side2.Select(t => Country(r, t)))));

		List<int> engagements = r.EngagementsOfWar(war);
		var battles = engagements.Select(r.BattleOf).Distinct().ToList();
		var all = new CWikiAddress(EWikiKind.Battles, $"war-{war.ToString(CultureInfo.InvariantCulture)}");

		// The theatres fought in: each side's theatre commands whose theatres its battles were fought in, most battles first.
		rows.Add((w.Text("WIKI_NAV_THEATRES", "Theatres"), Theatres(r, engagements, members)));

		// Its campaigns, a row a continent where it was fought on more than one, and those at sea last, a row of their own.
		var continents = CWikiCampaignGrouping.ByContinent(r.AllCampaigns(war));
		int onLand = continents.Count(g => g.Continent != CWikiCampaignGrouping.AtSea);
		foreach ((string continent, List<CWikiCampaign> campaigns) in continents)
		{
			rows.Add((continent == CWikiCampaignGrouping.AtSea ? w.Text("WIKI_NAV_CAMPAIGNS_AT_SEA", "Campaigns at sea")
				: onLand > 1 ? w.Text("WIKI_NAV_CAMPAIGNS_IN", "Campaigns, $CONTINENT$", ("CONTINENT", CWikiCampaignGrouping.ContinentHeading(r, continent)))
				: w.Text("WIKI_NAV_CAMPAIGNS", "Campaigns"), Capped(w, campaigns.Select(c => CWikiBattlesPage.CampaignLink(r, c)).ToList(), RowCap, null)));
		}

		// The battles, a row a year where there are more than a row's worth: the bloodiest on land of each, in the order they began.
		var byYear = battles.GroupBy(b => CWikiRecord.DateOf(r.Eng(b).Start).Year).OrderBy(g => g.Key).ToList();
		bool years = battles.Count > BattlesAYear;
		foreach (var year in byYear)
		{
			var shown = year.OrderByDescending(r.LandMenLost).ThenByDescending(r.BattleDays).ThenBy(b => b).Take(BattlesAYear).OrderBy(b => r.Eng(b).Start).ThenBy(b => b)
				.Select(b => Battle(r, b)).ToList();
			var items = Dotted(shown);
			if (year.Count() > BattlesAYear)
			{
				items.Add(CWikiRun.Plain(" · "));
				items.Add(new CWikiRun(w.Text("WIKI_NAV_MORE", "and $N$ more", ("N", CWikiWords.Figure(year.Count() - BattlesAYear))), all));
			}
			rows.Add((years ? w.Text("WIKI_NAV_BATTLES_YEAR", "Battles, $YEAR$", ("YEAR", year.Key.ToString(CultureInfo.InvariantCulture))) : w.Text("WIKI_NAV_BATTLES", "Battles"), items));
		}

		// The encirclements, the largest where there are many, in the order they formed.
		CPlaythroughTable started = r.T("pocket_started");
		var pockets = started.Where(CWikiRecord.C(started, "war"), war);
		var named = pockets.OrderByDescending(row => started[row, CWikiRecord.C(started, "men")]).ThenBy(row => row).Take(RowCap)
			.OrderBy(row => started.Hours[row]).ThenBy(row => row)
			.Select(row => new List<CWikiRun> { new(CWikiPocketPage.Name(r, row), new CWikiAddress(EWikiKind.Pocket,
				started[row, CWikiRecord.C(started, "pocket")].ToString(CultureInfo.InvariantCulture))) }).ToList();
		if (pockets.Count > RowCap)
		{
			named.Add(new List<CWikiRun> { new(w.Text("WIKI_NAV_MORE", "and $N$ more", ("N", CWikiWords.Figure(pockets.Count - RowCap))), Muted: true) });
		}
		rows.Add((w.Text("WIKI_NAV_POCKETS", "Encirclements"), Dotted(named)));

		// Each side's commanders who led most of its battles.
		var led = new Dictionary<(int Side, int Leader), HashSet<int>>();
		foreach (int number in engagements)
		{
			var e = r.Eng(number);
			int battle = r.BattleOf(number);
			foreach ((int leader, int gameSide) in new[] { (e.AttackerLeader, 1), (e.DefenderLeader, 2) })
			{
				// The side his camp's first country was on as the engagement began.
				if (leader == 0 || !r.LeaderFits(leader, e.Kind)
					|| r.SideAt(war, r.CampCountries(battle, r.Camp(number, gameSide)).FirstOrDefault() ?? "", e.Start) is not (> 0 and int on))
				{
					continue;
				}
				(led.TryGetValue((on, leader), out var set) ? set : led[(on, leader)] = new HashSet<int>()).Add(battle);
			}
		}
		foreach (int side in new[] { 1, 2 })
		{
			var leaders = led.Where(p => p.Key.Side == side).OrderByDescending(p => p.Value.Count).ThenBy(p => p.Key.Leader).Take(RowCap)
				.Select(p => Leader(r, p.Key.Leader)).ToList();
			rows.Add((w.Text("WIKI_NAV_COMMANDERS_OF", "Commanders, $SIDE$", ("SIDE", sides.Label(side))), Dotted(leaders)));
		}
		page.Footer.Add(Box(r.WarName(war), new CWikiAddress(EWikiKind.War, war.ToString(CultureInfo.InvariantCulture)), rows));
	}

	/// <summary>
	/// The theatre commands of a war's battles: for each engagement, the headquarters <c>theatre_month</c> gave each of its
	/// theatres' countries in the month it began - the war's countries only - most engagements first.
	/// </summary>
	private static List<CWikiRun> Theatres(CWikiRecord r, List<int> engagements, Dictionary<string, (int Side, long Joined, long Left)> members)
	{
		CPlaythroughTable months = r.T("theatre_month");
		if (months.Count == 0)
		{
			return new List<CWikiRun>();
		}
		// The month rows' hours, to find the one at or before an engagement's start: the rows are in time order.
		var hours = new List<long>();
		for (int row = 0; row < months.Count; row++)
		{
			if (hours.Count == 0 || months.Hours[row] != hours[^1])
			{
				hours.Add(months.Hours[row]);
			}
		}
		var codes = members.Keys.Select(t => r.Record.Texts.Find(t)).Where(c => c != 0).ToList();
		var counts = new Dictionary<int, int>();
		var whose = new Dictionary<int, int>();
		foreach (int number in engagements)
		{
			var e = r.Eng(number);
			int at = hours.BinarySearch(e.Start);
			long month = at >= 0 ? hours[at] : ~at > 0 ? hours[~at - 1] : -1;
			if (month < 0)
			{
				continue;
			}
			var seen = new HashSet<int>();
			foreach (int theatre in new[] { e.AttackerTheatre, e.DefenderTheatre }.Where(t => t != 0).Distinct())
			{
				foreach (int code in codes)
				{
					int hq = r.TheatreHeadquarters(month, code, theatre);
					if (hq != 0 && seen.Add(hq))
					{
						counts[hq] = counts.GetValueOrDefault(hq) + 1;
						whose.TryAdd(hq, code);
					}
				}
			}
		}
		// Each command with its country's flag: two countries' theatre commands may share a name.
		return Capped(r.Words, counts.OrderByDescending(p => p.Value).ThenBy(p => p.Key)
			.Select(p => Join(CWikiWarPage.FlagCell(r, r.Text(whose[p.Key])), Plain(" "), Unit(r, p.Key))).ToList(), RowCap, null);
	}

	/// <summary>
	/// A campaign's box: its battles in the order they began, capped, the rest on its list of battles - a campaign on land's
	/// that has battles at sea in two rows, on land and at sea, as an encyclopedia's Guadalcanal box splits its "Land" and
	/// "Naval", each capped on its own.
	/// </summary>
	public static void AddCampaign(CWikiRecord r, CWikiPage page, CWikiCampaign c)
	{
		CWikiWords w = r.Words;
		var all = new CWikiAddress(EWikiKind.Battles, $"campaign-{c.Id.ToString(CultureInfo.InvariantCulture)}");
		// Where there are many, the bloodiest on land - at sea those that sank most warships - still in the order they began.
		List<CWikiRun> Items(IEnumerable<int> of, bool atSea)
		{
			var battles = of.OrderBy(b => r.Eng(b).Start).ThenBy(b => b).ToList();
			var shown = battles.Count <= CampaignCap ? battles
				: (atSea ? battles.OrderByDescending(b => CWikiSeaCampaignPage.ShipsSunk(r, b, c.War)) : battles.OrderByDescending(r.LandMenLost))
					.ThenByDescending(r.BattleDays).ThenBy(b => b).Take(CampaignCap).OrderBy(b => r.Eng(b).Start).ThenBy(b => b).ToList();
			var items = Dotted(shown.Select(b => Battle(r, b)));
			if (battles.Count > CampaignCap)
			{
				items.Add(CWikiRun.Plain(" · "));
				items.Add(new CWikiRun(w.Text("WIKI_NAV_MORE", "and $N$ more", ("N", CWikiWords.Figure(battles.Count - CampaignCap))), all));
			}
			return items;
		}
		var rows = new List<(string, List<CWikiRun>)>();
		if (c.SeaBattles.Count > 0)
		{
			rows.Add((w.Text("WIKI_NAV_LAND", "Land"), Items(c.Battles, false)));
			rows.Add((w.Text("WIKI_NAV_NAVAL", "Naval"), Items(c.SeaBattles, true)));
		}
		else
		{
			rows.Add((w.Text("WIKI_NAV_BATTLES", "Battles"), Items(c.Battles, c.AtSea)));
		}
		rows.Add((w.Text("WIKI_NAV_WAR", "War"), War(r, c.War)));
		page.Footer.Add(Box(c.Display, new CWikiAddress(EWikiKind.Campaign, c.Id.ToString(CultureInfo.InvariantCulture)), rows));
	}

	/// <summary>The most battles a campaign's box names.</summary>
	public const int CampaignCap = 24;

	/// <summary>A battle's boxes: its campaign's, where it was fought in one, then its war's.</summary>
	public static void AddBattle(CWikiRecord r, CWikiPage page, int battle)
	{
		if (r.CampaignOf(battle) is { } c)
		{
			AddCampaign(r, page, c);
		}
		AddWar(r, page, r.Eng(battle).War);
	}
}
