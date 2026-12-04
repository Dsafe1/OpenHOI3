using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The Wiki on any date (<c>docs/mechanics/wiki.md</c>, section 9): a page as it read on a past day,
/// <c>wiki://country/GER@1938-03-09</c> - made from the record cut at that day's last hour, its links leading to the
/// pages of the same day, and a hatnote saying so. A kind whose page reads the game as it stands more than the record
/// is not kept for past days: its page is shown as it stands, and says that.
/// </summary>
public static class CWikiAsOf
{
	private static readonly Regex Suffix = new(@"^(.*)@(\d{4})-(\d{1,2})-(\d{1,2})$", RegexOptions.Compiled);

	/// <summary>A day as an address writes it: 1938-03-09.</summary>
	public static string DayText(int day)
	{
		CDate date = CDate.FromDayNumber(day);
		return string.Create(CultureInfo.InvariantCulture, $"{date.Year:0000}-{date.Month:00}-{date.Day:00}");
	}

	/// <summary>An address typed with a day after it, apart: its address and the day's number; null where it has none.</summary>
	public static (string Address, int Day)? Split(string text)
	{
		Match m = Suffix.Match(text);
		if (!m.Success)
		{
			return null;
		}
		int year = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), month = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture),
			day = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
		if (month < 1 || month > 12 || day < 1 || day > 31)
		{
			return null;
		}
		return (m.Groups[1].Value, Math.Max(1, new CDate(year, month, day).DayNumber));
	}

	/// <summary>The hour a page of a day is read as of: the day's last, so that what the day itself recorded is in it.</summary>
	public static long Hour(int day) => (long)day * CGameState.HoursPerDay + CGameState.HoursPerDay - 1;

	/// <summary>
	/// The kinds kept for a past day: those made from the record, whose reads of the game as it stands are left out of a
	/// past page. The rest - lists and categories, the record book, politics, the stories, the player's notes, the mods'
	/// pages - are shown as they stand.
	/// </summary>
	public static bool Kept(EWikiKind kind) => kind is EWikiKind.Main or EWikiKind.Country or EWikiKind.War or EWikiKind.Battle
		or EWikiKind.Campaign or EWikiKind.Leader or EWikiKind.Unit or EWikiKind.Ship or EWikiKind.Pocket or EWikiKind.Province
		or EWikiKind.Battles or EWikiKind.Year or EWikiKind.Day or EWikiKind.Siege or EWikiKind.Wall or EWikiKind.Redirect;

	/// <summary>The hatnote of a past page: its day, a link to the page as it stands, and what is left out.</summary>
	public static List<CWikiRun> Note(CWikiWords w, CWikiAddress present, long hour) =>
		w.Runs("WIKI_ASOF_NOTE", "As of $DATE$ ($NOW$). Some figures, taken from the game as it stands, are not shown for past dates, nor what the battles still being fought that day had cost.",
			("DATE", CWikiLinks.Plain(w.Date(hour))), ("NOW", new List<CWikiRun> { new(w.Text("WIKI_ASOF_NOW", "see the page as it stands"), present) }));

	/// <summary>The hatnote of a kind not kept for past days, shown as it stands.</summary>
	public static List<CWikiRun> NotKept(CWikiWords w, CDate today) =>
		CWikiLinks.Plain(w.Text("WIKI_ASOF_NOT_KEPT", "This page is not kept for past dates; it is shown as of $DATE$.", ("DATE", w.Date(today))));

	/// <summary>
	/// The page of a subject the record held nothing of yet on the day: its title as it stands, and a line saying so with a
	/// link to the page as it stands.
	/// </summary>
	public static CWikiPage NotYet(CWikiWords w, CWikiAddress address, string title, long hour)
	{
		var page = new CWikiPage(address, title)
		{
			Kind = w.Text("WIKI_KIND_NOT_YET", "Not yet written"),
			NotYet = true,
			From = CWikiLinks.Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(hour)))),
		};
		page.Lead.AddRange(w.Runs("WIKI_ASOF_NOT_YET", "On $DATE$ the record held nothing of this subject yet, and the page did not exist. $NOW$.",
			("DATE", CWikiLinks.Plain(w.Date(hour))), ("NOW", new List<CWikiRun> { new(w.Text("WIKI_ASOF_NOW_CAP", "See the page as it stands"), address.Present) })));
		return page;
	}

	/// <summary>Every link of a past page to a kind kept for past days led to that page of the same day.</summary>
	public static void Date(CWikiPage page, int day)
	{
		void Runs(List<CWikiRun>? runs)
		{
			if (runs is null)
			{
				return;
			}
			for (int i = 0; i < runs.Count; i++)
			{
				if (runs[i].Link is { AsOfDay: 0 } link && Kept(link.Kind))
				{
					runs[i] = runs[i] with { Link = link with { AsOfDay = day } };
				}
			}
		}
		void Blocks(IEnumerable<CWikiBlock> blocks)
		{
			foreach (CWikiBlock block in blocks)
			{
				Runs(block.Paragraph);
				if (block.Table is { } table)
				{
					foreach (var row in table.Rows)
					{
						row.Cells.ForEach(Runs);
					}
				}
				if (block.Timeline is { } timeline)
				{
					for (int i = 0; i < timeline.Entries.Count; i++)
					{
						Runs(timeline.Entries[i].Runs);
						if (timeline.Entries[i].WhenLink is { AsOfDay: 0 } when && Kept(when.Kind))
						{
							timeline.Entries[i] = timeline.Entries[i] with { WhenLink = when with { AsOfDay = day } };
						}
					}
				}
				if (block.List is { } list)
				{
					list.Items.ForEach(Runs);
				}
				if (block.Fold is { } fold)
				{
					Blocks(fold.Blocks);
				}
			}
		}
		Runs(page.From);
		Runs(page.Lead);
		page.Hatnotes.ForEach(Runs);
		foreach (CWikiInfoRow row in page.Infobox)
		{
			Runs(row.Value);
			Runs(row.Left);
			Runs(row.Right);
		}
		foreach (CWikiSection section in page.Sections.Concat(page.Statistics).Concat(page.Trivia))
		{
			Blocks(section.Blocks);
		}
		Blocks(page.Footer);
	}

	/// <summary>
	/// What a table of changes held for a subject as of a past record: the last change's <paramref name="to"/> by its hour;
	/// before any, the first change's <paramref name="from"/>, read from the whole record; null where the record never
	/// changed it, and the game's own value then held all along.
	/// </summary>
	public static int? Held(CWikiRecord r, string table, string keyColumn, int key, string to, string from, Func<CPlaythroughTable, int, bool>? also = null)
	{
		if (key == 0)
		{
			return null;
		}
		CPlaythroughTable cut = r.T(table);
		int last = cut.Where(CWikiRecord.C(cut, keyColumn), key).Where(row => also?.Invoke(cut, row) ?? true).LastOrDefault(-1);
		if (last >= 0)
		{
			return cut[last, CWikiRecord.C(cut, to)];
		}
		CPlaythroughTable full = r.Full(table);
		int first = full.Where(CWikiRecord.C(full, keyColumn), key).Where(row => also?.Invoke(full, row) ?? true).FirstOrDefault(-1);
		return first >= 0 ? full[first, CWikiRecord.C(full, from)] : null;
	}

	/// <summary>A country's government by post: the game's now, or as of a past record from the record's appointments.</summary>
	public static Dictionary<string, CMinister> Government(CWikiRecord r, CCountry country)
	{
		if (!r.Past)
		{
			return country.Government;
		}
		int code = r.Record.Texts.Find(country.Tag.Value);
		var government = new Dictionary<string, CMinister>(StringComparer.OrdinalIgnoreCase);
		foreach ((string post, CMinister now) in country.Government)
		{
			int? held = Held(r, "minister", "country", code, "minister", "from",
				(t, row) => string.Equals(r.Text(t[row, CWikiRecord.C(t, "post")]), post, StringComparison.OrdinalIgnoreCase));
			if (held is null)
			{
				government[post] = now;
			}
			else if (country.Ministers.TryGetValue(held.Value, out CMinister? then))
			{
				government[post] = then;
			}
		}
		return government;
	}

	/// <summary>A country's alliance: the game's now, or as of a past record.</summary>
	public static string Faction(CWikiRecord r, CCountry country)
	{
		if (!r.Past)
		{
			return country.Faction;
		}
		int? held = Held(r, "faction", "country", r.Record.Texts.Find(country.Tag.Value), "to", "from");
		return held is null ? country.Faction : r.Text(held.Value);
	}

	/// <summary>A country's overlord: the game's now, or as of a past record.</summary>
	public static CCountryTag? Overlord(CWikiRecord r, CCountry country)
	{
		if (!r.Past)
		{
			return country.Overlord;
		}
		int? held = Held(r, "overlord", "country", r.Record.Texts.Find(country.Tag.Value), "to", "from");
		return held is null ? country.Overlord : r.Text(held.Value) is { Length: > 0 } tag ? new CCountryTag(tag) : null;
	}

	/// <summary>
	/// Whether a war had begun as of the record read: always as the record stands; as of a past day, where the record told
	/// its start by then, or never told it at all - a war under way as the record began.
	/// </summary>
	public static bool WarBegun(CWikiRecord r, int war)
	{
		if (!r.Past)
		{
			return true;
		}
		CPlaythroughTable started = r.T("war_started");
		if (started.Where(CWikiRecord.C(started, "war"), war).Count > 0)
		{
			return true;
		}
		// Never told: under way as the record began, or begun where the record missed it - then by the game's own day of it,
		// and where the game keeps none, by the first the record told of it: a country joining it, or a battle of it.
		CPlaythroughTable full = r.Full("war_started");
		if (full.Where(CWikiRecord.C(full, "war"), war).Count > 0)
		{
			return false;
		}
		if (war <= r.State.Wars.Count && r.State.Wars[war - 1].Started != default)
		{
			return (long)r.State.Wars[war - 1].Started.DayNumber * CGameState.HoursPerDay <= r.Now;
		}
		long first = long.MaxValue;
		foreach (string name in new[] { "war_side", "battle_ended" })
		{
			CPlaythroughTable table = r.Full(name);
			if (table.Where(CWikiRecord.C(table, "war"), war).FirstOrDefault(-1) is int row and >= 0)
			{
				first = Math.Min(first, table.Hours[row]);
			}
		}
		return first == long.MaxValue || r.AtStart(first) || first <= r.Now;
	}

	/// <summary>How many wars had begun as of the record read.</summary>
	public static int Wars(CWikiRecord r) => r.Past ? Enumerable.Range(1, r.State.Wars.Count).Count(war => WarBegun(r, war)) : r.State.Wars.Count;
}
