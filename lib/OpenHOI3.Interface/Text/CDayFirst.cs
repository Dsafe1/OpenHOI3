using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using OpenHOI3.Interface.Messages;

namespace OpenHOI3.Interface.Text;

/// <summary>
/// Dates written the way the top bar writes them, the day first and no comma: <c>15 February 1936</c>. The original writes the same day
/// in half a dozen ways - "1936 Feb 15", "15 February, 1936", "15, February 1936", "February 15, 1936", "1936.2.15" -, each kept where
/// it is made; a mod's theme may have them drawn alike (<c>dates = day_first</c>, <c>docs/mechanics/uilanguage.md</c>, section 8.2).
/// A month's word stays as it stood, long or short; a month in figures becomes its name. The months are the game's own words, so
/// that "1936 men 15" is no date. A long line is the mod's prose, and left as it was written.
/// </summary>
public sealed class CDayFirst
{
	/// <summary>A line longer than this is a sentence somebody wrote, not one the game put together.</summary>
	public const int LongestLine = 160;

	private static readonly string[] Short = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
	private static readonly Regex Figures = new(@"(?<![\d.])(1[0-9]{3}|2[0-9]{3})\.(1[0-2]|0?[1-9])\.(3[01]|[12][0-9]|0?[1-9])(?![\d.]*\d)", RegexOptions.CultureInvariant);

	private readonly string[] _months;
	private readonly Regex _yearFirst;
	private readonly Regex _comma;
	private readonly Regex _monthFirst;

	public CDayFirst(Func<string, string> localise)
	{
		_months = CMessageText.Months.Select(localise).ToArray();
		// A month cut to three letters stands in some of the original's dates whatever its short word is.
		IEnumerable<string> words = _months.Concat(Short.Select(localise)).Concat(_months.Select(month => month.Length > 3 ? month[..3] : month))
			.Where(word => word.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(word => word.Length);
		string month = "(" + string.Join('|', words.Select(Regex.Escape)) + @")(?!\p{L})";
		const string day = @"(3[01]|[12][0-9]|0?[1-9])", year = @"([12][0-9]{3})(?!\d)";
		const RegexOptions options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
		_yearFirst = new Regex(@"(?<!\d)" + year + " " + month + " " + day + @"(?!\d)", options);
		_comma = new Regex(@"(?<!\d)" + day + ",? " + month + ",? " + year, options);
		// The letter of a colour's escape may stand right before it.
		_monthFirst = new Regex(@"(?<!(?<!" + CColouredText.Escape + @")\p{L})" + month + " " + day + ", " + year, options);
	}

	/// <summary>A text with every date in it written so.</summary>
	public string Written(string text)
	{
		if (!HasYear(text))
		{
			return text;
		}
		if (!text.Contains('\n'))
		{
			return Line(text);
		}
		return string.Join('\n', text.Split('\n').Select(Line));
	}

	private string Line(string line)
	{
		if (line.Length > LongestLine || !HasYear(line))
		{
			return line;
		}
		line = Figures.Replace(line, match => $"{Whole(match.Groups[3])} {_months[Whole(match.Groups[2]) - 1]} {match.Groups[1].Value}");
		line = _yearFirst.Replace(line, "$3 $2 $1");
		line = _comma.Replace(line, "$1 $2 $3");
		return _monthFirst.Replace(line, "$2 $1 $3");
	}

	private static int Whole(Group group) => int.Parse(group.Value, CultureInfo.InvariantCulture);

	/// <summary>Whether four figures stand in a row somewhere: what has no year is not looked at any closer.</summary>
	private static bool HasYear(string text)
	{
		int run = 0;
		foreach (char letter in text)
		{
			run = char.IsAsciiDigit(letter) ? run + 1 : 0;
			if (run == 4)
			{
				return true;
			}
		}
		return false;
	}
}
