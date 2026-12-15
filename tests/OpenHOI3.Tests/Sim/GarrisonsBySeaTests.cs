using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>The enhanced fix <c>garrisons_by_sea</c> (<c>docs/mechanics/moving.md</c>, section 7.2; <c>docs/enhanced.md</c>, AI).</summary>
public sealed class GarrisonsBySeaTests
{
	private static readonly CCountryTag Eng = new("ENG");

	[Fact]
	public void A_division_is_shipped_to_the_block_of_its_sealift_target_only_where_that_is_another_block()
	{
		// Great Britain's block, one area; Northern Ireland's, two areas - Belfast's (1341) and Armagh's (1385).
		var britain = new CSupplyGroup { Order = 1 };
		var ulster = new CSupplyGroup { Order = 2 };
		var london = new CSupplyArea(Eng) { RegionGroup = britain };
		var belfast = new CSupplyArea(Eng) { RegionGroup = ulster };
		var armagh = new CSupplyArea(Eng) { RegionGroup = ulster };
		var areaOf = new Dictionary<int, CSupplyArea> { [1964] = london, [1521] = london, [1341] = belfast, [1385] = armagh };
		CSupplyArea? AreaOf(int province) => areaOf.GetValueOrDefault(province);
		var division = new CUnit(EUnitKind.Division, Eng) { Id = 1, Location = 1341 };

		// No target: nowhere by sea.
		Assert.Null(CGarrisonsBySea.SeaGroup(AreaOf, division));
		// A target across the water: Great Britain's block.
		division.SealiftTarget = 1964;
		Assert.Same(britain, CGarrisonsBySea.SeaGroup(AreaOf, division));
		// A target on its own ground, another area of its block - one shipped there before and landed: nowhere by sea.
		division.SealiftTarget = 1385;
		Assert.Null(CGarrisonsBySea.SeaGroup(AreaOf, division));
		// Aboard at sea, in no area: Great Britain's still - it is not to be given another target on the way.
		division.SealiftTarget = 1964;
		division.Location = 3000;
		Assert.Same(britain, CGarrisonsBySea.SeaGroup(AreaOf, division));
		// Ashore in its target's block, in another area of it: nowhere by sea.
		division.Location = 1521;
		Assert.Null(CGarrisonsBySea.SeaGroup(AreaOf, division));
		// A target in no area.
		division.Location = 1341;
		division.SealiftTarget = 3000;
		Assert.Null(CGarrisonsBySea.SeaGroup(AreaOf, division));
	}

	[Fact]
	public void Those_on_their_way_count_for_their_block_while_out_of_the_commitment_by_their_targets_alone()
	{
		var britain = new CSupplyGroup { Order = 1 };
		var ulster = new CSupplyGroup { Order = 2 };
		var london = new CSupplyArea(Eng) { RegionGroup = britain };
		var belfast = new CSupplyArea(Eng) { RegionGroup = ulster };
		var areaOf = new Dictionary<int, CSupplyArea> { [1964] = london, [1299] = london, [1341] = belfast };
		CSupplyArea? AreaOf(int province) => areaOf.GetValueOrDefault(province);
		// Nothing is kept of which were shipped: a fresh agent, as after a load, counts the same.
		var agent = new CAgent(Eng, 8);
		CUnit Land(int id, int location, int target, EUnitKind kind = EUnitKind.Division)
		{
			var unit = new CUnit(kind, Eng) { Id = id, Location = location, SealiftTarget = target };
			agent.Land.Add(unit);
			return unit;
		}
		CUnit waiting = Land(1, 1341, 1299);     // in Belfast, waiting for a transport: out of the commitment
		CUnit aboard = Land(2, 3000, 1299);      // at sea, aboard
		CUnit committed = Land(3, 1341, 1299);   // still committed: the split counts it itself
		_ = Land(4, 1964, 1299);                 // ashore in Great Britain: done
		_ = Land(5, 1341, 0);                    // no target
		_ = Land(6, 1341, 1299, EUnitKind.Corps); // a headquarters is no garrison
		CUnit gone = Land(7, 1341, 1299);        // taken out of the game
		gone.IsRemoved = true;

		Dictionary<CSupplyGroup, List<CUnit>> coming = CGarrisonsBySea.Coming(agent, AreaOf, new HashSet<CUnit> { committed });

		// The one waiting and the one aboard count for Great Britain, in the agent's order; the committed one is the split's own count.
		Assert.Equal(new[] { waiting, aboard }, coming[britain]);
		Assert.False(coming.ContainsKey(ulster));
	}

	[Fact]
	public void A_marked_garrison_out_of_the_count_for_now_and_standing_in_its_block_still_is_counted_for_it()
	{
		var britain = new CSupplyGroup { Order = 1 };
		var ulster = new CSupplyGroup { Order = 2 };
		var london = new CSupplyArea(Eng) { RegionGroup = britain };
		var belfast = new CSupplyArea(Eng) { RegionGroup = ulster };
		var areaOf = new Dictionary<int, CSupplyArea> { [1964] = london, [1299] = london, [1341] = belfast };
		CSupplyArea? AreaOf(int province) => areaOf.GetValueOrDefault(province);
		// A theatre's headquarters with a corps under it, and under the theatre an army that has an agent of its own.
		var headquarters = new CUnit(EUnitKind.Theatre, Eng) { Id = 100, Location = 1964 };
		var agent = new CAgent(Eng, 8) { Unit = headquarters };
		headquarters.Agent = agent;
		var corps = new CUnit(EUnitKind.Corps, Eng) { Id = 101, Location = 1341, Parent = headquarters };
		headquarters.Children.Add(corps);
		var army = new CUnit(EUnitKind.Army, Eng) { Id = 102, Location = 1341, Parent = headquarters };
		headquarters.Children.Add(army);
		var other = new CAgent(Eng, 8) { Unit = army };
		army.Agent = other;
		var invasion = new CInvasion(Eng, 5191);
		CUnit Division(int id, int location, bool garrison = true, int target = 0, CUnit? above = null)
		{
			CUnit parent = above ?? corps;
			var unit = new CUnit(EUnitKind.Division, Eng)
			{
				Id = id, Location = location, IsGarrison = garrison, SealiftTarget = target, Parent = parent,
			};
			parent.Children.Add(unit);
			return unit;
		}
		// The invasion planner's for a day: out of the agent's land units, standing in Belfast still.
		invasion.Add(Division(1, 1341));
		// One of the agent's waiting for a transport on its own ground, no target across the water.
		agent.Land.Add(Division(2, 1341));
		// Counted by the split itself.
		CUnit committed = Division(3, 1341);
		agent.Land.Add(committed);
		// The planner's too, and aboard already: it is leaving.
		CUnit sailing = Division(4, 1341);
		sailing.Transport = new CUnit(EUnitKind.Navy, Eng) { Id = 200, Location = 1341 };
		invasion.Add(sailing);
		// The planner's, and no garrison.
		invasion.Add(Division(5, 1341, garrison: false));
		// The planner's, and the garrison of the agent below.
		invasion.Add(Division(6, 1341, above: army));
		// One of the agent's own listed and waiting for a transport to Great Britain: that block's among those coming
		// (Coming), and not counted again here.
		agent.Land.Add(Division(7, 1341, target: 1299));
		// The planner's, standing in Great Britain.
		invasion.Add(Division(8, 1964));
		// The planner's, in Belfast and bound by sea for Great Britain, not yet aboard: Great Britain's, where it is bound.
		invasion.Add(Division(9, 1341, target: 1299));
		// Let go by the planner this morning and on none of the agent's lists until they are sorted: bound for Great Britain.
		_ = Division(10, 1341, target: 1299);

		Dictionary<CSupplyGroup, int> away = CGarrisonsBySea.Away(agent, AreaOf, new HashSet<CUnit> { committed });

		// Northern Ireland: the borrowed one and the one waiting. Great Britain: the one borrowed there, the one borrowed
		// and bound there, and the one let go and bound there.
		Assert.Equal(2, away[ulster]);
		Assert.Equal(3, away[britain]);
		// The agent below counts its own alone.
		Dictionary<CSupplyGroup, int> below = CGarrisonsBySea.Away(other, AreaOf, new HashSet<CUnit>());
		Assert.Equal(1, below[ulster]);
		Assert.False(below.ContainsKey(britain));
		// An agent with no headquarters counts none.
		Assert.Empty(CGarrisonsBySea.Away(new CAgent(Eng, 8), AreaOf, new HashSet<CUnit>()));
	}

	[Fact]
	public void The_garrisons_beyond_the_targets_are_brought_by_sea_only_to_the_capitals_block_in_the_capitals_theatre()
	{
		// Britain at home: London (1964) in Great Britain's block, Belfast (1341) in Northern Ireland's, one theatre over both;
		// and a theatre overseas, Malta (5191) and Gibraltar (5183), each a block of its own.
		var britain = new CSupplyGroup { Order = 1 };
		var ulster = new CSupplyGroup { Order = 2 };
		var malta = new CSupplyGroup { Order = 3 };
		var areaOf = new Dictionary<int, CSupplyArea>
		{
			[1964] = new CSupplyArea(Eng) { RegionGroup = britain },
			[1341] = new CSupplyArea(Eng) { RegionGroup = ulster },
			[5191] = new CSupplyArea(Eng) { RegionGroup = malta },
		};
		CSupplyArea? AreaOf(int province) => areaOf.GetValueOrDefault(province);
		var country = new CCountry { Tag = Eng, Name = "Britain", DefinitionFile = "", Capital = 1964 };
		var home = new OpenHOI3.Sim.Theatres.CTheatre(1, Eng);
		home.AllProvinces.AddRange(new[] { 1964, 1341 });
		var overseas = new OpenHOI3.Sim.Theatres.CTheatre(2, Eng);
		overseas.AllProvinces.AddRange(new[] { 5191, 5183 });

		// The home theatre's largest block is the capital's: the rest come home, Northern Ireland's thirty.
		Assert.True(CGarrisonsBySea.BringsTheRestBySea(country, home, AreaOf, britain));
		// Were its largest block another than the capital's, they would stay.
		Assert.False(CGarrisonsBySea.BringsTheRestBySea(country, home, AreaOf, ulster));
		// A theatre the capital is not in leaves its own where they stand, whichever block is its largest.
		Assert.False(CGarrisonsBySea.BringsTheRestBySea(country, overseas, AreaOf, malta));
		// The capital's block reaching into a theatre the capital is not in - Alaska, on the capital's continent - is not home.
		overseas.AllProvinces.Add(1521);
		areaOf[1521] = new CSupplyArea(Eng) { RegionGroup = britain };
		Assert.False(CGarrisonsBySea.BringsTheRestBySea(country, overseas, AreaOf, britain));
		// It is where the country is governed from that counts: with the government moved to Malta, that theatre is home.
		country.ActingCapital = 5191;
		Assert.True(CGarrisonsBySea.BringsTheRestBySea(country, overseas, AreaOf, malta));
		Assert.False(CGarrisonsBySea.BringsTheRestBySea(country, home, AreaOf, britain));
		// A country with no capital brings none.
		Assert.False(CGarrisonsBySea.BringsTheRestBySea(new CCountry { Tag = Eng, Name = "", DefinitionFile = "" }, home, AreaOf, britain));
	}

	[Fact]
	public void A_shipped_garrison_is_told_by_its_mark_and_its_target_and_a_marked_garrison_is_kept_from_the_sealift()
	{
		var britain = new CSupplyGroup { Order = 1 };
		var ulster = new CSupplyGroup { Order = 2 };
		var london = new CSupplyArea(Eng) { RegionGroup = britain };
		var belfast = new CSupplyArea(Eng) { RegionGroup = ulster };
		var areaOf = new Dictionary<int, CSupplyArea> { [1299] = london, [1341] = belfast };
		CSupplyArea? AreaOf(int province) => areaOf.GetValueOrDefault(province);
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new OpenHOI3.Sim.Provinces.CProvince(0, "", isSea: false) },
			System.Array.Empty<CCountry>());
		var division = new CUnit(EUnitKind.Division, Eng) { Id = 1, Location = 1341, SealiftTarget = 1299, IsGarrison = true };

		// A faithful game has none of it: the mark goes as the unit boards and as it lands, as the original's.
		Assert.False(CGarrisonsBySea.IsShipped(state, AreaOf, division));
		Assert.False(CGarrisonsBySea.IsKeptFromTheSealift(state, division));
		Assert.False(CGarrisonsBySea.KeepsItsMark(state, division));

		state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>(), new[] { OpenHOI3.Sim.Rules.EChoice.GarrisonsBySea }));
		Assert.True(CGarrisonsBySea.IsShipped(state, AreaOf, division));
		Assert.True(CGarrisonsBySea.IsKeptFromTheSealift(state, division));
		// Aboard and ashore it keeps its mark while it holds its target; one let go of it, or never marked, is as any unit.
		Assert.True(CGarrisonsBySea.KeepsItsMark(state, division));
		Assert.False(CGarrisonsBySea.KeepsItsMark(state, new CUnit(EUnitKind.Division, Eng) { Id = 2, Location = 1341, IsGarrison = true }));
		Assert.False(CGarrisonsBySea.KeepsItsMark(state, new CUnit(EUnitKind.Division, Eng) { Id = 3, Location = 1341, SealiftTarget = 1299 }));
		// At sea it is shipped still: the sealift does not let it go there.
		division.Location = 3000;
		Assert.True(CGarrisonsBySea.IsShipped(state, AreaOf, division));
		// Ashore in its target's block it is shipped no longer, and kept from the sealift all the same.
		division.Location = 1299;
		Assert.False(CGarrisonsBySea.IsShipped(state, AreaOf, division));
		Assert.True(CGarrisonsBySea.IsKeptFromTheSealift(state, division));
		// One stranded outside the theatre is brought in, a garrison or not.
		division.IsStranded = true;
		Assert.False(CGarrisonsBySea.IsKeptFromTheSealift(state, division));
		division.IsStranded = false;
		// Without its mark - one the split found no room for - it is the sealift's to release or to take.
		division.Location = 1341;
		division.IsGarrison = false;
		Assert.False(CGarrisonsBySea.IsShipped(state, AreaOf, division));
		Assert.False(CGarrisonsBySea.IsKeptFromTheSealift(state, division));
		// And without the fix.
		division.IsGarrison = true;
		state.Rules.Set(EChoice.GarrisonsBySea, false);
		Assert.False(CGarrisonsBySea.IsShipped(state, AreaOf, division));
		Assert.False(CGarrisonsBySea.IsKeptFromTheSealift(state, division));
	}
}
