using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's trivia (<c>docs/mechanics/wiki.md</c>, section 4, *The record book*): one bulleted list with no subheading -
/// its rivals and allies in battle (<see cref="CWikiRivals.Sentences"/>), and its black and finest days: the day it lost
/// the most provinces, divisions and ships, and the day it took the most provinces and sank the most ships, each from the
/// record's hourly rows - under a link to its page in the record book.
/// </summary>
public static class CWikiCountryTrivia
{
	/// <summary>The least a day must count to be told as a black or finest day.</summary>
	public const int DayTold = 2;

	/// <summary>Why a division is counted as destroyed: no retreat, shattered, cut off, or lost with what carried it.</summary>
	public static bool Destroyed(EUnitRemoval reason) => reason is EUnitRemoval.NoRetreat or EUnitRemoval.Shattered or EUnitRemoval.CutOff or EUnitRemoval.PassengerLost;

	/// <summary>
	/// The country's trivia: one list under the chapter's heading, with no subheading - a sentence an item: its nemesis, its
	/// closest comrade, its black days and its finest - under a link to its page in the record book, the rules behind
	/// them behind the list's "[?]". The link alone where it has no sentence to tell; nothing where it has neither.
	/// </summary>
	public static void Add(CWikiRecord r, CWikiPage page, string tag)
	{
		var list = new CWikiList();
		List<List<CWikiRun>> rivals = CWikiRivals.Sentences(r, 'C', tag);
		list.Items.AddRange(rivals);
		int days = list.Items.Count;
		AddDays(r, list, tag);
		var section = new CWikiSection("");
		if (r.Book.CountryBouts(tag).Count > 0)
		{
			section.Text(Join(new List<CWikiRun> { new(r.Words.Text("WIKI_MAIN_ARTICLE", "Main article: "), Muted: true) },
				new List<CWikiRun> { new(CWikiRecordsPage.CountryTitle(r, tag), CWikiRecordsPage.Address(tag)) }));
		}
		if (list.Items.Count == 0)
		{
			CWikiTrivia.Add(page, section);
			return;
		}
		var hints = new List<string>();
		if (rivals.Count > 0)
		{
			hints.Add(CWikiRivals.Note(r.Words, 'C'));
		}
		if (list.Items.Count > days)
		{
			hints.Add(r.Words.Text("WIKI_NOTE_DAYS",
				"A day of the game's calendar. Provinces: those whose control passed between it and a country it was at war with in that hour. Divisions: those destroyed - beaten with no retreat, shattered, cut off, or lost with what carried them. Ships: warships of its fleets, not a convoy's; sunk by its forces, where the unit that sank one was its in that hour. A day must count two or more; a tie goes to the first."));
		}
		section.Blocks.Add(new CWikiBlock { List = list, Hint = string.Join("\n\n", hints) });
		CWikiTrivia.Add(page, section);
	}

	/// <summary>The country a unit belonged to at an hour: the last the record told it passing to by then, else the one it was made for.</summary>
	public static string OwnerAt(CWikiRecord r, int unit, long hour)
	{
		CPlaythroughTable owners = r.T("unit_owner"), created = r.T("unit_created");
		int handed = owners.Where(CWikiRecord.C(owners, "unit"), unit, 0, hour + 1).LastOrDefault(-1);
		if (handed >= 0)
		{
			return r.Text(owners[handed, CWikiRecord.C(owners, "to")]);
		}
		int made = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
		return made >= 0 ? r.Text(created[made, CWikiRecord.C(created, "owner")]) : "";
	}

	/// <summary>A tally of days: how many on each, and whom each day's were from or to.</summary>
	private sealed class CDays
	{
		public readonly SortedDictionary<long, (int Count, List<string> Others)> Days = new();

		public void Add(long hour, string other)
		{
			long day = hour / OpenHOI3.Sim.CGameState.HoursPerDay;
			var was = Days.GetValueOrDefault(day, (0, new List<string>()));
			if (other.Length > 0 && !was.Item2.Contains(other))
			{
				was.Item2.Add(other);
			}
			Days[day] = (was.Item1 + 1, was.Item2);
		}

		/// <summary>The day of the most, the first of those tied; how many; and how many days had as many.</summary>
		public (long Day, int Count, List<string> Others, int Tied)? Most()
		{
			if (Days.Count == 0)
			{
				return null;
			}
			int most = Days.Values.Max(d => d.Count);
			var first = Days.First(d => d.Value.Count == most);
			return (first.Key, most, first.Value.Others, Days.Count(d => d.Value.Count == most));
		}
	}

	/// <summary>Its black and finest days, a sentence an item of <paramref name="list"/>.</summary>
	private static void AddDays(CWikiRecord r, CWikiList list, string tag)
	{
		CWikiWords w = r.Words;
		int code = r.Record.Texts.Find(tag);
		if (code == 0)
		{
			return;
		}
		CDays provincesLost = new(), provincesTaken = new(), divisionsLost = new(), shipsLost = new(), shipsSunk = new();
		var atWar = new Dictionary<(string, string, long), bool>();
		bool AtWar(string one, string other, long hour)
		{
			if (!atWar.TryGetValue((one, other, hour), out bool at))
			{
				atWar[(one, other, hour)] = at = r.AtWarAt(one, other, hour);
			}
			return at;
		}
		CPlaythroughTable control = r.T("province_controller");
		foreach (int row in control.Where(CWikiRecord.C(control, "from"), code))
		{
			string to = r.Text(control[row, CWikiRecord.C(control, "to")]);
			if (to.Length > 0 && AtWar(tag, to, control.Hours[row]))
			{
				provincesLost.Add(control.Hours[row], to);
			}
		}
		foreach (int row in control.Where(CWikiRecord.C(control, "to"), code))
		{
			string from = r.Text(control[row, CWikiRecord.C(control, "from")]);
			if (from.Length > 0 && AtWar(tag, from, control.Hours[row]))
			{
				provincesTaken.Add(control.Hours[row], from);
			}
		}
		CPlaythroughTable removed = r.T("unit_removed");
		foreach (int row in removed.Where(CWikiRecord.C(removed, "owner"), code))
		{
			if (r.IsDivision(removed[row, CWikiRecord.C(removed, "unit")]) && Destroyed((EUnitRemoval)removed[row, CWikiRecord.C(removed, "reason")]))
			{
				divisionsLost.Add(removed.Hours[row], "");
			}
		}
		CPlaythroughTable sunk = r.T("ship_sunk");
		for (int row = 0; row < sunk.Count; row++)
		{
			if (r.IsConvoyShip(sunk[row, CWikiRecord.C(sunk, "brigade")]))
			{
				continue;
			}
			string owner = r.Text(sunk[row, CWikiRecord.C(sunk, "owner")]);
			int by = sunk[row, CWikiRecord.C(sunk, "by")];
			if (by != 0 && owner != tag && OwnerAt(r, r.UnitOfBrigadeAt(by, sunk.Hours[row]), sunk.Hours[row]) == tag)
			{
				shipsSunk.Add(sunk.Hours[row], owner);
			}
		}
		// Its ships sunk, each once: not those an event took away, nor those of a fleet merged, disbanded or removed by an
		// event, nor those gone with a fleet as the country was annexed, which ship_sunk lists with the rest.
		foreach (CWikiLoss loss in r.Fallen.All)
		{
			if (loss.IsSunk && loss.Owner == tag)
			{
				shipsLost.Add(loss.Hour, "");
			}
		}

		string Date(long day) => w.Date(day * OpenHOI3.Sim.CGameState.HoursPerDay);
		List<CWikiRun> Tied(int tied) => tied > 1 ? Plain(w.Text("WIKI_DAY_TIED", ", the first of $N$ days with as many", ("N", w.Count(tied)))) : new();
		if (provincesLost.Most() is { Count: >= DayTold } pl)
		{
			list.Items.Add(w.Runs("WIKI_BLACK_DAY_LAND", "Its blackest day on land was $DATE$$TIED$, when it lost $N$ to $WHO$.",
				("DATE", Plain(Date(pl.Day))), ("TIED", Tied(pl.Tied)), ("N", Plain(w.Counted(pl.Count, "WIKI_N_PROVINCES", "province", "provinces"))),
				("WHO", List(w, pl.Others.Select(o => Prose(r, o))))));
		}
		if (divisionsLost.Most() is { Count: >= DayTold } dl)
		{
			list.Items.Add(w.Runs("WIKI_BLACK_DAY_ARMY", "Its army's worst day was $DATE$$TIED$, when $N$ were destroyed.",
				("DATE", Plain(Date(dl.Day))), ("TIED", Tied(dl.Tied)), ("N", Plain(w.Counted(dl.Count, "WIKI_N_DIVISIONS", "division", "divisions")))));
		}
		if (shipsLost.Most() is { Count: >= DayTold } sl)
		{
			list.Items.Add(w.Runs("WIKI_BLACK_DAY_SEA", "At sea, its worst day was $DATE$$TIED$, when it lost $N$.",
				("DATE", Plain(Date(sl.Day))), ("TIED", Tied(sl.Tied)), ("N", Plain(w.Counted(sl.Count, "WIKI_N_SHIPS", "ship", "ships")))));
		}
		if (provincesTaken.Most() is { Count: >= DayTold } pt)
		{
			list.Items.Add(w.Runs("WIKI_FINEST_DAY_LAND", "Its finest day on land was $DATE$$TIED$, when it took $N$ from $WHO$.",
				("DATE", Plain(Date(pt.Day))), ("TIED", Tied(pt.Tied)), ("N", Plain(w.Counted(pt.Count, "WIKI_N_PROVINCES", "province", "provinces"))),
				("WHO", List(w, pt.Others.Select(o => Prose(r, o))))));
		}
		if (shipsSunk.Most() is { Count: >= DayTold } ss)
		{
			list.Items.Add(w.Runs("WIKI_FINEST_DAY_SEA", "At sea, its finest day was $DATE$$TIED$, when its forces sank $N$ $ADJ$ ships.",
				("DATE", Plain(Date(ss.Day))), ("TIED", Tied(ss.Tied)), ("N", Plain(w.Count(ss.Count))),
				("ADJ", List(w, ss.Others.Select(o => Plain(r.Adjective(o)))))));
		}
	}
}
