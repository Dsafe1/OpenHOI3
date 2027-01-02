using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim.Leaders;

namespace OpenHOI3.Tests.Interface;

/// <summary>An enhanced game's search in the leader window, against <c>docs/mechanics/leaders.md</c>, section 12.</summary>
public class LeaderSearchTests
{
	private static string Localise(string key) => key switch
	{
		"panzer_leader" => "Panzer Leader",
		"winter_specialist" => "Winter Specialist",
		"engineer" => "Engineer",
		_ => key,
	};

	private static CLeader Leader(int id, string name, params string[] traits)
	{
		var leader = new CLeader(id) { Name = name, Rank = 1 };
		foreach (string trait in traits)
		{
			leader.Traits.Add(new CTrait(trait));
		}
		return leader;
	}

	private static readonly CLeader Guderian = Leader(1, "Guderian", "panzer_leader");
	private static readonly CLeader Mueller = Leader(2, "Müller, E.", "winter_specialist");
	private static readonly CLeader Fessmann = Leader(3, "Fessmann");
	private static readonly CLeader Engel = Leader(4, "Engel", "engineer");

	private static List<string> Kept(CLeaderSearch search)
	{
		var leaders = new List<CLeader> { Guderian, Mueller, Fessmann, Engel };
		search.Narrow(leaders, Localise);
		return leaders.Select(leader => leader.Name).ToList();
	}

	[Fact]
	public void A_name_is_found_whatever_its_capitals_and_accents()
	{
		var search = new CLeaderSearch { Open = true, Text = "muller", Traits = false };
		Assert.Equal(new[] { "Müller, E." }, Kept(search));
		search.Text = "  GUDER ";
		Assert.Equal(new[] { "Guderian" }, Kept(search));
	}

	[Fact]
	public void A_trait_is_found_by_its_name_as_the_window_writes_it_not_its_key()
	{
		var search = new CLeaderSearch { Open = true, Text = "panzer", Names = false };
		Assert.Equal(new[] { "Guderian" }, Kept(search));
		search.Text = "winter_specialist";
		Assert.Empty(Kept(search));
	}

	[Fact]
	public void With_both_ticks_a_leader_is_kept_by_either_in_the_list_s_order()
	{
		// "eng" is in Engel's name and his trait alone; "er" in two names and in all three traits.
		var search = new CLeaderSearch { Open = true, Text = "eng" };
		Assert.Equal(new[] { "Engel" }, Kept(search));
		search.Text = "er";
		Assert.Equal(new[] { "Guderian", "Müller, E.", "Engel" }, Kept(search));
		search.Names = false;
		Assert.Equal(new[] { "Guderian", "Müller, E.", "Engel" }, Kept(search));
		search.Traits = false;
		search.Names = true;
		Assert.Equal(new[] { "Guderian", "Müller, E." }, Kept(search));
	}

	[Fact]
	public void What_narrows_the_list_is_said_with_how_many_it_shows()
	{
		static string Words(string key) => key + " $SHOWN$/$ALL$";
		Assert.Null(CLeaderSearch.ActiveText(search: false, traits: false, 9, 9, Words));
		Assert.Equal("OPENHOI_LEADER_FILTER_SEARCH 2/9", CLeaderSearch.ActiveText(search: true, traits: false, 2, 9, Words));
		Assert.Equal("OPENHOI_LEADER_FILTER_TRAITS 9/9", CLeaderSearch.ActiveText(search: false, traits: true, 9, 9, Words));
		Assert.Equal("OPENHOI_LEADER_FILTER_BOTH 0/9", CLeaderSearch.ActiveText(search: true, traits: true, 0, 9, Words));
	}

	[Fact]
	public void Shut_with_nothing_typed_or_both_ticks_off_the_list_is_whole()
	{
		var all = new[] { "Guderian", "Müller, E.", "Fessmann", "Engel" };
		Assert.Equal(all, Kept(new CLeaderSearch { Open = false, Text = "guderian" }));
		Assert.Equal(all, Kept(new CLeaderSearch { Open = true, Text = "   " }));
		Assert.Equal(all, Kept(new CLeaderSearch { Open = true, Text = "guderian", Names = false, Traits = false }));
		Assert.False(new CLeaderSearch { Open = true, Text = "x", Names = false, Traits = false }.Narrows);
	}
}
