using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Settings;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>The steps of a convoy drawn on the map, against <c>docs/mechanics/ownconvoys.md</c>, section 7.</summary>
public class ConvoyDrawingTests : COwnConvoyWorld
{
	private readonly CConvoyDrawing _drawing;

	public ConvoyDrawingTests()
		: this(chosen: true)
	{
	}

	private ConvoyDrawingTests(bool chosen)
		: base(4, chosen)
	{
		// A harbour at home within five provinces of its depot is fed by land, as the game's define has it.
		_state.Defines.Set(CConvoyRules.MilitarySection, "SUPPLY_SAME_AREA_DIST_CUTOFF", CFixedPoint.FromInt(5));
		_drawing = new CConvoyDrawing(_state, Ger);
	}

	private int[] Lit => _drawing.Lit.Keys.OrderBy(id => id).ToArray();

	private CConvoyLook From(int start, int to)
	{
		_drawing.Begin();
		_drawing.Click(start);
		return _drawing.LookAt(to);
	}

	[Fact]
	public void The_harbours_one_may_start_from_are_lit_by_what_would_sail()
	{
		_drawing.Begin();
		Assert.Equal(EConvoyDrawing.PickStart, _drawing.Stage);
		Assert.Equal(new Dictionary<int, bool> { [_kiel] = true, [_hamburg] = true, [_tsingtao] = false, [_second] = false }, _drawing.Lit);
	}

	[Fact]
	public void A_start_taken_lights_where_it_may_go_and_a_second_click_makes_it()
	{
		_drawing.Begin();
		Assert.Null(_drawing.Click(_kiel));
		Assert.Equal((EConvoyDrawing.PickEnd, _kiel), (_drawing.Stage, _drawing.Start));
		Assert.Equal(new[] { _tsingtao, _second }, Lit);

		CCommand command = Assert.IsType<COwnConvoyCommand>(_drawing.Click(_tsingtao));
		command.Execute(_state);
		CConvoy made = Assert.Single(_germany.Convoys);
		Assert.Equal((_kiel, _tsingtao, true, true, -1, -1), (made.Start, made.End, made.IsOwn, made.IsSupply, made.KeepTransports, made.KeepEscorts));
		Assert.Equal((EConvoyDrawing.PickStart, 0), (_drawing.Stage, _drawing.Start));
	}

	[Fact]
	public void From_a_harbour_overseas_it_brings_resources_home()
	{
		_drawing.Begin();
		_drawing.Click(_second);
		Assert.Equal(new[] { _kiel, _hamburg }.OrderBy(id => id), Lit);
		_drawing.Click(_kiel)!.Execute(_state);
		Assert.False(Assert.Single(_germany.Convoys).IsSupply);
	}

	[Fact]
	public void Back_lets_the_start_go_and_then_puts_the_tool_down()
	{
		_drawing.Begin();
		_drawing.Click(_kiel);
		_drawing.Back();
		Assert.Equal((EConvoyDrawing.PickStart, 0), (_drawing.Stage, _drawing.Start));
		_drawing.Back();
		Assert.Equal(EConvoyDrawing.Browse, _drawing.Stage);
		Assert.Empty(_drawing.Lit);
	}

	[Fact]
	public void A_click_on_what_is_not_lit_changes_nothing()
	{
		_drawing.Begin();
		Assert.Null(_drawing.Click(_warsaw));
		Assert.Equal(EConvoyDrawing.PickStart, _drawing.Stage);
		_drawing.Click(_kiel);
		Assert.Null(_drawing.Click(_hamburg));
		Assert.Equal((EConvoyDrawing.PickEnd, _kiel), (_drawing.Stage, _drawing.Start));
	}

	[Fact]
	public void The_sea_before_one_lit_harbour_means_it_and_before_two_means_neither()
	{
		_drawing.Begin();
		Assert.Equal(0, _drawing.HarbourAt(_seas[0]));
		Assert.Equal(_kiel, _drawing.HarbourAt(_kiel));
		Assert.Equal(0, _drawing.HarbourAt(_inland));
		_state.Province(_second).Controller = Pol;
		_drawing.Refresh();
		Assert.Equal(_tsingtao, _drawing.HarbourAt(_seas[^1]));
	}

	[Fact]
	public void The_look_has_the_way_the_ships_and_what_is_landed()
	{
		CConvoyLook look = From(_kiel, _tsingtao);
		Assert.True(look.MayMake);
		Assert.Equal(new[] { _kiel }.Concat(_seas).Append(_tsingtao), look.Path);
		Assert.Equal((2, 0), (look.Needed, look.Escorts));
		Assert.Equal(CFixedPoint.FromInt(60), look.Lands);
		Assert.Null(look.Replaces);
		Assert.Empty(_germany.Convoys);
	}

	[Fact]
	public void At_war_it_wants_escorts()
	{
		War();
		Assert.True(From(_kiel, _tsingtao).Escorts > 0);
	}

	[Fact]
	public void The_automatic_convoy_whose_place_it_takes_is_named()
	{
		CConvoy automatic = Make(_hamburg, _tsingtao, supplies: true);
		Assert.Same(automatic, From(_kiel, _tsingtao).Replaces);
		Assert.Null(From(_kiel, _second).Replaces);
	}

	[Fact]
	public void Where_no_way_leads_it_cannot_be_made()
	{
		foreach (int sea in _seas)
		{
			_state.Province(sea).Edges = System.Array.Empty<OpenHOI3.Sim.Provinces.CProvinceEdge>();
		}
		CConvoyLook look = From(_kiel, _tsingtao);
		Assert.True(look.HasNoWay);
		Assert.False(look.MayMake);
		Assert.Null(_drawing.Click(_tsingtao));
	}

	[Fact]
	public void A_start_lost_while_the_game_runs_is_asked_for_again()
	{
		_drawing.Begin();
		_drawing.Click(_kiel);
		_state.Province(_kiel).Controller = Pol;
		_drawing.Refresh();
		Assert.Equal((EConvoyDrawing.PickStart, 0), (_drawing.Stage, _drawing.Start));
	}

	[Fact]
	public void The_Arcade_game_mode_lights_the_harbours_for_resources_alone()
	{
		_state.GamePlay.GameMode = CGamePlaySettings.ArcadeMode;
		_drawing.Begin();
		Assert.Equal(new[] { _tsingtao, _second }, Lit);
		Assert.Equal((true, EOwnConvoyRefusal.Arcade), _drawing.StartAt(_kiel));
	}

	[Fact]
	public void Without_the_choice_there_is_nothing_to_draw()
	{
		var world = new ConvoyDrawingTests(chosen: false);
		world._drawing.Begin();
		Assert.Equal(EConvoyDrawing.Off, world._drawing.Stage);
		Assert.False(CConvoyDrawing.IsOffered(world._state));
	}

	[Fact]
	public void A_convoy_shown_is_let_go_as_it_ends()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		_drawing.Show(own);
		Assert.Same(own, _drawing.Shown);
		_germany.Convoys.Clear();
		_drawing.Refresh();
		Assert.Equal(EConvoyDrawing.Browse, _drawing.Stage);
	}

	[Fact]
	public void Only_what_the_player_made_may_be_taken_away()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		CConvoy automatic = Make(_hamburg, _second, supplies: true);
		_drawing.Browse();
		Assert.Equal(new[] { own, automatic }, _drawing.Pickable);
		_drawing.BeginRemove();
		Assert.Equal(new[] { own }, _drawing.Pickable);
		Assert.Equal(EConvoyRemoval.Automatic, CConvoyDrawing.MayRemove(_state, automatic));
		Assert.Null(_drawing.Remove(automatic.Id));

		_drawing.Remove(own.Id)!.Execute(_state);
		Assert.Equal(new[] { automatic }, _germany.Convoys);
		Assert.Null(_drawing.Remove(own.Id));
		Assert.Equal(EConvoyDrawing.Remove, _drawing.Stage);
	}

	[Fact]
	public void With_the_automatic_convoys_off_any_of_their_kind_may_be_taken_away_but_a_trades_never()
	{
		CConvoy supplies = Make(_hamburg, _second, supplies: true);
		CConvoy resources = Make(_tsingtao, _kiel, supplies: false);
		_germany.AutoSupplyConvoys = false;
		Assert.Equal(EConvoyRemoval.May, CConvoyDrawing.MayRemove(_state, supplies));
		Assert.Equal(EConvoyRemoval.Automatic, CConvoyDrawing.MayRemove(_state, resources));
		supplies.IsTrade = true;
		Assert.Equal(EConvoyRemoval.Anothers, CConvoyDrawing.MayRemove(_state, supplies));
	}

	[Fact]
	public void The_far_end_tells_a_convoy_from_the_others()
	{
		Assert.Equal(_second, CConvoyDrawing.FarEnd(Make(_hamburg, _second, supplies: true)));
		Assert.Equal(_tsingtao, CConvoyDrawing.FarEnd(Make(_tsingtao, _kiel, supplies: false)));
	}

	[Fact]
	public void Harbours_are_coloured_by_what_sails_and_other_land_is_darkened()
	{
		Assert.Null(CConvoyMapColours.Over(_drawing, _state.Province(_kiel)));
		_drawing.Begin();
		CColor supplies = CConvoyMapColours.Over(_drawing, _state.Province(_kiel))!.Value;
		CColor resources = CConvoyMapColours.Over(_drawing, _state.Province(_tsingtao))!.Value;
		CColor other = CConvoyMapColours.Over(_drawing, _state.Province(_berlin))!.Value;
		Assert.Equal(CConvoyMapColours.Supplies, supplies with { A = 1f });
		Assert.Equal(CConvoyMapColours.Resources, resources with { A = 1f });
		Assert.Equal((0f, 0f, 0f), (other.R, other.G, other.B));
		Assert.Null(CConvoyMapColours.Over(_drawing, _state.Province(_seas[0])));
	}

	[Fact]
	public void The_line_runs_from_harbour_to_harbour_and_in_one_piece_over_the_edge()
	{
		var bases = new CMapPosition[_provinces.Count];
		bases[_kiel] = new CMapPosition(95, 90);
		List<Vector2> corners = CConvoyWayLine.Corners(_state, new[] { _kiel, _seas[0], _seas[3], _tsingtao }, bases, 500);
		Assert.Equal(new Vector2(95, 90), corners[0]);
		Assert.Equal(new Vector2(-100, 100), corners[2]);   // 400 is nearer 100 over the edge of a map 500 wide
		Assert.Equal(new Vector2(-90, 100), corners[3]);
		List<Vector2> line = CConvoyWayLine.Through(corners);
		Assert.Equal((corners[0], corners[^1]), (line[0], line[^1]));
		Assert.Empty(CConvoyWayLine.Through(new List<Vector2>()));
	}

	[Fact]
	public void An_own_convoy_has_an_arrow_of_its_own_drawn_over_the_others()
	{
		Own(_kiel, _tsingtao);
		Make(_hamburg, _second, supplies: true);
		var bases = new CMapPosition[_provinces.Count];
		Assert.Equal(new[] { CArrowTypes.Attack, CArrowTypes.OwnConvoy }, CConvoyArrows.Of(_state, _germany, bases, 10000).Select(arrow => arrow.Type));
	}
}
