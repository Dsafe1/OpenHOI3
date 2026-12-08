using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// the Wiki's words. Each phrase has a localisation key, <c>WIKI_...</c>, and the English the engine says where no
/// file gives the key - this fork's choice, against the rule that the engine words nothing (<c>docs/compatibility.md</c>,
/// the Wiki entry): a mod or a translation overrides any phrase by giving its key in its localisation. A
/// phrase's <c>$NAME$</c> marks where a figure, a name or a link goes, as the game's own localisation marks them. The
/// game's own words are used where it has them: <c>BATTLE_OF</c>, the weather's names, a country's <c>_ADJ</c>.
/// </summary>
public sealed class CWikiWords
{
	private readonly Func<string, string> _localise;
	private readonly Func<string, string>? _read;

	/// <summary>
	/// The words of a localisation; with <paramref name="read"/>, each read as it is drawn - in a Chinese game, a text held
	/// a character a byte read as its characters (<c>docs/mechanics/interface.md</c>, section 6, <i>Text of another
	/// character set</i>), which a window drawing them needs and nothing else does. Without it a word is as it is held.
	/// </summary>
	public CWikiWords(Func<string, string> localise, Func<string, string>? read = null)
	{
		_read = read;
		_localise = read is null ? localise : key => read(localise(key));
	}

	/// <summary>A text of the game's - a name, a mod's words - as it is drawn: itself where no reading was given.</summary>
	public string Read(string text) => _read is null ? text : _read(text);

	/// <summary>Whether the words are read as a Chinese game's are drawn (<see cref="Read"/>).</summary>
	public bool Reads => _read is not null;

	/// <summary>A key of the game's own localisation, as it gives it (the key itself where it has none).</summary>
	public string Game(string key) => _localise(key);

	/// <summary>Whether the game's localisation has a key.</summary>
	public bool Has(string key) => _localise(key) is { Length: > 0 } text && text != key;

	/// <summary>A phrase: the localisation's where it has the key, else the English given; its <c>$NAME$</c>s filled.</summary>
	public string Text(string key, string english, params (string Name, string Value)[] values)
	{
		string text = Has(key) ? _localise(key) : english;
		foreach ((string name, string value) in values)
		{
			text = text.Replace("$" + name + "$", value, StringComparison.Ordinal);
		}
		return text;
	}

	/// <summary>
	/// A name as an owner: <c>WIKI_POSSESSIVE</c>, "$NAME$'s" - "Germany's" - or, for a name ending in one of the endings
	/// <c>WIKI_POSSESSIVE_S_ENDINGS</c> lists a space apart ("s"), <c>WIKI_POSSESSIVE_S</c>, "$NAME$'" - "the Allies'",
	/// "the Netherlands'". The rule is English's and every part of it a key: a translation words both forms and lists its
	/// own endings, or gives the two forms alike.
	/// </summary>
	public string Possessive(string name) => EndsForPossessive(name)
		? Text("WIKI_POSSESSIVE_S", "$NAME$'", ("NAME", name)) : Text("WIKI_POSSESSIVE", "$NAME$'s", ("NAME", name));

	/// <summary>The same as runs, the name's own runs - a link - kept (<see cref="Possessive(string)"/>).</summary>
	public List<CWikiRun> Possessive(IReadOnlyList<CWikiRun> name) => EndsForPossessive(string.Concat(name.Select(r => r.Text)))
		? Runs("WIKI_POSSESSIVE_S", "$NAME$'", ("NAME", name)) : Runs("WIKI_POSSESSIVE", "$NAME$'s", ("NAME", name));

	private bool EndsForPossessive(string name) => Text("WIKI_POSSESSIVE_S_ENDINGS", "s").Split(' ', StringSplitOptions.RemoveEmptyEntries)
		.Any(ending => name.TrimEnd().EndsWith(ending, StringComparison.OrdinalIgnoreCase));

	/// <summary>A phrase as runs: its words, and at each <c>$NAME$</c> the runs given for it - a link, a flag and a name.</summary>
	public List<CWikiRun> Runs(string key, string english, params (string Name, IReadOnlyList<CWikiRun> Runs)[] values)
	{
		string text = Has(key) ? _localise(key) : english;
		var runs = new List<CWikiRun>();
		int at = 0;
		while (at < text.Length)
		{
			int open = text.IndexOf('$', at);
			int close = open < 0 ? -1 : text.IndexOf('$', open + 1);
			if (open < 0 || close < 0)
			{
				runs.Add(CWikiRun.Plain(text[at..]));
				break;
			}
			if (open > at)
			{
				runs.Add(CWikiRun.Plain(text[at..open]));
			}
			string name = text[(open + 1)..close];
			int found = Array.FindIndex(values, v => v.Name == name);
			if (found >= 0)
			{
				runs.AddRange(values[found].Runs);
			}
			else
			{
				runs.Add(CWikiRun.Plain(text[open..(close + 1)]));
			}
			at = close + 1;
		}
		return runs;
	}

	private static readonly string[] Months =
		{ "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

	public string Month(int month) => Text($"WIKI_MONTH_{month}", Months[month - 1]);

	/// <summary>A day as a page says it: "2 September 1939".</summary>
	public string Date(CDate date) => Text("WIKI_DATE", "$DAY$ $MONTH$ $YEAR$", ("DAY", date.Day.ToString(CultureInfo.InvariantCulture)),
		("MONTH", Month(date.Month)), ("YEAR", date.Year.ToString(CultureInfo.InvariantCulture)));

	public string Date(long hour) => Date(CDate.FromDayNumber((int)(hour / CGameState.HoursPerDay)));

	/// <summary>Two days as a span: "2–22 September 1939", "17 September – 7 October 1939".</summary>
	public string Span(long from, long to)
	{
		CDate a = CDate.FromDayNumber((int)(from / CGameState.HoursPerDay)), b = CDate.FromDayNumber((int)(to / CGameState.HoursPerDay));
		if (a.Equals(b))
		{
			return Date(a);
		}
		if (a.Year == b.Year && a.Month == b.Month)
		{
			return $"{a.Day}–{Date(b)}";
		}
		if (a.Year == b.Year)
		{
			return $"{a.Day} {Month(a.Month)} – {Date(b)}";
		}
		return $"{Date(a)} – {Date(b)}";
	}

	private static readonly string[] Mons = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

	/// <summary>A month's short name, for a table's cells: "Sep".</summary>
	public string ShortMonth(int month) => Text($"WIKI_MON_{month}", Mons[month - 1]);

	/// <summary>A day as a table's cell says it: "2 Sep 1939".</summary>
	public string ShortDate(long hour)
	{
		CDate d = CDate.FromDayNumber((int)(hour / CGameState.HoursPerDay));
		return $"{d.Day} {ShortMonth(d.Month)} {d.Year}";
	}

	/// <summary>Two days as a table's cell says them: "2–22 Sep 1939", "17 Sep – 7 Oct 1939", "3 Dec 1939 – 8 Jan 1940".</summary>
	public string ShortSpan(long from, long to)
	{
		CDate a = CDate.FromDayNumber((int)(from / CGameState.HoursPerDay)), b = CDate.FromDayNumber((int)(to / CGameState.HoursPerDay));
		if (a.Equals(b))
		{
			return ShortDate(from);
		}
		if (a.Year == b.Year && a.Month == b.Month)
		{
			return $"{a.Day}–{ShortDate(to)}";
		}
		if (a.Year == b.Year)
		{
			return $"{a.Day} {ShortMonth(a.Month)} – {ShortDate(to)}";
		}
		return $"{ShortDate(from)} – {ShortDate(to)}";
	}

	/// <summary>
	/// What has begun and not ended: "1 January 1936 – present", or in a table's cell "1 Jan 1936 – present". Prose says
	/// "since 1 January 1936" instead (<c>WIKI_SINCE_DATE</c>).
	/// </summary>
	public string OpenSpan(long from, bool cell = false) => Text("WIKI_OPEN_SPAN", "$FROM$ – present", ("FROM", cell ? ShortDate(from) : Date(from)));

	/// <summary>
	/// How long from one day to another, as an infobox gives a war's length: "6 years, 1 day", "3 months, 12 days" - whole
	/// years, then months, then days, on the game's calendar, each in figures and left out where nought; a month counted from
	/// a day to the same day of the next - its last day where that month is shorter. Empty for none, or a span backwards.
	/// </summary>
	public string Lasting(long from, long to)
	{
		CDate a = CDate.FromDayNumber((int)(from / CGameState.HoursPerDay)), b = CDate.FromDayNumber((int)(to / CGameState.HoursPerDay));
		if (b <= a)
		{
			return "";
		}
		// The whole months, then the days past the same day of the month after them - the month's last day where it is shorter.
		static int Length(int year, int month) => new CDate(year, month, 1).AddMonths(1).DayNumber - new CDate(year, month, 1).DayNumber;
		int whole = (b.Year - a.Year) * 12 + b.Month - a.Month - (b.Day < Math.Min(a.Day, Length(b.Year, b.Month)) ? 1 : 0);
		var month = new CDate(a.Year, a.Month, 1).AddMonths(whole);
		int length = Length(month.Year, month.Month);
		int days = b.DayNumber - new CDate(month.Year, month.Month, Math.Min(a.Day, length)).DayNumber;
		int years = whole / 12, months = whole % 12;
		string Part(int n, string key, string one, string many) => n == 1 ? Text(key + "_ONE", "$N$ " + one, ("N", "1")) : Text(key, "$N$ " + many, ("N", Figure(n)));
		var parts = new List<string>();
		if (years > 0)
		{
			parts.Add(Part(years, "WIKI_N_YEARS", "year", "years"));
		}
		if (months > 0)
		{
			parts.Add(Part(months, "WIKI_N_MONTHS", "month", "months"));
		}
		if (days > 0)
		{
			parts.Add(Part(days, "WIKI_N_DAYS", "day", "days"));
		}
		return string.Join(Text("WIKI_LASTING_BETWEEN", ", "), parts);
	}

	/// <summary>A whole number with its thousands marked: "17,900".</summary>
	public static string Figure(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

	private static readonly string[] Small = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine" };

	/// <summary>A count from zero to nine in words, a larger one in figures, as an encyclopedia writes them: "seven", "10".</summary>
	public string Count(long value) => value is >= 0 and <= 9 ? Text($"WIKI_NUMBER_{value}", Small[value]) : Figure(value);

	/// <summary>A count where nothing is "none": "none", "one", "12".</summary>
	public string CountNone(long value) => value == 0 ? Text("WIKI_NONE", "none") : Count(value);

	/// <summary>
	/// A count and its noun, singular or plural as the count asks: "one battle", "two battles", "12 battles" - each form
	/// its own key, <paramref name="key"/> and <paramref name="key"/><c>_ONE</c>, a translation's to give. With
	/// <paramref name="none"/>, nothing is "no battles".
	/// </summary>
	public string Counted(long value, string key, string one, string many, bool none = false) => value == 1
		? Text(key + "_ONE", "$N$ " + one, ("N", Count(1)))
		: Text(key, "$N$ " + many, ("N", value == 0 && none ? Text("WIKI_NUMBER_0", "no") : Count(value)));

	/// <summary>
	/// The same in figures, as an infobox gives a count: "1 warship sunk", "8 warships sunk", "1,204 warships sunk" - the
	/// keys <see cref="Counted"/>'s; with <paramref name="none"/>, nothing is still "no warships sunk".
	/// </summary>
	public string CountedFigure(long value, string key, string one, string many, bool none = false) => value == 1
		? Text(key + "_ONE", "$N$ " + one, ("N", Figure(1)))
		: Text(key, "$N$ " + many, ("N", value == 0 && none ? Text("WIKI_NUMBER_0", "no") : Figure(value)));

	/// <summary>How often: "once", "twice", "three times".</summary>
	public string Times(long value) => value switch
	{
		1 => Text("WIKI_ONCE", "once"),
		2 => Text("WIKI_TWICE", "twice"),
		_ => Text("WIKI_N_TIMES", "$N$ times", ("N", Count(value))),
	};

	/// <summary>A day and month: "4 January".</summary>
	public static string DayMonth(CWikiWords w, long hour)
	{
		var d = CWikiRecord.DateOf(hour);
		return $"{d.Day} {w.Month(d.Month)}";
	}

	/// <summary>A month and year: "March 1941".</summary>
	public static string MonthYear(CWikiWords w, long hour)
	{
		var d = CWikiRecord.DateOf(hour);
		return $"{w.Month(d.Month)} {d.Year}";
	}

	/// <summary>A text with its first letter a capital, for the start of a sentence.</summary>
	public static string Capital(string text) => text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;

	/// <summary>Words in a list: "A", "A and B", "A, B and C" - a comma between all but the last two, never "A and B and C".</summary>
	public string And(IEnumerable<string> items)
	{
		var all = items as IReadOnlyList<string> ?? new List<string>(items);
		if (all.Count <= 1)
		{
			return all.Count == 0 ? "" : all[0];
		}
		var text = new System.Text.StringBuilder();
		for (int i = 0; i < all.Count; i++)
		{
			text.Append(i == 0 ? "" : i == all.Count - 1 ? Text("WIKI_LIST_AND", " and ") : ", ").Append(all[i]);
		}
		return text.ToString();
	}

	/// <summary>
	/// A side named by its countries' words - their adjectives, or their names where two sides' adjectives are alike - each
	/// once and none empty: "German", "German and Slovak", "German and allied".
	/// </summary>
	public string Side(IEnumerable<string> words)
	{
		List<string> all = words.Where(word => word.Length > 0).Distinct().ToList();
		return all.Count == 0 ? "" : all.Count <= 2 ? string.Join(Text("WIKI_LIST_AND", " and "), all)
			: Text("WIKI_ADJ_AND_ALLIED", "$ADJ$ and allied", ("ADJ", all[0]));
	}

	/// <summary>The article before a word in English: "an" before a vowel's sound as its first letter shows it, else "a".</summary>
	public string A(string word) => word.Length > 0 && "AEIOUaeiou".Contains(word[0]) ? Text("WIKI_AN", "an") : Text("WIKI_A", "a");

	private static readonly string[] Ordinals = { "First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth", "Ninth", "Tenth" };

	/// <summary>"First", "Second" ... "Tenth", then "11th" (<see cref="Numbered"/>).</summary>
	public string Ordinal(int n) => n >= 1 && n <= Ordinals.Length ? Text($"WIKI_ORDINAL_{n}", Ordinals[n - 1]) : Numbered(n);

	/// <summary>An ordinal in figures, as a rank is written: "1st", "2nd", "11th", "23rd", "1,339th".</summary>
	public string Numbered(int n)
	{
		string suffix = (n % 100) is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
		return Text("WIKI_ORDINAL_N", "$N$" + suffix, ("N", Figure(n)));
	}

	/// <summary>Thousandths of a point to the nearest tenth, none below nought: "91.7" for 91,650.</summary>
	public static string Tenths(long thousandths) => ((Math.Max(0, thousandths) + 50) / 100 / 10.0).ToString("0.0", CultureInfo.InvariantCulture);

	/// <summary>Thousandths of a point to the tenth below, in figures: "1,212.4" for 1,212,499.</summary>
	public static string TenthsDown(long thousandths) => $"{Figure(thousandths / 1000)}.{thousandths % 1000 / 100}";

	/// <summary>Men as a short figure, rounded to the nearest: 150,950 is "151k", 1,580,000 "1.6M", 2,000,000 "2M".</summary>
	public static string Short(long value)
	{
		if (value < 10_000)
		{
			return Figure(value);
		}
		long thousands = (value + 500) / 1000;
		if (thousands < 1000)
		{
			return thousands.ToString(CultureInfo.InvariantCulture) + "k";
		}
		long tenths = (value + 50_000) / 100_000;
		return (tenths % 10 == 0 ? (tenths / 10).ToString(CultureInfo.InvariantCulture) : $"{tenths / 10}.{tenths % 10}") + "M";
	}

	/// <summary>
	/// A commander's trait by its key: the game's name for it, or the key itself where the localisation lacks it, as the
	/// game shows it - BlackICE's trait "GER_tag", localised under "german_tag", is "GER_tag", a missing localisation the
	/// mod's to see and mend (the user's word, 3 December 2026).
	/// </summary>
	public string TraitName(string key) => Has(key) ? Game(key) : key;
}
