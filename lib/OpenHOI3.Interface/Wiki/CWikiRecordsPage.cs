using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The record book's pages (<c>docs/mechanics/wiki.md</c>, section 4, *The record book*): its index,
/// <c>wiki://records</c> - the years, the leaders of the whole playthrough and the countries' records; a year's leaders,
/// <c>wiki://records/1941</c> - the commanders, units and countries that won most battles and cost the enemy most men in
/// battles begun that year; and a country's records, <c>wiki://records/GER</c> - its year by year and its records. Each a
/// list article: no infobox, the rule behind every figure in a note.
/// </summary>
public static class CWikiRecordsPage
{
	/// <summary>The most places a leaderboard ranks; those tied for the last place shown too, to <see cref="Rows"/>.</summary>
	public const int Places = 10;

	/// <summary>The most rows a leaderboard draws, ties and all.</summary>
	public const int Rows = 25;

	public static CWikiAddress Address(string id) => new(EWikiKind.Records, id);

	public static string IndexTitle(CWikiWords w) => w.Text("WIKI_RECORDS_TITLE", "Record book");

	public static string YearTitle(CWikiWords w, int year) => w.Text("WIKI_RECORDS_YEAR_TITLE", "Records of $YEAR$", ("YEAR", year.ToString(CultureInfo.InvariantCulture)));

	public static string CountryTitle(CWikiRecord r, string tag) => r.Words.Text("WIKI_RECORDS_COUNTRY_TITLE", "Records of $COUNTRY$",
		("COUNTRY", r.TakesThe(tag) ? r.Words.Text("WIKI_THE", "the") + " " + r.Country(tag) : r.Country(tag)));

	public static CWikiPage? Build(CWikiRecord r, string id) => Build(r, id, null);

	public static CWikiPage? Build(CWikiRecord r, string id, CWikiAccess? access)
	{
		if (id.Length == 0)
		{
			return Index(r, access);
		}
		if (id.Length == 4 && int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out int year))
		{
			return Year(r, year, access);
		}
		return Country(r, id.ToUpperInvariant(), access);
	}

	private static CWikiPage Page(CWikiRecord r, string id, string title)
	{
		CWikiWords w = r.Words;
		var page = new CWikiPage(Address(id), title)
		{
			Kind = w.Text("WIKI_KIND_RECORDS", "List"),		};
		return page;
	}

	// ---- A year's leaders ---------------------------------------------------------------------------------------------

	private static CWikiPage? Year(CWikiRecord r, int year, CWikiAccess? access)
	{
		(int first, int last) = CWikiYearPage.Years(r);
		if (year < first || year > last)
		{
			return null;
		}
		bool restricted = access is { FullAccess: false };
		CWikiWords w = r.Words;
		CWikiRecordBook book = r.Book;
		string label = year.ToString(CultureInfo.InvariantCulture);
		CWikiPage page = Page(r, label, YearTitle(w, year));
		page.Hatnotes.Add(w.Runs("WIKI_RECORDS_YEAR_HATNOTE", "For what happened in the year, see $YEAR$.", ("YEAR", new List<CWikiRun> { new(label, CWikiAddress.OfYear(year)) })));
		var near = new List<CWikiRun>();
		if (year > first)
		{
			near.Add(new CWikiRun("← " + YearTitle(w, year - 1), Address((year - 1).ToString(CultureInfo.InvariantCulture))));
		}
		if (year < last)
		{
			if (near.Count > 0)
			{
				near.Add(CWikiRun.Plain(" · "));
			}
			near.Add(new CWikiRun(YearTitle(w, year + 1) + " →", Address((year + 1).ToString(CultureInfo.InvariantCulture))));
		}
		if (near.Count > 0)
		{
			page.Hatnotes.Add(near);
		}
		int battles = r.AllBattles().Count(b => book.YearOf(b) == year && (!restricted || access!.IsBattleVisible(b)));
		page.Lead.AddRange(Plain(battles == 0
			? w.Text("WIKI_RECORDS_YEAR_NONE", "No battle began in $YEAR$.", ("YEAR", label))
			: w.Text(year == last ? "WIKI_RECORDS_YEAR_LEAD_NOW" : "WIKI_RECORDS_YEAR_LEAD",
				year == last ? "The commanders, units and countries that have won the most battles and cost the enemy the most men in the $N$ begun in $YEAR$ so far."
					: "The commanders, units and countries that won the most battles and cost the enemy the most men in the $N$ begun in $YEAR$.",
				("N", w.Counted(battles, "WIKI_N_BATTLES", "battle", "battles")), ("YEAR", label))));
		if (battles == 0)
		{
			return page;
		}
		var groups = new (char Kind, int Group, string Heading, bool Men)[]
		{
			// A commander's enemy men are his whole side's, every unit in his engagements: no board ranks commanders by them.
			('L', (int)ELeaderType.Land, w.Text("WIKI_RECORDS_ARMY_COMMANDERS", "Army commanders"), false),
			('L', (int)ELeaderType.Sea, w.Text("WIKI_RECORDS_NAVAL_COMMANDERS", "Naval commanders"), false),
			('L', (int)ELeaderType.Air, w.Text("WIKI_RECORDS_AIR_COMMANDERS", "Air commanders"), false),
			('U', CWikiRecordBook.LandUnits, w.Text("WIKI_RECORDS_LAND_UNITS", "Army units"), true),
			('U', CWikiRecordBook.Fleets, w.Text("WIKI_RECORDS_FLEETS", "Fleets"), false),
			('U', CWikiRecordBook.AirUnits, w.Text("WIKI_RECORDS_AIR_UNITS", "Air units"), false),
			('C', 0, w.Text("WIKI_RECORDS_COUNTRIES", "Countries"), true),
		};
		foreach ((char kind, int group, string heading, bool men) in groups)
		{
			List<(string Id, CWikiCareerYear Line)> lines;
			if (!restricted)
			{
				lines = book.YearLines(kind, group, year).ToList();
			}
			else if (kind == 'L')
			{
				lines = new List<(string, CWikiCareerYear)>();
				foreach (int id in book.Leaders())
				{
					if (!access!.IsLeaderVisible(id) || !r.State.Leaders.TryGetValue(id, out var l) || (int)l.Type != group)
					{
						continue;
					}
					var bouts = book.LeaderBouts(id).Where(b => book.YearOf(b.Battle) == year && access.BattleAccess(b.Battle) == EWikiBattleAccess.Full).ToList();
					if (bouts.Count > 0)
					{
						lines.Add((id.ToString(CultureInfo.InvariantCulture), book.Whole(bouts, leader: true, men: true)));
					}
				}
			}
			else if (kind == 'U')
			{
				lines = new List<(string, CWikiCareerYear)>();
				foreach (int id in book.Units())
				{
					if (!access!.IsUnitKnown(id) || book.GroupOf(id) != group)
					{
						continue;
					}
					bool fullOwner = access.HasFullCountryAccess(UnitCountry(r, id));
					var bouts = book.UnitBouts(id).Where(b => book.YearOf(b.Battle) == year && (fullOwner || access.BattleAccess(b.Battle) == EWikiBattleAccess.Full)).ToList();
					if (bouts.Count > 0)
					{
						lines.Add((id.ToString(CultureInfo.InvariantCulture), book.Whole(bouts, leader: false, men: true)));
					}
				}
			}
			else
			{
				lines = new List<(string, CWikiCareerYear)>();
				foreach (string tag in book.Countries())
				{
					var bouts = book.CountryBouts(tag).Where(b => book.YearOf(b.Battle) == year && access!.BattleAccess(b.Battle) == EWikiBattleAccess.Full).ToList();
					if (bouts.Count > 0)
					{
						lines.Add((tag, Whole(bouts)));
					}
				}
			}
			if (lines.Count == 0)
			{
				continue;
			}
			var section = new CWikiSection(heading);
			Board(r, section, kind, w.Text("WIKI_RECORDS_MOST_WON", "Most battles won"), lines.Select(l => (l.Id, (long)l.Line.Won, l.Line.Battles)).ToList(),
				w.Text("WIKI_COL_WON", "Won"));
			if (men)
			{
				Board(r, section, kind, w.Text("WIKI_RECORDS_MOST_ENEMY_MEN", "Most enemy men lost"), lines.Select(l => (l.Id, l.Line.EnemyMen, l.Line.Battles)).ToList(),
					w.Text("WIKI_COL_ENEMY_MEN_LOST", "Enemy men lost"));
			}
			if (section.Blocks.Count > 0)
			{
				page.Sections.Add(section);
			}
		}
		if (page.Sections.Count > 0)
		{
			// The rule of every ranking on the page, beside the first one's heading.
			page.Sections[0].Explain(w.Text("WIKI_NOTE_RECORDS_YEAR",
				"A battle is counted in the year it began. A commander's battles are those he led a side in or a unit under him fought in; commanders are not ranked by enemy men lost, which are their whole side's. A unit's enemy men lost are the men the enemy lost to its fire in land battles; a country's, the men the other camp lost in the battles it fought. A point of a brigade's strength is a hundred men. Places are shared by ties, and those tied for the tenth are listed too."));
		}
		return page;
	}

	/// <summary>
	/// A leaderboard under a subheading: the first <see cref="Places"/> places by a figure - more than nothing - each with its
	/// place, ties sharing one ("1, 2, 2, 4"), those tied for the last place listed too, to <see cref="Rows"/> rows.
	/// </summary>
	private static void Board(CWikiRecord r, CWikiSection section, char kind, string title, List<(string Id, long Figure, int Battles)> lines, string header)
	{
		CWikiWords w = r.Words;
		var ranked = lines.Where(l => l.Figure > 0).OrderByDescending(l => l.Figure).ThenBy(l => CWikiRivals.Name(r, kind, l.Id), StringComparer.InvariantCulture).ToList();
		if (ranked.Count == 0)
		{
			return;
		}
		var table = new CWikiTable { Fit = true };
		table.Columns.Add((w.Text("WIKI_COL_PLACE", "#"), true));
		table.Columns.Add((kind == 'C' ? w.Text("WIKI_COL_COUNTRY", "Country") : kind == 'L' ? w.Text("WIKI_COL_COMMANDER", "Commander") : w.Text("WIKI_COL_UNIT", "Unit"), false));
		if (kind != 'C')
		{
			table.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
		}
		table.Columns.Add((header, true));
		table.Columns.Add((w.Text("WIKI_COL_BATTLES", "Battles"), true));
		int place = 0;
		for (int i = 0; i < ranked.Count && i < Rows; i++)
		{
			if (i == 0 || ranked[i].Figure != ranked[i - 1].Figure)
			{
				place = i + 1;
			}
			if (place > Places)
			{
				break;
			}
			var cells = new List<List<CWikiRun>> { Plain(place.ToString(CultureInfo.InvariantCulture)), CWikiRivals.Link(r, kind, ranked[i].Id) };
			if (kind != 'C')
			{
				cells.Add(Flag(r, kind == 'L' ? LeaderCountry(r, int.Parse(ranked[i].Id, CultureInfo.InvariantCulture)) : UnitCountry(r, int.Parse(ranked[i].Id, CultureInfo.InvariantCulture))));
			}
			cells.Add(Plain(CWikiWords.Figure(ranked[i].Figure)));
			cells.Add(Plain(CWikiWords.Figure(ranked[i].Battles)));
			table.Rows.Add((cells, false));
		}
		section.Blocks.Add(new CWikiBlock { Subheading = title, Table = table });
	}

	private static List<CWikiRun> Flag(CWikiRecord r, string tag) =>
		tag.Length == 0 ? Plain("–") : new() { new CWikiRun(r.Country(tag), new CWikiAddress(EWikiKind.Country, tag), Flag: tag, FlagOnly: true) };

	/// <summary>A commander's country, as the game holds him; none for one it no longer holds.</summary>
	public static string LeaderCountry(CWikiRecord r, int leader) => CWikiAsOf.LeaderCountry(r, leader);

	/// <summary>
	/// Whether a commander ('L') has left service, a unit ('U') is gone or a country ('C') was annexed, as the record
	/// read holds it: a run still open at its end is then not "present" but over with its last battle.
	/// </summary>
	public static bool Gone(CWikiRecord r, char kind, int id)
	{
		CPlaythroughTable table = r.T(kind == 'L' ? "leader_left" : "unit_removed");
		return table.Where(CWikiRecord.C(table, kind == 'L' ? "leader" : "unit"), id).Any();
	}

	/// <summary>Whether a country is gone, annexed: as <see cref="Gone(CWikiRecord, char, int)"/> for a country.</summary>
	public static bool Gone(CWikiRecord r, string tag) => r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(tag)) is not null
		&& CWikiLifetime.Ended(r, tag) >= 0;

	/// <summary>A unit's country: the last the record told it passing to, else the one it was made for.</summary>
	public static string UnitCountry(CWikiRecord r, int unit)
	{
		CPlaythroughTable owners = r.T("unit_owner"), created = r.T("unit_created");
		int handed = owners.Where(CWikiRecord.C(owners, "unit"), unit).LastOrDefault(-1);
		if (handed >= 0)
		{
			return r.Text(owners[handed, CWikiRecord.C(owners, "to")]);
		}
		int made = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
		return made >= 0 ? r.Text(created[made, CWikiRecord.C(created, "owner")]) : "";
	}

	// ---- The index ----------------------------------------------------------------------------------------------------

	private static CWikiPage Index(CWikiRecord r, CWikiAccess? access)
	{
		bool restricted = access is { FullAccess: false };
		CWikiWords w = r.Words;
		CWikiRecordBook book = r.Book;
		CWikiPage page = Page(r, "", IndexTitle(w));
		page.Lead.AddRange(Plain(w.Text("WIKI_RECORDS_LEAD",
			"The record book of this playthrough: the commanders, units and countries that have won the most battles and cost the enemy the most men, over the whole of it and in each year, and each country's own records.")));

		var years = new CWikiSection(w.Text("WIKI_RECORDS_BY_YEAR", "By year"));
		(int first, int last) = CWikiYearPage.Years(r);
		var links = new List<CWikiRun>();
		for (int year = first; year <= last; year++)
		{
			if (links.Count > 0)
			{
				links.Add(CWikiRun.Plain(" · "));
			}
			links.Add(new CWikiRun(year.ToString(CultureInfo.InvariantCulture), Address(year.ToString(CultureInfo.InvariantCulture))));
		}
		years.Text(links);
		page.Sections.Add(years);

		IReadOnlyList<CWikiBout> LeaderBouts(int id) => restricted
			? book.LeaderBouts(id).Where(b => access!.BattleAccess(b.Battle) == EWikiBattleAccess.Full).ToList()
			: book.LeaderBouts(id);
		IReadOnlyList<CWikiBout> UnitBouts(int id) => restricted
			? book.UnitBouts(id).Where(b => access!.BattleAccess(b.Battle) == EWikiBattleAccess.Full || access.HasFullCountryAccess(UnitCountry(r, id))).ToList()
			: book.UnitBouts(id);

		// The whole playthrough's leaders, each career's whole as its page counts it.
		var careers = new CWikiSection(w.Text("WIKI_RECORDS_CAREERS_SINCE", "Since $START$", ("START", w.Date(r.Began))));
		var leaders = book.Leaders().Where(id => !restricted || access!.IsLeaderVisible(id))
			.Select(id => (Id: id, Whole: book.Whole(LeaderBouts(id), leader: true, men: true))).ToList();
		Board(r, careers, 'L', w.Text("WIKI_RECORDS_LEADERS_WON", "Commanders: most battles won"),
			leaders.Select(l => (l.Id.ToString(CultureInfo.InvariantCulture), (long)l.Whole.Won, l.Whole.Battles)).ToList(), w.Text("WIKI_COL_WON", "Won"));
		var units = book.Units().Where(u => book.GroupOf(u) == CWikiRecordBook.LandUnits && (!restricted || access!.IsUnitKnown(u)))
			.Select(id => (Id: id, Whole: book.Whole(UnitBouts(id), leader: false, men: true))).ToList();
		Board(r, careers, 'U', w.Text("WIKI_RECORDS_UNITS_WON", "Army units: most battles won"),
			units.Select(u => (u.Id.ToString(CultureInfo.InvariantCulture), (long)u.Whole.Won, u.Whole.Battles)).ToList(), w.Text("WIKI_COL_WON", "Won"));
		Board(r, careers, 'U', w.Text("WIKI_RECORDS_UNITS_MEN", "Army units: most enemy men lost"),
			units.Select(u => (u.Id.ToString(CultureInfo.InvariantCulture), u.Whole.EnemyMen, u.Whole.Battles)).ToList(), w.Text("WIKI_COL_ENEMY_MEN_LOST", "Enemy men lost"));
		// The longest runs of victories, a commander's or a unit's, the present ones marked.
		var runs = book.Leaders().Where(id => !restricted || access!.IsLeaderVisible(id)).Select(id => ('L', id, CWikiRecordBook.Streaks(LeaderBouts(id))))
			.Concat(book.Units().Where(id => !restricted || access!.IsUnitKnown(id)).Select(id => ('U', id, CWikiRecordBook.Streaks(UnitBouts(id)))))
			.SelectMany(x => x.Item3.Where(s => s.Winning && s.Length >= CWikiCareer.StreakTold).Select(s => (Kind: x.Item1, Id: x.Item2, Streak: s)))
			.OrderByDescending(x => x.Streak.Length).ThenBy(x => r.Eng(x.Streak.First).Start).ThenBy(x => x.Id).ToList();
		if (runs.Count > 0)
		{
			var table = new CWikiTable { Fit = true };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_PLACE", "#"), true), (w.Text("WIKI_COL_NAME", "Name"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false),
				(w.Text("WIKI_COL_VICTORIES", "Victories"), true), (w.Text("WIKI_COL_FROM", "From"), false), (w.Text("WIKI_COL_TO", "To"), false) });
			int place = 0;
			for (int i = 0; i < runs.Count && i < Rows; i++)
			{
				if (i == 0 || runs[i].Streak.Length != runs[i - 1].Streak.Length)
				{
					place = i + 1;
				}
				if (place > Places)
				{
					break;
				}
				(char kind, int id, CWikiStreak s) = runs[i];
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Plain(place.ToString(CultureInfo.InvariantCulture)), CWikiRivals.Link(r, kind, id.ToString(CultureInfo.InvariantCulture)),
					Flag(r, kind == 'L' ? LeaderCountry(r, id) : UnitCountry(r, id)), Plain(CWikiWords.Figure(s.Length)),
					Battle(r, s.First),
					s.EndedBy == 0 && !Gone(r, kind, id) ? new() { new CWikiRun(w.Text("WIKI_PRESENT", "present"), Muted: true) } : Battle(r, s.Last),
				}, false));
			}
			careers.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_RECORDS_STREAKS", "Longest runs of victories"), Table = table });
		}
		if (careers.Blocks.Count > 0)
		{
			careers.Explain(w.Text("WIKI_NOTE_RECORDS_CAREERS",
				"Each career whole, as its page counts it. A run of victories is counted among the battles over, in the order they ended: a defeat ends it, and a battle not decided neither adds to it nor ends it. Places are shared by ties, and those tied for the tenth are listed too."));
			page.Sections.Add(careers);
		}

		// Each country's records, those that fought the most battles first.
		var countries = book.Countries()
			.Select(tag => (Tag: tag, Battles: restricted ? book.CountryBouts(tag).Count(b => access!.IsBattleVisible(b.Battle)) : book.CountryBouts(tag).Count))
			.Where(c => c.Battles > 0)
			.OrderByDescending(c => c.Battles)
			.ThenBy(c => r.Country(c.Tag), StringComparer.InvariantCulture).ToList();
		if (countries.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_RECORDS_BY_COUNTRY", "By country"));
			var list = new CWikiList { Cap = 25 };
			foreach ((string tag, int count) in countries)
			{
				list.Items.Add(Join(new List<CWikiRun> { new(CountryTitle(r, tag), Address(tag), Flag: tag) },
					Plain(" (" + w.Counted(count, "WIKI_N_BATTLES", "battle", "battles") + ")")));
			}
			section.Blocks.Add(new CWikiBlock { List = list });
			page.Sections.Add(section);
		}
		return page;
	}

	// ---- A country's records ------------------------------------------------------------------------------------------

	private static CWikiPage? Country(CWikiRecord r, string tag, CWikiAccess? access)
	{
		if (r.State.Country(new CCountryTag(tag)) is null)
		{
			return null;
		}
		bool restricted = access is { FullAccess: false };
		CWikiWords w = r.Words;
		CWikiRecordBook book = r.Book;
		IReadOnlyList<CWikiBout> bouts = restricted
			? book.CountryBouts(tag).Where(b => access!.BattleAccess(b.Battle) == EWikiBattleAccess.Full).ToList()
			: book.CountryBouts(tag);
		CWikiPage page = Page(r, tag, CountryTitle(r, tag));
		page.Hatnotes.Add(w.Runs("WIKI_RECORDS_COUNTRY_HATNOTE", "For the country, see $C$.", ("C", CWikiLinks.Country(r, tag))));
		if (bouts.Count == 0)
		{
			page.Lead.AddRange(Capitalised(Join(Prose(r, tag), Plain(" " + w.Text("WIKI_RECORDS_COUNTRY_NONE_SINCE", "has fought no battle since $START$.", ("START", w.Date(r.Began)))))));
			return page;
		}
		CWikiCareerYear whole = Whole(bouts);
		page.Lead.AddRange(Capitalised(Join(Prose(r, tag), Plain(" " + w.Text("WIKI_RECORDS_COUNTRY_LEAD_SINCE",
			"has fought $N$ since $START$, winning $W$ and losing $L$. Its records are those of the battles it stood in a camp of, a battle of coalitions counted for each country in it.",
			("N", w.Counted(bouts.Count, "WIKI_N_BATTLES", "battle", "battles")), ("START", w.Date(r.Began)), ("W", w.CountNone(whole.Won)), ("L", w.CountNone(whole.Lost)))))));

		// Year by year, the year's most of any country in bold.
		var table = new CWikiTable { Fit = true };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_YEAR", "Year"), false), (w.Text("WIKI_COL_BATTLES", "Battles"), true), (w.Text("WIKI_COL_WON", "Won"), true),
			(w.Text("WIKI_COL_LOST", "Lost"), true), (w.Text("WIKI_COL_MEN_LOST", "Men lost"), true), (w.Text("WIKI_COL_ENEMY_MEN_LOST", "Enemy men lost"), true) });
		IEnumerable<CWikiCareerYear> countryYears = restricted
			? bouts.GroupBy(b => book.YearOf(b.Battle)).OrderBy(g => g.Key).Select(g => Whole(g.ToList(), g.Key))
			: book.CountryYears(tag);
		foreach (CWikiCareerYear y in countryYears)
		{
			(int Battles, int Won, long EnemyMen) best = restricted ? (-1, -1, -1L) : book.Best('C', 0, y.Year);
			table.Rows.Add((new List<List<CWikiRun>>
			{
				new() { new CWikiRun(y.Year.ToString(CultureInfo.InvariantCulture), Address(y.Year.ToString(CultureInfo.InvariantCulture))) },
				CWikiCareer.Cell(y.Battles, best.Battles), CWikiCareer.Cell(y.Won, best.Won), CWikiCareer.Cell(y.Lost, -1), CWikiCareer.Cell(y.MenLost, -1),
				CWikiCareer.Cell(y.EnemyMen, best.EnemyMen),
			}, false));
		}
		table.Rows.Add((new List<List<CWikiRun>>
		{
			Plain(w.Text("WIKI_TOTAL", "Total")), CWikiCareer.Cell(whole.Battles, -1), CWikiCareer.Cell(whole.Won, -1), CWikiCareer.Cell(whole.Lost, -1),
			CWikiCareer.Cell(whole.MenLost, -1), CWikiCareer.Cell(whole.EnemyMen, -1),
		}, true));
		var years = new CWikiSection(w.Text("WIKI_STAT_YEAR_BY_YEAR", "Year by year"));
		years.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_RECORDS_COUNTRY_YEARS",
			"A battle is counted in the year it began. Men lost: its army's, in battle and under air attack; enemy men lost: those of the countries of the other camp in the same battles. A point of a brigade's strength is a hundred men. Bold: the most of any country that year; a tie is bold for each.") });
		page.Sections.Add(years);

		// Its records: a table of what, who or which, how much and when.
		var records = new CWikiTable { Fit = true };
		records.Columns.AddRange(new[] { (w.Text("WIKI_COL_RECORD", "Record"), false), (w.Text("WIKI_COL_HOLDER", "Holder"), false),
			(w.Text("WIKI_COL_FIGURE", "Figure"), true), (w.Text("WIKI_COL_DATES", "Dates"), false) });
		void Row(string what, List<CWikiRun> holder, string figure, string dates) =>
			records.Rows.Add((new List<List<CWikiRun>> { Plain(what), holder, Plain(figure), Plain(dates) }, false));
		// A figure in a cell, in figures and with its noun: "1 battle", "12,345 men".
		string Of(long n, string key, string one, string many) => n == 1
			? w.Text(key + "_CELL_ONE", "1 " + one)
			: w.Text(key + "_CELL", "$N$ " + many, ("N", CWikiWords.Figure(n)));
		var over = bouts.Where(b => b.Over).ToList();
		if (over.Where(b => b.Result > 0 && b.EnemyMen > 0).OrderByDescending(b => b.EnemyMen).ThenBy(b => b.Start).FirstOrDefault() is { } largest)
		{
			Row(w.Text("WIKI_RECORD_LARGEST_VICTORY", "Largest victory"), Battle(r, largest.Battle),
				Of(largest.EnemyMen, "WIKI_N_ENEMY_MEN", "enemy man lost", "enemy men lost"), r.BattleDates(largest.Battle));
		}
		if (over.Where(b => b.MenLost > 0).OrderByDescending(b => b.MenLost).ThenBy(b => b.Start).FirstOrDefault() is { } costliest)
		{
			Row(w.Text("WIKI_RECORD_COSTLIEST", "Costliest battle"), Battle(r, costliest.Battle),
				Of(costliest.MenLost, "WIKI_N_MEN_LOST", "man lost", "men lost"), r.BattleDates(costliest.Battle));
		}
		if (over.Count > 0)
		{
			CWikiBout longest = over.OrderByDescending(b => r.BattleDays(b.Battle)).ThenBy(b => b.Start).First();
			Row(w.Text("WIKI_RECORD_LONGEST_BATTLE", "Longest battle"), Battle(r, longest.Battle),
				Of(r.BattleDays(longest.Battle), "WIKI_N_DAYS", "day", "days"), r.BattleDates(longest.Battle));
		}
		var streaks = CWikiRecordBook.Streaks(bouts);
		bool gone = Gone(r, tag);
		foreach (bool winning in new[] { true, false })
		{
			if (streaks.Where(s => s.Winning == winning).OrderByDescending(s => s.Length).FirstOrDefault() is { Length: >= CWikiCareer.StreakTold } s)
			{
				Row(winning ? w.Text("WIKI_RECORD_RUN_WON", "Longest run of victories") : w.Text("WIKI_RECORD_RUN_LOST", "Longest run of defeats"),
					Join(Battle(r, s.First), Plain(" – "), Battle(r, s.Last)), Of(s.Length, "WIKI_N_BATTLES", "battle", "battles"),
					s.EndedBy == 0 && !gone ? w.OpenSpan(r.Eng(s.First).Start, cell: true) : w.ShortSpan(r.Eng(s.First).Start, r.BattleEnd(s.Last)));
			}
		}
		var leaders = book.Leaders().Where(id => LeaderCountry(r, id) == tag && (!restricted || access!.IsLeaderVisible(id)))
			.Select(id => (Id: id, Whole: book.Whole(restricted ? book.LeaderBouts(id).Where(b => access!.BattleAccess(b.Battle) == EWikiBattleAccess.Full).ToList() : book.LeaderBouts(id), leader: true, men: true))).ToList();
		if (leaders.Where(l => l.Whole.Won > 0).OrderByDescending(l => l.Whole.Won).ThenBy(l => l.Id).FirstOrDefault() is { Id: > 0 } mostWon)
		{
			Row(w.Text("WIKI_RECORD_COMMANDER_WON", "Most battles won by a commander"), Leader(r, mostWon.Id),
				Of(mostWon.Whole.Won, "WIKI_N_BATTLES", "battle", "battles"), "");
		}
		var units = book.Units().Where(id => book.GroupOf(id) == CWikiRecordBook.LandUnits && UnitCountry(r, id) == tag && (!restricted || access!.IsUnitKnown(id)))
			.Select(id => (Id: id, Whole: book.Whole(restricted ? book.UnitBouts(id).Where(b => access!.BattleAccess(b.Battle) == EWikiBattleAccess.Full || access.HasFullCountryAccess(tag)).ToList() : book.UnitBouts(id), leader: false, men: true))).ToList();
		if (units.Where(u => u.Whole.EnemyMen > 0).OrderByDescending(u => u.Whole.EnemyMen).ThenBy(u => u.Id).FirstOrDefault() is { Id: > 0 } mostMen)
		{
			Row(w.Text("WIKI_RECORD_UNIT_MEN", "Most enemy men lost to a unit's fire"), Unit(r, mostMen.Id),
				Of(mostMen.Whole.EnemyMen, "WIKI_N_MEN", "man", "men"), "");
		}
		if (records.Rows.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_SECTION_RECORDS", "Records"));
			section.Blocks.Add(new CWikiBlock { Table = records, Hint = w.Text("WIKI_NOTE_RECORDS_COUNTRY",
				"Of the battles over. Largest victory: by the men the other camp lost; costliest battle: by the men its army lost; a battle's days are counted as its dates give them. A run is counted in the order the battles ended: a battle lost ends a run of victories, one won a run of defeats, and one not decided neither adds to a run nor ends it. A commander is the country's as the game holds him now, a unit as the record last told its owner; their figures are their pages'. A tie goes to the first.") });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>A country's battles whole: their count, won and lost, and the men either camp lost, summed exact and rounded once.</summary>
	private static CWikiCareerYear Whole(IReadOnlyList<CWikiBout> bouts, int year = 0) => new()
	{
		Year = year, Battles = bouts.Count, Won = bouts.Count(b => b.Result > 0), Lost = bouts.Count(b => b.Result < 0),
		MenLost = CWikiRecord.Men(bouts.Sum(b => b.LostRaw)), EnemyMen = CWikiRecord.Men(bouts.Sum(b => b.EnemyRaw)),
	};
}
