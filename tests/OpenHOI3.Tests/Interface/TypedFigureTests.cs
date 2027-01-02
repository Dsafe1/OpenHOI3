using OpenHOI3.Interface.Text;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>A figure typed into a declared window's <c>field</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.2).</summary>
public class TypedFigureTests
{
	[Theory]
	[InlineData("50", "2", 0.0, 122.0, "50")]
	[InlineData("007", "2", 0.0, 122.0, "7")]
	[InlineData("0", "2", 0.0, null, "0")]
	[InlineData("99999", "2", 0.0, 122.0, "122")]
	[InlineData("99999", "2", 0.0, 37.6, "37")]
	[InlineData("3", "20", 10.0, 122.0, "10")]
	[InlineData("99999", "2", null, null, "99999")]
	public void AFigureIsBroughtToTheNearestTheFieldMayHold(string typed, string stood, double? least, double? most, string taken)
	{
		Assert.Equal(taken, CTypedFigure.Taken(typed, stood, least, most));
	}

	[Theory]
	[InlineData("", "2")]
	[InlineData("2", "2")]
	[InlineData("02", "2")]
	[InlineData("-5", "2")]
	[InlineData("1.5", "2")]
	[InlineData("99999", "122")]
	public void NothingIsTakenOverOfABoxLeftEmptyOrSayingWhatItSaid(string typed, string stood)
	{
		Assert.Null(CTypedFigure.Taken(typed, stood, 0, 122));
	}
}
