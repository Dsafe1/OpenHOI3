using System;
using System.IO;
using OpenHOI3.Content.Replays;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Moving through a playback (<c>docs/replay.md</c>, section 18): the places of a chain of recordings, a stop at a
/// save's mark that the playback goes on from, and the clock that nothing pauses by itself while it seeks.
/// </summary>
public class ReplaySeekTests
{
	private static CGameState State() =>
		new(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) }, Array.Empty<CCountry>());

	/// <summary>Recordings each played back to that mark.</summary>
	private static CReplayLink[] Marks(params int[] marks) => Array.ConvertAll(marks, mark => new CReplayLink("r", mark));

	[Fact]
	public void The_start_of_a_game_taken_over_in_a_playback_is_a_place_after_the_saves_passed_before_it()
	{
		// Taken over after the first recording's second save, and the second's before it was ever saved.
		var places = new CReplayPlaces(new[] { new CReplayLink("a", 2, 40), new CReplayLink("b", 0, 7), new CReplayLink("c", 1) });

		Assert.Equal(6, places.Count);
		Assert.Equal((0, 2), places[2]);
		Assert.Equal((1, 0), places[3]);
		Assert.Equal((2, 0), places[4]);
		Assert.Equal((2, 1), places[5]);
		Assert.Equal(2, places.IndexOf(0, 2));
		Assert.Equal(4, places.IndexOf(2, 0));
		Assert.Equal(1, places.LoadFor(3, at: 0, recording: 0, _ => true));
	}

	[Fact]
	public void When_a_game_taken_over_in_a_playback_begins_is_counted_by_the_entries_played()
	{
		string folder = Path.Combine(Path.GetTempPath(), $"openhoi3-takenover-{Guid.NewGuid():N}");
		string store = CReplayStore.Folder(folder);
		try
		{
			// Recorded: saved after 5 hours and after 20. Played back and saved after 12.
			CGameState first = State();
			var firstRun = new CSimulation(first);
			(CReplayFile file, CReplay recording) = CReplayStore.Begin(store,
				new CReplayHeader(Array.Empty<CCountryTag>(), first.Seed, "first"));
			first.Replay = recording;
			firstRun.RunHours(5);
			firstRun.MarkSaved();
			firstRun.RunHours(15);
			firstRun.MarkSaved();
			file.Dispose();
			CGameState watched = State();
			var watchedRun = new CSimulation(watched);
			CReplayLink taken;
			using (CReplayFile read = CReplayFile.Open(CReplayStore.PathOf(store, "first"), watched))
			{
				watched.Replay = CReplay.Replaying(read, untilMark: 2);
				watchedRun.RunHours(12);
				taken = watched.Replay.Place()!;
			}
			Assert.True(taken.ByEntries);
			CGameState second = State();
			var secondRun = new CSimulation(second);
			(CReplayFile secondFile, CReplay secondRecording) = CReplayStore.Begin(store,
				new CReplayHeader(Array.Empty<CCountryTag>(), second.Seed, "second", taken));
			second.Replay = secondRecording;
			secondRun.RunHours(3);
			secondRun.MarkSaved();
			secondFile.Dispose();
			File.WriteAllText(Path.Combine(folder, "taken.hoi3"), $"date=\"1936.1.1.12\"\nopenhoi_replay=\"{taken.Text}\"\n",
				System.Text.Encoding.Latin1);

			var chain = CReplayStore.Chain(store, new CReplayLink("second", 1))!;
			var places = new CReplayPlaces(chain.ConvertAll(segment => segment.Until));
			byte[] start = System.Text.Encoding.Latin1.GetBytes("date=\"1936.1.1.0\"\nplayer=\"GER\"\n");
			CReplayTimeline timeline = CReplayTimeline.Read(chain, places, start, folder);

			long january1 = (long)new CDate(1936, 1, 1).DayNumber * CGameState.HoursPerDay;
			Assert.Equal(new[] { january1, january1 + 5, january1 + 12, january1 + 15 }, timeline.Hours);
			Assert.Empty(timeline.Saves[1]);
			Assert.Equal(new[] { "taken" }, timeline.Saves[2]);
		}
		finally
		{
			Directory.Delete(folder, recursive: true);
		}
	}

	[Fact]
	public void The_places_are_the_start_and_every_save_a_recordings_last_being_the_next_ones_start()
	{
		var places = new CReplayPlaces(Marks(3, 2, 4));

		Assert.Equal(10, places.Count);
		Assert.Equal((0, 0), places[0]);
		Assert.Equal((0, 2), places[2]);
		Assert.Equal((1, 0), places[3]);
		Assert.Equal((1, 1), places[4]);
		Assert.Equal((2, 0), places[5]);
		Assert.Equal((2, 4), places[9]);

		Assert.Equal(0, places.IndexOf(0, 0));
		Assert.Equal(2, places.IndexOf(0, 2));
		Assert.Equal(3, places.IndexOf(1, 0));
		Assert.Equal(4, places.IndexOf(1, 1));
		Assert.Equal(9, places.IndexOf(2, 4));

		Assert.Equal(5, places.Next(4));
		Assert.Null(places.Next(9));
		Assert.Equal(3, places.Previous(4, standing: true));
		Assert.Equal(4, places.Previous(4, standing: false));
		Assert.Null(places.Previous(0, standing: true));
		Assert.Equal(0, places.Previous(0, standing: false));

		// A place is reached from its recording's own start, else the nearest before it that is kept.
		Assert.Equal(2, places.StartFor(7, _ => true));
		Assert.Equal(0, places.StartFor(7, recording => recording == 0));
		Assert.Equal(1, places.StartFor(9, recording => recording < 2));
		Assert.Null(places.StartFor(4, _ => false));
	}

	[Fact]
	public void A_place_past_a_load_the_player_made_is_loaded_and_one_with_no_start_on_the_way_is_run_to()
	{
		// Places 0 to 2 are the first recording's, 3 and 4 the second's, 5 to 9 the third's.
		var places = new CReplayPlaces(Marks(3, 2, 4));

		// On, past one load or two: the last start before the place, whatever lies between.
		Assert.Equal(1, places.LoadFor(3, at: 0, recording: 0, _ => true));
		Assert.Equal(2, places.LoadFor(5, at: 0, recording: 0, _ => true));
		Assert.Equal(2, places.LoadFor(8, at: 1, recording: 0, _ => true));
		// The place's own start not kept, the nearest before it that lies ahead.
		Assert.Equal(1, places.LoadFor(8, at: 1, recording: 0, recording => recording < 2));

		// On within the recording played, or with no start kept ahead: run to.
		Assert.Null(places.LoadFor(2, at: 0, recording: 0, _ => true));
		Assert.Null(places.LoadFor(8, at: 5, recording: 2, _ => true));
		Assert.Null(places.LoadFor(8, at: 1, recording: 0, recording => recording == 0));
		Assert.Null(places.LoadFor(8, at: 1, recording: 0, _ => false));

		// Back, and to the place last passed: always from a start.
		Assert.Equal(2, places.LoadFor(6, at: 7, recording: 2, _ => true));
		Assert.Equal(2, places.LoadFor(7, at: 7, recording: 2, _ => true));
		Assert.Equal(0, places.LoadFor(1, at: 7, recording: 2, _ => true));
		Assert.Null(places.LoadFor(1, at: 7, recording: 2, _ => false));
	}

	[Fact]
	public void A_playback_stops_at_the_save_asked_for_standing_where_it_was_saved_and_goes_on_from_there_as_the_game_did()
	{
		string folder = Path.Combine(Path.GetTempPath(), $"openhoi3-seek-{Guid.NewGuid():N}");
		string store = CReplayStore.Folder(folder);
		try
		{
			CGameState recorded = State();
			var recordedRun = new CSimulation(recorded);
			(CReplayFile file, CReplay recording) = CReplayStore.Begin(store,
				new CReplayHeader(Array.Empty<CCountryTag>(), recorded.Seed, "first"));
			recorded.Replay = recording;
			recorded.FogOfWar = true;
			recordedRun.RunHours(2);
			recordedRun.Post(new CFogOfWarCommand(false));
			recordedRun.Pump();
			recordedRun.MarkSaved();
			long savedAt = recorded.TotalHours;
			// After the first save: an order and hours, then a second save and more.
			recordedRun.Post(new CFogOfWarCommand(true));
			recordedRun.RunHours(3);
			recordedRun.MarkSaved();
			recordedRun.RunHours(2);
			file.Dispose();

			CGameState replayed = State();
			replayed.FogOfWar = true;
			var replayedRun = new CSimulation(replayed);
			using CReplayFile read = CReplayFile.Open(CReplayStore.PathOf(store, "first"), replayed);
			replayed.Replay = CReplay.Replaying(read, untilMark: 2);
			replayed.Replay.StopAtMark = 1;

			Assert.Throws<CReplayStoppedException>(() => replayedRun.RunHours(10));
			Assert.Equal(1, replayed.Replay.LastMark);
			Assert.Null(replayed.Replay.StopAtMark);
			Assert.Equal(savedAt, replayed.TotalHours);
			Assert.False(replayed.FogOfWar);

			// Asked again, it goes on: the order given after the save, and on to the playback's own end at the second.
			Assert.Throws<CReplayEndedException>(() => replayedRun.RunHours(10));
			Assert.Equal(2, replayed.Replay.LastMark);
			Assert.Equal(recorded.TotalHours - 2, replayed.TotalHours);
			Assert.True(replayed.FogOfWar);
		}
		finally
		{
			Directory.Delete(folder, recursive: true);
		}
	}

	[Fact]
	public void Nothing_pauses_by_itself_while_a_playback_seeks_and_a_players_pause_still_holds()
	{
		var pace = new CPace(new CClock());
		pace.Set(paused: false, CClock.SpeedCount - 1);
		pace.Seeking = true;

		Assert.False(pace.PauseByItself());
		Assert.False(pace.Paused);
		pace.TogglePause();
		Assert.True(pace.Paused);

		pace.Set(paused: false, 2);
		pace.Seeking = false;
		Assert.True(pace.PauseByItself());
	}

	[Fact]
	public void When_each_save_stands_is_its_recordings_start_and_the_hours_ticked_before_it_and_the_saves_that_name_it()
	{
		string folder = Path.Combine(Path.GetTempPath(), $"openhoi3-timeline-{Guid.NewGuid():N}");
		string store = CReplayStore.Folder(folder);
		try
		{
			// A first recording saved after 5 hours and after 30, the second begun from the 30th hour's save and saved
			// after 10 more; the first begins at 1 January 1936, 0h.
			CGameState first = State();
			var firstRun = new CSimulation(first);
			(CReplayFile file, CReplay recording) = CReplayStore.Begin(store,
				new CReplayHeader(Array.Empty<CCountryTag>(), first.Seed, "first"));
			first.Replay = recording;
			firstRun.RunHours(5);
			firstRun.MarkSaved();
			firstRun.RunHours(25);
			firstRun.MarkSaved();
			file.Dispose();
			CGameState second = State();
			var secondRun = new CSimulation(second);
			(CReplayFile secondFile, CReplay secondRecording) = CReplayStore.Begin(store,
				new CReplayHeader(Array.Empty<CCountryTag>(), second.Seed, "second", new CReplayLink("first", 2)));
			second.Replay = secondRecording;
			secondRun.RunHours(10);
			secondRun.MarkSaved();
			secondFile.Dispose();
			File.WriteAllText(Path.Combine(folder, "early.hoi3"), "date=\"1936.1.1.5\"\nopenhoi_replay=\"first:1\"\n",
				System.Text.Encoding.Latin1);
			File.WriteAllText(Path.Combine(folder, "loaded.hoi3"), "date=\"1936.1.2.6\"\nopenhoi_replay=\"first:2\"\n",
				System.Text.Encoding.Latin1);
			File.WriteAllText(Path.Combine(folder, "other.hoi3"), "date=\"1936.1.2.6\"\nopenhoi_replay=\"elsewhere:1\"\n",
				System.Text.Encoding.Latin1);

			var chain = CReplayStore.Chain(store, new CReplayLink("second", 1))!;
			var places = new CReplayPlaces(chain.ConvertAll(segment => segment.Until));
			byte[] start = System.Text.Encoding.Latin1.GetBytes("date=\"1936.1.1.0\"\nplayer=\"GER\"\n");
			CReplayTimeline timeline = CReplayTimeline.Read(chain, places, start, folder);

			long january1 = (long)new CDate(1936, 1, 1).DayNumber * CGameState.HoursPerDay;
			Assert.Equal(new[] { january1, january1 + 5, january1 + 30, january1 + 40 }, timeline.Hours);
			Assert.Empty(timeline.Saves[0]);
			Assert.Equal(new[] { "early" }, timeline.Saves[1]);
			Assert.Equal(new[] { "loaded" }, timeline.Saves[2]);
			Assert.Empty(timeline.Saves[3]);

			// What the bar says of it: a row a place, and the date of where a button goes.
			Func<string, string> words = key => key;
			var view = new OpenHOI3.Interface.Screens.CReplaySeekView(1, 3, 2, 3, timeline.Hours, timeline.Saves,
				place => place == 2);
			Assert.EndsWith("1936 - the start", OpenHOI3.Interface.Screens.CReplayBarText.SaveRow(words, view, 0));
			Assert.EndsWith(" - loaded *", OpenHOI3.Interface.Screens.CReplayBarText.SaveRow(words, view, 2));
			Assert.DoesNotContain(" - ", OpenHOI3.Interface.Screens.CReplayBarText.SaveRow(words, view, 3));
			string tip = OpenHOI3.Interface.Screens.CReplayBarText.SeekTip(words, "to $DATE$, at $AT$ of $COUNT$", view.Next, view);
			Assert.Equal("to " + OpenHOI3.Interface.Screens.CReplayBarText.When(words, january1 + 40) + ", at 2 of 3", tip);
			Assert.Equal("to ?, at 2 of 3", OpenHOI3.Interface.Screens.CReplayBarText.SeekTip(words, "to $DATE$, at $AT$ of $COUNT$",
				view.Next, view with { Hours = null }));
		}
		finally
		{
			Directory.Delete(folder, recursive: true);
		}
	}
}
