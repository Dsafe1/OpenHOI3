using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Which allied objectives the player sees marked on the map, with whose flag and which frame, against
/// <c>docs/mechanics/provinceview.md</c>, section 6.
/// </summary>
public class ObjectiveMarkerTests
{
	[Fact]
	public void Asked_of_the_player_its_own_flag_framed_three_where_it_also_asked_others_there()
	{
		CGameState state = RebelWorld.State();
		state.AlliedObjectives.Set(RebelWorld.Ger, RebelWorld.Pol, 4, active: true);
		state.AlliedObjectives.Set(RebelWorld.Ger, RebelWorld.Slo, 5, active: true);
		state.AlliedObjectives.Set(RebelWorld.Slo, RebelWorld.Ger, 5, active: true);
		Assert.Equal(new[]
		{
			new CObjectiveMarker(4, RebelWorld.Ger, CObjectiveMarkers.Asked),
			new CObjectiveMarker(5, RebelWorld.Ger, CObjectiveMarkers.AskedAndAsking),
		}, CObjectiveMarkers.Build(state, RebelWorld.Ger));
	}

	[Fact]
	public void Asked_by_the_player_the_first_asked_in_the_countries_order_framed_one_where_several()
	{
		CGameState state = RebelWorld.State();
		state.AlliedObjectives.Set(RebelWorld.Reb, RebelWorld.Ger, 4, active: true);
		state.AlliedObjectives.Set(RebelWorld.Slo, RebelWorld.Ger, 6, active: true);
		state.AlliedObjectives.Set(RebelWorld.Pol, RebelWorld.Ger, 6, active: true);
		Assert.Equal(new[]
		{
			new CObjectiveMarker(4, RebelWorld.Reb, CObjectiveMarkers.AskingOne),
			// Slovakia asked first, Poland comes first among the countries.
			new CObjectiveMarker(6, RebelWorld.Pol, CObjectiveMarkers.AskingSeveral),
		}, CObjectiveMarkers.Build(state, RebelWorld.Ger));
	}

	[Fact]
	public void An_asking_of_the_player_taken_back_leaves_its_marker_and_one_by_the_player_does_not()
	{
		CGameState state = RebelWorld.State();
		state.AlliedObjectives.Set(RebelWorld.Ger, RebelWorld.Pol, 4, active: true);
		state.AlliedObjectives.Set(RebelWorld.Slo, RebelWorld.Ger, 6, active: true);
		state.AlliedObjectives.Set(RebelWorld.Ger, RebelWorld.Pol, 4, active: false);
		state.AlliedObjectives.Set(RebelWorld.Slo, RebelWorld.Ger, 6, active: false);
		Assert.Equal(new[] { new CObjectiveMarker(4, RebelWorld.Ger, CObjectiveMarkers.Asked) },
			CObjectiveMarkers.Build(state, RebelWorld.Ger));
	}
}
