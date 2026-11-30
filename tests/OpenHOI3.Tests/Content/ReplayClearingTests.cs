using System;
using System.IO;
using OpenHOI3.Content.Replays;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The recordings no save leads to, cleared at the main menu, and what the recordings hold said in the lobby's tooltip:
/// <c>docs/replay.md</c>, section 10.1.
/// </summary>
public sealed class ReplayClearingTests : IDisposable
{
	private readonly string _saves = Path.Combine(Path.GetTempPath(), $"openhoi3-clearing-{Guid.NewGuid():N}");
	private string Store => CReplayStore.Folder(_saves);

	/// <summary>A time well after every file here was written, so that none counts as written lately.</summary>
	private static DateTime Later => DateTime.UtcNow + TimeSpan.FromHours(1);

	public ReplayClearingTests()
	{
		Directory.CreateDirectory(_saves);
	}

	public void Dispose()
	{
		Directory.Delete(_saves, recursive: true);
	}

	private void Recording(string name, CReplayLink? parent = null, bool start = false)
	{
		CReplayStore.Begin(Store, new CReplayHeader(Array.Empty<CCountryTag>(), 1, name, parent)).File.Dispose();
		if (start)
		{
			CReplayStore.WriteStart(Store, name, new byte[] { 1, 2, 3 });
		}
	}

	private void Save(string file, string? place, string before = "")
	{
		string top = "date=\"1936.1.1\"\n" + before + "openhoi_rules=\"enhanced\"\nopenhoi_engine=\"openhoi3-test\"\n"
			+ (place is null ? "" : $"openhoi_replay=\"{place}\"\n") + "seed=1\n" + new string('x', 400) + "\n";
		File.WriteAllText(Path.Combine(_saves, file), top, System.Text.Encoding.Latin1);
	}

	private bool Kept(string name) => File.Exists(CReplayStore.PathOf(Store, name));

	[Fact]
	public void What_no_save_leads_to_goes_with_its_start_and_every_chain_a_save_names_stays()
	{
		Recording("a", start: true);
		Recording("b", new CReplayLink("a", 3));
		Recording("c", start: true);
		Recording("d", new CReplayLink("gone", 1));
		Save("one.hoi3", "b:1");
		Save("two.hoi3", "d:2");
		Save("three.hoi3", null);

		CReplayCleared cleared = CReplayClearing.Clear(_saves, Later);

		Assert.Equal(1, cleared.Recordings);
		Assert.True(cleared.Bytes > 0);
		Assert.True(Kept("a") && File.Exists(CReplayStore.StartPathOf(Store, "a")));
		Assert.True(Kept("b"));
		Assert.True(Kept("d"));
		Assert.False(Kept("c"));
		Assert.False(File.Exists(CReplayStore.StartPathOf(Store, "c")));
	}

	[Fact]
	public void A_recording_written_lately_or_held_open_stays_and_keeps_its_start()
	{
		Recording("young");
		Assert.Equal(0, CReplayClearing.Clear(_saves, DateTime.UtcNow).Recordings);
		Assert.True(Kept("young"));

		Recording("open", start: true);
		using (new FileStream(CReplayStore.PathOf(Store, "open"), FileMode.Open, FileAccess.Write, FileShare.Read))
		{
			var told = new System.Collections.Generic.List<string>();
			CReplayCleared cleared = CReplayClearing.Clear(_saves, Later, told.Add);
			Assert.Equal(1, cleared.Recordings);
			Assert.False(Kept("young"));
			Assert.True(Kept("open"));
			Assert.True(File.Exists(CReplayStore.StartPathOf(Store, "open")));
			Assert.Single(told);
		}
	}

	[Fact]
	public void A_saves_place_is_read_from_its_top_and_from_the_whole_file_where_the_top_does_not_settle_it()
	{
		Save("short.hoi3", "s:1");
		Assert.Equal(new CReplayLink("s", 1), CReplayClearing.PlaceOf(Path.Combine(_saves, "short.hoi3")));

		// The engine's line past the first megabyte: the whole file is read.
		Save("long.hoi3", "l:2", before: "flags={\n" + new string('f', CReplayClearing.HeadBytes) + "\n}\n");
		Assert.Equal(new CReplayLink("l", 2), CReplayClearing.PlaceOf(Path.Combine(_saves, "long.hoi3")));
		Save("none.hoi3", null);
		Assert.Null(CReplayClearing.PlaceOf(Path.Combine(_saves, "none.hoi3")));
	}

	[Fact]
	public void What_the_recordings_hold_is_said_in_kilobytes_and_megabytes()
	{
		Assert.Equal(0, CReplayClearing.Held(_saves));
		Recording("a", start: true);
		File.WriteAllText(Path.Combine(Store, "notes.txt"), new string('n', 5000));
		long held = new FileInfo(CReplayStore.PathOf(Store, "a")).Length + new FileInfo(CReplayStore.StartPathOf(Store, "a")).Length;
		Assert.Equal(held, CReplayClearing.Held(_saves));

		Assert.Equal("0 KB", CLobbyRulesText.Size(0));
		Assert.Equal("1 KB", CLobbyRulesText.Size(1));
		Assert.Equal("560 KB", CLobbyRulesText.Size(560 * 1024));
		Assert.Equal("1.0 MB", CLobbyRulesText.Size(1024 * 1024));
		Assert.Equal("48.3 MB", CLobbyRulesText.Size((long)(48.3 * 1024 * 1024)));
		Assert.Equal("Held: 2 KB.", CLobbyRulesText.ReplayTipHolding("Held: $SIZE$.", 2048));
		Assert.Equal("No figure.", CLobbyRulesText.ReplayTipHolding("No figure.", 2048));
	}
}
