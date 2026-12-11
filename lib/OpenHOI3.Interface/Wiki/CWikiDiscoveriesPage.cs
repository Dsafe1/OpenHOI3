using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The intelligence briefing (<c>wiki://discoveries</c>) and its compact main-page box: newly uncovered country
/// dossiers (with <see cref="CWikiComparePage"/> diff links), newly spotted or encountered foreign units, and
/// recently declassified wars and captured archives.
/// </summary>
public static class CWikiDiscoveriesPage
{
	private const int DefaultWindowDays = 14;
	private const int FallbackWindowDays = 30;
	private const int MainBoxMaxItems = 6;

	private sealed record DossierUpdate(
		string Tag,
		int OldDay,
		int NowDay,
		long NowHour,
		int NonMonthlyCount,
		string Summary,
		CWikiAddress? CompareLink);

	private sealed record SpottedUnit(
		int UnitId,
		string Owner,
		int SpotLevel,
		EUnitKind Kind,
		int Province,
		int Day,
		bool IsEspionage);

	private sealed record ArchiveItem(
		long Hour,
		bool IsWar,
		int WarId,
		string CountryTag,
		string Reason);

	public static CWikiAddress Address => CWikiAddress.Discoveries;

	public static string Title(CWikiWords w) => w.Text("WIKI_DISCOVERIES_TITLE", "Recent intelligence");

	public static CWikiPage Build(CWikiRecord r, CWikiAccess access)
	{
		CWikiWords w = r.Words;
		var page = new CWikiPage(Address, Title(w))
		{
			Kind = w.Text("WIKI_KIND_DISCOVERIES", "Intelligence"),
		};
		if (access.FullAccess)
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_DISCOVERIES_OPEN",
				"Intelligence filtering is off: every country, unit, battle and archive in this playthrough is shown live.")));
			return page;
		}

		(int windowDays, List<DossierUpdate> dossiers, List<SpottedUnit> units, List<ArchiveItem> archives) = Gather(r, access);
		int total = dossiers.Count + units.Count + archives.Count;
		page.Lead.AddRange(Plain(total == 0
			? w.Text("WIKI_DISCOVERIES_LEAD_NONE",
				"No new intelligence dossiers, unit contacts or captured archives have been logged in the last $DAYS$ days.",
				("DAYS", windowDays.ToString(CultureInfo.InvariantCulture)))
			: w.Text("WIKI_DISCOVERIES_LEAD",
				"Intelligence uncovered over the last $DAYS$ days: $D$, $U$ and $A$.",
				("DAYS", windowDays.ToString(CultureInfo.InvariantCulture)),
				("D", w.Counted(dossiers.Count, "WIKI_N_DOSSIERS", "updated country dossier", "updated country dossiers", none: true)),
				("U", w.Counted(units.Count, "WIKI_N_CONTACTS", "newly spotted unit", "newly spotted units", none: true)),
				("A", w.Counted(archives.Count, "WIKI_N_ARCHIVES", "declassified archive", "declassified archives", none: true)))));

		if (dossiers.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DISCOVERIES_DOSSIERS", "Updated country dossiers"));
			var table = new CWikiTable { Cap = 25 };
			table.Columns.AddRange(new[]
			{
				(w.Text("WIKI_COL_COUNTRY", "Country"), false),
				(w.Text("WIKI_COL_DATES", "Period uncovered"), false),
				(w.Text("WIKI_COL_SUMMARY", "Uncovered"), false),
				(w.Text("WIKI_COL_COMPARE", "Changes"), false),
			});
			foreach (DossierUpdate d in dossiers)
			{
				string span = d.OldDay > 0
					? w.Span(CWikiAsOf.Hour(d.OldDay), d.NowHour)
					: w.Text("WIKI_DISCOVERIES_UP_TO", "up to $DATE$", ("DATE", w.Date(d.NowHour)));
				List<CWikiRun> compareCell = d.CompareLink is { } link
					? new List<CWikiRun> { new(w.Text("WIKI_COMPARE_LINK", "Compare"), link) }
					: Plain("–");
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Country(r, d.Tag),
					Plain(span),
					Plain(d.Summary),
					compareCell,
				}, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}

		if (units.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DISCOVERIES_UNITS", "Newly spotted & identified units"));
			var table = new CWikiTable { Cap = 25 };
			table.Columns.AddRange(new[]
			{
				(w.Text("WIKI_COL_UNIT", "Unit"), false),
				(w.Text("WIKI_COL_COUNTRY", "Country"), false),
				(w.Text("WIKI_COL_LOCATION", "Location"), false),
				(w.Text("WIKI_COL_SOURCE", "Source"), false),
			});
			foreach (SpottedUnit u in units)
			{
				table.Rows.Add((new List<List<CWikiRun>>
				{
					UnitLabel(r, w, u),
					CWikiWarPage.FlagCell(r, u.Owner),
					u.Province > 0 && u.SpotLevel >= 2 ? Province(r, u.Province) : Plain("–"),
					Plain(u.IsEspionage
						? w.Text("WIKI_SOURCE_ESPIONAGE", "Military espionage")
						: w.Text("WIKI_SOURCE_COMBAT", "Combat contact")),
				}, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}

		if (archives.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DISCOVERIES_ARCHIVES", "Declassified wars & captured archives"));
			var table = new CWikiTable { Cap = 25 };
			table.Columns.AddRange(new[]
			{
				(w.Text("WIKI_COL_DATE", "Date"), false),
				(w.Text("WIKI_COL_SUBJECT", "Subject"), false),
				(w.Text("WIKI_COL_REASON", "Declassification"), false),
			});
			foreach (ArchiveItem a in archives)
			{
				List<CWikiRun> subject = a.IsWar ? War(r, a.WarId) : Country(r, a.CountryTag);
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Plain(w.ShortDate(a.Hour)),
					subject,
					Plain(a.Reason),
				}, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}

		return page;
	}

	public static CWikiSection? MainPageBox(CWikiRecord r, CWikiAccess access)
	{
		if (access.FullAccess)
		{
			return null;
		}
		CWikiWords w = r.Words;
		(_, List<DossierUpdate> dossiers, List<SpottedUnit> units, List<ArchiveItem> archives) = Gather(r, access);
		var section = new CWikiSection(w.Text("WIKI_MAIN_INTELLIGENCE", "Recent intelligence"));
		var list = new CWikiList();

		// Balanced selection of up to MainBoxMaxItems highlights across the three groups.
		var items = new List<List<CWikiRun>>();
		void AddArchive(ArchiveItem a)
		{
			List<CWikiRun> subject = a.IsWar ? War(r, a.WarId) : Country(r, a.CountryTag);
			items.Add(Join(subject, Plain(" — " + a.Reason)));
		}
		void AddDossier(DossierUpdate d)
		{
			var runs = Join(Country(r, d.Tag), Plain(" — " + d.Summary));
			if (d.CompareLink is { } link)
			{
				runs.Add(CWikiRun.Plain(" ("));
				runs.Add(new CWikiRun(w.Text("WIKI_COMPARE_LINK", "Compare"), link));
				runs.Add(CWikiRun.Plain(")"));
			}
			items.Add(runs);
		}
		void AddUnit(SpottedUnit u)
		{
			var runs = Join(UnitLabel(r, w, u), Plain(" ("), Country(r, u.Owner), Plain(")"));
			if (u.Province > 0 && u.SpotLevel >= 2)
			{
				runs.AddRange(Plain(w.Text("WIKI_AT_SPACE", " at ")));
				runs.AddRange(Province(r, u.Province));
			}
			items.Add(runs);
		}

		int ai = 0, di = 0, ui = 0;
		for (int round = 0; round < 3 && items.Count < MainBoxMaxItems; round++)
		{
			int perRound = round == 0 ? 2 : MainBoxMaxItems;
			for (int k = 0; k < perRound && ai < archives.Count && items.Count < MainBoxMaxItems; k++)
			{
				AddArchive(archives[ai++]);
			}
			for (int k = 0; k < perRound && di < dossiers.Count && items.Count < MainBoxMaxItems; k++)
			{
				AddDossier(dossiers[di++]);
			}
			for (int k = 0; k < perRound && ui < units.Count && items.Count < MainBoxMaxItems; k++)
			{
				AddUnit(units[ui++]);
			}
		}

		if (items.Count > 0)
		{
			list.Items.AddRange(items);
			section.Blocks.Add(new CWikiBlock { List = list });
		}
		else
		{
			section.Text(Plain(w.Text("WIKI_DISCOVERIES_QUIET", "No new intelligence reports in the last 30 days.")));
		}
		section.Text(new List<CWikiRun> { new(w.Text("WIKI_MAIN_FULL_BRIEFING", "Full intelligence briefing…"), Address) });
		return section;
	}

	private static (int WindowDays, List<DossierUpdate> Dossiers, List<SpottedUnit> Units, List<ArchiveItem> Archives) Gather(CWikiRecord r, CWikiAccess access)
	{
		var d14 = GatherDossiers(r, access, DefaultWindowDays);
		var u14 = GatherUnits(r, access, DefaultWindowDays);
		var a14 = GatherArchives(r, access, DefaultWindowDays);
		if (d14.Count + u14.Count + a14.Count > 0)
		{
			return (DefaultWindowDays, d14, u14, a14);
		}
		return (
			FallbackWindowDays,
			GatherDossiers(r, access, FallbackWindowDays),
			GatherUnits(r, access, FallbackWindowDays),
			GatherArchives(r, access, FallbackWindowDays));
	}

	private static List<DossierUpdate> GatherDossiers(CWikiRecord r, CWikiAccess access, int windowDays)
	{
		CWikiWords w = r.Words;
		int todayDay = r.State.Date.DayNumber;
		int sinceDay = Math.Max(0, todayDay - windowDays);
		CPlaythroughTable tech = r.Full("technology");
		CPlaythroughTable law = r.Full("law");
		CPlaythroughTable minister = r.Full("minister");
		CPlaythroughTable ev = r.Full("event");
		CPlaythroughTable dec = r.Full("decision");
		CPlaythroughTable warSide = r.Full("war_side");
		CPlaythroughTable month = r.Full("country_month");

		int techCol = CWikiRecord.C(tech, "country");
		int lawCol = CWikiRecord.C(law, "country");
		int minCol = CWikiRecord.C(minister, "country");
		int evCol = CWikiRecord.C(ev, "country");
		int decCol = CWikiRecord.C(dec, "country");
		int warCol = CWikiRecord.C(warSide, "country");
		int monCol = CWikiRecord.C(month, "country");

		var results = new List<DossierUpdate>();
		foreach (CCountry country in r.State.Countries)
		{
			if (CRebelFactions.IsRebels(country.Tag))
			{
				continue;
			}
			string tag = country.Tag.Value;
			if (access.IsAllied(tag))
			{
				continue;
			}
			int nowDay = access.KnownUpToDay(tag);
			int oldDay = sinceDay > 0 ? access.KnownUpToDayAt(tag, sinceDay) : 0;
			if (nowDay <= 0 || nowDay <= oldDay)
			{
				continue;
			}
			int code = r.Record.Texts.Find(tag);
			if (code == 0)
			{
				continue;
			}
			long oldHour = oldDay > 0 ? CWikiAsOf.Hour(oldDay) : -1L;
			long nowHour = CWikiAsOf.Hour(nowDay);
			long fromHour = oldHour + 1;
			long toHour = nowHour + 1;

			int nTech = tech.Where(techCol, code, fromHour, toHour).Count;
			int nLaw = law.Where(lawCol, code, fromHour, toHour).Count;
			int nMin = minister.Where(minCol, code, fromHour, toHour).Count;
			int nEv = ev.Where(evCol, code, fromHour, toHour).Count;
			int nDec = dec.Where(decCol, code, fromHour, toHour).Count;
			int nWar = warSide.Where(warCol, code, fromHour, toHour).Count;
			int nMon = month.Where(monCol, code, fromHour, toHour).Count;
			int nonMonthly = nTech + nLaw + nMin + nEv + nDec + nWar;
			if (nonMonthly + nMon == 0)
			{
				continue;
			}

			var parts = new List<string>();
			if (nTech > 0) parts.Add(w.Counted(nTech, "WIKI_N_TECHS", "technology", "technologies"));
			if (nLaw > 0) parts.Add(w.Counted(nLaw, "WIKI_N_LAWS", "law", "laws"));
			if (nMin > 0) parts.Add(w.Counted(nMin, "WIKI_N_MINISTERS", "minister change", "minister changes"));
			if (nDec > 0) parts.Add(w.Counted(nDec, "WIKI_N_DECISIONS", "decision", "decisions"));
			if (nEv > 0) parts.Add(w.Counted(nEv, "WIKI_N_EVENTS", "event", "events"));
			if (nWar > 0) parts.Add(w.Counted(nWar, "WIKI_N_WAR_ENTRIES", "war entry", "war entries"));
			if (nMon > 0 && parts.Count < 3) parts.Add(w.Counted(nMon, "WIKI_N_MONTHLY_REPORTS", "monthly report", "monthly reports"));

			CWikiAddress? compare = oldDay > 0 && CWikiAsOf.Hour(oldDay) >= r.Began
				? CWikiComparePage.Address(oldDay, nowDay, new CWikiAddress(EWikiKind.Country, tag))
				: null;
			results.Add(new DossierUpdate(tag, oldDay, nowDay, nowHour, nonMonthly, string.Join(", ", parts), compare));
		}
		return results.OrderByDescending(d => d.NowDay).ThenByDescending(d => d.NonMonthlyCount).ThenBy(d => r.Country(d.Tag), StringComparer.InvariantCulture).ToList();
	}

	private static List<SpottedUnit> GatherUnits(CWikiRecord r, CWikiAccess access, int windowDays)
	{
		int todayDay = r.State.Date.DayNumber;
		long sinceHour = Math.Max(0L, r.Now - (long)windowDays * CGameState.HoursPerDay);
		var found = new Dictionary<int, SpottedUnit>();

		// 1. Live foreign units with recent military espionage grants.
		foreach (CCountry country in r.State.Countries)
		{
			if (access.IsAllied(country.Tag.Value))
			{
				continue;
			}
			foreach (CUnit unit in country.AllUnits())
			{
				int spot = access.UnitSpotLevel(unit);
				if (spot < 2)
				{
					continue;
				}
				int bestAge = int.MaxValue;
				foreach (CIntelGrant grant in unit.IntelGrants)
				{
					if (grant.Days > 0 && access.IsAllied(grant.Country.Value))
					{
						int age = 32 - grant.Days;
						if (age <= windowDays && age < bestAge)
						{
							bestAge = age;
						}
					}
				}
				if (bestAge <= windowDays)
				{
					int day = Math.Max(0, todayDay - Math.Max(0, bestAge));
					found[unit.Id] = new SpottedUnit(unit.Id, unit.Owner.Value, spot, unit.Kind, unit.Location, day, IsEspionage: true);
				}
			}
		}

		// 2. Foreign units first encountered in a participant battle within the window.
		CPlaythroughTable battleUnits = r.Full("battle_unit");
		int battleCol = CWikiRecord.C(battleUnits, "battle");
		int unitCol = CWikiRecord.C(battleUnits, "unit");
		int ownerCol = CWikiRecord.C(battleUnits, "owner");
		var firstParticipantHour = new Dictionary<int, (long Hour, string Owner)>();
		int lastEng = -1;
		bool lastPart = false;
		long lastStart = 0;
		for (int row = 0; row < battleUnits.Count; row++)
		{
			int eng = battleUnits[row, battleCol];
			if (eng != lastEng)
			{
				lastEng = eng;
				lastPart = r.IsEngagement(eng) && access.IsParticipantInBattle(eng);
				lastStart = lastPart ? r.Eng(eng).Start : 0;
			}
			if (!lastPart)
			{
				continue;
			}
			int unitId = battleUnits[row, unitCol];
			if (!firstParticipantHour.ContainsKey(unitId))
			{
				firstParticipantHour[unitId] = (lastStart, r.Text(battleUnits[row, ownerCol]));
			}
		}
		foreach (CCombat combat in r.State.Combats)
		{
			if (combat.IsConvoyBattle)
			{
				continue;
			}
			bool allied = combat.Attacker.Countries.Any(c => access.IsAllied(c.Value))
				|| combat.Defender.Countries.Any(c => access.IsAllied(c.Value))
				|| combat.Attacker.Units.Any(u => access.IsAllied(u.Owner.Value))
				|| combat.Defender.Units.Any(u => access.IsAllied(u.Owner.Value));
			if (!allied)
			{
				continue;
			}
			foreach (CUnit u in combat.Attacker.Units.Concat(combat.Defender.Units))
			{
				if (!firstParticipantHour.ContainsKey(u.Id))
				{
					firstParticipantHour[u.Id] = (r.Now, u.Owner.Value);
				}
			}
		}

		foreach ((int unitId, (long hour, string owner)) in firstParticipantHour)
		{
			if (hour <= sinceHour || owner.Length == 0 || access.IsAllied(owner) || found.ContainsKey(unitId))
			{
				continue;
			}
			CUnit? live = access.LiveUnit(unitId);
			int spot = live is not null ? Math.Max(access.UnitSpotLevel(live), 5) : 5;
			EUnitKind kind = live?.Kind ?? r.UnitKind(unitId);
			int province = live is not null && access.UnitSpotLevel(live) >= 2 ? live.Location : 0;
			int day = (int)(hour / CGameState.HoursPerDay);
			found[unitId] = new SpottedUnit(unitId, owner, spot, kind, province, day, IsEspionage: false);
		}

		return found.Values
			.OrderByDescending(u => u.Day)
			.ThenByDescending(u => u.SpotLevel)
			.ThenBy(u => u.UnitId)
			.ToList();
	}

	private static List<ArchiveItem> GatherArchives(CWikiRecord r, CWikiAccess access, int windowDays)
	{
		CWikiWords w = r.Words;
		long sinceHour = Math.Max(0L, r.Now - (long)windowDays * CGameState.HoursPerDay);
		var items = new List<ArchiveItem>();

		CPlaythroughTable warEnded = r.Full("war_ended");
		int warCol = CWikiRecord.C(warEnded, "war");
		for (int row = warEnded.FirstAtOrAfter(sinceHour + 1); row < warEnded.Count; row++)
		{
			if (!CWikiRecord.EndSeen(warEnded, row))
			{
				continue;
			}
			int warId = warEnded[row, warCol];
			if (warId >= 1 && warId <= r.State.Wars.Count)
			{
				items.Add(new ArchiveItem(warEnded.Hours[row], IsWar: true, warId, "",
					w.Text("WIKI_DISCOVERIES_WAR_ENDED", "War ended; full records declassified")));
			}
		}

		var countryArchives = new Dictionary<string, ArchiveItem>(StringComparer.OrdinalIgnoreCase);
		CPlaythroughTable annexed = r.Full("annexed");
		int annCountryCol = CWikiRecord.C(annexed, "country");
		for (int row = annexed.FirstAtOrAfter(sinceHour + 1); row < annexed.Count; row++)
		{
			string tag = r.Text(annexed[row, annCountryCol]);
			if (tag.Length > 0 && !access.IsAllied(tag) && access.IsDeclassifiedCountry(tag))
			{
				countryArchives[tag] = new ArchiveItem(annexed.Hours[row], IsWar: false, 0, tag,
					w.Text("WIKI_DISCOVERIES_ANNEXED", "Annexed; archives captured"));
			}
		}
		CPlaythroughTable surrender = r.Full("surrender");
		int surCountryCol = CWikiRecord.C(surrender, "country");
		for (int row = surrender.FirstAtOrAfter(sinceHour + 1); row < surrender.Count; row++)
		{
			string tag = r.Text(surrender[row, surCountryCol]);
			if (tag.Length > 0 && !access.IsAllied(tag) && access.IsDeclassifiedCountry(tag)
				&& (!countryArchives.TryGetValue(tag, out ArchiveItem? prev) || surrender.Hours[row] > prev.Hour))
			{
				countryArchives[tag] = new ArchiveItem(surrender.Hours[row], IsWar: false, 0, tag,
					w.Text("WIKI_DISCOVERIES_SURRENDERED", "Surrendered; archives captured"));
			}
		}
		items.AddRange(countryArchives.Values);
		return items.OrderByDescending(i => i.Hour).ThenBy(i => i.IsWar ? 0 : 1).ToList();
	}

	private static List<CWikiRun> UnitLabel(CWikiRecord r, CWikiWords w, SpottedUnit u)
	{
		if (u.SpotLevel >= 5)
		{
			return Unit(r, u.UnitId);
		}
		if (u.SpotLevel >= 3)
		{
			string kindText = u.Kind switch
			{
				EUnitKind.Division => w.Text("WIKI_UNIDENTIFIED_DIVISION", "Unidentified division"),
				EUnitKind.Navy => w.Text("WIKI_UNIDENTIFIED_FLEET", "Unidentified fleet"),
				EUnitKind.Air => w.Text("WIKI_UNIDENTIFIED_AIR", "Unidentified air wing"),
				_ => w.Text("WIKI_UNIDENTIFIED_HQ", "Unidentified headquarters"),
			};
			return Plain(kindText);
		}
		return Plain(w.Text("WIKI_UNIDENTIFIED_CONTACT", "Unidentified contact"));
	}
}
