using System;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Notes;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Content;

/// <summary>The player's notes in an enhanced save, as <c>docs/mechanics/savegame.md</c>, section 27, has them.</summary>
public class SaveNotesTests
{
	private static CGameState State(bool enhanced = true)
	{
		var state = new CGameState(new CDate(1940, 5, 10),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Sedan", isSea: false) },
			new[] { new CCountry { Tag = new CCountryTag("GER"), Name = "Germany", DefinitionFile = "" } });
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		return state;
	}

	private static string Block(string save)
	{
		int start = save.IndexOf(CSaveNotes.Key + "=", StringComparison.Ordinal);
		return start < 0 ? "" : save[start..save.IndexOf("\r\n}\r\n", start, StringComparison.Ordinal)];
	}

	[Fact]
	public void Notes_go_through_the_save_whatever_was_typed_and_come_back_the_same()
	{
		CGameState state = State();
		int day = state.Date.DayNumber;
		state.Notes.Write("wiki://battle/12", "Battle of Sedan", "Cross the \"Meuse\" here {fast}.\nThen wiki://note/Plan Gelb.\n\nВперёд \\ ok", false, day);
		state.Notes.Write("wiki://note/Plan Gelb", "Plan Gelb", "", true, day + 3);

		string save = CSaveWriter.Write(state);
		ClausewitzNode node = ClausewitzParser.Parse(save).Get(CSaveNotes.Key)!;
		CGameState loaded = State();
		var report = new CSaveReport();
		CSaveNotes.Read(loaded, node, report);

		Assert.Empty(report.UnreadKeys);
		Assert.Equal(state.Notes.All(), loaded.Notes.All());
		// Written again from what was read: the same, word for word.
		Assert.Equal(Block(save), Block(CSaveWriter.Write(loaded)));
		// The count of notes written goes on from the save's.
		loaded.Notes.Write("wiki://country/GER", "Germany", "x", false, day);
		Assert.Equal(3, loaded.Notes.Get("wiki://country/GER")!.Order);
	}

	[Fact]
	public void No_notes_and_a_faithful_game_write_no_key()
	{
		Assert.DoesNotContain(CSaveNotes.Key, CSaveWriter.Write(State()));
		CGameState faithful = State(enhanced: false);
		faithful.Notes.Write("wiki://battle/1", "Battle", "text", false, 0);
		Assert.DoesNotContain(CSaveNotes.Key, CSaveWriter.Write(faithful));
	}

	[Fact]
	public void A_line_that_is_no_note_is_reported_and_the_rest_read()
	{
		CGameState state = State();
		state.Notes.Write("wiki://note/A", "A", "kept", true, 5);
		string block = Block(CSaveWriter.Write(state));
		string text = block + "\r\nn={ 1 2 3 }\r\nn={ 1 2 0 notletters tx t }\r\n}\r\n";
		var loaded = State();
		var report = new CSaveReport();
		CSaveNotes.Read(loaded, ClausewitzParser.Parse(text).Get(CSaveNotes.Key)!, report);
		Assert.Equal(2, report.UnreadKeys[(CSaveNotes.Key, "n")]);
		Assert.Equal("kept", loaded.Notes.Get("wiki://note/a")!.Text);
		Assert.Equal(1, loaded.Notes.Count);
	}

	[Fact]
	public void The_notes_are_no_part_of_the_state_hash()
	{
		CGameState state = State();
		ulong[] before = OpenHOI3.Sim.Replay.CStateHash.Of(state);
		state.Notes.Write("wiki://battle/1", "Battle", "text", false, 0);
		Assert.Equal(before, OpenHOI3.Sim.Replay.CStateHash.Of(state));
	}

	[Fact]
	public void Talk_left_empty_is_taken_away_an_article_stays_and_a_rename_is_refused_onto_another()
	{
		var notes = new CPlayerNotes();
		Assert.False(notes.Write("wiki://battle/1", "B", "  ", false, 0));
		notes.Write("wiki://battle/1", "B", "text", false, 0);
		Assert.True(notes.Write("wiki://battle/1", "B", "", false, 0));
		Assert.Equal(0, notes.Count);
		notes.Write("wiki://note/One", "One", "", true, 0);
		notes.Write("wiki://note/Two", "Two", "2", true, 0);
		Assert.Equal(2, notes.Count);
		Assert.False(notes.Rename("wiki://note/One", "wiki://note/TWO", "TWO", 1));
		// Its own name in another case is no other's.
		Assert.True(notes.Rename("wiki://note/One", "wiki://note/ONE", "ONE", 1));
		Assert.Equal(new[] { "Two", "ONE" }, notes.All().Select(n => n.Title));
	}
}
