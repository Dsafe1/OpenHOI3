using OpenHOI3.Interface.Text;

namespace OpenHOI3.Tests.Interface;

/// <summary>The dates of the original's texts drawn with the day first (<c>docs/mechanics/uilanguage.md</c>, section 8.2).</summary>
public class DayFirstTests
{
	private static readonly CDayFirst English = new(key => key);

	[Theory]
	[InlineData("1936 Jul 21", "21 Jul 1936")]
	[InlineData("1936 July 21", "21 July 1936")]
	[InlineData("15 February, 1936", "15 February 1936")]
	[InlineData("11:00 1, January 1936", "11:00 1 January 1936")]
	[InlineData("8:00, 1 January, 1936", "8:00, 1 January 1936")]
	[InlineData("Next election: §YFebruary 15, 1936", "Next election: §Y15 February 1936")]
	[InlineData("1936.1.1", "1 January 1936")]
	[InlineData("From 1936.1.1 to 1939.9.30.", "From 1 January 1936 to 30 September 1939.")]
	[InlineData("1936 Jan 4 11:00", "4 Jan 1936 11:00")]
	[InlineData("one 1936 Jan 4\ntwo 1937 Feb 5", "one 4 Jan 1936\ntwo 5 Feb 1937")]
	public void A_date_is_written_with_the_day_first(string game, string drawn) => Assert.Equal(drawn, English.Written(game));

	[Theory]
	[InlineData("1 January 1936")]
	[InlineData("1936 men 15")]
	[InlineData("1936 Marines 15")]
	[InlineData("Version 1936.13.1")]
	[InlineData("10.1936.1.1.5")]
	[InlineData("")]
	public void What_is_no_date_or_is_right_already_stays(string text) => Assert.Equal(text, English.Written(text));

	[Fact]
	public void A_months_word_is_the_games_own()
	{
		var german = new CDayFirst(key => key == "January" ? "Januar" : key == "October" ? "Oktober" : key == "Oct" ? "Okt" : key);
		Assert.Equal("1 Januar 1936, 2 Oktober 1941, 3 Okt 1942", german.Written("1936.1.1, 1941 Oktober 2, 1942 Okt 3"));
	}

	[Fact]
	public void A_long_line_is_prose_and_is_left()
	{
		string prose = new string('a', CDayFirst.LongestLine) + " on February 15, 1936";
		Assert.Equal(prose, English.Written(prose));
	}
}
