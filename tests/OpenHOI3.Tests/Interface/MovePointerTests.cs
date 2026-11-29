using OpenHOI3.Interface.Map;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>A moving unit's pointer, shown and in which frame, against <c>docs/mechanics/mapunits.md</c>, section 2.</summary>
public class MovePointerTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static CUnit Unit(CCountryTag owner, int id) => new(EUnitKind.Army, owner) { Id = id, Location = 1 };

	[Fact]
	public void A_way_shows_it_green_a_battle_hides_it_and_it_stays_hidden_until_a_new_way()
	{
		var pointers = new CMovePointers();
		CUnit unit = Unit(Ger, 1);
		pointers.Update(new[] { unit }, Ger);
		Assert.Null(pointers.FrameOf(unit));

		unit.Path.Add(2);
		unit.Path.Add(3);
		pointers.Update(new[] { unit }, Ger);
		Assert.Equal(CMovePointers.Marching, pointers.FrameOf(unit));

		// Into a battle on the way: an attack, so none - and none still once the battle is over and it marches on.
		var battle = new CCombat(2);
		battle.Attacker.Units.Add(unit);
		unit.Combats.Add(battle);
		pointers.Update(new[] { unit }, Ger);
		Assert.Null(pointers.FrameOf(unit));
		unit.Combats.Clear();
		unit.Path.RemoveAt(0);
		pointers.Update(new[] { unit }, Ger);
		Assert.Null(pointers.FrameOf(unit));

		// A new way shows it again; arriving hides it.
		unit.Path.Add(4);
		pointers.Update(new[] { unit }, Ger);
		Assert.Equal(CMovePointers.Marching, pointers.FrameOf(unit));
		unit.Path.Clear();
		pointers.Update(new[] { unit }, Ger);
		Assert.Null(pointers.FrameOf(unit));
	}

	[Fact]
	public void A_support_attack_in_a_battle_of_the_players_shows_it_red_and_in_anyone_elses_none()
	{
		var pointers = new CMovePointers();
		CUnit supporting = Unit(Pol, 1);
		supporting.Order = EUnitOrder.SupportAttack;
		supporting.Path.Add(2);
		var battle = new CCombat(2);
		battle.Attacker.Units.Add(supporting);
		supporting.Combats.Add(battle);

		// Seen first in its battle, as a game entered: the battle's rule. Nobody of Germany's is in it.
		pointers.Update(new[] { supporting }, Ger);
		Assert.Null(pointers.FrameOf(supporting));

		// A German unit in the defence: the player's battle, red.
		CUnit german = Unit(Ger, 2);
		battle.Defender.Units.Add(german);
		Assert.Equal(CMovePointers.Supporting, CMovePointers.Fighting(supporting, Ger));
		var fresh = new CMovePointers();
		fresh.Update(new[] { supporting }, Ger);
		Assert.Equal(CMovePointers.Supporting, fresh.FrameOf(supporting));

		// The same unit on a plain attack: none.
		supporting.Order = EUnitOrder.Move;
		Assert.Null(CMovePointers.Fighting(supporting, Ger));
	}
}
