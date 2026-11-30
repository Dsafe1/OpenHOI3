using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Tests.Interface;

/// <summary>The game options' display row (<c>docs/mechanics/gameoptions.md</c>, section 3): what it shows, steps to and says.</summary>
public class AdapterRowTests
{
	[Theory]
	[InlineData(0, 3, 0)]
	[InlineData(2, 3, 2)]
	[InlineData(3, 3, 0)]
	[InlineData(-1, 3, 0)]
	[InlineData(1, 1, 0)]
	public void It_shows_the_settings_adapter_or_the_first_where_the_displays_do_not_reach_it(int adapter, int adapters, int shown)
	{
		Assert.Equal(shown, CAdapterRow.Held(adapter, adapters));
	}

	[Fact]
	public void The_arrows_go_round_the_displays_both_ways()
	{
		Assert.Equal(1, CAdapterRow.Step(0, 1, 3));
		Assert.Equal(0, CAdapterRow.Step(2, 1, 3));
		Assert.Equal(2, CAdapterRow.Step(0, -1, 3));
		Assert.Equal(1, CAdapterRow.Step(2, -1, 3));
		// One the displays do not reach steps from the first.
		Assert.Equal(1, CAdapterRow.Step(7, 1, 3));
	}

	[Fact]
	public void With_one_display_the_arrows_change_nothing()
	{
		Assert.Equal(0, CAdapterRow.Step(0, 1, 1));
		Assert.Equal(0, CAdapterRow.Step(0, -1, 1));
	}

	[Fact]
	public void The_value_is_the_localisations_with_the_number_counted_from_one_and_the_size()
	{
		string Localise(string key) => key switch
		{
			CAdapterRow.PrimaryKey => "$NUMBER$: $WIDTH$x$HEIGHT$ (primary)",
			CAdapterRow.OtherKey => "$NUMBER$: $WIDTH$x$HEIGHT$",
			_ => key,
		};
		Assert.Equal("1: 2560x1440 (primary)", CAdapterRow.Value(Localise, 0, 2560, 1440));
		Assert.Equal("3: 1920x1080", CAdapterRow.Value(Localise, 2, 1920, 1080));
		// No table has the key: it shows as itself.
		Assert.Equal(CAdapterRow.OtherKey, CAdapterRow.Value(key => key, 1, 1920, 1080));
	}
}
