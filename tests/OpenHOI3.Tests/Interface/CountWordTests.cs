using OpenHOI3.Interface.Text;
using Xunit;

namespace OpenHOI3.Tests.Interface;

public class CountWordTests
{
	[Fact]
	public void The_original_word_stands_where_a_mod_gives_none()
	{
		Assert.Equal("Division(s)", CCountWord.Of(key => key == "NUM_DIVISONS" ? "Division(s)" : key, "NUM_DIVISONS", 1));
	}

	[Theory]
	[InlineData(0, "Divisions")]
	[InlineData(1, "Division")]
	[InlineData(2, "Divisions")]
	public void A_mod_gives_one_word_for_one_and_another_for_more(int count, string word)
	{
		string Localise(string key) => key switch
		{
			"NUM_DIVISONS" => "Division(s)",
			"OPENHOI_ONE_NUM_DIVISONS" => "Division",
			"OPENHOI_MANY_NUM_DIVISONS" => "Divisions",
			_ => key,
		};
		Assert.Equal(word, CCountWord.Of(Localise, "NUM_DIVISONS", count));
	}
}
