using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The choice <c>front_sectors</c>: the sectors kept from day to day, and divisions changing places
/// (<c>docs/mechanics/sectors.md</c>, sections 4 to 7). A row of provinces 100 of the game's kilometres apart, the line
/// provinces 1 to 6.
/// </summary>
public sealed class FrontSectorsTests
{
	private static readonly CCountryTag Ger = new("GER");

	private int _nextId;

	private readonly CGameState _state;

	private readonly CCountry _germany;

	private readonly CAgent _agent = new(Ger, 0);

	private readonly CUnit _top;

	public FrontSectorsTests() : this(cutAfter: 0)
	{
	}

	/// <param name="cutAfter">The province the row of land ends at, the rest of it a land of its own; 0 for one row.</param>
	private FrontSectorsTests(int cutAfter)
	{
		var provinces = new CProvince[13];
		for (int id = 0; id < provinces.Length; id++)
		{
			provinces[id] = new CProvince(id, $"p{id}", isSea: false)
			{
				Owner = Ger, Controller = Ger, CentreX = id * 25,
				Neighbours = id == 0 ? System.Array.Empty<int>() : new[] { id - 1, id + 1 }.Where(other => other is > 0 and < 13 && (id <= cutAfter) == (other <= cutAfter)).ToArray(),
			};
		}
		TestRoads.Pave(provinces);
		_germany = new CCountry { Tag = Ger, Name = "GER", DefinitionFile = "", Capital = 1 };
		_state = new CGameState(new CDate(1936, 1, 1), provinces, new[] { _germany }, buildings: new[] { TestRoads.Infra }) { MapWidth = 100000 };
		_state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>(), new[] { EChoice.FrontSectors }));
		_top = new CUnit(EUnitKind.Theatre, Ger) { Id = ++_nextId, Location = 1 };
		_germany.Units.Add(_top);
		_agent.Unit = _top;
		Line(1, 2, 3, 4, 5, 6);
	}

	private void Line(params int[] provinces)
	{
		_agent.LinePositions.Clear();
		_agent.LinePositions.AddRange(provinces.Select(province => new CPosition(province, 1000) { Want = 1, Cap = 5 }));
	}

	private CUnit Corps(params int[] places)
	{
		var corps = new CUnit(EUnitKind.Corps, Ger) { Id = ++_nextId, Location = places[0], Parent = _top };
		_top.Children.Add(corps);
		foreach (int place in places)
		{
			corps.Children.Add(new CUnit(EUnitKind.Division, Ger) { Id = ++_nextId, Location = place, Parent = corps });
		}
		_state.ForgetPositions();
		return corps;
	}

	private void Update(bool daily = true) => CFrontSectors.Update(_state, _germany, _agent, _top, daily);

	[Fact]
	public void The_line_is_cut_at_first_and_follows_the_front_without_being_cut_again()
	{
		CUnit west = Corps(1, 2, 3);
		CUnit east = Corps(4, 5, 6);
		Update(daily: false);
		Assert.Equal(new[] { 1, 2, 3 }, west.Sector!.Provinces);
		Assert.Equal(new[] { 4, 5, 6 }, east.Sector!.Provinces);
		int cut = _top.Sector!.CutDay;
		Assert.Equal(_state.Date.DayNumber, cut);
		// The front moves on: what left it is dropped, and the new province is that of the corps beside it.
		Line(2, 3, 4, 5, 6, 7);
		Update(daily: false);
		Assert.Equal(new[] { 2, 3 }, west.Sector.Provinces);
		Assert.Equal(new[] { 4, 5, 6, 7 }, east.Sector.Provinces);
		// Once a day the two even out where their stretches meet.
		Update();
		Assert.Equal(new[] { 2, 3, 4 }, west.Sector.Provinces);
		Assert.Equal(new[] { 5, 6, 7 }, east.Sector.Provinces);
		Assert.Equal(cut, _top.Sector.CutDay);
	}

	[Fact]
	public void A_corps_holds_the_land_it_stands_on_whatever_its_army_holds_elsewhere()
	{
		new FrontSectorsTests(cutAfter: 6).HoldsTheLandItStandsOn();
	}

	private void HoldsTheLandItStandsOn()
	{
		Line(1, 2, 3, 4, 8);
		// One army with a corps on each land, and another corps of its on the small one, which wants a single division.
		var army = new CUnit(EUnitKind.Army, Ger) { Id = ++_nextId, Location = 1, Parent = _top };
		_top.Children.Add(army);
		CUnit near = Under(Corps(1, 2, 3)), far = Under(Corps(8, 9, 10)), beside = Under(Corps(9, 10, 11));
		Update();
		Assert.Equal(new[] { 1, 2, 3, 4 }, near.Sector!.Provinces);
		Assert.Equal(new[] { 8 }, far.Sector!.Provinces);
		Assert.Equal(new[] { 8 }, beside.Sector!.Provinces);
		// Shipped over, it is given a stretch where it now stands, without anything being cut again.
		foreach (CUnit division in beside.Children)
		{
			division.Location = 4;
		}
		_state.ForgetPositions();
		Update();
		Assert.Equal(new[] { 8 }, far.Sector.Provinces);
		Assert.DoesNotContain(8, beside.Sector.Provinces);
		Assert.Equal(new[] { 1, 2, 3, 4 }, near.Sector.Provinces.Concat(beside.Sector.Provinces).Order());

		CUnit Under(CUnit corps)
		{
			_top.Children.Remove(corps);
			army.Children.Add(corps);
			corps.Parent = army;
			return corps;
		}
	}

	[Fact]
	public void One_that_arrives_takes_part_of_the_longest_stretch_and_shares_only_where_nobody_has_two()
	{
		CUnit first = Corps(1, 2, 3);
		Update();
		Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, first.Sector!.Provinces);
		CUnit second = Corps(6, 6, 6);
		Update(daily: false);
		Assert.Equal(new[] { 1, 2, 3 }, first.Sector.Provinces);
		Assert.Equal(new[] { 4, 5, 6 }, second.Sector!.Provinces);
		Line(1, 6);
		Update();
		CUnit third = Corps(6, 6, 6);
		Update();
		Assert.Equal(new[] { 1 }, first.Sector.Provinces);
		Assert.Equal(new[] { 6 }, second.Sector.Provinces);
		Assert.Equal(new[] { 6 }, third.Sector!.Provinces);
		// With places again it shares no more.
		Line(1, 2, 3, 6);
		Update();
		Assert.Equal(4, new[] { first, second, third }.Sum(corps => corps.Sector!.Provinces.Count));
		Assert.All(new[] { first, second, third }, corps => Assert.NotEmpty(corps.Sector!.Provinces));
	}

	private CUnit Army(params CUnit[] corps)
	{
		var army = new CUnit(EUnitKind.Army, Ger) { Id = ++_nextId, Location = 1, Parent = _top };
		_top.Children.Add(army);
		foreach (CUnit each in corps)
		{
			_top.Children.Remove(each);
			army.Children.Add(each);
			each.Parent = army;
		}
		return army;
	}

	[Fact]
	public void One_that_arrives_stands_beside_its_own_army_and_those_between_move_on_by_one()
	{
		CUnit a = Corps(1, 1), b = Corps(2, 2), c = Corps(3, 3), d = Corps(4, 5);
		CUnit west = Army(a, b);
		Army(c, d);
		Line(1, 2, 3, 4, 5);
		Update();
		Assert.Equal(new[] { 4, 5 }, d.Sector!.Provinces);
		// The only one with two places is of the other army, at the far end; the newcomer stands there too.
		CUnit e = Corps(5, 5);
		_top.Children.Remove(e);
		west.Children.Add(e);
		e.Parent = west;
		Update(daily: false);
		int[] order = new[] { a, b, e, c, d }.Select(corps => Assert.Single(corps.Sector!.Provinces)).ToArray();
		Assert.Equal(new[] { 4, 5 }, order.TakeLast(2));
		Assert.Equal(new[] { 1, 2, 3 }, order.Take(3).Order());
	}

	[Fact]
	public void Two_near_each_other_exchange_stretches_for_the_sake_of_their_armies()
	{
		CUnit a = Corps(1, 1), b = Corps(2, 2), c = Corps(3, 3), d = Corps(4, 4);
		Army(a, c);
		Army(b, d);
		Line(1, 2, 3, 4);
		_top.Sector = new CSector { CutDay = _state.Date.DayNumber };
		foreach ((CUnit corps, int place) in new[] { (a, 1), (b, 2), (c, 3), (d, 4) })
		{
			corps.Parent!.Sector ??= new CSector { CutDay = _state.Date.DayNumber };
			corps.Sector = new CSector { Provinces = { place } };
		}
		Update(daily: false);
		Assert.Equal(new[] { 2 }, b.Sector!.Provinces);
		Update();
		Assert.Equal(1, System.Math.Abs(a.Sector!.Provinces[0] - c.Sector!.Provinces[0]));
		Assert.Equal(1, System.Math.Abs(b.Sector.Provinces[0] - d.Sector!.Provinces[0]));
		// And there it stays.
		string Now() => string.Join(",", new[] { a, b, c, d }.Select(corps => corps.Sector!.Provinces[0]));
		string then = Now();
		Update();
		Assert.Equal(then, Now());
	}

	[Theory]
	[InlineData(false, false, true)]
	[InlineData(true, false, false)]
	[InlineData(true, true, false)]
	public void Two_armies_exchange_theirs_so_that_an_army_group_lies_in_one_piece(bool atWar, bool fighting, bool mended)
	{
		// The first group's two armies stand on both sides of the second's.
		CUnit a = Corps(1, 1), b = Corps(2, 2), c = Corps(3, 3), d = Corps(4, 4), e = Corps(5, 5), f = Corps(6, 6);
		CUnit first = Army(a, b), other = Army(c, d), second = Army(e, f);
		Group(first, second);
		Group(other);
		CUnit[] row = { a, b, c, d, e, f };
		foreach (CUnit command in _top.WithAllBelow().Where(unit => unit.Kind != EUnitKind.Division))
		{
			command.Sector = new CSector { CutDay = row.Contains(command) ? 0 : _state.Date.DayNumber };
		}
		for (int index = 0; index < row.Length; index++)
		{
			row[index].Sector!.Provinces.Add(index + 1);
		}
		_agent.FrontierAtWar = atWar;
		// Lately cut, the line is left as it is; a week later the armies change over, but at war not where that puts eight
		// divisions 200 kilometres from their stretches for one piece, nor with anybody in a battle.
		Update();
		Assert.False(Lies(new[] { a, b, e, f }));
		foreach (CUnit command in _top.WithAllBelow().Where(unit => unit.Sector is { CutDay: > 0 }))
		{
			command.Sector!.CutDay = _state.Date.DayNumber - 7;
		}
		if (fighting)
		{
			CUnit division = c.Children[0];
			division.Combats.Add(new CCombat(3));
			Assert.True(division.IsFighting);
		}
		Update();
		Assert.Equal(mended, Lies(new[] { a, b, e, f }));
		foreach (CUnit army in new[] { first, other, second })
		{
			Assert.True(Lies(army.Children.ToArray()));
		}
		// And there it stays.
		string Now() => string.Join(",", new[] { a, b, c, d, e, f }.Select(corps => corps.Sector!.Provinces[0]));
		string then = Now();
		Update();
		Assert.Equal(then, Now());

		bool Lies(CUnit[] corps)
		{
			int[] places = corps.SelectMany(unit => unit.Sector!.Provinces).Order().ToArray();
			return places[^1] - places[0] == places.Length - 1;
		}

		void Group(params CUnit[] armies)
		{
			var group = new CUnit(EUnitKind.ArmyGroup, Ger) { Id = ++_nextId, Location = 1, Parent = _top };
			_top.Children.Add(group);
			foreach (CUnit army in armies)
			{
				_top.Children.Remove(army);
				group.Children.Add(army);
				army.Parent = group;
			}
		}
	}

	private void Hold(CUnit corps, params int[] places) => corps.Sector = new CSector { Provinces = places.ToList() };

	private void CutToday() => _top.Sector = new CSector { CutDay = _state.Date.DayNumber };

	[Fact]
	public void When_the_front_leaps_each_who_lost_his_place_has_the_nearest_new_one()
	{
		CUnit a = Corps(3, 3), b = Corps(3, 3), kept = Corps(4, 4);
		CutToday();
		Hold(a, 3);
		Hold(b, 3);
		Hold(kept, 4);
		Line(4, 5, 6);
		Update(daily: false);
		Assert.Equal(new[] { 5 }, a.Sector!.Provinces);
		Assert.Equal(new[] { 6 }, b.Sector!.Provinces);
		Assert.Equal(new[] { 4 }, kept.Sector!.Provinces);
	}

	[Fact]
	public void At_war_one_without_a_place_takes_the_nearest_and_nobody_moves_on_for_it()
	{
		CUnit a = Corps(1, 1), b = Corps(2, 2), c = Corps(4, 5), late = Corps(5, 5);
		CutToday();
		Hold(a, 1);
		Hold(b, 2, 3);
		Hold(c, 4, 5);
		Line(1, 2, 3, 4, 5);
		_agent.FrontierAtWar = true;
		Update(daily: false);
		Assert.Equal(new[] { 5 }, late.Sector!.Provinces);
		Assert.Equal(new[] { 4 }, c.Sector!.Provinces);
		Assert.Equal(new[] { 2, 3 }, b.Sector!.Provinces);
		Assert.Equal(new[] { 1 }, a.Sector!.Provinces);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void At_war_two_exchange_stretches_that_lie_far_from_their_divisions(bool atWar)
	{
		CUnit a = Corps(5, 5), b = Corps(1, 1), between = Corps(3, 3);
		CutToday();
		Hold(a, 1);
		Hold(b, 5);
		Hold(between, 3);
		Line(1, 3, 5);
		_agent.FrontierAtWar = atWar;
		Update();
		Assert.Equal(new[] { atWar ? 5 : 1 }, a.Sector!.Provinces);
		Assert.Equal(new[] { atWar ? 1 : 5 }, b.Sector!.Provinces);
		Assert.Equal(new[] { 3 }, between.Sector!.Provinces);
	}

	[Fact]
	public void A_place_left_among_anothers_goes_to_the_one_beside_it()
	{
		CUnit a = Corps(1, 1, 1), b = Corps(4, 4, 4);
		Army(a);
		Army(b);
		Update();
		a.Sector!.Provinces = new List<int> { 1, 2, 5 };
		b.Sector!.Provinces = new List<int> { 3, 4, 6 };
		Update();
		Assert.Equal(new[] { 1, 2, 3 }, a.Sector.Provinces.Order());
		Assert.Equal(new[] { 4, 5, 6 }, b.Sector.Provinces.Order());
	}

	[Fact]
	public void Places_are_next_to_each_other_where_no_third_lies_between()
	{
		// A row of three, one far off beyond it, and one beside its middle.
		var pieces = new CSectorPieces(new[] { (1, 0, 0), (2, 10, 0), (3, 20, 0), (4, 200, 0), (5, 10, 8) }
			.Select(at => new CSectorPlace(at.Item1, at.Item2, at.Item3, 1, 0)).ToArray(), 100000);
		Assert.Equal((1, 5, 5), pieces.Of(new[] { 1, 2, 3, 4, 5 }));
		Assert.Equal((2, 2, 1), pieces.Of(new[] { 1, 3 }));
		Assert.Equal((1, 2, 2), pieces.Of(new[] { 3, 4 }));
		Assert.Equal((2, 3, 2), pieces.Of(new[] { 1, 2, 4 }));
		// One of another block counts for nothing.
		Assert.Equal((1, 1, 1), pieces.Of(new[] { 1, 99 }));
		Assert.Contains(5, pieces.Beside(2));
	}

	[Fact]
	public void The_last_division_beside_an_enemys_land_stays_until_another_has_come()
	{
		CUnit corps = Corps(2);
		CUnit division = corps.Children[0];
		Assert.False(CUnitMayLeave.LeavesOpen(_state, _germany, division, null));
		_state.Province(1).Controller = new CCountryTag("REB");
		Assert.True(CUnitMayLeave.LeavesOpen(_state, _germany, division, null));
		// One on its way out holds nothing, nor one that is to go with it.
		var other = new CUnit(EUnitKind.Division, Ger) { Id = ++_nextId, Location = 2, Parent = corps, AiBound = 5 };
		corps.Children.Add(other);
		_state.ForgetPositions();
		Assert.True(CUnitMayLeave.LeavesOpen(_state, _germany, division, null));
		other.AiBound = 0;
		Assert.False(CUnitMayLeave.LeavesOpen(_state, _germany, division, null));
		Assert.True(CUnitMayLeave.LeavesOpen(_state, _germany, division, new[] { other }));
		_state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>(), System.Array.Empty<EChoice>()));
		Assert.False(CUnitMayLeave.LeavesOpen(_state, _germany, division, new[] { other }));
	}

	[Fact]
	public void A_command_that_is_gone_leaves_its_positions_to_the_one_beside_it()
	{
		CUnit west = Corps(1, 2, 3);
		CUnit east = Corps(4, 5, 6);
		Update();
		_top.Children.Remove(east);
		Update();
		Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, west.Sector!.Provinces);
	}

	[Fact]
	public void It_is_cut_again_only_out_of_proportion_and_only_after_the_days()
	{
		CUnit west = Corps(1, 2, 3);
		CUnit east = Corps(4, 5, 6);
		Update();
		// Five of eight wanted in the west: a misfit of 0.125, and nothing moves however long it lasts.
		_top.Sector!.CutDay = _state.Date.DayNumber - 100;
		_agent.LinePositions[0].Want = 3;
		Update();
		Assert.Equal(new[] { 1, 2, 3 }, west.Sector!.Provinces);
		// Nine of twelve, exactly 0.25, is not over it either; ten and more is.
		_agent.LinePositions[2].Want = 9;
		_top.Sector.CutDay = _state.Date.DayNumber - 6;
		Update();
		Assert.Equal(new[] { 1, 2, 3 }, west.Sector.Provinces);
		_top.Sector.CutDay = _state.Date.DayNumber - 7;
		Update(daily: false);
		Assert.Equal(new[] { 1, 2, 3 }, west.Sector.Provinces);
		Update();
		Assert.Equal(new[] { 1, 2 }, west.Sector.Provinces);
		Assert.Equal(new[] { 3, 4, 5, 6 }, east.Sector!.Provinces);
		Assert.Equal(_state.Date.DayNumber, _top.Sector.CutDay);
	}

	[Fact]
	public void Home_is_the_nearest_position_of_the_sector_and_everywhere_for_a_division_of_no_command()
	{
		CUnit west = Corps(1, 2, 3);
		Corps(4, 5, 6);
		var loose = new CUnit(EUnitKind.Division, Ger) { Id = ++_nextId, Location = 9, Parent = _top };
		_top.Children.Add(loose);
		Update();
		var homes = new CSectorHomes(_state, _top);
		Assert.Equal(0, homes.Distance(west.Children[0], 3));
		Assert.Equal(300, homes.Distance(west.Children[0], 6));
		Assert.Equal(0, homes.Distance(loose, 6));
		// Nor has a corps without a stretch of the line one: it would chase its own middle.
		west.Sector = null;
		Assert.Equal(0, new CSectorHomes(_state, _top).Distance(west.Children[0], 6));
	}

	[Fact]
	public void A_division_given_to_a_theatre_stays_there_thirty_days_unless_another_is_in_real_need()
	{
		CUnit division = Corps(1).Children[0];
		var taker = new CAgent(Ger, 1) { DivisionNeed = 10, DivisionCount = 6 };
		Assert.False(CStickyCorps.StaysInTheatre(_state, division, taker));
		CStickyCorps.NoteGiven(_state, _top);
		Assert.True(CStickyCorps.StaysInTheatre(_state, division, taker));
		taker.DivisionCount = 4;
		Assert.False(CStickyCorps.StaysInTheatre(_state, division, taker));
		taker.DivisionCount = 6;
		division.TheatreGivenDay -= 30;
		Assert.False(CStickyCorps.StaysInTheatre(_state, division, taker));
	}

	/// <summary>A division of one infantry brigade at full strength and organisation.</summary>
	private void Fill(CUnit division)
	{
		var type = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(10));
		type.Stats.Values.Set(CSubUnitType.DefaultOrganisation, CFixedPoint.FromInt(30));
		var brigade = new CSubUnit(type) { Id = ++_nextId, Unit = division };
		CUnits.RebuildStats(brigade);
		brigade.Strength = CFixedPoint.FromInt(10);
		brigade.Organisation = CFixedPoint.FromInt(30);
		division.SubUnits.Add(brigade);
	}

	private void Relieve(params CUnit[] divisions)
	{
		foreach (CUnit division in divisions)
		{
			if (division.SubUnits.Count == 0)
			{
				Fill(division);
			}
		}
		_agent.CommittedAtFirst.Clear();
		_agent.CommittedAtFirst.AddRange(divisions);
		CSectorRelief.Run(_state, _germany, _agent, _top);
	}

	[Fact]
	public void Two_divisions_in_each_others_sector_change_places_and_duties()
	{
		CUnit west = Corps(1, 2, 6);
		CUnit east = Corps(5, 4, 1);
		Update();
		CUnit lost = west.Children[2], other = east.Children[2];
		lost.IsGarrison = true;
		Relieve(west.Children.Concat(east.Children).ToArray());
		Assert.Equal(1, CAgentUnits.DestinationOrPlace(lost));
		Assert.Equal(6, CAgentUnits.DestinationOrPlace(other));
		Assert.False(lost.IsGarrison);
		Assert.True(other.IsGarrison);
		// Those at home stay where they are.
		Assert.All(west.Children.Take(2).Concat(east.Children.Take(2)), unit => Assert.False(unit.IsMoving));
	}

	/// <summary>Who changes corps, by division and corps, of divisions made ready.</summary>
	private (int Division, int Corps)[] Adopt()
	{
		foreach (CUnit unit in _top.WithAllBelow().Where(unit => unit.Kind == EUnitKind.Division && unit.SubUnits.Count == 0))
		{
			Fill(unit);
		}
		_state.Outbox.Clear();
		var adopted = new List<(int, int)>();
		_state.AttachTrace = (unit, corps, _) => adopted.Add((unit.Id, corps.Id));
		CSectorAdoption.Run(_state, _germany, _agent, _top);
		Assert.Equal(adopted.Count, _state.Outbox.Count);
		return adopted.ToArray();
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void One_that_cannot_walk_to_its_corps_sector_joins_the_corps_it_stands_among(bool atWar)
	{
		var world = new FrontSectorsTests(cutAfter: 6);
		world._agent.FrontierAtWar = atWar;
		world.Line(1, 2, 3, 8, 9, 10);
		CUnit here = world.Corps(1, 2);
		// Its own corps is short of a division over there, and still it is of no use to it here.
		CUnit across = world.Corps(8, 9, 3);
		world.Hold(here, 1, 2, 3);
		world.Hold(across, 8, 9, 10);
		Assert.Equal(new[] { (across.Children[2].Id, here.Id) }, world.Adopt());
		// Not one about to sail, nor on the march.
		across.Children[2].SealiftTarget = 8;
		Assert.Empty(world.Adopt());
		across.Children[2].SealiftTarget = 0;
		across.Children[2].Path.Add(2);
		Assert.Empty(world.Adopt());
		across.Children[2].Path.Clear();
		// Nor to a corps with enough, and not where most of its corps is here: its sector is to follow it.
		world.Hold(here, 2, 3);
		Assert.Empty(world.Adopt());
		world.Hold(here, 1, 2, 3);
		across.Children[1].Location = 2;
		Assert.Empty(world.Adopt());
	}

	[Fact]
	public void At_peace_a_corps_with_enough_gives_one_to_the_corps_whose_sector_it_stands_in()
	{
		CUnit many = Corps(1, 2, 3, 4), few = Corps(5);
		Hold(many, 1, 2);
		Hold(few, 3, 4, 5);
		// Both are taken, the further from home first.
		Assert.Equal(new[] { (many.Children[3].Id, few.Id), (many.Children[2].Id, few.Id) }, Adopt());
		// One alone where its own would be short without the second.
		Hold(many, 1, 2, 6);
		Assert.Equal(new[] { (many.Children[3].Id, few.Id) }, Adopt());
		// None at war, nor for a player's headquarters that is not to be rearranged.
		_agent.FrontierAtWar = true;
		Assert.Empty(Adopt());
		_agent.FrontierAtWar = false;
		_germany.UnitAi.RunsUnits = false;
		Assert.Empty(Adopt());
		_top.Plan.AllowHqReorg = true;
		Assert.Single(Adopt());
	}

	[Fact]
	public void No_corps_takes_more_than_five_and_none_gives_its_last()
	{
		CUnit full = Corps(1, 1, 1, 1, 1), spare = Corps(3, 2, 2);
		Line(1, 2, 3);
		_agent.LinePositions[1].Want = 9;
		Hold(full, 1, 2);
		Hold(spare, 3);
		Assert.Empty(Adopt());
		CUnit last = Corps(2);
		Hold(last, 4);
		full.Children.RemoveAt(4);
		spare.Children.RemoveRange(1, 2);
		Assert.Empty(Adopt());
	}

	[Fact]
	public void At_war_a_corps_takes_over_its_place_and_whoever_held_it_leaves_only_then()
	{
		// Province 1 is the enemy's; 2 is the west's and held by the east, whose own place is 3.
		_state.Province(1).Controller = new CCountryTag("REB");
		_agent.FrontierAtWar = true;
		Line(2, 3);
		CUnit west = Corps(4);
		CUnit east = Corps(3, 2);
		west.Sector = new CSector { Provinces = { 2 } };
		east.Sector = new CSector { Provinces = { 3 } };
		CUnit comes = west.Children[0], goes = east.Children[1];
		comes.IsGarrison = true;
		CPosition place = _agent.LinePositions[0];
		Relieve(west.Children.Concat(east.Children).ToArray());
		Assert.Equal(2, CAgentUnits.DestinationOrPlace(comes));
		Assert.Equal(2, CAgentUnits.DestinationOrPlace(goes));
		Assert.False(comes.IsGarrison);
		Assert.True(goes.IsGarrison);
		Assert.False(CSectorTakeover.IsLetGo(_state, _agent, goes, place));
		// Once it has come the other is let go, and it stays itself however full the place is.
		comes.AiBound = 0;
		comes.Path.Clear();
		comes.Location = 2;
		_state.ForgetPositions();
		place.Cap = 1;
		_agent.Committed.Clear();
		_agent.Committed.AddRange(new[] { comes, goes, east.Children[0] });
		Assert.True(CSectorTakeover.IsLetGo(_state, _agent, goes, place));
		Assert.False(CSectorTakeover.IsLetGo(_state, _agent, comes, place));
		Assert.True(CSectorTakeover.KeepsItsPlace(_state, _agent, comes, place));
		// Nobody else is sent there to be let go at once - but its own may come.
		Assert.True(CSectorTakeover.WouldBeLetGo(_state, _agent, east.Children[0], place));
		Assert.False(CSectorTakeover.WouldBeLetGo(_state, _agent, comes, place));
		// One held back counts for nothing on the line: with the corps' own no longer the line's, the other stays.
		_agent.Committed.Remove(comes);
		Assert.False(CSectorTakeover.IsLetGo(_state, _agent, goes, place));
	}

	[Fact]
	public void One_called_from_the_reserve_to_its_place_is_the_lines_from_then_on()
	{
		// Both held back: the one that comes would keep the mark, and the reserve call it back every day.
		_state.Province(1).Controller = new CCountryTag("REB");
		_agent.FrontierAtWar = true;
		Line(2, 3);
		CUnit west = Corps(4);
		CUnit east = Corps(3, 2);
		west.Sector = new CSector { Provinces = { 2 } };
		east.Sector = new CSector { Provinces = { 3 } };
		CUnit comes = west.Children[0], goes = east.Children[1];
		comes.IsHeldBack = goes.IsHeldBack = true;
		Relieve(west.Children.Concat(east.Children).ToArray());
		Assert.Equal(2, CAgentUnits.DestinationOrPlace(comes));
		Assert.False(comes.IsHeldBack);
		Assert.True(goes.IsHeldBack);
	}

	[Fact]
	public void Two_that_stay_far_from_the_front_do_not_change_places()
	{
		// The front is province 1 and 2 alone, and the two stand at 11 and 12.
		Line(1, 2);
		CUnit west = Corps(1, 1, 12);
		CUnit east = Corps(2, 2, 2, 11);
		Update();
		_state.Defines.Set("military", CSectorRelief.GainDefine, CFixedPoint.Zero);
		Relieve(west.Children[2], east.Children[3]);
		Assert.False(west.Children[2].IsMoving);
		Assert.False(east.Children[3].IsMoving);
	}

	[Fact]
	public void A_front_that_is_all_new_is_cut_at_once()
	{
		CUnit west = Corps(1, 2, 3);
		Corps(4, 5, 6);
		Update();
		Line(8, 9, 10, 11);
		Update(daily: false);
		Assert.Equal(new[] { 8, 9 }, west.Sector!.Provinces);
	}

	[Fact]
	public void Nobody_changes_places_for_nothing()
	{
		CUnit west = Corps(1, 2, 3);
		CUnit east = Corps(4, 5, 6);
		Update();
		// One far from home and nobody to change with who would be better off: it stays.
		west.Children[2].Location = 6;
		_state.ForgetPositions();
		Relieve(west.Children.Concat(east.Children).ToArray());
		Assert.All(west.Children.Concat(east.Children), unit => Assert.False(unit.IsMoving));
	}

	[Fact]
	public void The_sectors_and_the_days_go_through_a_save()
	{
		CUnit west = Corps(1, 2, 3);
		Corps(4, 5, 6);
		Update();
		CStickyCorps.NoteGiven(_state, west);
		var writer = new CSaveTextWriter();
		CSaveSectors.Write(writer, _state);
		List<CUnit> all = _top.WithAllBelow().ToList();
		var before = all.ConvertAll(Kept);
		all.ForEach(unit => (unit.Sector, unit.TheatreGivenDay) = (null, 0));
		CSaveSectors.Read(_state, ClausewitzParser.Parse(writer.Text).Get(CSaveSectors.Key)!, all.ToDictionary(unit => unit.Id));
		Assert.Equal(before, all.ConvertAll(Kept));
		Assert.Equal(new[] { 1, 2, 3 }, west.Sector!.Provinces);
		Assert.Equal(_state.Date.DayNumber, west.Children[0].TheatreGivenDay);

		static string Kept(CUnit unit) => $"{unit.Id} {unit.Sector?.CutDay} {string.Join(",", unit.Sector?.Provinces ?? new List<int>())} {unit.TheatreGivenDay}";
	}

	[Fact]
	public void Without_the_choice_nothing_is_marked_or_written()
	{
		CUnit division = Corps(1).Children[0];
		_state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>(), System.Array.Empty<EChoice>()));
		CStickyCorps.NoteGiven(_state, _top);
		Assert.Equal(0, division.TheatreGivenDay);
		division.Parent!.Sector = new CSector();
		var writer = new CSaveTextWriter();
		CSaveSectors.Write(writer, _state);
		Assert.DoesNotContain(CSaveSectors.Key, writer.Text);
	}

	[Fact]
	public void A_garrison_post_is_shared_out_with_the_line_but_for_what_the_brigades_hold()
	{
		CUnit west = Corps(1, 2, 3);
		CUnit east = Corps(11, 12);
		Line(1, 2, 3);
		var brigade = new CUnit(EUnitKind.Division, Ger) { Id = ++_nextId, Location = 9 };
		var type = new CSubUnitType("garrison_brigade", EUnitBranch.Land);
		type.Stats.Values.Set(CUnitTotals.Softness, CFixedPoint.One);
		var men = new CSubUnit(type) { Id = ++_nextId, Unit = brigade };
		CUnits.RebuildStats(men);
		brigade.SubUnits.Add(men);
		CGarrisonPosts.Note(_agent, new[] { 9, 11, 12 }, new[] { brigade, east.Children[0], east.Children[1] });
		Assert.Equal(new[] { 11, 12 }, _agent.GarrisonPosts.Keys.OrderBy(id => id));
		Update();
		Assert.Equal(new[] { 1, 2, 3 }, west.Sector!.Provinces);
		// The corps on guard is at home where it stands guard, and no stretch of the front is called its own.
		Assert.Equal(new[] { 11, 12 }, east.Sector!.Provinces);
		Assert.Equal(0, new CSectorHomes(_state, _top).Distance(east.Children[0], 11));
		// Its headquarters has no front to stand behind and goes to the middle of its divisions, with a sector or without.
		Fill(east);
		east.Children[1].Location = 9;
		east.Children[0].Location = 5;
		Assert.Equal(7, new CCommandPosts(_state, _germany, _agent).For(east));
		east.Sector = null;
		Assert.Equal(7, new CCommandPosts(_state, _germany, _agent).For(east));
		// It stays where another place is hardly nearer the middle.
		east.Location = 7;
		east.Children[1].Location = 10;
		Assert.Equal(7, new CCommandPosts(_state, _germany, _agent).For(east));
	}

	[Fact]
	public void A_headquarters_stands_behind_its_stretch_of_the_line_the_higher_the_further_back()
	{
		// The front is province 1, and the land runs back from it.
		Line(1);
		CUnit corps = Headquarters(EUnitKind.Corps), army = Headquarters(EUnitKind.Army), group = Headquarters(EUnitKind.ArmyGroup);
		var posts = new CCommandPosts(_state, _germany, _agent);
		Assert.Equal(2, posts.For(corps));
		Assert.Equal(4, posts.For(army));
		Assert.Equal(6, posts.For(group));
		// Another place in its band has to be nearer by more than 50 kilometres for it to move, and 2 is 100 nearer than 3.
		corps.Location = 3;
		Assert.Equal(2, posts.For(corps));
		// With more garrison posts than places of the line it stands amid its divisions.
		corps.Location = 1;
		corps.Sector = new CSector { Provinces = { 1, 9, 10, 11 } };
		foreach (int place in new[] { 9, 10, 11 })
		{
			corps.Children.Add(new CUnit(EUnitKind.Division, Ger) { Id = ++_nextId, Location = place, Parent = corps });
		}
		Assert.Equal(10, posts.For(corps));

		CUnit Headquarters(EUnitKind kind)
		{
			var unit = new CUnit(kind, Ger) { Id = ++_nextId, Location = 1, Parent = _top, Sector = new CSector { Provinces = { 1 } } };
			_top.Children.Add(unit);
			Fill(unit);
			_state.ForgetPositions();
			return unit;
		}
	}
}
