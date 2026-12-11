using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's roll of honour, <c>wiki://memorial/GER</c> (<c>docs/mechanics/wiki.md</c>, section 4, *The memorial*):
/// every division, air wing and ship it lost, a section a war - each a table in the order they fell, with the date, the
/// place, the cause and the last commander - then those tied to no one war, and the commanders who left service as the
/// record tells it (<c>leader_left</c>). No commander is among the lost: the game kills none in battle.
/// </summary>
public static class CWikiMemorialPage
{
	public static CWikiAddress Address(string tag) => new(EWikiKind.Memorial, tag);

	public static string Title(CWikiRecord r, string tag) =>
		r.Words.Text("WIKI_MEMORIAL_TITLE", "Roll of honour of $COUNTRY$", ("COUNTRY", CWikiWarPage.NameText(r, tag)));

	/// <summary>Whether a memorial loss entry is visible under <paramref name="access"/>.</summary>
	internal static bool IsLossVisible(CWikiAccess access, CWikiLoss loss)
	{
		if (access.FullAccess)
		{
			return true;
		}
		if (loss.War > 0 && access.IsWarEnded(loss.War))
		{
			return true;
		}
		if (loss.Owner.Length > 0 && access.HasFullCountryAccess(loss.Owner))
		{
			return true;
		}
		if (loss.Kind == EWikiLossKind.Ship)
		{
			if (!access.IsShipKnown(loss.Id))
			{
				return false;
			}
			if (loss.By > 0 && access.ShipOwner(loss.By) is { Length: > 0 } byOwner && access.IsAllied(byOwner))
			{
				return true;
			}
			return (loss.Engagement > 0 && access.IsBattleVisible(loss.Engagement))
				|| (loss.Owner.Length > 0 && loss.Hour <= access.KnownUpToHour(loss.Owner));
		}
		return access.IsUnitKnown(loss.Id)
			&& ((loss.Engagement > 0 && access.IsBattleVisible(loss.Engagement))
				|| (loss.Owner.Length > 0 && loss.Hour <= access.KnownUpToHour(loss.Owner)));
	}

	public static CWikiPage? Build(CWikiRecord r, string tag, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		if (r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(tag)) is null && r.Fallen.OfCountry(tag).Count == 0)
		{
			return null;
		}
		CWikiFallen fallen = r.Fallen;
		var losses = access is null || access.FullAccess
			? fallen.OfCountry(tag)
			: fallen.OfCountry(tag).Where(l => IsLossVisible(access, l)).ToList();
		var page = new CWikiPage(Address(tag), Title(r, tag))
		{
			Kind = w.Text("WIKI_KIND_MEMORIAL", "Memorial"),			Flag = tag,
		};
		var name = CWikiWarPage.Named(r, tag, capital: true);
		if (losses.Count == 0)
		{
			page.Lead.AddRange(w.Runs("WIKI_MEMORIAL_NONE_SINCE", "$COUNTRY$ has lost no division, air wing or ship since $START$.", ("COUNTRY", name), ("START", Plain(w.Date(r.Began)))));
			AddLeft(r, page, tag, access);
			return page;
		}
		page.Lead.AddRange(w.Runs("WIKI_MEMORIAL_LEAD_SINCE", "The roll of honour of $COUNTRY$ lists every division, air wing and ship it has lost since $START$, war by war, in the order they fell: $COUNTS$. ",
			("COUNTRY", Plain(CWikiWarPage.NameText(r, tag))), ("START", Plain(w.Date(r.Began))), ("COUNTS", Plain(fallen.Counts(losses)))));
		page.Lead.AddRange(w.Runs("WIKI_MEMORIAL_FIRST_LAST", losses.Count == 1 ? "It was lost on $FIRST$." : "The first was lost on $FIRST$, the latest on $LAST$.",
			("FIRST", Plain(w.Date(losses[0].Hour))), ("LAST", Plain(w.Date(losses[^1].Hour)))));

		bool noted = false;
		foreach (var group in losses.GroupBy(l => l.War).OrderBy(g => g.Key == 0 ? int.MaxValue : g.Key))
		{
			var mine = group.ToList();
			var section = new CWikiSection(group.Key == 0 ? w.Text("WIKI_MEMORIAL_NO_WAR", "Not tied to one war") : r.WarName(group.Key));
			if (group.Key != 0)
			{
				bool oneDay = mine[0].Hour / OpenHOI3.Sim.CGameState.HoursPerDay == mine[^1].Hour / OpenHOI3.Sim.CGameState.HoursPerDay;
				section.Text(w.Runs(oneDay ? "WIKI_MEMORIAL_WAR_ONE_DAY" : "WIKI_MEMORIAL_WAR", oneDay ? "In the $WAR$ $COUNTRY$ lost $COUNTS$, on $FIRST$." : "In the $WAR$ $COUNTRY$ lost $COUNTS$, from $FIRST$ to $LAST$.",
					("WAR", War(r, group.Key)), ("COUNTRY", Plain(CWikiWarPage.NameText(r, tag))), ("COUNTS", Plain(fallen.Counts(mine))), ("FIRST", Plain(w.Date(mine[0].Hour))),
					("LAST", Plain(w.Date(mine[^1].Hour)))));
			}
			else
			{
				section.Text(Plain(w.Text("WIKI_MEMORIAL_NO_WAR_SAYS", "Losses the record ties to no war, or to more than one: $COUNTS$.", ("COUNTS", fallen.Counts(mine)))));
			}
			section.Blocks.Add(new CWikiBlock { Table = fallen.Table(mine, country: false, cap: 25), Hint = noted ? null : fallen.Note() + " " + fallen.WarRule() });
			noted = true;
			page.Sections.Add(section);
		}
		AddLeft(r, page, tag, access);
		return page;
	}

	/// <summary>
	/// The commanders of the country the record tells leaving service (<c>leader_left</c>, a script's <c>kill_leader</c>):
	/// in its own words, "left service", never a death.
	/// </summary>
	private static void AddLeft(CWikiRecord r, CWikiPage page, string tag, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		var left = r.T("leader_left");
		int code = r.Record.Texts.Find(tag);
		var rows = code == 0 ? new List<int>() : left.Where(CWikiRecord.C(left, "country"), code);
		if (access is { FullAccess: false } && !access.HasFullCountryAccess(tag))
		{
			long horizon = access.KnownUpToHour(tag);
			rows = rows.Where(row => left.Hours[row] <= horizon && access.IsLeaderVisible(left[row, CWikiRecord.C(left, "leader")])).ToList();
		}
		if (rows.Count == 0)
		{
			return;
		}
		var table = new CWikiTable { Fit = true, Cap = 25 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_COMMANDER", "Commander"), false), (w.Text("WIKI_COL_LEFT_SERVICE", "Left service"), false) });
		foreach (int row in rows)
		{
			table.Rows.Add((new List<List<CWikiRun>> { Leader(r, left[row, CWikiRecord.C(left, "leader")]), Plain(w.ShortDate(left.Hours[row])) }, false));
		}
		var section = new CWikiSection(w.Text("WIKI_MEMORIAL_LEFT", "Commanders who left service"));
		section.Text(Plain(rows.Count == 1
			? w.Text("WIKI_MEMORIAL_LEFT_SAYS_ONE", "One commander of $COUNTRY$ has left service since $START$, as the record tells it.",
				("COUNTRY", CWikiWarPage.NameText(r, tag)), ("START", w.Date(r.Began)))
			: w.Text("WIKI_MEMORIAL_LEFT_SAYS_SINCE", "$N$ of $COUNTRY$ have left service since $START$, as the record tells it.",
				("N", CWikiWords.Capital(w.Counted(rows.Count, "WIKI_N_COMMANDERS", "commander", "commanders"))), ("COUNTRY", CWikiWarPage.NameText(r, tag)), ("START", w.Date(r.Began)))));
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Sections.Add(section);
	}

	/// <summary>
	/// The memorial pages and lists a search finds by their titles: each country's roll of honour and each war's wall where
	/// it lost anything, the lists of losses at sea and in the air, and the lists of shipwrecks.
	/// </summary>
	public static IEnumerable<(CWikiAddress Page, string Title)> Searchable(CWikiRecord r)
	{
		CWikiFallen fallen = r.Fallen;
		foreach (string tag in fallen.All.Select(l => l.Owner).Where(t => t.Length > 0).Distinct())
		{
			yield return (Address(tag), Title(r, tag));
		}
		foreach (int war in fallen.All.Select(l => l.War).Where(x => x >= 1 && x <= r.State.Wars.Count).Distinct())
		{
			yield return (CWikiWallPage.Address(war), CWikiWallPage.Title(r, war));
		}
		foreach (string key in CWikiSeaAirLists.Keys)
		{
			yield return (new CWikiAddress(EWikiKind.List, key), CWikiSeaAirLists.Title(r.Words, key)!);
		}
		yield return (CWikiShipwrecksPage.Index, CWikiShipwrecksPage.IndexTitle(r.Words));
		foreach ((int year, int month) in CWikiShipwrecksPage.Months(r))
		{
			yield return (CWikiShipwrecksPage.Month(year, month), CWikiShipwrecksPage.MonthTitle(r.Words, year, month));
		}
	}

	/// <summary>The country's infobox row leading to its roll of honour, where it has lost anything: "Roll of honour: 412 lost".</summary>
	public static void AddInfoboxRow(CWikiRecord r, CWikiPage page, string tag, CWikiAccess? access = null)
	{
		int lost = access is null || access.FullAccess
			? r.Fallen.OfCountry(tag).Count
			: r.Fallen.OfCountry(tag).Count(l => IsLossVisible(access, l));
		if (lost > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = r.Words.Text("WIKI_INFO_ROLL_OF_HONOUR", "Roll of honour"),
				Value = new List<CWikiRun> { new(r.Words.Text("WIKI_N_LOST", "$N$ lost", ("N", CWikiWords.Figure(lost))), Address(tag)) } });
		}
	}
}
