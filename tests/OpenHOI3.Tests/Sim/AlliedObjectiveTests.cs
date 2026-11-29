using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Ai;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The provinces countries ask their allies to take, against <c>docs/mechanics/provinceview.md</c>, section 6.
/// </summary>
public class AlliedObjectiveTests
{
	[Fact]
	public void An_objective_is_kept_by_both_in_the_order_asked_and_taken_back_from_both()
	{
		var objectives = new CAlliedObjectives();
		objectives.Set(RebelWorld.Pol, RebelWorld.Ger, 4, active: true);
		objectives.Set(RebelWorld.Slo, RebelWorld.Ger, 4, active: true);
		Assert.Equal(new[] { RebelWorld.Pol, RebelWorld.Slo }, objectives.AskedBy(RebelWorld.Ger, 4));
		Assert.Single(objectives.AskedOf(RebelWorld.Pol));
		objectives.Set(RebelWorld.Pol, RebelWorld.Ger, 4, active: false);
		Assert.Equal(new[] { RebelWorld.Slo }, objectives.AskedBy(RebelWorld.Ger, 4));
		Assert.Empty(objectives.AskedOf(RebelWorld.Pol));
	}

	[Fact]
	public void A_province_is_one_record_and_a_country_in_it_once()
	{
		var objectives = new CAlliedObjectives();
		objectives.Set(RebelWorld.Pol, RebelWorld.Ger, 4, active: true);
		objectives.Set(RebelWorld.Pol, RebelWorld.Slo, 5, active: true);
		objectives.Set(RebelWorld.Pol, RebelWorld.Slo, 4, active: true);
		objectives.Set(RebelWorld.Pol, RebelWorld.Ger, 4, active: true);
		Assert.Equal(new[] { (4, RebelWorld.Ger), (4, RebelWorld.Slo), (5, RebelWorld.Slo) }, objectives.AskedOf(RebelWorld.Pol));
		Assert.Equal(new[] { 4, 5 }, objectives.RecordsAskedOf(RebelWorld.Pol).Select(record => record.Province));
	}

	[Fact]
	public void Taking_back_the_last_asking_keeps_the_asked_countrys_record_empty_and_strikes_the_askers()
	{
		var objectives = new CAlliedObjectives();
		objectives.Set(RebelWorld.Pol, RebelWorld.Ger, 4, active: true);
		objectives.Set(RebelWorld.Pol, RebelWorld.Ger, 4, active: false);
		CAlliedObjective kept = Assert.Single(objectives.RecordsAskedOf(RebelWorld.Pol));
		Assert.Equal(4, kept.Province);
		Assert.Empty(kept.Countries);
		Assert.Empty(objectives.AskedOf(RebelWorld.Pol));
		Assert.Empty(objectives.RecordsAsking(RebelWorld.Ger));
		// Asked again, the kept record is filled again rather than another made.
		objectives.Set(RebelWorld.Pol, RebelWorld.Slo, 4, active: true);
		Assert.Equal(new[] { RebelWorld.Slo }, Assert.Single(objectives.RecordsAskedOf(RebelWorld.Pol)).Countries);
	}

	[Fact]
	public void Taking_back_one_of_two_askings_strikes_the_asked_countrys_whole_record()
	{
		var objectives = new CAlliedObjectives();
		objectives.Set(RebelWorld.Pol, RebelWorld.Ger, 4, active: true);
		objectives.Set(RebelWorld.Pol, RebelWorld.Slo, 4, active: true);
		objectives.Set(RebelWorld.Pol, RebelWorld.Ger, 4, active: false);
		// The original's slip: Slovakia's asking is gone from Poland's side and stays on its own.
		Assert.Empty(objectives.RecordsAskedOf(RebelWorld.Pol));
		Assert.Equal(new[] { RebelWorld.Pol }, objectives.AskedBy(RebelWorld.Slo, 4));
		Assert.Empty(objectives.AskedBy(RebelWorld.Ger, 4));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void The_fix_allied_objective_withdraw_strikes_the_asked_countrys_record_once_empty_and_only_then(bool mended)
	{
		CGameState state = RebelWorld.State();
		// An enhanced game with every fix, or one going without this one, which stands as the original.
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(mended
			? System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()
			: new[] { OpenHOI3.Sim.Rules.EFix.AlliedObjectiveWithdraw }));
		new CSetAlliedObjectiveCommand(RebelWorld.Pol, RebelWorld.Ger, 4, true).Execute(state);
		new CSetAlliedObjectiveCommand(RebelWorld.Pol, RebelWorld.Slo, 4, true).Execute(state);
		new CSetAlliedObjectiveCommand(RebelWorld.Pol, RebelWorld.Ger, 4, false).Execute(state);
		// One of two taken back: mended, Slovakia's asking stays on Poland's side; unmended the record went with it.
		Assert.Equal(mended ? new[] { (4, RebelWorld.Slo) } : System.Array.Empty<(int, CCountryTag)>(),
			state.AlliedObjectives.AskedOf(RebelWorld.Pol));
		new CSetAlliedObjectiveCommand(RebelWorld.Pol, RebelWorld.Slo, 4, true).Execute(state);
		new CSetAlliedObjectiveCommand(RebelWorld.Pol, RebelWorld.Slo, 4, false).Execute(state);
		// The last taken back: mended, no record; unmended an empty one stays.
		Assert.Equal(mended ? 0 : 1, state.AlliedObjectives.RecordsAskedOf(RebelWorld.Pol).Count);
	}

	[Fact]
	public void Leaving_a_faction_clears_every_objective_either_way()
	{
		CGameState state = RebelWorld.State();
		state.AlliedObjectives.Set(RebelWorld.Pol, RebelWorld.Ger, 4, active: true);
		state.AlliedObjectives.Set(RebelWorld.Ger, RebelWorld.Slo, 5, active: true);
		CFactionMembership.Leave(state, state.Country(RebelWorld.Ger)!);
		Assert.Empty(state.AlliedObjectives.AskedBy(RebelWorld.Ger, 4));
		Assert.Empty(state.AlliedObjectives.AskedOf(RebelWorld.Pol));
		Assert.Empty(state.AlliedObjectives.AskedBy(RebelWorld.Slo, 5));
	}

	[Fact]
	public void The_command_asks_where_both_are_countries_and_the_province_not_below_nought()
	{
		CGameState state = RebelWorld.State();
		Assert.False(new CSetAlliedObjectiveCommand(RebelWorld.Pol, RebelWorld.Ger, -1, true).MayExecute(state));
		var command = new CSetAlliedObjectiveCommand(RebelWorld.Pol, RebelWorld.Ger, 0, true);
		Assert.True(command.MayExecute(state));
		command.Execute(state);
		Assert.Equal(new[] { RebelWorld.Pol }, state.AlliedObjectives.AskedBy(RebelWorld.Ger, 0));
	}
}
