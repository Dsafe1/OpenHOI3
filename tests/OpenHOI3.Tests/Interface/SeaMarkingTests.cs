using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>Seas marked on the map, against <c>docs/mechanics/ownconvoys.md</c>, section 7: the box, the click, and what is said before a mark that stops convoys.</summary>
public class SeaMarkingTests : COwnConvoyWorld
{
	private readonly CConvoyDrawing _drawing;
	private readonly CSeaMarking _seasMarked;

	public SeaMarkingTests()
	{
		_state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), new[] { EChoice.OwnConvoys, EChoice.ConvoySeaMarks }));
		_drawing = new CConvoyDrawing(_state, Ger);
		_seasMarked = _drawing.Seas;
	}

	private static string Localise(string key) => key switch
	{
		"OPENHOI_CONVOY_STOPS" => "stops $NUM$",
		"OPENHOI_CONVOY_STOPS_ELSEWHERE" => "elsewhere $NUM$",
		"OPENHOI_CONVOY_WAY" => "$FROM$>$TO$",
		"OPENHOI_CONVOY_SEA_SUPPLY" => "sup $WAY$",
		"OPENHOI_CONVOY_SEA_RESOURCES" => "res $WAY$",
		"OPENHOI_CONVOY_SEA_CONVOYS" => "pass $NUM$",
		"OPENHOI_CONVOY_SEA_DANGER" => "danger $DANGER$",
		"OPENHOI_CONVOY_SEAS_MARKED" => "$AVOID$/$NEVER$",
		"OPENHOI_CONVOY_AND_MORE" => "+$NUM$",
		"OPENHOI_CONVOY_SEA_SAME" => "$CONVOY$ x$NUM$",
		_ when key.StartsWith("OPENHOI_CONVOY_", StringComparison.Ordinal) => key["OPENHOI_CONVOY_".Length..],
		_ => key,
	};

	private void Give(CSeaOrder? order)
	{
		Assert.NotNull(order);
		Assert.True(_seasMarked.Command(order).MayExecute(_state));
		_seasMarked.Command(order).Execute(_state);
	}

	private CConvoy Sailing(CConvoy convoy)
	{
		convoy.Transports = 1;
		return convoy;
	}

	[Fact]
	public void A_box_holds_the_seas_whose_middle_lies_in_it_whichever_way_it_is_drawn()
	{
		Assert.Equal(_seas[1..3], _seasMarked.InBox(150, 50, 350, 150, 10000));
		Assert.Equal(_seas[1..3], _seasMarked.InBox(350, 150, 150, 50, 10000));
		Assert.Empty(_seasMarked.InBox(150, 101, 350, 150, 10000));
	}

	[Fact]
	public void A_box_over_the_maps_edge_holds_what_is_on_either_side()
	{
		Assert.Equal(new[] { _seas[0], _seas[3] }, _seasMarked.InBox(390, 50, 610, 150, 500));
	}

	[Fact]
	public void Painting_gives_only_the_seas_that_change()
	{
		Give(_seasMarked.Paint(new[] { _seas[0], _kiel }));
		Assert.Equal(ESeaMark.Avoid, _seasMarked.At(_seas[0]));
		Assert.Equal(new[] { _seas[1] }, _seasMarked.Paint(new[] { _seas[0], _seas[1] })!.Seas);
		Assert.Null(_seasMarked.Paint(new[] { _seas[0] }));
		_seasMarked.Brush = ESeaMark.None;
		Give(_seasMarked.Paint(_seas));
		Assert.Empty(_seasMarked.Marks);
		Assert.Null(_seasMarked.ClearAll());
	}

	[Fact]
	public void Painting_over_marks_of_the_AIs_makes_them_the_players_and_a_click_takes_one_off()
	{
		new CMarkSeasCommand(Ger, _seas[..2], ESeaMark.Avoid, byAi: true).Execute(_state);
		Assert.Empty(_germany.SeaMarksByHand);

		Give(_seasMarked.Paint(_seas[..1]));
		Assert.Equal(_seas[..1], _germany.SeaMarksByHand);
		Assert.Equal(ESeaMark.Avoid, _seasMarked.At(_seas[0]));
		Assert.Null(_seasMarked.Paint(_seas[..1]));

		Give(_seasMarked.Click(_seas[1]));
		Assert.Equal(ESeaMark.None, _seasMarked.At(_seas[1]));
	}

	[Fact]
	public void A_second_click_takes_the_mark_off_and_another_brush_changes_it()
	{
		Give(_seasMarked.Click(_seas[0]));
		_seasMarked.Brush = ESeaMark.Never;
		Give(_seasMarked.Click(_seas[0]));
		Assert.Equal(ESeaMark.Never, _seasMarked.At(_seas[0]));
		Give(_seasMarked.Click(_seas[0]));
		Assert.Equal(ESeaMark.None, _seasMarked.At(_seas[0]));
		Assert.Null(_seasMarked.Click(_kiel));
		_seasMarked.Brush = ESeaMark.None;
		Assert.Null(_seasMarked.Click(_seas[0]));
	}

	[Fact]
	public void Never_over_the_only_way_names_the_convoys_it_would_stop_and_changes_nothing()
	{
		CConvoy own = Sailing(Own(_kiel, _tsingtao));
		CConvoy home = Sailing(Make(_second, _hamburg, supplies: false));
		_seasMarked.Brush = ESeaMark.Never;
		CSeaOrder order = _seasMarked.Click(_seas[1])!;

		Assert.Equal(new[] { own, home }, _seasMarked.WouldStop(order));
		Assert.Empty(_seasMarked.Marks);
		Assert.True(own.Path.Count > 2);
		Assert.Equal($"stops 2\nsup P{_kiel}>P{_tsingtao}\nres P{_second}>P{_hamburg}\nSTOPS_WHAT", CSeaMarkText.Warning(Localise, _state, _seasMarked.WouldStop(order)));
		Assert.EndsWith("\nSTOPS_WHAT\nelsewhere 3", CSeaMarkText.Warning(Localise, _state, _seasMarked.WouldStop(order), elsewhere: 3));

		// What was said is what comes: the two stop, and none is named twice.
		Give(order);
		Assert.All(_germany.Convoys, convoy => Assert.StartsWith("STOPPED_NEVER", COwnConvoyText.Stopped(Localise, _state, convoy)));
		Assert.Empty(_seasMarked.WouldStop(_seasMarked.Click(_seas[2])!));
	}

	[Fact]
	public void Convoys_that_read_the_same_are_one_line_with_their_number_where_the_mod_words_it()
	{
		CConvoy supplies = Make(_kiel, _tsingtao, supplies: true);
		CConvoy first = Make(_second, _hamburg, supplies: false);
		CConvoy again = Make(_second, _hamburg, supplies: false);
		CConvoy back = Make(_hamburg, _second, supplies: false);
		CConvoy[] all = { supplies, first, again, back, back, first };
		string one = $"sup P{_kiel}>P{_tsingtao}";
		string home = $"res P{_second}>P{_hamburg}";
		string away = $"res P{_hamburg}>P{_second}";

		Assert.Equal($"stops 6\n{one}\n{home} x3\n{away} x2\nSTOPS_WHAT", CSeaMarkText.Warning(Localise, _state, all));
		// A mod without the text: a line each, and the sixth counted.
		Assert.Equal($"stops 6\n{one}\n{home}\n{home}\n{away}\n{away}\n+1\nSTOPS_WHAT",
			CSeaMarkText.Warning(key => key == "OPENHOI_CONVOY_SEA_SAME" ? key : Localise(key), _state, all));
	}

	[Fact]
	public void To_avoid_stops_none()
	{
		Sailing(Own(_kiel, _tsingtao));
		Assert.Empty(_seasMarked.WouldStop(_seasMarked.Paint(_seas)!));
	}

	[Fact]
	public void Supplies_are_named_first_and_a_long_list_is_cut()
	{
		int[] ports = { _kiel, _hamburg, _second, _tsingtao };
		var stopped = ports.SelectMany(from => ports.Where(to => to != from).Select(to => Make(from, to, supplies: false))).Take(7).Append(Make(_kiel, _tsingtao, supplies: true)).ToList();
		string[] lines = CSeaMarkText.Warning(Localise, _state, stopped).Split('\n');
		Assert.Equal(8, lines.Length);
		Assert.StartsWith("sup ", lines[1]);
		Assert.Equal("+3", lines[6]);
	}

	[Fact]
	public void A_sea_says_its_mark_its_danger_and_who_passes()
	{
		Own(_kiel, _tsingtao);
		_drawing.BeginSeas();
		Assert.Equal($"§YS{_seas[0]}§!\nSEA_OPEN\npass 1\nsup P{_kiel}>P{_tsingtao}", CSeaMarkText.AtPointer(Localise, _state, _germany, (false, false), _seas[0]));
		War();
		_germany.ConvoyDanger[_seas[0]] = 150;
		_germany.ConvoyDanger[_seas[1]] = 300;
		_drawing.Refresh();
		Assert.Equal((EConvoyDanger.Some, EConvoyDanger.High, EConvoyDanger.None), (_drawing.DangerAt(_seas[0]), _drawing.DangerAt(_seas[1]), _drawing.DangerAt(_seas[2])));
		Assert.Contains("\ndanger SEA_DANGER_MET\n", CSeaMarkText.AtPointer(Localise, _state, _germany, _drawing.DangerFrom(_seas[0]), _seas[0]));
		Assert.DoesNotContain("danger", CSeaMarkText.AtPointer(Localise, _state, _germany, _drawing.DangerFrom(_seas[2]), _seas[2]));
		// The strip speaks of darkened seas only while there are some.
		Assert.EndsWith("\nSEAS_DARK", CSeaMarkText.Hint(Localise, _seasMarked, _drawing.AnyDanger));
		_germany.ConvoyDanger.Clear();
		_drawing.Refresh();
		Assert.DoesNotContain("SEAS_DARK", CSeaMarkText.Hint(Localise, _seasMarked, _drawing.AnyDanger));
		Assert.Equal("", CSeaMarkText.AtPointer(Localise, _state, _germany, (false, false), _kiel));
	}

	[Fact]
	public void The_hint_counts_both_kinds_of_mark()
	{
		Give(_seasMarked.Paint(_seas[..3]));
		_seasMarked.Brush = ESeaMark.Never;
		Give(_seasMarked.Click(_seas[3]));
		Assert.Equal("SEAS_PAINT\n3/1", CSeaMarkText.Hint(Localise, _seasMarked));
	}

	[Fact]
	public void The_marks_lines_are_whole_in_the_convoy_mode_faint_in_the_naval_one_and_in_no_other()
	{
		Assert.Equal(1f, CConvoyMapColours.Hatch(inMode: true, inNaval: false));
		Assert.InRange(CConvoyMapColours.Hatch(inMode: false, inNaval: true), 0.01f, 0.3f);
		Assert.Equal(0f, CConvoyMapColours.Hatch(inMode: false, inNaval: false));
		Assert.NotEqual(CConvoyMapColours.Of(ESeaMark.Avoid), CConvoyMapColours.Of(ESeaMark.Never));
	}

	[Fact]
	public void A_marked_sea_is_darkened_by_its_danger_as_any_other_and_filled_by_nothing()
	{
		War();
		_germany.ConvoyDanger[_seas[0]] = 300;
		Give(_seasMarked.Paint(_seas[..2]));
		_drawing.BeginSeas();
		Assert.Equal(new CColor(0f, 0f, 0f), CConvoyMapColours.Over(_drawing, _state.Province(_seas[0]))!.Value with { A = 1f });
		Assert.Null(CConvoyMapColours.Over(_drawing, _state.Province(_seas[1])));
		Assert.Null(CConvoyMapColours.Over(_drawing, _state.Province(_kiel)));
	}

	[Fact]
	public void The_mode_darkens_dangerous_seas_and_leaves_land_to_its_own_colours()
	{
		War();
		_germany.ConvoyDanger[_seas[0]] = 300;
		_drawing.Browse();
		Assert.NotNull(CConvoyMapColours.Over(_drawing, _state.Province(_seas[0])));
		Assert.Null(CConvoyMapColours.Over(_drawing, _state.Province(_berlin)));
		CColor ours = CConvoyMapColours.Ground(_state, _state.Province(_berlin), Ger);
		Assert.NotEqual(ours, CConvoyMapColours.Ground(_state, _state.Province(_warsaw), Ger));
	}

	[Fact]
	public void A_game_without_the_choice_has_no_brushes()
	{
		_state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), new[] { EChoice.OwnConvoys }));
		Assert.False(CSeaMarking.IsOffered(_state));
		_drawing.BeginSeas();
		Assert.Equal(EConvoyDrawing.Browse, _drawing.Stage);
	}
}
