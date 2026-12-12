using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's page (<c>docs/mechanics/wiki.md</c>, section 4): who governs it and what it has; its government and its
/// wars; its history, a year a fold holding a timeline - wars, annexations, alliances and its standing first in a day,
/// then events by their titles, each opening to its text as its window told it, decisions, laws and ministers; its
/// research, a year a fold holding a line for each folder of technologies; and in its statistics, its industry, its
/// men under arms, its manpower, stockpiles and resources month by month, and its losses.
/// </summary>
public static class CWikiCountryPage
{
	/// <summary>The post of the head of government, as the files name it.</summary>
	public const string HeadOfGovernmentPost = "head_of_government";

	/// <summary>A history of this many entries or fewer shows every year open; a longer one only its latest.</summary>
	public const int AllOpenUpTo = 80;

	public static CWikiPage? Build(CWikiRecord r, string tag, CWikiAccess access, Func<long, CWikiRecord>? pastRecord = null)
	{
		if (r.State.Country(new CCountryTag(tag)) is not { } country)
		{
			return null;
		}
		CWikiWords w = r.Words;
		bool restricted = !access.HasFullCountryAccess(tag);
		int horizonDay = 0;
		long horizonHour = -1;
		CWikiRecord? confirmed = null;
		if (restricted)
		{
			horizonDay = r.Past
				? access!.ClampDay(tag, (int)(r.Now / OpenHOI3.Sim.CGameState.HoursPerDay))
				: access!.KnownUpToDay(tag);
			horizonHour = r.Past
				? (horizonDay > 0 ? CWikiAsOf.Hour(horizonDay) : -1L)
				: access!.KnownUpToHour(tag);
			if (horizonDay > 0 && horizonHour >= r.Began)
			{
				confirmed = horizonHour >= r.Now
					? r
					: (pastRecord?.Invoke(horizonHour) ?? new CWikiRecord(r.State, r.Words, horizonHour) { Map = r.Map });
			}
		}
		CWikiRecord body = restricted ? (confirmed ?? r) : r;
		bool hasConfirmed = !restricted || confirmed is not null;
		// What the confirmed body tells is cut to the horizon already: its parts read it whole.
		CWikiAccess bodyAccess = CWikiAccess.Open(r.State, body);

		int code = r.Record.Texts.Find(tag);
		CPlaythroughTable annexed = r.T("annexed"), months = r.T("country_month"), unitMonths = r.T("unit_month");

		var monthly = code == 0 ? new List<int>() : months.Where(CWikiRecord.C(months, "country"), code);
		// An annexed country's months stop at its annexation, an older save's rows past it aside.
		int annexedRow = code == 0 ? -1 : CWikiLifetime.EndRow(r, tag) is >= 0 and var ended ? ended : annexed.Where(CWikiRecord.C(annexed, "country"), code).LastOrDefault(-1);
		// A country is while it owns a province, as the game's own "exists" asks; one that no longer does is told in the
		// past, with its end - its annexation's day and by whom, where the record has it.
		// As of a past day, while it was not annexed and its month was counted - or, in a month not yet counted, such as the
		// record's first, while it owned land on the day.
		bool exists = r.Past ? annexedRow < 0 && (monthly.Count > 0 || CWikiAsOf.OwnedLand(r, tag)) : CCountryLists.OwnedCount(r.State, new CCountryTag(tag)) > 0;
		if (annexedRow >= 0 && !exists)
		{
			monthly = monthly.Where(row => months.Hours[row] <= annexed.Hours[annexedRow]).ToList();
		}
		List<(long Hour, long Men, int Units)> army = code == 0 ? new List<(long Hour, long Men, int Units)>() : unitMonths.Where(CWikiRecord.C(unitMonths, "owner"), code)
			.Where(row => r.IsDivision(unitMonths[row, CWikiRecord.C(unitMonths, "unit")]))
			.GroupBy(row => (long)unitMonths.Hours[row]).OrderBy(g => g.Key)
			.Select(g => (g.Key, g.Sum(row => (long)unitMonths[row, CWikiRecord.C(unitMonths, "strength")]) / 10, g.Count())).ToList();

		// For restricted foreign countries with confirmed history, slice monthly & army series to the confirmed record.
		CPlaythroughTable bodyMonths = body.T("country_month"), bodyUnitMonths = body.T("unit_month");
		List<int> bodyMonthly = !restricted ? monthly
			: !hasConfirmed || code == 0 ? new List<int>()
			: bodyMonths.Where(CWikiRecord.C(bodyMonths, "country"), code);
		if (restricted && hasConfirmed && annexedRow >= 0 && !exists)
		{
			bodyMonthly = bodyMonthly.Where(row => bodyMonths.Hours[row] <= annexed.Hours[annexedRow]).ToList();
		}
		List<(long Hour, long Men, int Units)> bodyArmy = !restricted ? army
			: !hasConfirmed || code == 0 ? new List<(long Hour, long Men, int Units)>()
			: bodyUnitMonths.Where(CWikiRecord.C(bodyUnitMonths, "owner"), code)
				.Where(row => body.IsDivision(bodyUnitMonths[row, CWikiRecord.C(bodyUnitMonths, "unit")]))
				.GroupBy(row => (long)bodyUnitMonths.Hours[row]).OrderBy(g => g.Key)
				.Select(g => (g.Key, g.Sum(row => (long)bodyUnitMonths[row, CWikiRecord.C(bodyUnitMonths, "strength")]) / 10, g.Count())).ToList();

		string name = r.Country(tag);
		// Its name as a sentence begins with it: "The United Kingdom", "Germany".
		string subject = r.TakesThe(tag) ? CWikiWords.Capital(w.Text("WIKI_THE", "the")) + " " + name : name;
		// Its capital as of the page's day (CWikiCapitals): the game's now, else the record's - null where it does not know.
		int? capital = CWikiCapitals.Of(r, country);
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, tag), name)
		{
			Kind = w.Text("WIKI_KIND_COUNTRY", "Country"),			Flag = tag,
			InfoboxTitle = name,
			InfoboxFlag = tag,
			MapProvince = capital is > 0 ? capital.Value : country.Capital,
		};
		if (restricted)
		{
			page.Hatnotes.Insert(0, Plain(hasConfirmed
				? w.Text("WIKI_INTEL_COUNTRY_HORIZON", "Confirmed records for $COUNTRY$ are available up to $DATE$. The infobox's industry today is what the espionage screen shows.",
					("COUNTRY", name), ("DATE", w.Date(CWikiAsOf.Hour(horizonDay))))
				: w.Text("WIKI_INTEL_COUNTRY_NONE", "No confirmed internal records for $COUNTRY$ have been uncovered yet. The infobox's industry today is what the espionage screen shows.",
					("COUNTRY", name))));
		}
		// One that holds no land is not always gone: the rebels never hold any of their own, and a country in exile, or with
		// units still in the field, is still in the game.
		bool rebels = OpenHOI3.Sim.Revolts.CRebelFactions.IsRebels(country.Tag);
		string? inField = exists || r.Past || restricted ? null : InField(w, country);
		bool landless = !exists && !rebels && annexedRow < 0 && !r.Past && (country.InExile || inField is not null);
		// And one that has held none in the whole playthrough - Iceland or India waiting to be released, a country a mod's
		// event may form - never was one of it: no month of its, no province ever its, no annexation.
		bool never = !exists && !rebels && !landless && annexedRow < 0 && monthly.Count == 0 && !HeldLand(r, code);
		// A country with no capital - the rebels - has no row for one, and its sentences name none; nor one never formed. As of
		// a day the record does not know its capital for - one before it kept capitals - the row says so and the lead names none.
		bool hasCapital = capital > 0;
		if (hasCapital && !never)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CAPITAL", "Capital"), Value = Province(r, capital!.Value) });
		}
		else if (capital is null && !never && !rebels)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CAPITAL", "Capital"),
				Value = new List<CWikiRun> { new(w.Text("WIKI_NOT_RECORDED", "Not recorded"), Muted: true) } });
		}
		// How it came into being in play, and came back after losing all its land; then, where it is gone, its fate.
		if (!never && !rebels)
		{
			page.Infobox.AddRange(CWikiCountryLand.Infobox(r, tag, exists));
		}
		if (never)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_STATUS", "Status"), Value = Plain(w.Text("WIKI_NOT_FORMED", "Not formed in this playthrough")) });
		}
		else if (!exists && !rebels)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FATE", "Fate"), Value = annexedRow >= 0
				? Join(Plain(w.Text("WIKI_ANNEXED_BY_ON", "Annexed by ")), Country(r, r.Text(annexed[annexedRow, CWikiRecord.C(annexed, "by")])),
					Plain(", " + w.Date(annexed.Hours[annexedRow])))
				: landless ? Plain(country.InExile ? w.Text("WIKI_IN_EXILE", "Government in exile") : w.Text("WIKI_HOLDS_NO_LAND", "Holds no land"))
				: CWikiCountryLand.Fate(r, tag) ?? Plain(w.Text("WIKI_NO_LONGER", "No longer exists")) });
		}
		var cabinetNow = CWikiAsOf.Government(r, country);
		string alliance = CWikiAsOf.Faction(r, country);
		if (exists && !r.Past && country.GovernmentType.Length > 0 && w.Has(country.GovernmentType))
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_GOVERNMENT", "Government"), Value = Plain(w.Game(country.GovernmentType)) });
		}
		var headOfState = exists && cabinetNow.TryGetValue(Screens.CLobbyText.HeadOfStatePost, out var heading) ? heading : null;
		var headOfGovernment = exists && cabinetNow.TryGetValue(HeadOfGovernmentPost, out var governing) ? governing : null;
		if (headOfState is not null)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_HEAD", "Head of state"), Value = Minister(r, tag, headOfState.Id) });
		}
		if (headOfGovernment is not null)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_HEAD_OF_GOVERNMENT", "Head of government"), Value = Minister(r, tag, headOfGovernment.Id) });
		}
		if (exists && alliance.Length > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ALLIANCE", "Alliance"), Value = Plain(w.Game(alliance)) });
		}
		// As of a past day, its industry is its last month's, dated; none before its first month is counted.
		if (exists && r.Past)
		{
			if (bodyMonthly.Count > 0)
			{
				page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_INDUSTRY", "Industry"), Value = Plain(w.Text("WIKI_N_IC_ON", "$N$ IC ($DATE$)",
					("N", bodyMonths[bodyMonthly[^1], CWikiRecord.C(bodyMonths, "ic")].ToString()), ("DATE", w.Date(bodyMonths.Hours[bodyMonthly[^1]])))) });
			}
		}
		else if (exists && restricted)
		{
			// A foreign country's industry today as the espionage screen shows it, exact with a spy there (CWikiAccess.SpiedIc);
			// without, its last confirmed month's, dated; with neither, not known.
			page.Infobox.Add(new CWikiInfoRow
			{
				Label = w.Text("WIKI_INFO_INDUSTRY", "Industry"),
				Value = access!.SpiedIc(tag) is { } ic
					? Plain(w.Text("WIKI_N_IC_TODAY", "$N$ IC (today)", ("N", ic.ToString())))
					: bodyMonthly.Count > 0
					? Plain(w.Text("WIKI_N_IC_ON", "$N$ IC ($DATE$)",
						("N", bodyMonths[bodyMonthly[^1], CWikiRecord.C(bodyMonths, "ic")].ToString()), ("DATE", w.Date(bodyMonths.Hours[bodyMonthly[^1]]))))
					: new List<CWikiRun> { new("?", Muted: true) },
			});
		}
		else if (exists)
		{
			// The game's figure at this hour, said to be today's: the statistics' is the one counted at the month's turn, which may differ.
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_INDUSTRY", "Industry"), Value = Plain(w.Text("WIKI_N_IC_TODAY", "$N$ IC (today)", ("N", country.TotalIc.ToString()))) });
		}
		// The army now is the last month's count, where that month is the record's last: none in it is no army, and a
		// record that has counted no month yet says nothing of it.
		long lastMonth = unitMonths.Count > 0 ? unitMonths.Hours[unitMonths.Count - 1] : -1;
		long armyNow = army.Count > 0 && army[^1].Hour == lastMonth ? army[^1].Men : 0;
		long bodyLastMonth = bodyUnitMonths.Count > 0 ? bodyUnitMonths.Hours[bodyUnitMonths.Count - 1] : -1;
		long bodyArmyNow = bodyArmy.Count > 0 && bodyArmy[^1].Hour == bodyLastMonth ? bodyArmy[^1].Men : 0;
		if (exists && restricted && !r.Past)
		{
			// The espionage screen has no estimate of an army: a foreign one's is its last confirmed month's, dated - none in it
			// no row, as an army of none has none - or, with no month confirmed, not known.
			if (bodyArmyNow > 0 || !hasConfirmed)
			{
				page.Infobox.Add(new CWikiInfoRow
				{
					Label = w.Text("WIKI_INFO_ARMY", "Army"),
					Value = bodyArmyNow > 0
						? Plain(w.Text("WIKI_N_MEN_ON", "$N$ men ($DATE$)", ("N", CWikiWords.Figure(bodyArmyNow)), ("DATE", w.Date(bodyLastMonth))))
						: new List<CWikiRun> { new("?", Muted: true) },
				});
			}
		}
		else if (exists && (r.Past ? bodyArmyNow : armyNow) > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ARMY", "Army"), Value = Plain(r.Past
				? w.Text("WIKI_N_MEN_ON", "$N$ men ($DATE$)", ("N", CWikiWords.Figure(bodyArmyNow)), ("DATE", w.Date(bodyLastMonth)))
				: w.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(armyNow)))) });
		}
		if (!r.Past && CWikiOobPage.InfoboxRow(r, country, access) is { } oob)
		{
			page.Infobox.Add(oob);
		}
		if (!r.Past && hasConfirmed && CWikiLeadersPage.InfoboxRow(body, country) is { } commanders)
		{
			page.Infobox.Add(commanders);
		}
		if (hasConfirmed)
		{
			CWikiMemorialPage.AddInfoboxRow(body, page, tag, bodyAccess);
		}
		if (Paper.CWikiPaperPage.InfoboxRow(r, country, access) is { } paper)
		{
			page.Infobox.Add(paper);
		}
		if (CWikiAsOf.Overlord(r, country) is { } overlord && exists)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_OVERLORD", "Overlord"), Value = Country(r, overlord.Value) });
		}
		if (!exists && annexedRow >= 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SUCCEEDED_BY", "Succeeded by"), Value = Country(r, r.Text(annexed[annexedRow, CWikiRecord.C(annexed, "by")])) });
		}

		// The lead: its name in bold, "The" before it where English puts one.
		List<CWikiRun> named = r.TakesThe(tag) ? Join(Plain(CWikiWords.Capital(w.Text("WIKI_THE", "the")) + " "), Bold(name)) : Bold(name);
		var wars = r.CountryWars(tag);
		CPlaythroughTable warEnds = r.T("war_ended");
		int WarEnd(int war) => warEnds.Where(CWikiRecord.C(warEnds, "war"), war).FirstOrDefault(-1);
		if (!exists && rebels)
		{
			page.Lead.AddRange(w.Runs("WIKI_COUNTRY_REBELS", "$NAME$ are the rebels of this playthrough's risings; they hold no land of their own.", ("NAME", named)));
			if (inField is not null)
			{
				page.Lead.AddRange(Plain(" " + w.Text("WIKI_COUNTRY_REBELS_FIELD", "They have $N$ in the field.", ("N", inField))));
			}
		}
		else if (never)
		{
			page.Lead.AddRange(w.Runs("WIKI_COUNTRY_NEVER", "$NAME$ has not existed in this playthrough: it has held no land, though the game knows it and it may yet be formed or released.", ("NAME", named)));
		}
		else if (landless)
		{
			page.Lead.AddRange(country.InExile
				? w.Runs("WIKI_COUNTRY_IN_EXILE", "$NAME$ is a country of this playthrough, its government in exile; it holds no land now.", ("NAME", named))
				: w.Runs("WIKI_COUNTRY_LANDLESS", "$NAME$ is a country of this playthrough; it holds no land now.", ("NAME", named)));
			foreach (List<CWikiRun> sentence in CWikiCountryLand.Lead(r, tag, -1))
			{
				page.Lead.AddRange(Join(Plain(" "), sentence));
			}
			if (inField is not null)
			{
				page.Lead.AddRange(Plain(" " + w.Text("WIKI_COUNTRY_STILL_FIELD", "It still has $N$ in the field.", ("N", inField))));
			}
		}
		else if (!exists)
		{
			// The event or decision its land went by as it was annexed, where the record tells which: " through the event X".
			List<CWikiRun> through = annexedRow >= 0
				? CWikiCountryLand.AnnexedThrough(r, tag, annexed.Hours[annexedRow], r.Text(annexed[annexedRow, CWikiRecord.C(annexed, "by")])) : new List<CWikiRun>();
			page.Lead.AddRange(annexedRow >= 0
				? (hasCapital
					? w.Runs("WIKI_COUNTRY_WAS_ANNEXED", "$NAME$ was a country of this playthrough, governed from $CAPITAL$, until $DATE$, when it was annexed by $BY$$THROUGH$.",
						("NAME", named), ("CAPITAL", Province(r, capital!.Value)), ("DATE", Plain(w.Date(annexed.Hours[annexedRow]))),
						("BY", Prose(r, r.Text(annexed[annexedRow, CWikiRecord.C(annexed, "by")]))), ("THROUGH", through))
					: w.Runs("WIKI_COUNTRY_WAS_ANNEXED_NO_CAPITAL", "$NAME$ was a country of this playthrough until $DATE$, when it was annexed by $BY$$THROUGH$.",
						("NAME", named), ("DATE", Plain(w.Date(annexed.Hours[annexedRow]))),
						("BY", Prose(r, r.Text(annexed[annexedRow, CWikiRecord.C(annexed, "by")]))), ("THROUGH", through)))
				: hasCapital
					? w.Runs("WIKI_COUNTRY_WAS", "$NAME$ was a country of this playthrough, governed from $CAPITAL$; it holds no land now.",
						("NAME", named), ("CAPITAL", Province(r, capital!.Value)))
					: w.Runs("WIKI_COUNTRY_WAS_NO_CAPITAL", "$NAME$ was a country of this playthrough; it holds no land now.", ("NAME", named)));
			foreach (List<CWikiRun> sentence in CWikiCountryLand.Lead(r, tag, annexedRow >= 0 ? annexed.Hours[annexedRow] : -1))
			{
				page.Lead.AddRange(Join(Plain(" "), sentence));
			}
		}
		else
		{
			// "... with A as head of state and B as head of government", or "of state and government" where one holds both.
			var head = new List<CWikiRun>();
			if (headOfState is not null)
			{
				head = headOfGovernment is null ? w.Runs("WIKI_WITH_HEAD", " with $HOS$ as head of state", ("HOS", Minister(r, tag, headOfState.Id)))
					: headOfGovernment.Id == headOfState.Id ? w.Runs("WIKI_WITH_HEAD_BOTH", " with $HOS$ as head of state and government", ("HOS", Minister(r, tag, headOfState.Id)))
					: w.Runs("WIKI_WITH_HEADS", " with $HOS$ as head of state and $HOG$ as head of government",
						("HOS", Minister(r, tag, headOfState.Id)), ("HOG", Minister(r, tag, headOfGovernment.Id)));
			}
			else if (headOfGovernment is not null)
			{
				head = w.Runs("WIKI_WITH_HEAD_OF_GOVERNMENT", " with $HOG$ as head of government", ("HOG", Minister(r, tag, headOfGovernment.Id)));
			}
			List<CWikiRun> faction = Plain(alliance.Length > 0 ? w.Text("WIKI_A_MEMBER_OF", ", a member of the $F$,", ("F", w.Game(alliance))) : "");
			page.Lead.AddRange(hasCapital
				? w.Runs("WIKI_COUNTRY_LEAD", "$NAME$$FACTION$ is governed from $CAPITAL$$HEAD$. ",
					("NAME", named), ("FACTION", faction), ("CAPITAL", Province(r, capital!.Value)), ("HEAD", head))
				: w.Runs("WIKI_COUNTRY_LEAD_NO_CAPITAL", "$NAME$$FACTION$ is a country of this playthrough$HEAD$. ",
					("NAME", named), ("FACTION", faction), ("HEAD", head)));
			// How it came into being in play, and any time it lost all its land and came back.
			foreach (List<CWikiRun> sentence in CWikiCountryLand.Lead(r, tag, -1))
			{
				page.Lead.AddRange(Join(sentence, Plain(" ")));
			}
			// The wars it is fighting now: its enemies in them, the first few by name.
			var enemies = new List<string>();
			foreach ((int war, int lastSide, long _, long left) in wars)
			{
				if (left >= 0 || WarEnd(war) >= 0)
				{
					continue;
				}
				var game = r.State.Wars[war - 1];
				// Its side at the page's hour (CWikiRecord.SideIn): one that changed sides is at war with its enemies of then.
				int side = r.SideIn(war, tag, r.Now) is > 0 and int now ? now : lastSide;
				// As of a past day, its enemies are the record's countries on the other side then in the war.
				var others = r.Past ? r.WarSidesAt(war, r.Now).Where(m => m.Value != side).Select(m => new CCountryTag(m.Key)).ToList()
					: side == 1 ? game.Defenders : game.Attackers;
				foreach (var enemy in others)
				{
					if (!enemies.Contains(enemy.Value) && (r.Past || CCountryLists.OwnedCount(r.State, enemy) > 0))
					{
						enemies.Add(enemy.Value);
					}
				}
			}
			if (enemies.Count > 0)
			{
				const int Named = 3;
				var them = enemies.Take(enemies.Count > Named + 1 ? Named : enemies.Count).Select(t => Prose(r, t)).ToList();
				if (enemies.Count > Named + 1)
				{
					them.Add(Plain(w.Counted(enemies.Count - Named, "WIKI_N_OTHER_COUNTRIES", "other country", "other countries")));
				}
				page.Lead.AddRange(w.Runs("WIKI_COUNTRY_AT_WAR", "It is at war with $WHO$. ", ("WHO", List(w, them))));
			}
		}
		if (exists && hasConfirmed && bodyMonthly.Count > 1 && bodyArmy.Count > 0)
		{
			bool pastSpark = body.Past;
			// From the first month counted to today, its industry and its army: grew or fell, each as it went. Its
			// industry ends at today's, the infobox's; its army at the last month counted.
			long ic0 = bodyMonths[bodyMonthly[0], CWikiRecord.C(bodyMonths, "ic")], ic1 = pastSpark ? bodyMonths[bodyMonthly[^1], CWikiRecord.C(bodyMonths, "ic")] : country.TotalIc;
			long men0 = bodyArmy[0].Men;
			long men1 = pastSpark ? bodyArmy[^1].Men : bodyArmyNow;
			string Moved(long from, long to) => to >= from ? w.Text("WIKI_GREW", "grew") : w.Text("WIKI_FELL", "fell");
			// Beside each figure it ends at, its course as a sparkline: each month's figure of the statistics' charts, then today's.
			// As of a past day both end at its last month counted, which the sentence then names: nothing of the day itself is read.
			var icSpark = pastSpark ? new CWikiSpark(bodyMonthly.Select(row => (long)bodyMonths[row, CWikiRecord.C(bodyMonths, "ic")]), w.Text("WIKI_SPARK_IC_PAST", "Industrial capacity on the first of each month"))
				: new CWikiSpark(bodyMonthly.Select(row => (long)bodyMonths[row, CWikiRecord.C(bodyMonths, "ic")]).Append(ic1),
				w.Text("WIKI_SPARK_IC", "Industrial capacity on the first of each month, and today"));
			var menSpark = pastSpark ? new CWikiSpark(bodyArmy.Select(a => a.Men), w.Text("WIKI_SPARK_ARMY_PAST", "Men under arms on the first of each month"))
				: new CWikiSpark(bodyArmy.Select(a => a.Men).Append(men1), w.Text("WIKI_SPARK_ARMY", "Men under arms on the first of each month, and today"));
			// A figure that ends where it began did not grow: "its industry ended where it began, at 201 IC".
			List<CWikiRun> Course(long from, long to, string fromText, string toText, string unit) => from == to
				? Plain(w.Text("WIKI_COUNTRY_SAME", "ended where it began, at $N$ $UNIT$", ("N", fromText), ("UNIT", unit)))
				: Plain(w.Text("WIKI_COUNTRY_MOVED", "$MOVED$ from $N$ to $N2$ $UNIT$", ("MOVED", Moved(from, to)), ("N", fromText), ("N2", toText), ("UNIT", unit)));
			page.Lead.AddRange(w.Runs("WIKI_COUNTRY_GREW", "Between $FROM$ and $TO$ its industry $IC_COURSE$$IC_SPARK$ and its army $MEN_COURSE$$MEN_SPARK$.",
				// To today's figures as they stand, said so: not the month's count of the same day, the statistics'.
				("FROM", Plain(w.Date(bodyMonths.Hours[bodyMonthly[0]]))), ("TO", Plain(pastSpark ? w.Date(bodyMonths.Hours[bodyMonthly[^1]]) : w.Text("WIKI_TODAY_LOWER", "today"))),
				("IC_COURSE", Course(ic0, ic1, ic0.ToString(), ic1.ToString(), "IC")), ("IC_SPARK", new List<CWikiRun> { CWikiRun.Sparkline(icSpark) }),
				("MEN_COURSE", Course(men0, men1, CWikiWords.Figure(men0), CWikiWords.Figure(men1), w.Text("WIKI_MEN", "men"))),
				("MEN_SPARK", new List<CWikiRun> { CWikiRun.Sparkline(menSpark) })));
		}

		if (restricted && !hasConfirmed)
		{
			Maps.CWikiCountryMap.AddTo(r, page, tag);
			var intel = new CWikiSection(w.Text("WIKI_SECTION_INTELLIGENCE", "Intelligence"));
			intel.Text(Plain(w.Text("WIKI_INTEL_COUNTRY_NO_RECORDS", "No confirmed internal records for $COUNTRY$ have been uncovered yet.", ("COUNTRY", name))));
			page.Sections.Add(intel);
			return page;
		}

		// Its government now, each post its holder, a link. As of a past day, a post whose holder then is not recorded says so.
		var bodyCabinet = restricted ? CWikiAsOf.Government(body, country) : cabinetNow;
		var unrecorded = CWikiAsOf.Unrecorded(body, country);
		if (exists && (bodyCabinet.Count > 0 || unrecorded.Count > 0))
		{
			// Drawn as a gallery of the offices: a box a post, the oldest term first.
			CWikiGallery offices = CWikiGalleries.Government();
			var held = new List<long>();
			var cabinet = new CWikiTable { Gallery = offices };
			cabinet.Columns.AddRange(new[] { (w.Text("WIKI_COL_POST", "Post"), false), (w.Text("WIKI_COL_HOLDER", "Holder"), false),
				(w.Text("WIKI_COL_PERSONALITY", "Personality"), false), (w.Text("WIKI_COL_SINCE", "Since"), false) });
			foreach (string post in body.Past ? country.Government.Keys : bodyCabinet.Keys)
			{
				if (!bodyCabinet.TryGetValue(post, out var holder))
				{
					if (unrecorded.Contains(post))
					{
						cabinet.Rows.Add((new List<List<CWikiRun>> { Plain(w.Game(post)), new() { new CWikiRun(w.Text("WIKI_NOT_RECORDED", "Not recorded"), Muted: true) },
							Plain("–"), Plain(w.Text("WIKI_START_CAP", "Start")) }, false));
						offices.Boxes.Add(CWikiGalleries.NotRecorded(body));
						held.Add(-1);
					}
					continue;
				}
				long since = CWikiMinisterPage.Offices(body, country, holder).Where(o => o.Post == post && o.To < 0).Select(o => o.From).DefaultIfEmpty(-1).Last();
				cabinet.Rows.Add((new List<List<CWikiRun>> { Plain(w.Game(post)), Minister(body, tag, holder.Id),
					Plain(Screens.CPoliticsScreenText.Personality(w.Game, holder, post)),
					Plain(since < 0 ? w.Text("WIKI_START_CAP", "Start") : w.ShortDate(since)) }, false));
				offices.Boxes.Add(CWikiGalleries.Minister(body, holder, since));
				held.Add(CWikiGalleries.Key(body, since));
			}
			offices.OrderBy(held);
			var government = new CWikiSection(w.Text("WIKI_SECTION_GOVERNMENT", "Government"));
			government.Blocks.Add(new CWikiBlock
			{
				Table = cabinet,
				Note = unrecorded.Count > 0 ? w.Text("WIKI_NOTE_GOVERNMENT_UNRECORDED", "Not recorded: the record holds no appointment to the post by this day, and the first after it does not say whom it replaced - the record having been begun before it kept that.") : null,
			});
			page.Sections.Add(government);
		}
		CWikiCabinetPage.AddToCountry(body, page, country, bodyAccess);
		CWikiLaws.Add(body, page, country);
		CWikiForeignRelations.Add(body, page, tag);

		// Its wars, each a link: its side, when it joined and left, and what it lost.
		var bodyWars = restricted ? body.CountryWars(tag) : wars;
		CPlaythroughTable bodyWarEnds = body.T("war_ended");
		int BodyWarEnd(int war) => bodyWarEnds.Where(CWikiRecord.C(bodyWarEnds, "war"), war).FirstOrDefault(-1);
		CPlaythroughTable bodyAnnexed = body.T("annexed");
		int bodyAnnexedRow = !restricted ? annexedRow
			: code == 0 ? -1 : CWikiLifetime.EndRow(body, tag) is >= 0 and var bodyEnded ? bodyEnded : bodyAnnexed.Where(CWikiRecord.C(bodyAnnexed, "country"), code).LastOrDefault(-1);
		CWikiSection? casualties = null;
		if (bodyWars.Count > 0)
		{
			var table = new CWikiTable { Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_WAR", "War"), false), (w.Text("WIKI_COL_SIDE", "Side"), false), (w.Text("WIKI_COL_IN_WAR", "At war"), false),
				(w.Text("WIKI_COL_OUTCOME", "Outcome"), false) });
			var losses = new CWikiTable { Cap = 25 };
			losses.Columns.AddRange(new[] { (w.Text("WIKI_COL_WAR", "War"), false), (w.Text("WIKI_COL_MEN", "Men"), true), (w.Text("WIKI_COL_SHIPS_SUNK", "Ships sunk"), true),
				(w.Text("WIKI_COL_CONVOY", "Convoy ships"), true), (w.Text("WIKI_COL_AIR", "Air strength"), true) });
			var all = new List<CWikiLosses>();
			bool fighting = false;
			static List<List<CWikiRun>> Figures(List<CWikiRun> first, CWikiLosses lost) => new()
			{
				first, Plain(CWikiWords.Figure(lost.Men)), Plain(CWikiWords.Figure(lost.Ships)), Plain(CWikiWords.Figure(lost.Convoy)), Plain(CWikiWords.Figure(lost.Air / 1000)),
			};
			static bool Nothing(CWikiLosses lost) => lost.LandStrength == 0 && lost.Air == 0 && lost.Ships == 0 && lost.Convoy == 0;
			foreach ((int war, int lastSide, long firstJoined, long lastLeft) in bodyWars)
			{
				// A row a side it was on: one that changed sides in the war (CWikiRecord.SideSpans) a row for each, in turn.
				var turns = new List<(int Side, long Joined, long Left, bool Changed)>();
				if (body.SideSpans(war).TryGetValue(tag, out var spans) && spans.Select(s => s.Side).Distinct().Count() > 1)
				{
					foreach ((long spanFrom, long spanTo, int spanSide) in spans)
					{
						if (turns.Count > 0 && turns[^1].Side == spanSide)
						{
							turns[^1] = (spanSide, turns[^1].Joined, spanTo, false);
							continue;
						}
						if (turns.Count > 0)
						{
							turns[^1] = (turns[^1].Side, turns[^1].Joined, turns[^1].Left, true);
						}
						turns.Add((spanSide, spanFrom, spanTo, false));
					}
				}
				else
				{
					turns.Add((lastSide, firstJoined, lastLeft, false));
				}
				foreach ((int side, long joined, long left, bool changed) in turns)
				{
					// Its side: as one of the two the war began between, Attacker or Defender; else with the side's leader at the hour
					// it joined, or its faction then (CWikiWarSide) - not the game's first of the side today.
					var game = body.State.Wars[war - 1];
					(string opener1, string opener2) = CWikiWarPage.Openers(body, war, game.Attackers.FirstOrDefault().Value ?? "", game.Defenders.FirstOrDefault().Value ?? "");
					var with = tag == (side == 1 ? opener1 : opener2) ? (Leader: tag, Faction: "") : CWikiWarSide.At(body, war, side, joined < 0 ? body.Began : joined, new[] { tag });
					string leader = with.Leader;
					// A war it was in as the record began is dated from the record's first day.
					long from = joined < 0 ? body.Began : joined;
					int warEnd = BodyWarEnd(war);
					bool annexedIn = !changed && !exists && bodyAnnexedRow >= 0 && (warEnd < 0 || bodyAnnexed.Hours[bodyAnnexedRow] <= bodyWarEnds.Hours[warEnd]) && (joined < 0 || bodyAnnexed.Hours[bodyAnnexedRow] >= joined);
					bool leftIt = left >= 0 && (warEnd < 0 || left < bodyWarEnds.Hours[warEnd]);
					string outcome = changed ? w.Text("WIKI_OUTCOME_CHANGED_SIDES", "Changed sides")
						: annexedIn ? w.Text("WIKI_OUTCOME_ANNEXED", "Annexed")
						: leftIt ? w.Text("WIKI_OUTCOME_LEFT", "Left the war")
						: warEnd >= 0 ? w.Text("WIKI_OUTCOME_ENDED", "War ended") : w.Text("WIKI_ONGOING_CAP", "Ongoing");
					long to = annexedIn ? bodyAnnexed.Hours[bodyAnnexedRow] : leftIt ? left : warEnd >= 0 ? bodyWarEnds.Hours[warEnd] : left;
					fighting |= to < 0;
					// At war until the war's end, where the record found it over (CWikiRecord.WarEndUnseen): no day to give.
					string span = annexedIn || leftIt || warEnd < 0 || CWikiRecord.EndSeen(bodyWarEnds, warEnd)
						? (to < 0 ? w.OpenSpan(from, cell: true) : w.ShortSpan(from, to))
						: joined < 0 && to <= body.Began ? w.Text("WIKI_BEFORE_RECORD_CAP", "Before the record began")
						: w.Text("WIKI_SPAN_END_UNRECORDED_SHORT", "$FROM$ – not recorded", ("FROM", w.ShortDate(from)));
					table.Rows.Add((new List<List<CWikiRun>>
					{
						War(body, war), leader == tag || leader.Length == 0 ? Plain(side == 1 ? w.Text("WIKI_ATTACKER", "Attacker") : w.Text("WIKI_DEFENDER", "Defender"))
							: with.Faction.Length > 0 ? Plain(w.Text("WIKI_WITH_FACTION", "With $F$", ("F", CWikiWarSide.Name(body, with))))
							: Join(Plain(w.Text("WIKI_WITH_SIDE", "With ")), Country(body, leader)),
						Plain(span), Plain(outcome),
					}, false));
				}
				CWikiLosses lost = body.WarLosses(war).TryGetValue(tag, out var l) ? l : new CWikiLosses();
				all.Add(lost);
				// A war whose battles all went to an earlier war (CWikiWarPage.CountedElsewhere) has no figure of its own: a dash,
				// and the war page's note on where they were counted - not a row of noughts that reads as nothing lost.
				List<CWikiRun> elsewhere = body.EngagementsOfWar(war).Count == 0 && Nothing(lost) ? CWikiWarPage.CountedElsewhere(body, war, none: true) : new List<CWikiRun>();
				if (elsewhere.Count > 0)
				{
					List<CWikiRun> label = War(body, war);
					label.Add(CWikiRun.HintMark(string.Concat(elsewhere.Select(run => run.Text))));
					List<CWikiRun> Dash() => new() { new CWikiRun("–", Muted: true) };
					losses.Rows.Add((new List<List<CWikiRun>> { label, Dash(), Dash(), Dash(), Dash() }, false));
				}
				else
				{
					losses.Rows.Add((Figures(War(body, war), lost), false));
				}
			}
			// What it lost in battles that went to wars it was never in - beside a country that was, a battle going to the first
			// war its two leading countries are opposed in - and in those of no war: rows of their own, so that the total is all
			// it lost, and none of it put in a war of its own (CWikiRecord.LossesInOtherWars).
			var others = body.LossesInOtherWars(tag);
			var beside = others.Where(p => p.Key != 0).ToList();
			if (beside.Count > 0)
			{
				CWikiLosses lost = CWikiLosses.Sum(beside.Select(p => p.Value));
				all.Add(lost);
				List<CWikiRun> label = w.Runs("WIKI_CASUALTIES_BESIDE_OTHERS", "Beside others in $WARS$",
					("WARS", List(w, beside.Select(p => Join(Plain(w.Text("WIKI_THE", "the") + " "), War(body, p.Key))))));
				label.Add(CWikiRun.HintMark(w.Text("WIKI_NOTE_CASUALTIES_BESIDE_OTHERS",
					"Its losses in battles that went to wars it was not a party to: a battle goes to the first war its two leading countries are opposed in, so its units fighting under another country's lead may be counted in that country's war.")));
				losses.Rows.Add((Figures(label, lost), false));
			}
			if (others.TryGetValue(0, out CWikiLosses? noWar))
			{
				all.Add(noWar);
				List<CWikiRun> label = Plain(w.Text("WIKI_CASUALTIES_NO_WAR", "Outside any war"));
				label.Add(CWikiRun.HintMark(w.Text("WIKI_NOTE_CASUALTIES_NO_WAR", "Its losses in battles that went to no war, as those against rebels do.")));
				losses.Rows.Add((Figures(label, noWar), false));
			}
			CWikiLosses total = CWikiLosses.Sum(all);
			// "Germany has fought in one war, losing 60,534 men in its battles on land and seven warships in battle." - a
			// loss of none left out, the present perfect while a war of its goes on.
			var lostWhat = new List<List<CWikiRun>>();
			if (total.Men > 0)
			{
				lostWhat.Add(Plain(w.Text("WIKI_LOST_ON_LAND", "$MEN$ in its battles on land", ("MEN", w.Counted(total.Men, "WIKI_N_MEN", "man", "men")))));
			}
			if (total.Ships > 0)
			{
				lostWhat.Add(Plain(w.Text("WIKI_LOST_IN_BATTLE", "$SHIPS$ in battle", ("SHIPS", w.Counted(total.Ships, "WIKI_N_WARSHIPS", "warship", "warships")))));
			}
			if (total.Convoy > 0)
			{
				lostWhat.Add(Plain(w.Text("WIKI_LOST_FROM_CONVOYS", "$SHIPS$ from its convoys", ("SHIPS", w.Counted(total.Convoy, "WIKI_N_SHIPS", "ship", "ships")))));
			}
			var warSection = new CWikiSection(w.Text("WIKI_SECTION_WARS", "Wars"));
			warSection.Text(Join(
				Plain(fighting ? w.Text("WIKI_COUNTRY_HAS_FOUGHT", "$NAME$ has fought in $N$", ("NAME", subject), ("N", w.Counted(bodyWars.Count, "WIKI_N_WARS", "war", "wars")))
					: w.Text("WIKI_COUNTRY_FOUGHT", "$NAME$ fought in $N$", ("NAME", subject), ("N", w.Counted(bodyWars.Count, "WIKI_N_WARS", "war", "wars")))),
				lostWhat.Count > 0 ? w.Runs("WIKI_LOSING", ", losing $WHAT$", ("WHAT", List(w, lostWhat))) : new List<CWikiRun>(),
				Plain(".")));
			warSection.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(warSection);
			AddEnemies(body, page, tag, subject, fighting);
			if (losses.Rows.Count > 1)
			{
				losses.Rows.Add((Figures(Plain(w.Text("WIKI_TOTAL", "Total")), total), true));
				casualties = new CWikiSection(w.Text("WIKI_STAT_CASUALTIES_BY_WAR", "Casualties by war"));
				casualties.Blocks.Add(new CWikiBlock { Table = losses, Hint = w.Text("WIKI_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule.") });
			}
		}

		if (History(body, tag, code) is { } history)
		{
			page.Sections.Add(history);
		}
		if (CWikiDecisionPage.CountrySection(body, tag, bodyAccess) is { } decisionsTaken)
		{
			page.Sections.Add(decisionsTaken);
		}
		// Its land on maps: today's in the infobox, at its largest after its history (wiki.md, section 5a).
		Maps.CWikiCountryMap.AddTo(r, page, tag);
		if (Research(body, tag, code, subject) is { } research)
		{
			page.Sections.Add(research);
		}

		// Statistics: industry, men under arms, manpower.
		void Chart(string key, string english, string unit, IEnumerable<(int Day, long Value)> points, int colour)
		{
			var chart = new CWikiChart { Unit = unit };
			chart.Lines.Add((name, colour));
			chart.Points.AddRange(points.Select(p => (p.Day, new[] { p.Value })));
			if (chart.Points.Count > 1)
			{
				var stat = new CWikiSection(w.Text(key, english));
				stat.Blocks.Add(new CWikiBlock { Chart = chart });
				page.Statistics.Add(stat);
			}
		}
		CWikiCountryFigures.Add(body, page, tag);
		Chart("WIKI_STAT_IC", "Industrial capacity", "IC", bodyMonthly.Select(row => ((int)(bodyMonths.Hours[row] / 24), (long)bodyMonths[row, CWikiRecord.C(bodyMonths, "ic")])), 0);
		Chart("WIKI_STAT_ARMY", "Men under arms", w.Text("WIKI_CHART_MEN", "Men"), bodyArmy.Select(a => ((int)(a.Hour / 24), a.Men)), 0);
		Chart("WIKI_STAT_MANPOWER", "Manpower pool", w.Text("WIKI_CHART_MEN_AVAILABLE", "Men available"),
			bodyMonthly.Select(row => ((int)(bodyMonths.Hours[row] / 24), (long)bodyMonths[row, CWikiRecord.C(bodyMonths, "manpower")])), 1);

		// The economy: its stockpiles a month at a time - supplies, fuel, money - and its resources; when fuel ran out.
		long Goods(int row, string column) => bodyMonths[row, CWikiRecord.C(bodyMonths, column)];
		void Stock(string key, string english, string unit, params (string Column, string Label, int Colour)[] lines)
		{
			if (bodyMonthly.Count < 2)
			{
				return;
			}
			var chart = new CWikiChart { Unit = unit };
			foreach (var line in lines)
			{
				chart.Lines.Add((line.Label, line.Colour));
			}
			foreach (int row in bodyMonthly)
			{
				chart.Points.Add(((int)(bodyMonths.Hours[row] / 24), lines.Select(l => Math.Max(0, Goods(row, l.Column))).ToArray()));
			}
			var stat = new CWikiSection(w.Text(key, english));
			stat.Blocks.Add(new CWikiBlock { Chart = chart });
			page.Statistics.Add(stat);
		}
		Stock("WIKI_STAT_STOCKS", "Stockpiles", w.Text("WIKI_STAT_STOCKS_UNIT", "Amount held"),
			("supplies", w.Text("WIKI_GOODS_SUPPLIES", "Supplies"), 0), ("fuel", w.Text("WIKI_GOODS_FUEL", "Fuel"), 1), ("money", w.Text("WIKI_GOODS_MONEY", "Money"), 2));
		Stock("WIKI_STAT_RESOURCES", "Resources", w.Text("WIKI_STAT_RESOURCES_UNIT", "Amount held"),
			("energy", w.Text("WIKI_GOODS_ENERGY", "Energy"), 0), ("metal", w.Text("WIKI_GOODS_METAL", "Metal"), 1),
			("rare_materials", w.Text("WIKI_GOODS_RARE", "Rare materials"), 2), ("crude_oil", w.Text("WIKI_GOODS_OIL", "Crude oil"), 3));
		int dry = bodyMonthly.Skip(1).FirstOrDefault(row => Goods(row, "fuel") <= 0 && bodyMonthly.TakeWhile(x => x != row).Any(x => Goods(x, "fuel") > 0), -1);
		if (dry >= 0)
		{
			page.Lead.AddRange(Plain(" " + w.Text("WIKI_FUEL_RAN_OUT", "Its fuel ran out in $MONTH$.", ("MONTH", CWikiWords.MonthYear(w, bodyMonths.Hours[dry])))));
		}

		AddHomeFront(body, page, code, subject);

		// Its losses by cause, its army's men, over the game.
		var byCause = body.LossesByCause(new[] { tag }, 0, body.Now, body.IsDivision);
		if (byCause.Count > 0)
		{
			var causes = new CWikiTable { Fit = true };
			causes.Columns.AddRange(new[] { (w.Text("WIKI_COL_CAUSE", "Cause"), false), (w.Text("WIKI_COL_MEN", "Men"), true) });
			foreach (var pair in byCause.OrderByDescending(p => p.Value))
			{
				causes.Rows.Add((new List<List<CWikiRun>> { Plain(CWikiWords.Capital(body.CausePhrase(pair.Key))), Plain(CWikiWords.Figure(CWikiRecord.Men(pair.Value))) }, false));
			}
			causes.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_TOTAL", "Total")), Plain(CWikiWords.Figure(CWikiRecord.Men(byCause.Values.Sum()))) }, true));
			var stat = new CWikiSection(w.Text("WIKI_STAT_LOSSES_BY_CAUSE", "Losses by cause"));
			stat.Blocks.Add(new CWikiBlock { Table = causes, Hint = w.Text("WIKI_NOTE_COUNTRY_CAUSES", "Its divisions' men, war and peace alike.") });
			CWikiLossRose.Add(body, stat, tag);
			page.Statistics.Add(stat);
		}
		// Its losses against what was put back, and the month the one outran the other (country_reinforced).
		if (CWikiCrossover.Section(body, tag) is { } replacements)
		{
			page.Statistics.Add(replacements);
		}
		if (casualties is not null)
		{
			page.Statistics.Add(casualties);
		}
		CWikiCountryTrivia.Add(body, page, tag);
		if (CWikiLaws.HeldLand(body, country))
		{
			CWikiOfficePage.AddNavbox(body, page, country, null, bodyAccess);
		}
		return page;
	}

	/// <summary>
	/// The country's history, a year a fold holding a timeline, or null where the record holds none of it. In a day, its
	/// wars, annexations, alliances and standing first, in bold; then events, each a link to its page; then decisions;
	/// then the laws adopted, one entry; then the ministers appointed, one entry. An event or a decision that came again
	/// in a year is one entry at its first day, with how often and until when; a decision whose event fired the same day
	/// is that event's entry; a hidden event (<see cref="CWikiEventPage.Shown"/>) is left out.
	/// </summary>
	private static CWikiSection? History(CWikiRecord r, string tag, int code)
	{
		if (code == 0)
		{
			return null;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable decisions = r.T("decision"), sides = r.T("war_side"), annexed = r.T("annexed"), faction = r.T("faction");
		CPlaythroughTable laws = r.T("law"), ministers = r.T("minister"), overlords = r.T("overlord");
		const int Standing = 0, Event = 1, Decision = 2, Law = 3, Appointment = 4;
		var history = new List<(long Hour, int Order, List<CWikiRun> Runs, string? Detail)>();
		static long Day(long hour) => hour / OpenHOI3.Sim.CGameState.HoursPerDay;

		foreach (int row in sides.Where(CWikiRecord.C(sides, "country"), code))
		{
			bool joined = sides[row, CWikiRecord.C(sides, "joined")] == 1;
			history.Add((sides.Hours[row], Standing, Strong(Join(Plain(joined ? w.Text("WIKI_ENTERED_THE", "Entered the ") : w.Text("WIKI_LEFT_THE", "Left the ")),
				War(r, sides[row, CWikiRecord.C(sides, "war")]))), null));
		}
		// Its coming into land from none, and its losing the last of it but by an annexation, told below - before the
		// annexations, as the land an event hands over goes before the annexation that follows it the same day.
		foreach (CWikiLandStep step in CWikiCountryLand.Steps(r, tag))
		{
			if (CWikiCountryLand.Entry(r, tag, step, true) is { } entry)
			{
				history.Add((step.Hour, Standing, Strong(entry), null));
			}
		}
		foreach (int row in annexed.Where(CWikiRecord.C(annexed, "by"), code))
		{
			history.Add((annexed.Hours[row], Standing, Strong(Join(Plain(w.Text("WIKI_ANNEXED", "Annexed ")), Country(r, r.Text(annexed[row, CWikiRecord.C(annexed, "country")])))), null));
		}
		foreach (int row in annexed.Where(CWikiRecord.C(annexed, "country"), code))
		{
			// With the event or decision its land went by, where the record tells which.
			List<CWikiRun> through = CWikiCountryLand.AnnexedThrough(r, tag, annexed.Hours[row], r.Text(annexed[row, CWikiRecord.C(annexed, "by")]));
			history.Add((annexed.Hours[row], Standing, Strong(Join(Plain(w.Text("WIKI_ANNEXED_BY", "Annexed by ")), Country(r, r.Text(annexed[row, CWikiRecord.C(annexed, "by")])), through)), null));
		}
		foreach (int row in faction.Where(CWikiRecord.C(faction, "country"), code))
		{
			string to = r.Text(faction[row, CWikiRecord.C(faction, "to")]), from = r.Text(faction[row, CWikiRecord.C(faction, "from")]);
			history.Add((faction.Hours[row], Standing, Strong(Plain(to.Length > 0
				? w.Text("WIKI_JOINED_FACTION", "Joined the $F$", ("F", w.Game(to))) : w.Text("WIKI_LEFT_FACTION", "Left the $F$", ("F", w.Game(from))))), null));
		}
		foreach (int row in overlords.Where(CWikiRecord.C(overlords, "country"), code))
		{
			string from = r.Text(overlords[row, CWikiRecord.C(overlords, "from")]), to = r.Text(overlords[row, CWikiRecord.C(overlords, "to")]);
			history.Add((CWikiPuppets.Hour(r, row), Standing, Strong(to.Length > 0
				? w.Runs("WIKI_BECAME_PUPPET", "Became a puppet of $C$", ("C", Prose(r, to)))
				: w.Runs("WIKI_RELEASED", "Freed from $C$", ("C", Prose(r, from)))), null));
		}

		// Events by their titles, each a link to its page, decisions by theirs; a decision whose event fired the same day under
		// the same title - its part before a " (" or a " - " - is that event's entry. A hidden event is none
		// (CWikiEventPage.Shown).
		var fired = new List<(long Hour, int Id, string Title, string? Choice)>();
		foreach ((int id, var firings) in r.EventFirings())
		{
			if (!CWikiEventPage.HasPage(r, id))
			{
				continue;
			}
			OpenHOI3.Sim.Script.CEvent shown = r.EventOf(id)!;
			foreach (CWikiEventFiring f in firings.Where(f => f.Country == tag))
			{
				// How it was answered: the choice after its title, muted, where it offered one.
				string? choice = shown.Options.Count > 1 && f.Option >= 0 && f.Option < shown.Options.Count
					? CWikiEventPage.Worded(r, shown.Options[f.Option].Name, f).TrimEnd('.') : null;
				fired.Add((f.Hour, id, CWikiEventPage.TitleAt(r, shown, f), choice));
			}
		}
		fired = fired.OrderBy(e => e.Hour).ThenBy(e => e.Id).ToList();
		var taken = new List<(long Hour, string Key, string Title)>();
		foreach (int row in decisions.Where(CWikiRecord.C(decisions, "country"), code))
		{
			string decision = r.Text(decisions[row, CWikiRecord.C(decisions, "decision")]);
			if (w.Has(decision + "_title"))
			{
				taken.Add((decisions.Hours[row], decision, w.Game(decision + "_title")));
			}
		}
		taken.RemoveAll(d => fired.Any(e => Day(e.Hour) == Day(d.Hour) && (e.Title.StartsWith(d.Title, StringComparison.Ordinal) || Stem(e.Title) == Stem(d.Title))));
		// What came again in a year - an event a mod fires each day - is one entry at its first day: "seven times, until 8 January".
		void Once<T>(IEnumerable<T> items, Func<T, long> hour, Func<T, object> key, int order, Func<T, List<CWikiRun>> runs, Func<T, string?> detail)
		{
			foreach (var again in items.GroupBy(x => (Key: key(x), CWikiRecord.DateOf(hour(x)).Year)))
			{
				var all = again.ToList();
				List<CWikiRun> said = runs(all[0]);
				if (all.Count > 1)
				{
					said.Add(new CWikiRun(" — " + w.Text("WIKI_REPEATED", "$N$, until $DATE$", ("N", w.Times(all.Count)), ("DATE", CWikiWords.DayMonth(w, hour(all[^1])))), Muted: true));
				}
				history.Add((hour(all[0]), order, said, detail(all[0])));
			}
		}
		Once(fired, e => e.Hour, e => e.Id, Event, e => e.Choice is null ? new List<CWikiRun> { new(e.Title, CWikiEventPage.Address(e.Id)) }
			: new List<CWikiRun> { new(e.Title, CWikiEventPage.Address(e.Id)), new(" — " + e.Choice, Muted: true) }, _ => null);
		Once(taken, d => d.Hour, d => d.Key, Decision, d => w.Runs("WIKI_DECISION_TAKEN", "Decision: $D$", ("D", CWikiDecisionPage.Link(r, d.Key))), _ => null);

		// The laws of a day, one entry: "Adopted Heavy Industry Emphasis (Industrial Policy Laws), Total Economic Mobilisation (Economic Laws)".
		// Only its own: none the game made before its forming or after its annexation, nor what it was formed with.
		foreach (var day in laws.Where(CWikiRecord.C(laws, "country"), code).Where(row => CWikiLifetime.Own(r, tag, laws.Hours[row])).GroupBy(row => Day(laws.Hours[row])))
		{
			string adopted = string.Join(", ", day.Select(row => w.Text("WIKI_LAW_OF_GROUP", "$LAW$ ($GROUP$)",
				("LAW", w.Game(r.Text(laws[row, CWikiRecord.C(laws, "law")]))), ("GROUP", w.Game(r.Text(laws[row, CWikiRecord.C(laws, "group")]))))));
			history.Add((laws.Hours[day.First()], Law, Plain(w.Text("WIKI_ADOPTED_LAWS", "Adopted $LAWS$", ("LAWS", adopted))), null));
		}

		// A post that changed hands more than three times in a year is one entry: who held it in turn, and how often. The
		// other appointments of a day are one entry, a minister given several posts named once: "Appointed Franz Seldte
		// (Armament Minister), Benito Mussolini (Foreign Minister, Minister of Security)". None the game made after an annexation,
		// nor the government a country formed in play was formed with.
		var appointed = new List<int>();
		foreach (var postYear in ministers.Where(CWikiRecord.C(ministers, "country"), code).Where(row => CWikiLifetime.Own(r, tag, ministers.Hours[row]))
			.GroupBy(row => (Post: r.Text(ministers[row, CWikiRecord.C(ministers, "post")]), CWikiRecord.DateOf(ministers.Hours[row]).Year)))
		{
			var rows = postYear.ToList();
			if (rows.Count <= 3)
			{
				appointed.AddRange(rows);
				continue;
			}
			var who = rows.Select(row => ministers[row, CWikiRecord.C(ministers, "minister")]).Distinct().Select(id => Minister(r, tag, id)).ToList();
			history.Add((ministers.Hours[rows[0]], Appointment, w.Runs("WIKI_ALTERNATED", "$WHO$ held the post of $POST$ in turn; it changed hands $N$ by $DATE$",
				("WHO", List(w, who)), ("POST", Plain(w.Game(postYear.Key.Post))), ("N", Plain(w.Times(rows.Count))),
				("DATE", Plain(CWikiWords.DayMonth(w, ministers.Hours[rows[^1]])))), null));
		}
		foreach (var day in appointed.OrderBy(row => row).GroupBy(row => Day(ministers.Hours[row])))
		{
			var each = day.GroupBy(row => ministers[row, CWikiRecord.C(ministers, "minister")]).Select(posts => w.Runs("WIKI_MINISTER_OF_POST", "$WHO$ ($POST$)",
				("WHO", Minister(r, tag, posts.Key)), ("POST", Plain(string.Join(", ", posts.Select(row => w.Game(r.Text(ministers[row, CWikiRecord.C(ministers, "post")])))))))).ToList();
			var runs = new List<CWikiRun>();
			for (int i = 0; i < each.Count; i++)
			{
				if (i > 0)
				{
					runs.Add(CWikiRun.Plain(", "));
				}
				runs.AddRange(each[i]);
			}
			history.Add((ministers.Hours[day.First()], Appointment, w.Runs("WIKI_APPOINTED", "Appointed $WHO$", ("WHO", runs)), null));
		}
		if (history.Count == 0)
		{
			return null;
		}

		// A year a fold, its entries a timeline by their days; every year open for a short history, else only the latest.
		var ordered = history.OrderBy(h => Day(h.Hour)).ThenBy(h => h.Order).ToList();
		var years = ordered.GroupBy(h => CWikiRecord.DateOf(h.Hour).Year).ToList();
		var section = new CWikiSection(w.Text("WIKI_SECTION_HISTORY", "History"));
		foreach (var year in years)
		{
			var timeline = new CWikiTimeline();
			timeline.Entries.AddRange(year.Select(h => new CWikiEntry(CWikiWords.DayMonth(w, h.Hour), h.Runs, h.Detail)));
			var fold = new CWikiFold
			{
				Label = year.Key.ToString(),
				Link = CWikiAddress.OfYear(year.Key),
				Count = w.Counted(timeline.Entries.Count, "WIKI_N_ENTRIES", "entry", "entries"),
				Open = ordered.Count <= AllOpenUpTo || year.Key == years[^1].Key,
			};
			fold.Blocks.Add(new CWikiBlock { Timeline = timeline });
			section.Blocks.Add(new CWikiBlock { Fold = fold });
		}
		return section;
	}

	/// <summary>How many enemies the table lists before "Show all".</summary>
	public const int EnemiesShown = 15;

	/// <summary>
	/// Its enemies (<see cref="CWikiRecord.Enemies"/>), a section after its wars: a sentence of how many and which it fought
	/// most, then a sortable table, the most battles first - each country with its flag, battles, won–lost, the men it and
	/// the enemy lost in them, the provinces taken from it and lost to it, the convoy ships sunk each way; a column of
	/// nothing left out.
	/// </summary>
	private static void AddEnemies(CWikiRecord r, CWikiPage page, string tag, string subject, bool fighting)
	{
		CWikiWords w = r.Words;
		var enemies = r.Enemies(tag);
		if (enemies.Count == 0)
		{
			return;
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_ENEMIES", "Enemies"));
		var most = enemies[0];
		string count = w.Counted(enemies.Count, "WIKI_N_COUNTRIES", "country", "countries");
		section.Text(Join(Plain(fighting
				? w.Text("WIKI_ENEMIES_HAS_FOUGHT", "$NAME$ has fought $N$", ("NAME", subject), ("N", count))
				: w.Text("WIKI_ENEMIES_FOUGHT", "$NAME$ fought $N$", ("NAME", subject), ("N", count))),
			most.Battles > 0 && enemies.Count > 1
				? w.Runs("WIKI_ENEMIES_MOST", "; the most battles against $C$, $N$", ("C", Prose(r, most.Country)), ("N", CWikiRivals.Versus(r, 'C', tag, most.Country, CWikiWords.Figure(most.Battles))))
				: new List<CWikiRun>(),
			Plain(".")));
		var columns = new (string Header, Func<CWikiEnemy, long> Value)[]
		{
			(w.Text("WIKI_COL_BATTLES", "Battles"), e => e.Battles),
			(w.Text("WIKI_COL_WON_LOST", "Won–lost"), e => e.Won + e.Lost),
			(w.Text("WIKI_COL_MEN_LOST", "Men lost"), e => e.MenLost),
			(w.Text("WIKI_COL_ENEMY_MEN_LOST", "Enemy men lost"), e => e.EnemyMenLost),
			(w.Text("WIKI_COL_PROVINCES_TAKEN", "Provinces taken"), e => e.ProvincesTaken),
			(w.Text("WIKI_COL_PROVINCES_LOST", "Provinces lost"), e => e.ProvincesLost),
			(w.Text("WIKI_COL_CONVOY_SUNK", "Convoy ships sunk"), e => e.ConvoySunk),
			(w.Text("WIKI_COL_CONVOY_LOST", "Convoy ships lost"), e => e.ConvoyLost),
		};
		var shown = Enumerable.Range(0, columns.Length).Where(i => enemies.Any(e => columns[i].Value(e) != 0)).ToList();
		var table = new CWikiTable { Sortable = true, Cap = EnemiesShown };
		table.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
		table.Columns.AddRange(shown.Select(i => (columns[i].Header, true)));
		foreach (CWikiEnemy e in enemies)
		{
			var cells = new List<List<CWikiRun>> { Country(r, e.Country) };
			var keys = new List<IComparable> { r.Country(e.Country) };
			foreach (int i in shown)
			{
				long value = columns[i].Value(e);
				// Won–lost is two figures; it sorts by the battles won. The battles lead to the list of the two's battles.
				cells.Add(i == 0 && value != 0 ? CWikiRivals.Versus(r, 'C', tag, e.Country, CWikiWords.Figure(value))
					: Plain(i == 1 ? (e.Won + e.Lost > 0 ? $"{e.Won}–{e.Lost}" : "–") : value != 0 ? CWikiWords.Figure(value) : "–"));
				keys.Add(i == 1 ? e.Won : value);
			}
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_ENEMIES",
			"Battles in which the two stood in opposing camps, a battle of coalitions counted for each enemy in it, and the men each lost in them (a point of a brigade's strength is a hundred men); provinces whose control passed between them; convoy ships their raiders sank.") });
		page.Sections.Add(section);
	}

	/// <summary>How many lines a home front's chart draws: as many as the charts have colours.</summary>
	private const int HomeFrontLines = 4;

	/// <summary>A party is a line of the popularity chart where it reached this, in thousandths of a point, at some month: 5%.</summary>
	private const long PartyShown = 5_000;

	/// <summary>
	/// The home front, a section of the statistics from <c>country_month</c> and <c>party_month</c>, the months the record kept
	/// them (an older save's are nought, and left out): a paragraph - national unity from the first month to the last,
	/// dissent's and war exhaustion's highest where each reached a point, the most IC given to lend-lease - then charts a
	/// month a point, whole points: national unity, neutrality and threat felt and posed; dissent and war exhaustion where
	/// there was any; the officer ratio; the IC by use; and the popularity of the parties that reached 5%, the four that
	/// reached most.
	/// </summary>
	private static void AddHomeFront(CWikiRecord r, CWikiPage page, int code, string subject)
	{
		if (code == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable months = r.T("country_month"), parties = r.T("party_month");
		int C(string column) => CWikiRecord.C(months, column);
		// National unity is a point at least in the game: a month of nought is one recorded before the home front was.
		var rows = months.Where(C("country"), code).Where(row => months[row, C("unity")] > 0).ToList();
		if (rows.Count < 2)
		{
			return;
		}
		long V(int row, string column) => months[row, C(column)];
		static long Whole(long thousandths) => (thousandths + 500) / 1000;
		// To a tenth of a point, rounded, as the table beside the world gives them.
		int Day(int row) => (int)(months.Hours[row] / OpenHOI3.Sim.CGameState.HoursPerDay);
		var section = new CWikiSection(w.Text("WIKI_STAT_HOME_FRONT", "Home front"));

		// The paragraph: unity from first to last - "stood at" only where the two read the same to the tenth; dissent's and
		// war exhaustion's highest; lend-lease's most.
		var told = new List<string>();
		long unity0 = V(rows[0], "unity"), unity1 = V(rows[^1], "unity");
		string from = CWikiWords.MonthYear(w, months.Hours[rows[0]]), to = CWikiWords.MonthYear(w, months.Hours[rows[^1]]);
		told.Add(CWikiWords.Tenths(unity0) == CWikiWords.Tenths(unity1)
			? w.Text("WIKI_HOME_UNITY_HELD", "$NAME$'s national unity stood at $U$% from $FROM$ to $TO$.", ("NAME", subject), ("U", CWikiWords.Tenths(unity0)), ("FROM", from), ("TO", to))
			: w.Text("WIKI_HOME_UNITY", "$NAME$'s national unity $MOVED$ from $U$% in $FROM$ to $U2$% in $TO$.", ("NAME", subject),
				("MOVED", unity1 > unity0 ? w.Text("WIKI_ROSE", "rose") : w.Text("WIKI_FELL", "fell")), ("U", CWikiWords.Tenths(unity0)), ("FROM", from),
				("U2", CWikiWords.Tenths(unity1)), ("TO", to)));
		int Peak(string column) => rows.OrderByDescending(row => V(row, column)).ThenBy(row => row).First();
		int dissent = Peak("dissent"), exhaustion = Peak("war_exhaustion"), lent = Peak("ic_lend_lease");
		if (V(dissent, "dissent") >= 1000)
		{
			told.Add(w.Text("WIKI_HOME_DISSENT", "Dissent was highest in $MONTH$, at $D$%.", ("MONTH", CWikiWords.MonthYear(w, months.Hours[dissent])),
				("D", CWikiWords.Tenths(V(dissent, "dissent")))));
		}
		if (V(exhaustion, "war_exhaustion") >= 1000)
		{
			told.Add(w.Text("WIKI_HOME_EXHAUSTION", "War exhaustion was highest in $MONTH$, at $E$.", ("MONTH", CWikiWords.MonthYear(w, months.Hours[exhaustion])),
				("E", CWikiWords.Tenths(V(exhaustion, "war_exhaustion")))));
		}
		long lentIc = V(lent, "ic_lend_lease") * V(lent, "ic") / 1000;
		if (lentIc > 0)
		{
			told.Add(w.Text("WIKI_HOME_LEND_LEASE", "It gave most to lend-lease in $MONTH$, $N$ IC.", ("MONTH", CWikiWords.MonthYear(w, months.Hours[lent])),
				("N", CWikiWords.Figure(lentIc))));
		}
		section.Text(Plain(string.Join(" ", told)));

		// The charts, a month a point.
		void Chart(string subheading, string unit, string? note, params (string Label, Func<int, long> Value)[] lines)
		{
			var shown = lines.Where(l => rows.Any(row => l.Value(row) != 0)).Take(HomeFrontLines).ToList();
			if (shown.Count == 0)
			{
				return;
			}
			var chart = new CWikiChart { Unit = unit };
			for (int i = 0; i < shown.Count; i++)
			{
				chart.Lines.Add((shown[i].Label, i));
			}
			chart.Points.AddRange(rows.Select(row => (Day(row), shown.Select(l => l.Value(row)).ToArray())));
			section.Blocks.Add(new CWikiBlock { Subheading = subheading, Chart = chart, Hint = note });
		}
		string points = w.Text("WIKI_CHART_POINTS", "Points");
		Chart(w.Text("WIKI_HOME_CHART_UNITY", "National unity, neutrality and threat"), points,
			w.Text("WIKI_NOTE_HOME_THREAT", "Threat felt: from the country it feared most; threat posed: the most any country felt from it."),
			(w.Text("WIKI_HOME_UNITY_LINE", "National unity"), row => Whole(V(row, "unity"))),
			(w.Text("WIKI_HOME_NEUTRALITY_LINE", "Neutrality"), row => Whole(V(row, "neutrality"))),
			(w.Text("WIKI_HOME_THREAT_FELT_LINE", "Threat felt"), row => Whole(V(row, "threat"))),
			(w.Text("WIKI_HOME_THREAT_POSED_LINE", "Threat posed"), row => Whole(V(row, "threat_posed"))));
		Chart(w.Text("WIKI_HOME_CHART_DISSENT", "Dissent and war exhaustion"), points, null,
			(w.Text("WIKI_HOME_DISSENT_LINE", "Dissent"), row => Whole(V(row, "dissent"))),
			(w.Text("WIKI_HOME_EXHAUSTION_LINE", "War exhaustion"), row => Whole(V(row, "war_exhaustion"))));
		Chart(w.Text("WIKI_HOME_CHART_OFFICERS", "Officer ratio"), w.Text("WIKI_CHART_PER_CENT", "Per cent"), null,
			(w.Text("WIKI_HOME_OFFICERS_LINE", "Officer ratio"), row => (V(row, "officers") + 5) / 10));
		long Ic(int row, params string[] uses) => uses.Sum(use => V(row, use)) * V(row, "ic") / 1000;
		Chart(w.Text("WIKI_HOME_CHART_IC", "Industry by use"), "IC", null,
			(w.Text("WIKI_HOME_IC_PRODUCTION", "Production"), row => Ic(row, "ic_production")),
			(w.Text("WIKI_HOME_IC_CONSUMER", "Consumer goods"), row => Ic(row, "ic_consumer")),
			(w.Text("WIKI_HOME_IC_SUPPLIES", "Supplies"), row => Ic(row, "ic_supplies")),
			(w.Text("WIKI_HOME_IC_UPKEEP", "Reinforcement and upgrades"), row => Ic(row, "ic_reinforcement", "ic_upgrades")));

		// The parties that reached 5% at some month, the four that reached most, a line each.
		var popularity = new Dictionary<(int Hour, string Party), long>();
		foreach (int row in parties.Where(CWikiRecord.C(parties, "country"), code))
		{
			popularity[(parties.Hours[row], r.Text(parties[row, CWikiRecord.C(parties, "party")]))] = parties[row, CWikiRecord.C(parties, "popularity")];
		}
		var shownParties = popularity.GroupBy(p => p.Key.Party).Select(g => (Party: g.Key, Most: g.Max(p => p.Value)))
			.Where(p => p.Most >= PartyShown).OrderByDescending(p => p.Most).ThenBy(p => p.Party, StringComparer.Ordinal).Take(HomeFrontLines).ToList();
		Chart(w.Text("WIKI_HOME_CHART_PARTIES", "Party popularity"), w.Text("WIKI_CHART_PER_CENT", "Per cent"), null,
			shownParties.Select(p => (w.Has(p.Party) ? w.Game(p.Party) : p.Party,
				(Func<int, long>)(row => Whole(popularity.GetValueOrDefault((months.Hours[row], p.Party)))))).ToArray());
		page.Statistics.Add(section);
	}

	/// <summary>A title up to its first " (" or " - ": "Danzig or War" of "Danzig or War - WAR!".</summary>
	public static string Stem(string title)
	{
		int cut = title.Length;
		foreach (string mark in new[] { " (", " - " })
		{
			int at = title.IndexOf(mark, StringComparison.Ordinal);
			if (at >= 0 && at < cut)
			{
				cut = at;
			}
		}
		return title[..cut];
	}

	/// <summary>
	/// Whether a technology is one the research screen shows: the game declares it, in a folder the files list, and
	/// the localisation names it. A mod's hidden technologies - BlackICE's in no folder - are not research to tell.
	/// </summary>
	public static bool Shown(CWikiRecord r, string technology) =>
		r.State.Technologies.TryGetValue(technology, out var declared) && declared.Folder.Length > 0
		&& r.State.TechnologyFolders.Contains(declared.Folder, StringComparer.OrdinalIgnoreCase) && r.Words.Has(technology);

	/// <summary>
	/// The country's research, or null where it researched nothing the research screen shows: how many levels, from
	/// when to when, the most in a year, how many it was the first in the world to reach; then a year a fold - only the
	/// latest open - holding a timeline with a line for each folder in the files' order, its technologies in theirs,
	/// the levels of a year one range ("Industrial Efficiency 1–2"), a technology of one level by its name alone, and
	/// one it was the first to reach in bold.
	/// </summary>
	private static CWikiSection? Research(CWikiRecord r, string tag, int code, string subject)
	{
		if (code == 0)
		{
			return null;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable technology = r.T("technology");
		// Only its own research: not the levels a country formed in play was formed with, nor what the game went on researching
		// for it once it was annexed.
		var rows = technology.Where(CWikiRecord.C(technology, "country"), code).Where(row => CWikiLifetime.Own(r, tag, technology.Hours[row]))
			.Select(row => (Hour: (long)technology.Hours[row], Name: r.Text(technology[row, CWikiRecord.C(technology, "technology")]), Level: technology[row, CWikiRecord.C(technology, "level")]))
			.Where(t => Shown(r, t.Name)).ToList();
		if (rows.Count == 0)
		{
			return null;
		}
		var firsts = r.FirstsOf(tag).Where(f => Shown(r, f.Technology)).ToHashSet();
		var years = rows.GroupBy(t => CWikiRecord.DateOf(t.Hour).Year).OrderBy(g => g.Key).ToList();
		var most = years.OrderByDescending(g => g.Count()).First();
		var section = new CWikiSection(w.Text("WIKI_SECTION_RESEARCH", "Research"));
		string levels = w.Counted(rows.Count, "WIKI_N_TECH_LEVELS", "technology level", "technology levels");
		string opening = years.Count == 1
			? w.Text("WIKI_TECH_RESEARCHED_IN", "$NAME$ researched $N$ in $YEAR$.", ("NAME", subject), ("N", levels), ("YEAR", years[0].Key.ToString()))
			: w.Text("WIKI_TECH_RESEARCHED", "$NAME$ researched $N$ between $FROM$ and $TO$, the most in $YEAR$ ($M$).", ("NAME", subject), ("N", levels),
				("FROM", years[0].Key.ToString()), ("TO", years[^1].Key.ToString()), ("YEAR", most.Key.ToString()), ("M", most.Count().ToString()));
		if (firsts.Count > 0)
		{
			opening += " " + (firsts.Count == rows.Count && rows.Count > 1
				? w.Text("WIKI_TECH_FIRST_TO_ALL", "It was the first in the world to reach every one of them.")
				: w.Text("WIKI_TECH_FIRST_TO_REACH", "It was the first in the world to reach $N$ of them.", ("N", w.Count(firsts.Count))));
		}
		section.Text(Plain(opening));

		var folderAt = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		for (int i = 0; i < r.State.TechnologyFolders.Count; i++)
		{
			folderAt.TryAdd(r.State.TechnologyFolders[i], i);
		}
		var techAt = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		for (int i = 0; i < r.State.TechnologiesInOrder.Count; i++)
		{
			techAt.TryAdd(r.State.TechnologiesInOrder[i].Name, i);
		}
		foreach (var year in years)
		{
			var timeline = new CWikiTimeline();
			foreach (var folder in year.GroupBy(t => r.State.Technologies[t.Name].Folder, StringComparer.OrdinalIgnoreCase).OrderBy(g => folderAt[g.Key]))
			{
				var runs = new List<CWikiRun>();
				foreach (var tech in folder.GroupBy(t => t.Name, StringComparer.OrdinalIgnoreCase).OrderBy(g => techAt[g.Key]))
				{
					var declared = r.State.Technologies[tech.Key];
					int low = tech.Min(t => t.Level), high = tech.Max(t => t.Level);
					string said = w.Game(declared.Name) + (declared.MaxLevel == 1 ? "" : low == high ? " " + high : $" {low}–{high}");
					if (runs.Count > 0)
					{
						runs.Add(CWikiRun.Plain(", "));
					}
					runs.Add(new CWikiRun(said, Bold: tech.Any(t => firsts.Contains((declared.Name, t.Level)) || firsts.Contains((t.Name, t.Level)))));
				}
				timeline.Entries.Add(new CWikiEntry(w.Has(folder.Key) ? w.Game(folder.Key) : folder.Key, runs));
			}
			var fold = new CWikiFold
			{
				Label = year.Key.ToString(),
				Link = CWikiAddress.OfYear(year.Key),
				Count = w.Counted(year.Count(), "WIKI_N_LEVELS", "level", "levels"),
				Open = year.Key == years[^1].Key,
			};
			fold.Blocks.Add(new CWikiBlock { Timeline = timeline });
			section.Blocks.Add(new CWikiBlock { Fold = fold });
		}
		return section;
	}

	/// <summary>Whether the country has owned a province at any time the record has seen: one handed to it or taken from it.</summary>
	private static bool HeldLand(CWikiRecord r, int code)
	{
		if (code == 0)
		{
			return false;
		}
		CPlaythroughTable owners = r.T("province_owner");
		return owners.Where(CWikiRecord.C(owners, "from"), code).Any() || owners.Where(CWikiRecord.C(owners, "to"), code).Any();
	}

	/// <summary>
	/// What a country has in the field now, as its order of battle's row counts it - its divisions, else its units: "211
	/// divisions"; null for none.
	/// </summary>
	public static string? InField(CWikiWords w, CCountry country)
	{
		int divisions = 0, units = 0;
		foreach (OpenHOI3.Sim.Units.CUnit unit in country.AllUnits())
		{
			units++;
			divisions += unit.Kind == OpenHOI3.Sim.Units.EUnitKind.Division ? 1 : 0;
		}
		return divisions > 0 ? w.Counted(divisions, "WIKI_N_DIVISIONS", "division", "divisions")
			: units > 0 ? w.Counted(units, "WIKI_N_UNITS", "unit", "units") : null;
	}

	/// <summary>
	/// Whether a country is, as its page tells it (<see cref="Build"/>'s rule): while it owns a province; as of a past day,
	/// while not annexed and its month was counted, or in a month not yet counted while it owned land on the day. Its
	/// sections tell one that is not in the past ("Poland changed its laws 20 times"), not the present perfect.
	/// </summary>
	public static bool Exists(CWikiRecord r, string tag)
	{
		if (!r.Past)
		{
			return CCountryLists.OwnedCount(r.State, new CCountryTag(tag)) > 0;
		}
		int code = r.Record.Texts.Find(tag);
		if (code == 0)
		{
			return CWikiAsOf.OwnedLand(r, tag);
		}
		CPlaythroughTable annexed = r.T("annexed"), months = r.T("country_month");
		return annexed.Where(CWikiRecord.C(annexed, "country"), code).Count == 0
			&& (months.Where(CWikiRecord.C(months, "country"), code).Count > 0 || CWikiAsOf.OwnedLand(r, tag));
	}
}
