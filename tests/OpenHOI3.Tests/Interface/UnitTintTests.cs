using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>A unit's row tinted by its kind where a mod's picture has the frames: <c>docs/mechanics/unitpanel.md</c>, *Ours*.</summary>
public class UnitTintTests
{
	private static CUnit Unit(EUnitKind kind) => new(kind, new OpenHOI3.Sim.Countries.CCountryTag("ITA"));

	[Fact]
	public void A_picture_with_a_run_for_every_kind_shows_the_units_run()
	{
		Assert.Equal(1, CUnitTint.Frame(1, 2, 14, Unit(EUnitKind.Division)));
		Assert.Equal(2, CUnitTint.Frame(2, 2, 14, Unit(EUnitKind.Division)));
		Assert.Equal(9, CUnitTint.Frame(1, 2, 14, Unit(EUnitKind.Theatre)));
		Assert.Equal(14, CUnitTint.Frame(2, 2, 14, Unit(EUnitKind.Air)));
		Assert.Equal(6, CUnitTint.Frame(1, 1, 7, Unit(EUnitKind.Navy)));
	}

	[Fact]
	public void A_picture_without_them_shows_the_frame_it_always_did()
	{
		Assert.Equal(2, CUnitTint.Frame(2, 2, 4, Unit(EUnitKind.Theatre)));
		Assert.Equal(1, CUnitTint.Frame(1, 1, 1, Unit(EUnitKind.Air)));
	}
}
