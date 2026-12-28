using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The player's note on a unit he orders, from the order to the map and through a save, as
/// <c>docs/mechanics/buildqueue.md</c>, section 10, and <c>savegame.md</c>, section 33, have it.
/// </summary>
public class ProductionNoteTests
{
	private static readonly CCountryTag Ger = new("GER");
	private const int Berlin = 1;
	private const string Words = "To be deployed in Cardigan.";

	private static CGameState State(bool enhanced = true)
	{
		var type = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		type.Stats.Values.Set(CSubUnitStats.BuildCostIc, CFixedPoint.FromInt(2));
		type.Stats.Values.Set(CSubUnitStats.BuildTime, CFixedPoint.FromInt(100));
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(30));
		var defines = new CDefines();
		defines.Set(CManpower.MilitarySection, CUnitAvailability.BrigadesInDivision, CFixedPoint.FromInt(4));
		var country = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = Berlin, Manpower = CFixedPoint.FromInt(100) };
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(Berlin, "Berlin", isSea: false) { Owner = Ger, Controller = Ger, Neighbours = System.Array.Empty<int>() },
			},
			new[] { country }, defines: defines)
		{
			SubUnitTypes = new Dictionary<string, CSubUnitType>(System.StringComparer.OrdinalIgnoreCase) { [type.Key] = type },
			HistoryUnitNext = 100,
		};
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>()));
		}
		return state;
	}

	private static CConstruction Order(CGameState state, string note, int size = 1)
	{
		var command = new COrderUnitCommand(Ger, new[] { ("infantry_brigade", "1. Regiment") }, "1. Division", size, note: note);
		Assert.True(command.MayExecute(state));
		command.Execute(state);
		return state.Country(Ger)!.Constructions[^1];
	}

	[Theory]
	[InlineData(null, "")]
	[InlineData("  To Malta \n", "To Malta")]
	[InlineData("one\ttwo\nthree", "one two three")]
	[InlineData("\"a\" §Yb§! £c £ $d$ {e} \\f @g ¤", "a Yb! c  $d$ e f g")]
	[InlineData("\u0091quoted\u0092 \u0096 \u0080", "\u0091quoted\u0092 \u0096 \u0080")]
	[InlineData("bell\u0007 rub\u007F", "bell rub")]
	public void A_note_is_kept_without_what_a_text_or_a_save_would_read_as_its_own(string? typed, string kept)
	{
		Assert.Equal(kept, CProductionNote.Clean(typed));
		Assert.Equal(kept, CProductionNote.Clean(kept));
	}

	[Fact]
	public void A_note_is_no_longer_than_a_box_holds()
	{
		Assert.Equal(CProductionNote.MostCharacters, CProductionNote.Clean(new string('x', 1000)).Length);
	}

	[Fact]
	public void Every_unit_of_a_series_bears_the_note_the_line_has_as_it_is_finished_until_it_is_placed()
	{
		CGameState state = State();
		CCountry country = state.Country(Ger)!;
		CConstruction line = Order(state, " " + Words, size: 2);
		Assert.Equal(Words, line.Note);

		Assert.False(CBuildQueue.Deliver(state, country, line));
		new CSetProductionNoteCommand(Ger, line.Id, "To \"York\"").Execute(state);
		Assert.Equal("To York", line.Note);
		Assert.True(CBuildQueue.Deliver(state, country, line));

		// Written over, the note is the next unit's: the one finished before keeps its own.
		Assert.Equal(Words, country.Deployments[0].DeploymentNote);
		Assert.Equal("To York", country.Deployments[1].DeploymentNote);
		CUnit placed = country.Deployments[0];
		CDeployment.Place(state, country, placed, Berlin);
		Assert.Equal("", placed.DeploymentNote);
	}

	[Fact]
	public void An_order_without_a_note_has_an_empty_one()
	{
		CGameState state = State();
		CConstruction line = Order(state, "");
		CBuildQueue.Deliver(state, state.Country(Ger)!, line);
		Assert.Equal("", line.Note);
		Assert.Equal("", state.Country(Ger)!.Deployments[0].DeploymentNote);
	}

	[Fact]
	public void Only_a_units_line_that_is_still_there_takes_a_note()
	{
		CGameState state = State();
		CConstruction line = Order(state, Words);
		Assert.True(new CSetProductionNoteCommand(Ger, line.Id, "x").MayExecute(state));
		Assert.False(new CSetProductionNoteCommand(Ger, line.Id + 1000, "x").MayExecute(state));
		Assert.False(new CSetProductionNoteCommand(new CCountryTag("XXX"), line.Id, "x").MayExecute(state));

		var building = new CConstruction(Ger) { Id = 77, Building = new CBuilding(0, "fort", 10, "", CFixedPoint.Zero) };
		state.Country(Ger)!.Constructions.Add(building);
		Assert.False(new CSetProductionNoteCommand(Ger, 77, "x").MayExecute(state));
	}

	[Fact]
	public void A_save_of_an_enhanced_game_brings_both_notes_back()
	{
		CGameState state = State();
		CCountry country = state.Country(Ger)!;
		CBuildQueue.Deliver(state, country, Order(state, Words));
		country.Constructions.Clear();
		Order(state, "Reserve, \u0096 for \u0091York\u0092");
		Order(state, "");

		string text = Written(state);
		Assert.Contains("\t" + CSaveLines.NoteKey + "=\"" + Words + "\"\r\n", text);
		Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(text, CSaveLines.NoteKey).Count);

		CCountry loaded = Read(text, out CSaveReport report).Country(Ger)!;
		Assert.DoesNotContain(report.Lines(), line => line.Contains(CSaveLines.NoteKey, System.StringComparison.Ordinal));
		Assert.Equal(new[] { "Reserve, \u0096 for \u0091York\u0092", "" }, loaded.Constructions.ConvertAll(line => line.Note));
		Assert.Equal(Words, Assert.Single(loaded.Deployments).DeploymentNote);
	}

	[Fact]
	public void A_faithful_games_save_and_a_game_without_notes_hold_no_key_of_ours()
	{
		CGameState faithful = State(enhanced: false);
		Order(faithful, Words);
		Assert.DoesNotContain(CSaveLines.NoteKey, Written(faithful));

		CGameState without = State();
		Order(without, "");
		Assert.DoesNotContain(CSaveLines.NoteKey, Written(without));
	}

	[Fact]
	public void A_replay_holds_the_note_and_one_recorded_before_there_were_notes_still_orders()
	{
		CGameState state = State();
		var order = new COrderUnitCommand(Ger, new[] { ("infantry_brigade", "1. Regiment") }, "1. Division", note: Words);
		string json = Json(order);
		Replayed(json, state).Execute(state);
		CConstruction line = Assert.Single(state.Country(Ger)!.Constructions);
		Assert.Equal(Words, line.Note);

		Replayed(Json(new CSetProductionNoteCommand(Ger, line.Id, "To York")), state).Execute(state);
		Assert.Equal("To York", line.Note);

		string earlier = json.Replace(",\"_note\":\"" + Words + "\"", "").Replace("\"_note\":\"" + Words + "\",", "");
		Assert.DoesNotContain("_note", earlier);
		Replayed(earlier, state).Execute(state);
		Assert.Equal("", state.Country(Ger)!.Constructions[1].Note);
	}

	private static string Written(CGameState state)
	{
		var writer = new CSaveTextWriter();
		writer.OpenRoot();
		CSaveLines.WriteQueue(writer, state, state.Country(Ger)!);
		CSaveLines.WriteDeployments(writer, state, state.Country(Ger)!);
		return writer.Text;
	}

	private static CGameState Read(string text, out CSaveReport report)
	{
		CGameState state = State();
		CCountry country = state.Country(Ger)!;
		var ids = new CSaveIds();
		ids.SetHistoryNext(100);
		report = new CSaveReport();
		var units = new CSaveUnitReader(state, ids, report);
		foreach (ClausewitzNode block in ClausewitzParser.Parse(text).Children)
		{
			if (block.Key == "military_construction")
			{
				CSaveLines.ReadMilitary(state, country, block, ids, report);
			}
			else
			{
				Assert.Equal("unit_deployment", block.Key);
				CSaveLines.ReadUnitDeployment(country, block, ids, units, report);
			}
		}
		units.Finish();
		return state;
	}

	private static string Json(CCommand command)
	{
		using var buffer = new MemoryStream();
		using (var writer = new Utf8JsonWriter(buffer))
		{
			CCommandCodec.Write(writer, command);
		}
		return Encoding.UTF8.GetString(buffer.ToArray());
	}

	private static CCommand Replayed(string json, CGameState state)
	{
		using JsonDocument document = JsonDocument.Parse(json);
		return CCommandCodec.Read(document.RootElement, state);
	}
}
