using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Notes;

/// <summary>
/// <c>{{figure|…}}</c> in a page of the player's notes (<c>docs/mechanics/wiki.md</c>, section 8.1): one figure from the
/// record, read by the rule of the page of the Wiki's that states it and in its words - exact for what the words claim, or
/// not given. A small set, each written in the spec before it is offered: a country's losses in a year, a battle's
/// casualties, a country's losses in a war, a country's industry and manpower in the last month counted, and a battle's
/// length.
/// </summary>
public static class CWikiFigures
{
	/// <summary>
	/// The figure the template's words ask for - <paramref name="args"/> after the template's name, its day taken out - read
	/// from the record as of <paramref name="day"/> (0 as it stands): its runs, or why it cannot be given.
	/// </summary>
	public static (List<CWikiRun>? Runs, string? Why) Figure(CWikiTextSource source, IReadOnlyList<string> args, int day)
	{
		CWikiWords w = source.Words;
		if (args.Count == 0)
		{
			return (null, w.Text("WIKI_TEXT_FIGURE_WHICH", "Say which figure: losses, casualties, war losses, ic, manpower or days."));
		}
		string name = CWikiTemplates.Name(args[0]);
		string Arg(int i) => i < args.Count ? args[i].Trim() : "";
		// The figure's subject - the country, battle or war it is of - whose own page says the same figure: under the
		// Wiki's fog of war the record is read no later than the day the reader sees that page at, and a subject the
		// reader has no page of is told as one the record does not hold (section 10).
		CWikiAddress? subject = name switch
		{
			"losses" or "ic" or "manpower" => new CWikiAddress(EWikiKind.Country, Arg(1).ToUpperInvariant()),
			"casualties" or "days" => new CWikiAddress(EWikiKind.Battle, Arg(1)),
			"war losses" => new CWikiAddress(EWikiKind.War, Arg(1)),
			_ => null,
		};
		if (subject is { } hidden && source.Hidden(hidden))
		{
			return (null, hidden.Kind switch
			{
				EWikiKind.Battle => w.Text("WIKI_TEXT_NO_BATTLE", "The record holds no battle of this number."),
				EWikiKind.War => w.Text("WIKI_TEXT_NO_WAR", "The record holds no war of this number."),
				_ => w.Text("WIKI_TEXT_NO_COUNTRY", "The record never named this country."),
			});
		}
		CWikiRecord? read = subject is { } of ? source.RecordOf(of, day) : source.Record?.Invoke(day > 0 && day < source.Today ? day : 0);
		if (read is not { } r)
		{
			return (null, w.Text("WIKI_TEXT_NO_RECORD", "There is no record to read the figure from."));
		}
		return name switch
		{
			"losses" => Losses(r, Arg(1).ToUpperInvariant(), Arg(2)),
			"casualties" => Casualties(r, Arg(1), Arg(2).ToUpperInvariant()),
			"war losses" => WarLosses(r, Arg(1), Arg(2).ToUpperInvariant()),
			"ic" => Month(r, Arg(1).ToUpperInvariant(), "ic"),
			"manpower" => Month(r, Arg(1).ToUpperInvariant(), "manpower"),
			"days" => Days(r, Arg(1)),
			_ => (null, w.Text("WIKI_TEXT_FIGURE_UNKNOWN", "There is no figure of this name: losses, casualties, war losses, ic, manpower or days.")),
		};
	}

	private static List<CWikiRun> Says(string text) => new() { CWikiRun.Plain(text) };

	/// <summary>Whether the record ever named a country: a text of its tag.</summary>
	private static bool Named(CWikiRecord r, string tag) => tag.Length > 0 && r.Record.Texts.Find(tag) != 0;

	/// <summary>
	/// The men a country's divisions lost in a year, war and peace and every cause, as its page's "Losses by cause" counts
	/// them: each month's row of the record, written at the month's end. A year not over by the day read says the months
	/// counted; one the record began in, the day it began.
	/// </summary>
	private static (List<CWikiRun>?, string?) Losses(CWikiRecord r, string tag, string yearText)
	{
		CWikiWords w = r.Words;
		if (!Named(r, tag))
		{
			return (null, w.Text("WIKI_TEXT_NO_COUNTRY", "The record never named this country."));
		}
		if (!int.TryParse(yearText, NumberStyles.None, CultureInfo.InvariantCulture, out int year) || year < 1 || year > 9999)
		{
			return (null, w.Text("WIKI_TEXT_FIGURE_YEAR", "Give the year as a number: {{figure|losses|GER|1941}}."));
		}
		long from = CWikiRecord.HourOf(new CDate(year, 1, 1)), to = CWikiRecord.HourOf(new CDate(year + 1, 1, 1)) - 1;
		if (to < r.Began || from > r.Now)
		{
			return (null, w.Text("WIKI_TEXT_FIGURE_NO_YEAR", "The record holds nothing of this year."));
		}
		long men = CWikiRecord.Men(r.LossesByCause(new[] { tag }, from, to, r.IsDivision).Values.Sum());
		var runs = Says(w.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(men))));
		var asides = new List<string>();
		if (from < r.Began)
		{
			asides.Add(w.Text("WIKI_TEXT_FIGURE_FROM", "from $DATE$", ("DATE", w.Date(r.Began))));
		}
		if (to > r.Now)
		{
			// A month's losses are written at its end: the months counted are those before the one under way.
			CDate now = r.Today;
			var last = now.Month == 1 ? new CDate(now.Year - 1, 12, 1) : new CDate(now.Year, now.Month - 1, 1);
			asides.Add(last.Year < year
				? w.Text("WIKI_TEXT_FIGURE_NO_MONTH", "no month of it counted yet")
				: w.Text("WIKI_TEXT_FIGURE_TO_END", "to the end of $MONTH$", ("MONTH", CWikiWords.MonthYear(w, CWikiRecord.HourOf(last)))));
		}
		if (asides.Count > 0)
		{
			runs.Add(new CWikiRun(" (" + string.Join(", ", asides) + ")", Muted: true));
		}
		return (runs, null);
	}

	/// <summary>
	/// The men lost on land in a battle, as its lists of battles count them - both sides, or one country's; a dash for a
	/// battle still being fought on the past day read, whose losses the record writes as it ends.
	/// </summary>
	private static (List<CWikiRun>?, string?) Casualties(CWikiRecord r, string battleText, string tag)
	{
		CWikiWords w = r.Words;
		if (!int.TryParse(battleText, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || !r.IsEngagement(number))
		{
			return (null, w.Text("WIKI_TEXT_NO_BATTLE", "The record holds no battle of this number."));
		}
		int battle = r.BattleOf(number);
		if (r.Eng(battle).Kind != ECombatKind.Land)
		{
			return (null, w.Text("WIKI_TEXT_FIGURE_NOT_LAND", "This battle was not fought on land: its losses are not men."));
		}
		if (tag.Length > 0 && !r.CampCountries(battle, 1).Concat(r.CampCountries(battle, 2)).Contains(tag, StringComparer.Ordinal))
		{
			return (null, w.Text("WIKI_TEXT_FIGURE_NOT_IN_BATTLE", "This country did not fight in this battle."));
		}
		if (r.LossesOpen(battle))
		{
			return (new List<CWikiRun> { CWikiRun.Plain("–") }, null);
		}
		long men = tag.Length == 0 ? r.LandMenLost(battle) : CWikiRecord.Men(r.EngagementsOf(battle).Sum(n => r.StrengthLostIn(n, tag)));
		return (Says(w.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(men)))), null);
	}

	/// <summary>The men a country lost in a war's land engagements, as the war's casualties give them.</summary>
	private static (List<CWikiRun>?, string?) WarLosses(CWikiRecord r, string warText, string tag)
	{
		CWikiWords w = r.Words;
		if (!int.TryParse(warText, NumberStyles.None, CultureInfo.InvariantCulture, out int war) || war < 1 || war > r.State.Wars.Count)
		{
			return (null, w.Text("WIKI_TEXT_NO_WAR", "The record holds no war of this number."));
		}
		if (!r.WarMembers(war).ContainsKey(tag) && !r.WarLosses(war).ContainsKey(tag))
		{
			return (null, w.Text("WIKI_TEXT_FIGURE_NOT_IN_WAR", "This country took no part in this war."));
		}
		long men = r.WarLosses(war).TryGetValue(tag, out CWikiLosses? losses) ? losses.Men : 0;
		return (Says(w.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(men)))), null);
	}

	/// <summary>
	/// A country's industrial capacity or manpower on the first of the record's last month counted by the day read, with
	/// that month's date, as its figures beside the world's give them.
	/// </summary>
	private static (List<CWikiRun>?, string?) Month(CWikiRecord r, string tag, string column)
	{
		CWikiWords w = r.Words;
		if (!Named(r, tag))
		{
			return (null, w.Text("WIKI_TEXT_NO_COUNTRY", "The record never named this country."));
		}
		CPlaythroughTable months = r.T("country_month");
		var rows = months.Where(CWikiRecord.C(months, "country"), r.Record.Texts.Find(tag));
		if (rows.Count == 0)
		{
			return (null, w.Text("WIKI_TEXT_FIGURE_NO_MONTH_YET", "The record has counted no month of this country yet."));
		}
		int row = rows[^1];
		string value = CWikiWords.Figure(months[row, CWikiRecord.C(months, column)]), date = w.Date(months.Hours[row]);
		return (Says(column == "ic"
			? w.Text("WIKI_N_IC_ON", "$N$ IC ($DATE$)", ("N", value), ("DATE", date))
			: w.Text("WIKI_N_MEN_AVAILABLE_ON", "$N$ men available ($DATE$)", ("N", value), ("DATE", date))), null);
	}

	/// <summary>How many days a battle was fought, its first day and its last counted; none for one going on.</summary>
	private static (List<CWikiRun>?, string?) Days(CWikiRecord r, string battleText)
	{
		CWikiWords w = r.Words;
		if (!int.TryParse(battleText, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || !r.IsEngagement(number))
		{
			return (null, w.Text("WIKI_TEXT_NO_BATTLE", "The record holds no battle of this number."));
		}
		int battle = r.BattleOf(number);
		if (!r.BattleOver(battle))
		{
			return (new List<CWikiRun> { new(w.Text("WIKI_TEXT_FIGURE_GOING_ON", "still being fought"), Muted: true) }, null);
		}
		return (Says(w.Counted(r.BattleDays(battle), "WIKI_N_DAYS", "day", "days")), null);
	}
}
