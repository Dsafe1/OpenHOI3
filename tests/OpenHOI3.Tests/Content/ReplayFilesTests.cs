using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using OpenHOI3.Content.Replays;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The files a recording was made with: its play checksum in the header, set beside this machine's before a playback,
/// and the list of files an export carries where it vouches for the last recording - <c>docs/replay.md</c>, section 17.
/// </summary>
public sealed class ReplayFilesTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), $"openhoi3-replayfiles-{Guid.NewGuid():N}");
	private string Saves => Path.Combine(_root, "mine");
	private string Theirs => Path.Combine(_root, "theirs");

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	private static List<string> List(string checksum, params (string Path, string Figures)[] files)
	{
		var lines = new List<string> { "format\tOpenHOI3 play checksum 2", "engine\t", "rules\tenhanced" };
		lines.AddRange(files.Select(file => file.Path + "\t" + file.Figures));
		lines.Add("checksum\t" + checksum);
		return lines;
	}

	/// <summary>A game recorded in two pieces, a save naming the second's place.</summary>
	private string Recorded(string folder, string checksumA, string checksumB)
	{
		string store = CReplayStore.Folder(folder);
		var nobody = Array.Empty<CCountryTag>();
		CReplayStore.Begin(store, new CReplayHeader(nobody, 1, "a", null, "engine", PlayChecksum: checksumA)).File.Dispose();
		CReplayStore.WriteStart(store, "a", new byte[] { 1, 2, 3 });
		CReplayStore.Begin(store, new CReplayHeader(nobody, 1, "b", new CReplayLink("a", 1), "engine", PlayChecksum: checksumB))
			.File.Dispose();
		string save = Path.Combine(folder, "game.hoi3");
		File.WriteAllText(save, "date=\"1936.1.1\"\nopenhoi_rules=\"enhanced\"\nopenhoi_engine=\"engine\"\nopenhoi_replay=\"b:1\"\n",
			System.Text.Encoding.Latin1);
		return save;
	}

	[Fact]
	public void The_header_keeps_the_play_checksum_and_an_older_one_has_none()
	{
		string store = CReplayStore.Folder(Saves);
		CReplayStore.Begin(store, new CReplayHeader(Array.Empty<CCountryTag>(), 1, "new", PlayChecksum: "AB12CD34EF")).File.Dispose();
		CReplayStore.Begin(store, new CReplayHeader(Array.Empty<CCountryTag>(), 1, "old")).File.Dispose();

		Assert.Equal("AB12CD34EF", CReplayFile.ReadHeader(CReplayStore.PathOf(store, "new")).PlayChecksum);
		Assert.Equal("", CReplayFile.ReadHeader(CReplayStore.PathOf(store, "old")).PlayChecksum);
	}

	[Fact]
	public void The_first_recording_of_other_files_is_named_and_one_that_kept_none_is_passed_over()
	{
		var probe = new CReplayProbe(3, null, new[] { "", "AAAA1111", "BBBB2222" });

		Assert.Null(probe.OtherFiles(null));
		Assert.Equal("BBBB2222", probe.OtherFiles("aaaa1111"));
		Assert.Equal("AAAA1111", probe.OtherFiles("CCCC3333"));
		Assert.Null(new CReplayProbe(2, null, new[] { "", "AAAA1111" }).OtherFiles("AAAA1111"));
	}

	[Fact]
	public void An_export_carries_the_list_where_it_vouches_for_the_last_recording_and_the_receiver_is_told_which_files_differ()
	{
		string save = Recorded(Saves, "AAAA1111", "BBBB2222");
		List<string> recordedWith = List("BBBB2222", ("events/a.txt", "10\tx"), ("events/b.txt", "20\ty"), ("script/c.lua", "5\tz"));

		// Files changed since the last recording: no list goes in.
		string? stale = CReplayArchive.Export(save, Saves, List("CCCC3333", ("events/a.txt", "10\tx")));
		using (ZipArchive zip = ZipFile.OpenRead(stale!))
		{
			Assert.DoesNotContain(zip.Entries, entry => entry.FullName.EndsWith(CReplayStore.FilesExtension, StringComparison.Ordinal));
		}

		string? written = CReplayArchive.Export(save, Saves, recordedWith);
		Directory.CreateDirectory(CReplayArchive.ImportFolder(Theirs));
		string waiting = Path.Combine(CReplayArchive.ImportFolder(Theirs), Path.GetFileName(written!));
		File.Copy(written!, waiting);
		string? imported = CReplayArchive.Import(waiting, Theirs);
		Assert.Equal("game.hoi3", imported);

		string store = CReplayStore.Folder(Theirs);
		CReplayProbe probe = CReplayStore.Probe(store, new CReplayLink("b", 1), "engine")!;
		Assert.Equal(new[] { "AAAA1111", "BBBB2222" }, probe.Checksums);
		Assert.Equal(CReplayStore.FilesPathOf(store, "b"), probe.FilesPath);

		List<string> mine = List("DDDD4444", ("events/a.txt", "10\tx"), ("events/b.txt", "21\tq"), ("units/d.txt", "1\tw"));
		Assert.Equal("AAAA1111", probe.OtherFiles("DDDD4444"));
		IReadOnlyList<string> recorded = CReplayFiles.Read(probe.FilesPath!)!;
		Assert.Equal("BBBB2222", CReplayFiles.ChecksumOf(recorded));
		Assert.Equal(new[] { "events/b.txt", "units/d.txt", "script/c.lua" }, CReplayFiles.Differing(mine, recorded));
	}

	[Fact]
	public void A_list_goes_with_its_recording_when_that_is_cleared()
	{
		string store = CReplayStore.Folder(Saves);
		CReplayStore.Begin(store, new CReplayHeader(Array.Empty<CCountryTag>(), 1, "gone")).File.Dispose();
		File.WriteAllBytes(CReplayStore.FilesPathOf(store, "gone"), CReplayFiles.Pack(List("AAAA1111")));
		Assert.True(CReplayClearing.Held(Saves) > new FileInfo(CReplayStore.PathOf(store, "gone")).Length);

		Assert.Equal(1, CReplayClearing.Clear(Saves, DateTime.UtcNow + TimeSpan.FromHours(1)).Recordings);
		Assert.False(File.Exists(CReplayStore.FilesPathOf(store, "gone")));
	}

	[Fact]
	public void The_warning_names_both_checksums_and_the_first_eight_files()
	{
		Func<string, string> none = key => key;
		string bare = CReplayText.OtherFilesTooltip(none, "AAAA-1111", "DDDD-4444", null);
		Assert.Contains("(AAAA-1111) than yours (DDDD-4444)", bare);
		Assert.DoesNotContain("\n", bare);

		var files = Enumerable.Range(1, 10).Select(i => $"events/{i}.txt").ToList();
		string[] lines = CReplayText.OtherFilesTooltip(none, "AAAA-1111", "DDDD-4444", files).Split('\n');
		Assert.Equal("Files not as they were recorded (10):", lines[1]);
		Assert.Equal(" - events/1.txt", lines[2]);
		Assert.Equal(" - events/8.txt", lines[9]);
		Assert.Equal(" - ...", lines[10]);
		Assert.Equal(11, lines.Length);
		Assert.Equal("1234-ABCD", OpenHOI3.Content.Checksum.CPlayChecksum.Label("1234abcd99"));
	}
}
