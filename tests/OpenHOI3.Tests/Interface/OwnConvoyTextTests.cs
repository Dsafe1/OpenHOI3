using System;
using System.Linq;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>What is said of own convoys, against <c>docs/mechanics/ownconvoys.md</c>, section 7. The words are the mod's: a stand-in gives each key with its places.</summary>
public class OwnConvoyTextTests : COwnConvoyWorld
{
	public OwnConvoyTextTests()
	{
		_state.Defines.Set(CConvoyRules.MilitarySection, "SUPPLY_SAME_AREA_DIST_CUTOFF", CFixedPoint.FromInt(5));
	}

	private static string Localise(string key) => key switch
	{
		"OPENHOI_CONVOY_WAY" => "$FROM$>$TO$",
		"OPENHOI_CONVOY_TRANSPORTS" => "tra $NEED$ of $FREE$",
		"OPENHOI_CONVOY_ESCORTS" => "esc $NEED$ of $FREE$",
		"OPENHOI_CONVOY_LANDS" => "lands $VALUE$",
		"OPENHOI_CONVOY_SEAS" => "seas $NUM$",
		"OPENHOI_CONVOY_YIELDS" => "yields $GOODS$",
		"OPENHOI_CONVOY_REPLACES" => "instead of $WAY$ with $NUM$",
		"OPENHOI_CONVOY_KEEPS" => "keeps $TRA$ and $ESC$",
		"OPENHOI_CONVOY_KEEPS_NONE" => "none to $NAME$",
		"OPENHOI_CONVOY_KEEPS_TOO_MANY" => "more than $NEED$",
		"OPENHOI_CONVOY_STOPPED_PORT" => "$NAME$ lost to $COUNTRY$",
		"OPENHOI_CONVOY_STOPPED_NEVER" => "never $SEAS$",
		"OPENHOI_CONVOY_AND_MORE" => "and $NUM$",
		"OPENHOI_CONVOY_NO_NOT_OURS" => "held by $COUNTRY$",
		"METAL_IRO" => "Metal",
		_ when key.StartsWith("OPENHOI_CONVOY_", StringComparison.Ordinal) => key["OPENHOI_CONVOY_".Length..],
		_ => key,
	};

	private string AtPointer(int start, int harbour)
	{
		var drawing = new CConvoyDrawing(_state, Ger);
		drawing.Begin();
		if (start != 0)
		{
			drawing.Click(start);
		}
		return COwnConvoyText.AtPointer(Localise, _state, _germany, drawing, harbour, start == 0 ? null : drawing.LookAt(harbour));
	}

	[Fact]
	public void A_convoy_pointed_at_says_its_way_what_a_click_does_and_what_lies_under_it()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		var drawing = new CConvoyDrawing(_state, Ger);
		drawing.Browse();
		string[] browsed = COwnConvoyText.AtConvoy(Localise, _state, drawing, own, 2).Split('\n');
		Assert.Equal($"§YP{_kiel}>P{_tsingtao}§!", browsed[0]);
		Assert.Equal("KIND_SUPPLIES", browsed[1]);
		Assert.Equal("MORE_HERE_CLICK", browsed[^1]);
		drawing.BeginRemove();
		string[] removed = COwnConvoyText.AtConvoy(Localise, _state, drawing, own, 0).Split('\n');
		Assert.Equal(new[] { "§RREMOVE_CLICK§!", "REMOVE_AUTOMATIC" }, removed[^2..]);
	}

	[Fact]
	public void The_bar_says_what_a_click_does()
	{
		Own(_kiel, _tsingtao);
		var drawing = new CConvoyDrawing(_state, Ger);
		string Next() => COwnConvoyText.Next(Localise, _state, drawing);
		drawing.Browse();
		Assert.Equal("BROWSE", Next());
		drawing.BeginRemove();
		Assert.Equal("REMOVE_PICK", Next());
		drawing.Begin();
		Assert.Equal("PICK_START", Next());
		drawing.Click(_kiel);
		Assert.Equal("FROM PICK_END_SUPPLIES", Next());
		drawing.Show(_germany.Convoys[0]);
		Assert.Equal("", Next());
	}

	[Fact]
	public void The_button_that_removes_says_why_it_may_not()
	{
		CConvoy automatic = Make(_hamburg, _second, supplies: true);
		Assert.Equal("REMOVE_NOT_OWN", COwnConvoyText.RemovalTip(Localise, _state, automatic).Text);
		_germany.AutoSupplyConvoys = false;
		Assert.Equal("REMOVE_THIS_TIP", COwnConvoyText.RemovalTip(Localise, _state, automatic).Text);
		automatic.IsTrade = true;
		Assert.Equal("NO_ANOTHERS", COwnConvoyText.RemovalTip(Localise, _state, automatic).Text);
	}

	[Fact]
	public void A_harbour_to_start_from_says_what_would_sail()
	{
		Yield(_inland, 3);
		Assert.Equal($"§YP{_kiel}§!\nSTARTS_SUPPLIES", AtPointer(0, _kiel));
		Assert.Equal($"§YP{_tsingtao}§!\nSTARTS_RESOURCES\nyields 3.0 Metal", AtPointer(0, _tsingtao));
		Assert.Equal("", AtPointer(0, 0));
	}

	[Fact]
	public void A_harbour_to_go_to_says_what_the_convoy_would_be()
	{
		_germany.Transports = 5;
		Assert.Equal($"§YP{_kiel}>P{_tsingtao}§!\nlands 60.0\ntra 2 of §G5§!\nseas 4\nCLICK", AtPointer(_kiel, _tsingtao));
		Make(_hamburg, _tsingtao, supplies: true).Transports = 1;
		_germany.Transports = 0;
		Assert.Equal($"§YP{_kiel}>P{_tsingtao}§!\nlands 60.0\ntra 2 of §R1§!\nseas 4\ninstead of P{_hamburg}>P{_tsingtao} with 1\nCLICK",
			AtPointer(_kiel, _tsingtao));
	}

	[Fact]
	public void Each_harbour_refused_says_why()
	{
		_state.Province(_second).Controller = Pol;
		Assert.Equal($"§YP{_kiel}>P{_second}§!\n§Rheld by POL§!", AtPointer(_kiel, _second));
		Assert.EndsWith("§RNO_BY_LAND§!", AtPointer(_kiel, _hamburg));
		Assert.EndsWith("§RNO_SAME§!", AtPointer(_kiel, _kiel));
		Assert.EndsWith("§RNO_PORT§!", AtPointer(_kiel, _inland));
		Own(_hamburg, _tsingtao);
		Assert.EndsWith("§RNO_TWICE§!", AtPointer(_kiel, _tsingtao));
	}

	/// <summary>None of them falls to the line that says nothing but that it cannot be done, save those no window can come to.</summary>
	[Fact]
	public void Every_refusal_a_player_meets_has_a_line_of_its_own()
	{
		EOwnConvoyRefusal[] bare = Enum.GetValues<EOwnConvoyRefusal>()
			.Where(refusal => COwnConvoyText.Refusal(Localise, _state, refusal, _kiel, _tsingtao) == "NO").ToArray();
		Assert.Equal(new[] { EOwnConvoyRefusal.NotInThisGame, EOwnConvoyRefusal.Number, EOwnConvoyRefusal.StartNotHome,
			EOwnConvoyRefusal.StartAtHome, EOwnConvoyRefusal.NoSuchConvoy, EOwnConvoyRefusal.NotOwn }, bare);
	}

	[Fact]
	public void The_own_ones_stand_first_and_say_what_they_keep()
	{
		CConvoy automatic = Make(_kiel, _second, supplies: true);
		CConvoy own = Own(_kiel, _tsingtao, transports: 4);
		own.Transports = automatic.Transports = 1;
		Assert.Equal(new[] { own, automatic }, COwnConvoyText.OwnFirst(_state, CConvoyWindowText.Rows(_state, _germany)));

		var original = new CTooltip { Text = "original" };
		Assert.Equal("§YIS_OWN§! keeps 4 and AS_MANY\noriginal", Row(own, original, Ger).Text);
		Assert.Equal("IS_AUTOMATIC\noriginal", Row(automatic, original, Ger).Text);
	}

	private CTooltip Row(CConvoy convoy, CTooltip original, CCountryTag viewer) => COwnConvoyText.RowTooltip(Localise, _state, convoy, original, viewer,
		() => CConvoyStop.Of(_state, CSupplyNetworks.Refresh(_state), convoy));

	private string Note(CConvoy convoy) =>
		COwnConvoyText.Note(Localise, _state, convoy, CConvoyStop.Of(_state, CSupplyNetworks.Refresh(_state), convoy));

	[Fact]
	public void One_that_does_not_sail_says_why()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		Assert.Equal("STOPPED_NONE_FREE", COwnConvoyText.Stopped(Localise, _state, own));
		_germany.Transports = 1;
		Assert.Equal("STOPPED_SHIPS", COwnConvoyText.Stopped(Localise, _state, own));
		own.Transports = 2;
		Assert.Null(COwnConvoyText.Stopped(Localise, _state, own));
		_state.Province(_tsingtao).Controller = Pol;
		Assert.Equal($"P{_tsingtao} lost to POL", COwnConvoyText.Stopped(Localise, _state, own));
		Assert.Equal($"§RP{_tsingtao} lost to POL§!", Note(own));
	}

	[Fact]
	public void The_seas_to_blame_are_named_and_more_than_two_counted()
	{
		_state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), new[] { EChoice.OwnConvoys, EChoice.ConvoySeaMarks }));
		CConvoy own = Own(_kiel, _tsingtao);
		own.Transports = 2;
		new CMarkSeasCommand(Ger, _seas[..3], ESeaMark.Never).Execute(_state);
		CConvoyStop stop = CConvoyStop.Of(_state, CSupplyNetworks.Refresh(_state), own);
		Assert.Equal($"never S{_seas[0]}, S{_seas[1]}, and 1", COwnConvoyText.Stopped(Localise, _state, own, stop));
		Assert.Equal("ADVICE_NEVER_OWN", COwnConvoyText.Advice(Localise, _state, own, stop));
		var original = new CTooltip { Text = "original" };
		Assert.Equal($"§YIS_OWN§! KEEPS_AS_NEEDED\n§Rnever S{_seas[0]}, S{_seas[1]}, and 1§!\nADVICE_NEVER_OWN\noriginal",
			Row(own, original, Ger).Text);
		Assert.Same(original, Row(own, original, Pol));
	}

	[Fact]
	public void Keeping_none_is_said_to_keep_automatic_out_as_well()
	{
		CConvoy own = Own(_kiel, _tsingtao, transports: 0);
		Assert.Equal($"§Ynone to P{_tsingtao}§!", Note(own));
		Assert.Equal("0/0", COwnConvoyText.TransportsValue(_state, own));
		Assert.Equal("IS_AUTOMATIC", Note(Ready(Make(_kiel, _second, supplies: true))));
	}

	[Fact]
	public void Keeping_more_than_it_wants_is_said_to_bring_nothing()
	{
		CConvoy own = Ready(Own(_kiel, _tsingtao));
		Assert.Equal(2, CConvoyRules.DesiredTransports(_state, own));
		foreach ((int kept, string note) in new[] { (CConvoy.AsNeeded, ""), (1, ""), (2, ""), (3, "§Ymore than 2§!") })
		{
			own.KeepTransports = kept;
			Assert.Equal(note, Note(own));
		}
		// One that does not sail says that first.
		own.Transports = 0;
		Assert.Equal("§RSTOPPED_NONE_FREE§!", Note(own));
	}

	[Fact]
	public void One_just_drawn_keeps_both_kinds_of_ship_as_needed()
	{
		Make(_kiel, _tsingtao, supplies: true).KeepTransports = 7;
		var drawing = new CConvoyDrawing(_state, Ger);
		drawing.Begin();
		drawing.Click(_kiel);
		drawing.Click(_tsingtao)!.Execute(_state);
		CConvoy own = Assert.Single(_germany.Convoys);
		Assert.Equal((true, CConvoy.AsNeeded, CConvoy.AsNeeded), (own.IsOwn, own.KeepTransports, own.KeepEscorts));
		Assert.Equal("KEEPS_AS_NEEDED", COwnConvoyText.Keeps(Localise, own));
	}

	private static CConvoy Ready(CConvoy convoy)
	{
		convoy.Transports = 1;
		return convoy;
	}

	[Fact]
	public void A_step_goes_on_from_what_is_needed_and_stops_at_none()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		Run(COwnConvoyText.Step(_state, own, transports: true, 1)!);
		Assert.Equal((3, -1), (own.KeepTransports, own.KeepEscorts));
		Run(COwnConvoyText.Step(_state, own, transports: true, -10)!);
		Assert.Equal(0, own.KeepTransports);
		Assert.Null(COwnConvoyText.Step(_state, own, transports: true, -1));
		Run(COwnConvoyText.Step(_state, own, transports: false, 2)!);
		Assert.Equal((0, 2), (own.KeepTransports, own.KeepEscorts));
		Run(COwnConvoyText.AsNeeded(_state, own, transports: true, on: true));
		Assert.Equal((-1, 2), (own.KeepTransports, own.KeepEscorts));
		Run(COwnConvoyText.AsNeeded(_state, own, transports: true, on: false));
		Assert.Equal(2, own.KeepTransports);
	}

	private void Run(CKeepConvoyShipsCommand command)
	{
		Assert.Equal(EOwnConvoyRefusal.None, command.Refusal(_state));
		command.Execute(_state);
	}

	[Fact]
	public void A_trades_convoy_that_sails_is_left_as_the_original_has_it()
	{
		CConvoy trade = Make(_tsingtao, _kiel, supplies: false);
		trade.IsTrade = true;
		var original = new CTooltip { Text = "original" };
		trade.Transports = 1;
		Assert.Same(original, Row(trade, original, Ger));
		Assert.Null(COwnConvoyText.Stopped(Localise, _state, trade));
		Assert.Equal("IS_ANOTHERS", Note(trade));
		// One that does not sail says why as any other does.
		trade.Transports = 0;
		Assert.Equal("§RSTOPPED_NOTHING§!\noriginal", Row(trade, original, Ger).Text);
	}
}
