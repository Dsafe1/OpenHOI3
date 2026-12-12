using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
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
		// A day the calendar does not have - 31 February, or 29 February, the game's years having no leap day - is no date,
		// not the day it would run on into.
		var date = new CDate(year, month, day);
		if (CDate.FromDayNumber(date.DayNumber) != date)
		{
			return null;
		}
		return (m.Groups[1].Value, Math.Max(1, date.DayNumber));
	}

	/// <summary>The hour a page of a day is read as of: the day's last, so that what the day itself recorded is in it.</summary>
	public static long Hour(int day) => (long)day * CGameState.HoursPerDay + CGameState.HoursPerDay - 1;

	/// <summary>
	/// The kinds kept for a past day: those made from the record, whose reads of the game as it stands are left out of a
	/// past page. A story's page is one, sifted from the record cut at the day, so that a past page's hook or "Main
	/// article" leads to the story as it stood on that day, which today's record may no longer hold or may tell otherwise.
	/// The rest - lists and categories, the record book, politics, the lists of stories, the player's notes,
	/// the mods' pages - are shown as they stand.
	/// </summary>
	public static bool Kept(EWikiKind kind) => kind is EWikiKind.Main or EWikiKind.Country or EWikiKind.War or EWikiKind.Battle
		or EWikiKind.Campaign or EWikiKind.Leader or EWikiKind.Unit or EWikiKind.Ship or EWikiKind.Pocket or EWikiKind.Province
		or EWikiKind.Battles or EWikiKind.Year or EWikiKind.Day or EWikiKind.Wall or EWikiKind.Story or EWikiKind.Redirect;

	/// <summary>The hatnote of a past page: what is left out of it.</summary>
	public static List<CWikiRun> Note(CWikiWords w) =>
		CWikiLinks.Plain(w.Text("WIKI_ASOF_CAVEAT", "Some figures, taken from the game as it stands, are not shown for past dates, nor what the battles still being fought that day had cost."));

	/// <summary>
	/// The header of a page as it read on a past day: "Revision as of" the day, and under it "← Older revision (day) | Latest
	/// revision (day) | Newer revision (day) →" - the older the page's last revision before the day, the newer its first
	/// after it, the latest the page as it stands, each by <paramref name="revisions"/>, the days its history lists
	/// (<see cref="CWikiHistoryPage.Revisions"/>). A revision on today or later is the page as it stands; the older step
	/// with none before the day is plain, its day not named.
	/// </summary>
	public static CWikiRevision Revision(CWikiWords w, CWikiAddress present, int day, IReadOnlyList<int> revisions, CDate today)
	{
		int now = today.DayNumber;
		CWikiAddress At(int wanted) => present with { AsOfDay = wanted >= now ? 0 : wanted };
		string On(int wanted) => w.Date(CDate.FromDayNumber(Math.Min(wanted, now)));
		var title = new List<CWikiRun> { new(w.Text("WIKI_REVISION_TITLE", "Revision as of $DATE$", ("DATE", w.Date(CDate.FromDayNumber(day)))), Bold: true) };
		var steps = new List<CWikiRun>();
		int older = revisions.Where(d => d < day).DefaultIfEmpty(0).Max();
		steps.Add(older > 0
			? new CWikiRun(w.Text("WIKI_REVISION_OLDER", "← Older revision ($DATE$)", ("DATE", On(older))), At(older))
			: new CWikiRun(w.Text("WIKI_REVISION_OLDEST", "← Older revision"), Muted: true));
		string bar = w.Text("WIKI_REVISION_BAR", " | ");
		steps.Add(CWikiRun.Plain(bar));
		steps.Add(new CWikiRun(w.Text("WIKI_REVISION_LATEST", "Latest revision ($DATE$)", ("DATE", On(now))), present));
		steps.Add(CWikiRun.Plain(bar));
		// Every past day has a newer: its next revision, else the page as it stands - but for the latest day a reader the rule
		// on the Wiki's intelligence restricts may see, which is its own latest (wiki.md, section 10).
		if (day >= now)
		{
			steps.Add(new CWikiRun(w.Text("WIKI_REVISION_NEWEST", "Newer revision →"), Muted: true));
			return new CWikiRevision(title, steps);
		}
		int newer = revisions.Where(d => d > day).DefaultIfEmpty(now).Min();
		steps.Add(new CWikiRun(w.Text("WIKI_REVISION_NEWER", "Newer revision ($DATE$) →", ("DATE", On(newer))), At(newer)));
		return new CWikiRevision(title, steps);
	}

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
			NotYet = true,		};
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
					if (fold.Link is { AsOfDay: 0 } heading && Kept(heading.Kind))
					{
						fold.Link = heading with { AsOfDay = day };
					}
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
		return Unchanged(r, table, keyColumn, key, from, also);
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

	/// <summary>
	/// A commander's country: the game's now, or as of a past record from the record's changes of it (<c>leader_country</c>,
	/// from 4 December 2026). Nothing in the game moves a commander to another country, so a record from before, which kept
	/// none, holds his country now all along.
	/// </summary>
	public static string LeaderCountry(CWikiRecord r, CLeader leader)
	{
		string now = leader.Country?.Value ?? "";
		if (!r.Past)
		{
			return now;
		}
		int? held = Held(r, "leader_country", "leader", leader.Id, "to", "from");
		return held is null ? now : r.Text(held.Value);
	}

	/// <summary>A commander's country by his id, as <see cref="LeaderCountry(CWikiRecord, CLeader)"/>; "" for one the game does not hold.</summary>
	public static string LeaderCountry(CWikiRecord r, int leader) =>
		r.State.Leaders.TryGetValue(leader, out CLeader? held) ? LeaderCountry(r, held) : "";

	/// <summary>
	/// A commander's country at an hour, by the whole record: the last change of it by then, else the first after's "from",
	/// else his country now. "" for one the game does not hold.
	/// </summary>
	public static string LeaderCountryAt(CWikiRecord r, int leader, long hour)
	{
		if (!r.State.Leaders.TryGetValue(leader, out CLeader? held))
		{
			return "";
		}
		CPlaythroughTable changes = r.Full("leader_country");
		int column = CWikiRecord.C(changes, "leader");
		int last = changes.Where(column, leader, 0, hour + 1).LastOrDefault(-1);
		if (last >= 0)
		{
			return r.Text(changes[last, CWikiRecord.C(changes, "to")]);
		}
		int next = changes.Where(column, leader, hour + 1).FirstOrDefault(-1);
		return next >= 0 ? r.Text(changes[next, CWikiRecord.C(changes, "from")]) : held.Country?.Value ?? "";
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
		// and where the game keeps none, as the record began: a war the record never saw start was under way before it,
		// however late its first battle was told.
		CPlaythroughTable full = r.Full("war_started");
		if (full.Where(CWikiRecord.C(full, "war"), war).Count > 0)
		{
			return false;
		}
		if (war <= r.State.Wars.Count && r.State.Wars[war - 1].Started != default)
		{
			return CWikiRecord.HourOf(r.State.Wars[war - 1].Started) <= r.Now;
		}
		// A record begun before it kept wars' starts tells none: there a war begun in play is known by its countries joining
		// it, its first row of them a joining; one whose first is a leaving, or that has none, was under way as it began.
		CPlaythroughTable sides = r.Full("war_side");
		int first = sides.Where(CWikiRecord.C(sides, "war"), war).FirstOrDefault(-1);
		if (full.Count > 0 || first < 0 || sides[first, CWikiRecord.C(sides, "joined")] == 0)
		{
			return true;
		}
		return r.AtStart(sides.Hours[first]) || sides.Hours[first] <= r.Now;
	}

	/// <summary>How many wars had begun as of the record read.</summary>
	public static int Wars(CWikiRecord r) => r.Past ? Enumerable.Range(1, r.State.Wars.Count).Count(war => WarBegun(r, war)) : r.State.Wars.Count;

	/// <summary>
	/// What a subject held where the record read holds no change of it yet: as of a past record, what the first change after
	/// the day changed it from, read from the whole record - 0 where that change keeps none, as a record begun before the
	/// column was added; null as the record stands, or where the whole record never changed it, the game's own value then
	/// held all along. Every past page's fallback for a figure the cut record has not reached, never the game's value now.
	/// </summary>
	public static int? Unchanged(CWikiRecord r, string table, string keyColumn, int key, string from, Func<CPlaythroughTable, int, bool>? also = null)
	{
		if (!r.Past || key == 0)
		{
			return null;
		}
		CPlaythroughTable full = r.Full(table);
		int first = full.Where(CWikiRecord.C(full, keyColumn), key).Where(row => also?.Invoke(full, row) ?? true).FirstOrDefault(-1);
		return first >= 0 ? full[first, CWikiRecord.C(full, from)] : null;
	}

	/// <summary>
	/// Whether a country owned any land as of a past record: each province's owner the last change by the day, else what the
	/// first change after it took it from, else the game's owner now.
	/// </summary>
	public static bool OwnedLand(CWikiRecord r, string tag)
	{
		for (int id = 1; id < r.State.Provinces.Count; id++)
		{
			var province = r.State.Province(id);
			if (province.IsSea)
			{
				continue;
			}
			string owner = Held(r, "province_owner", "province", id, "to", "from") is { } held ? r.Text(held) : province.Owner?.Value ?? "";
			if (owner == tag)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Whether a country existed as of a past record: not annexed by then, and its month counted by then or, in a month
	/// not yet counted - the record's first, or the one it was released in - owning land on the day.
	/// </summary>
	public static bool Existed(CWikiRecord r, string tag)
	{
		int code = r.Record.Texts.Find(tag);
		CPlaythroughTable annexed = r.T("annexed"), months = r.T("country_month");
		if (code != 0 && annexed.Where(CWikiRecord.C(annexed, "country"), code).Count > 0)
		{
			return false;
		}
		return code != 0 && months.Where(CWikiRecord.C(months, "country"), code).Count > 0 || OwnedLand(r, tag);
	}

	/// <summary>
	/// The posts of a country's government whose holder as of a past record is not recorded: the cut record holds no
	/// appointment to it, and the first after the day keeps no "from" - a record begun before the column was added, or a
	/// post empty before it. None as the record stands.
	/// </summary>
	public static List<string> Unrecorded(CWikiRecord r, CCountry country)
	{
		var posts = new List<string>();
		if (!r.Past)
		{
			return posts;
		}
		int code = r.Record.Texts.Find(country.Tag.Value);
		foreach (string post in country.Government.Keys)
		{
			if (Held(r, "minister", "country", code, "minister", "from",
				(t, row) => string.Equals(r.Text(t[row, CWikiRecord.C(t, "post")]), post, StringComparison.OrdinalIgnoreCase)) == 0)
			{
				posts.Add(post);
			}
		}
		return posts;
	}

	/// <summary>A commander's traits: the game's now, or as of a past record those less the ones the record tells him earning after the day.</summary>
	public static List<OpenHOI3.Sim.Leaders.CTrait> Traits(CWikiRecord r, OpenHOI3.Sim.Leaders.CLeader leader)
	{
		if (!r.Past)
		{
			return leader.Traits.ToList();
		}
		CPlaythroughTable cut = r.T("leader_trait"), full = r.Full("leader_trait");
		var earned = cut.Where(CWikiRecord.C(cut, "leader"), leader.Id).Select(row => r.Text(cut[row, CWikiRecord.C(cut, "trait")])).ToHashSet(StringComparer.OrdinalIgnoreCase);
		var later = full.Where(CWikiRecord.C(full, "leader"), leader.Id).Select(row => r.Text(full[row, CWikiRecord.C(full, "trait")]))
			.Where(t => !earned.Contains(t)).ToHashSet(StringComparer.OrdinalIgnoreCase);
		return leader.Traits.Where(t => !later.Contains(t.Key)).ToList();
	}

	/// <summary>Whether a commander has a trait: now, or as of a past record (<see cref="Traits"/>).</summary>
	public static bool HasTrait(CWikiRecord r, CLeader leader, string key) =>
		r.Past ? Traits(r, leader).Any(t => t.Key == key) : leader.Traits.Any(t => t.Key == key);

	/// <summary>A commander's skill: the game's now, or as of a past record from the record's changes of it.</summary>
	public static int Skill(CWikiRecord r, CLeader leader) =>
		r.Past ? Held(r, "leader_skill", "leader", leader.Id, "to", "from") ?? leader.Skill : leader.Skill;

	/// <summary>A commander's rank: the game's now, or as of a past record from the record's changes of it.</summary>
	public static int Rank(CWikiRecord r, CLeader leader) =>
		r.Past ? Held(r, "leader_rank", "leader", leader.Id, "to", "from") ?? leader.Rank : leader.Rank;

	/// <summary>
	/// Whether a country owns land: in the game now, or as of a past record each province's owner by the record's changes
	/// (<see cref="OwnedLand"/>) - every owner worked out once for the record.
	/// </summary>
	public static bool HoldsLand(CWikiRecord r, string tag)
	{
		if (!r.Past)
		{
			return CCountryLists.OwnedCount(r.State, new CCountryTag(tag)) > 0;
		}
		return r.LandOwners(record =>
		{
			var owners = new HashSet<string>(StringComparer.Ordinal);
			for (int id = 1; id < record.State.Provinces.Count; id++)
			{
				var province = record.State.Province(id);
				if (!province.IsSea)
				{
					owners.Add(Held(record, "province_owner", "province", id, "to", "from") is { } held ? record.Text(held) : province.Owner?.Value ?? "");
				}
			}
			owners.Remove("");
			return owners;
		}).Contains(tag);
	}

	/// <summary>
	/// The day of the industry a list gives each country (<see cref="Ic"/>): as of a past record, the first of the last
	/// month the record counted by then; null as the record stands, the game's figure of today, or as of a past day before
	/// any month was counted, when no figure is known.
	/// </summary>
	public static long? IcCounted(CWikiRecord r)
	{
		if (!r.Past)
		{
			return null;
		}
		CPlaythroughTable months = r.T("country_month");
		return months.Count > 0 ? months.Hours[months.Count - 1] : null;
	}

	/// <summary>
	/// A country's industry as a list gives it: the game's figure now; as of a past record, its count in the last month the
	/// record counted by then (<see cref="IcCounted"/>) - 0 for a country not counted in that month, and for every country
	/// where no month was counted yet. Never the game's figure of today on a past page.
	/// </summary>
	public static long Ic(CWikiRecord r, CCountry country)
	{
		if (!r.Past)
		{
			return country.TotalIc;
		}
		if (IcCounted(r) is not { } month)
		{
			return 0;
		}
		CPlaythroughTable months = r.T("country_month");
		int code = r.Record.Texts.Find(country.Tag.Value);
		int last = code == 0 ? -1 : months.Where(CWikiRecord.C(months, "country"), code).LastOrDefault(-1);
		return last >= 0 && months.Hours[last] == month ? months[last, CWikiRecord.C(months, "ic")] : 0;
	}
}
