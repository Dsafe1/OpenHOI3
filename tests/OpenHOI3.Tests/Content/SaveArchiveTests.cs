using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Replays;
using OpenHOI3.Content.Saves;
using OpenHOI3.Content.Settings;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// A save written plain or compressed - a zip archive of one entry, the save's text - and every reader taking either
/// alike, and the player's <c>compress_saves</c>, with no word of the player's on in an enhanced game alone:
/// <c>docs/mechanics/savegame.md</c>, section 30.
/// </summary>
public sealed class SaveArchiveTests : IDisposable
{
	private readonly string _folder = Path.Combine(Path.GetTempPath(), "openhoi3_savearchive_" + Guid.NewGuid().ToString("N"));

	public SaveArchiveTests()
	{
		Directory.CreateDirectory(_folder);
	}

	public void Dispose()
	{
		Directory.Delete(_folder, recursive: true);
	}

	private static CGameState Game()
	{
		// A name with a byte above 127, which the save keeps as its Windows-1252 byte.
		var norway = new CCountry { Tag = new CCountryTag("NOR"), Name = "Norge æøå", DefinitionFile = "" };
		var state = new CGameState(new CDate(1936, 2, 1), new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Oslo", isSea: false) },
			new[] { norway });
		state.Played.Add(norway.Tag);
		return state;
	}

	private string PathOf(string name) => Path.Combine(_folder, name);

	[Fact]
	public void A_compressed_save_and_a_plain_one_of_the_same_game_read_back_the_same()
	{
		CGameState state = Game();
		CSaveFiles.Write(state, key => key, PathOf("plain.hoi3"), compress: false);
		CSaveFiles.Write(state, key => key, PathOf("packed.hoi3"), compress: true);

		byte[] plain = File.ReadAllBytes(PathOf("plain.hoi3"));
		Assert.False(CSaveArchive.IsCompressed(PathOf("plain.hoi3")));
		Assert.True(CSaveArchive.IsCompressed(PathOf("packed.hoi3")));
		// The archive's one entry is the plain file to the byte, and every reader gives the same of both.
		Assert.Equal(plain, CSaveArchive.ReadBytes(PathOf("packed.hoi3")));
		Assert.Equal(plain, CSaveArchive.ReadBytes(PathOf("plain.hoi3")));
		Assert.Equal(CSaveArchive.ReadText(PathOf("plain.hoi3")), CSaveArchive.ReadText(PathOf("packed.hoi3")));
		Assert.Equal(Encoding.Latin1.GetString(plain), CSaveArchive.ReadText(PathOf("packed.hoi3")));
		Assert.Equal(Tree(CSaveArchive.Parse(PathOf("plain.hoi3"))), Tree(CSaveArchive.Parse(PathOf("packed.hoi3"))));
		Assert.Equal(CSaveHeader.Read(PathOf("plain.hoi3")), CSaveHeader.Read(PathOf("packed.hoi3")));
		Assert.Equal(new CSaveHeader(new CDate(1936, 2, 1).DayNumber * 24L, new CCountryTag("NOR")), CSaveHeader.Read(PathOf("packed.hoi3")));
		Assert.Equal(CSaveArchive.ReadHead(PathOf("plain.hoi3"), 64), CSaveArchive.ReadHead(PathOf("packed.hoi3"), 64));
		Assert.Equal(plain.AsSpan(0, 64).ToArray(), CSaveArchive.ReadHead(PathOf("packed.hoi3"), 64));

		// One entry, deflated, named as the file is - so that an archive opened by hand gives a save of that name.
		using ZipArchive zip = ZipFile.OpenRead(PathOf("packed.hoi3"));
		ZipArchiveEntry entry = Assert.Single(zip.Entries);
		Assert.Equal("packed.hoi3", entry.FullName);
		Assert.Equal(plain.Length, entry.Length);
	}

	[Fact]
	public void Off_the_save_is_the_originals_plain_text()
	{
		CSaveFiles.Write(Game(), key => key, PathOf("plain.hoi3"));
		CSaveFiles.Write(Game(), key => key, PathOf("off.hoi3"), compress: false);

		Assert.StartsWith("date=\"1936.2.1.0\"", File.ReadAllText(PathOf("off.hoi3"), Encoding.Latin1));
		Assert.Equal(File.ReadAllBytes(PathOf("plain.hoi3")), File.ReadAllBytes(PathOf("off.hoi3")));
		Assert.Equal(Encoding.Latin1.GetBytes(CSaveWriter.Write(Game(), key => key)), File.ReadAllBytes(PathOf("off.hoi3")));
	}

	[Fact]
	public void An_autosave_is_compressed_where_asked_and_plain_where_not()
	{
		string packed = CAutosave.Write(Game(), key => key, PathOf("on"), CAutosave.Files, compress: true);
		string plain = CAutosave.Write(Game(), key => key, PathOf("off"), CAutosave.Files, compress: false);

		Assert.True(CSaveArchive.IsCompressed(packed));
		Assert.False(CSaveArchive.IsCompressed(plain));
		Assert.Equal(File.ReadAllBytes(plain), CSaveArchive.ReadBytes(packed));
	}

	[Fact]
	public void A_compressed_save_is_known_by_the_zip_signature_alone()
	{
		Assert.Equal(new byte[] { 0x50, 0x4B, 0x03, 0x04 }, CSaveArchive.Signature.ToArray());
		Assert.True(CSaveArchive.IsCompressed(new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00 }));
		Assert.False(CSaveArchive.IsCompressed("date=\"1936.1.1.0\""u8));
		// A zip's other records, a part of the signature and nothing at all are not one.
		Assert.False(CSaveArchive.IsCompressed("PK\x05\x06"u8));
		Assert.False(CSaveArchive.IsCompressed("PK\x03"u8));
		Assert.False(CSaveArchive.IsCompressed(ReadOnlySpan<byte>.Empty));

		File.WriteAllBytes(PathOf("short.hoi3"), "PK"u8.ToArray());
		Assert.False(CSaveArchive.IsCompressed(PathOf("short.hoi3")));
		// A file that is not compressed is read as text whatever it holds, as the original reads it.
		Assert.Equal("PK", CSaveArchive.ReadText(PathOf("short.hoi3")));
		File.WriteAllBytes(PathOf("empty.hoi3"), Array.Empty<byte>());
		Assert.False(CSaveArchive.IsCompressed(PathOf("empty.hoi3")));
		Assert.Equal("", CSaveArchive.ReadText(PathOf("empty.hoi3")));
		Assert.Equal(new CSaveHeader(null, null), CSaveHeader.Read(PathOf("empty.hoi3")));
	}

	[Fact]
	public void An_archive_of_more_than_one_entry_or_none_is_no_save()
	{
		using (ZipArchive zip = ZipFile.Open(PathOf("two.hoi3"), ZipArchiveMode.Create))
		{
			zip.CreateEntry("a.hoi3");
			zip.CreateEntry("b.hoi3");
		}
		Assert.True(CSaveArchive.IsCompressed(PathOf("two.hoi3")));
		Assert.Throws<InvalidDataException>(() => CSaveArchive.ReadText(PathOf("two.hoi3")));
		// The lobby's row has no date for it, as for any file it cannot read.
		Assert.Equal(new CSaveHeader(null, null), CSaveHeader.Read(PathOf("two.hoi3")));
	}

	[Fact]
	public void A_recordings_place_is_read_from_a_compressed_save_as_from_a_plain_one()
	{
		// An enhanced save's top, once with its place in the first bytes and once with it past them.
		foreach (string before in new[] { "", "flags={\n" + new string('f', CReplayClearing.HeadBytes) + "\n}\n" })
		{
			string text = "date=\"1936.1.1\"\n" + before + "openhoi_rules=\"enhanced\"\nopenhoi_engine=\"openhoi3-test\"\n"
				+ "openhoi_replay=\"game:3\"\nseed=1\n" + new string('x', 400) + "\n";
			CSaveArchive.Write(text, PathOf("plain.hoi3"), compress: false);
			CSaveArchive.Write(text, PathOf("packed.hoi3"), compress: true);

			Assert.Equal(new CReplayLink("game", 3), CReplayClearing.PlaceOf(PathOf("plain.hoi3")));
			Assert.Equal(new CReplayLink("game", 3), CReplayClearing.PlaceOf(PathOf("packed.hoi3")));
		}
	}

	[Fact]
	public void Compressed_saves_are_not_chosen_with_no_file_and_no_key_and_the_setting_goes_round_the_file()
	{
		// Nothing chosen: no key read and none written, and the game says - an enhanced one compresses, a faithful one not.
		Assert.Null(CEnhancedSettings.Default.CompressSaves);
		var warned = new System.Collections.Generic.List<string>();
		Assert.Null(CEnhancedSettingsFile.Parse("edge_scrolling = no\n", "test", warned.Add).CompressSaves);
		Assert.Null(CEnhancedSettingsFile.Read(PathOf("missing.txt")).CompressSaves);
		Assert.DoesNotContain("compress_saves", CEnhancedSettingsFile.Write(CEnhancedSettings.Default));
		Assert.True(CEnhancedSettings.Default.Compresses(enhanced: true));
		Assert.False(CEnhancedSettings.Default.Compresses(enhanced: false));

		// A choice holds in either game, and is written.
		CEnhancedSettings off = CEnhancedSettingsFile.Parse("compress_saves = no\n", "test", warned.Add);
		Assert.False(off.CompressSaves);
		Assert.False(off.Compresses(enhanced: true));
		Assert.Contains("compress_saves = no\n", CEnhancedSettingsFile.Write(off));
		CEnhancedSettings on = CEnhancedSettingsFile.Parse("compress_saves = yes\n", "test", warned.Add);
		Assert.True(on.CompressSaves);
		Assert.True(on.Compresses(enhanced: false));
		Assert.Contains("compress_saves = yes\n", CEnhancedSettingsFile.Write(on));
		Assert.Empty(warned);

		// Written to the file and read back, every other key kept.
		CEnhancedSettings chosen = CEnhancedSettings.Default with { CompressSaves = false, GameCursors = false, PreMonthDays = 3 };
		Assert.True(CEnhancedSettingsFile.WriteFile(chosen, PathOf(CEnhancedSettingsFile.FileName)));
		Assert.Equal(chosen, CEnhancedSettingsFile.Read(PathOf(CEnhancedSettingsFile.FileName)));
		Assert.True(CEnhancedSettingsFile.Read(PathOf(CEnhancedSettingsFile.FileName)) with { CompressSaves = true }
			is { CompressSaves: true, GameCursors: false, PreMonthDays: 3 });

		// A value it does not take is told and leaves nothing chosen.
		Assert.Null(CEnhancedSettingsFile.Parse("compress_saves = maybe\n", "test", warned.Add).CompressSaves);
		Assert.Single(warned);
	}

	[Fact]
	public void A_save_is_compressed_by_the_game_it_is_of_until_the_players_file_says()
	{
		// An install of folders alone, and a player's folder beside it.
		string install = PathOf("install"), player = PathOf("player");
		Directory.CreateDirectory(Path.Combine(install, "tfh", "common"));
		Directory.CreateDirectory(player);
		OpenHOI3.Content.CDirectorySettings folders = OpenHOI3.Content.CDirectorySettings.At(install, mods: null, documentsFolder: player);
		string settings = CEnhancedSettingsFile.DefaultPath(folders);

		// A faithful game, whose saves go into the original's folder: the text the original opens, with no file and
		// with a file that does not say.
		Assert.False(CEnhancedSettingsFile.CompressSaves(folders));
		File.WriteAllText(settings, "edge_scrolling = no\n");
		Assert.False(CEnhancedSettingsFile.CompressSaves(folders));
		// The player's word is taken there too.
		File.WriteAllText(settings, "compress_saves = yes\n");
		Assert.True(CEnhancedSettingsFile.CompressSaves(folders));
		File.Delete(settings);

		// An enhanced game, whose saves have a folder of their own: compressed until the player says no.
		File.WriteAllText(Path.Combine(install, "tfh", "common", "openhoi_enhanced.txt"), "# enhanced\n");
		Assert.True(CEnhancedSettingsFile.CompressSaves(folders));
		File.WriteAllText(settings, "edge_scrolling = no\n");
		Assert.True(CEnhancedSettingsFile.CompressSaves(folders));
		File.WriteAllText(settings, "compress_saves = no\n");
		Assert.False(CEnhancedSettingsFile.CompressSaves(folders));
	}

	[Fact]
	public void A_text_written_piece_by_piece_is_the_bytes_of_the_text_whole()
	{
		// Pieces of the writer's own: the first of sixteen characters, so that the emoji - a pair of UTF-16 characters, which
		// Latin-1 writes as a '?' each - is cut between two of them; and many more after it.
		var text = new CSaveTextWriter();
		text.Raw(new string('a', 15) + "\U0001F600 Norge æøå\r\n");
		for (int line = 0; line < 20_000; line++)
		{
			text.Word("key" + line, line % 7 == 0 ? "Ærø" : "value");
		}
		byte[] whole = Encoding.Latin1.GetBytes(text.Text);
		Assert.Equal("?? Norge æøå", Encoding.Latin1.GetString(whole, 15, 12));

		CSaveArchive.Write(text, PathOf("plain.hoi3"), compress: false);
		CSaveArchive.Write(text, PathOf("packed.hoi3"), compress: true);
		CSaveArchive.Write(text.Text, PathOf("string.hoi3"), compress: true);

		Assert.Equal(whole, File.ReadAllBytes(PathOf("plain.hoi3")));
		Assert.Equal(whole, CSaveArchive.ReadBytes(PathOf("packed.hoi3")));
		Assert.Equal(CSaveArchive.ReadBytes(PathOf("string.hoi3")), CSaveArchive.ReadBytes(PathOf("packed.hoi3")));
	}

	[Fact]
	public void Saves_handed_over_are_written_in_turn_and_a_failure_is_kept_to_be_said()
	{
		var writing = new CSavesWriting();
		var order = new System.Collections.Generic.List<int>();
		for (int index = 0; index < 5; index++)
		{
			int at = index;
			writing.Add("save " + at, () =>
			{
				System.Threading.Thread.Sleep(5 - at);
				lock (order)
				{
					order.Add(at);
				}
			});
		}
		writing.Add("broken", () => throw new IOException("the disk is full"));
		writing.Add("after", () => order.Add(5));
		writing.Wait();

		Assert.False(writing.Busy);
		Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, order);
		Assert.True(writing.TryTakeFailure(out string line));
		Assert.Equal("Failed to write save file broken: the disk is full", line);
		Assert.False(writing.TryTakeFailure(out _));
	}

	/// <summary>
	/// Every save wanted and not yet begun made at once where the session goes (CSession._ExitTree, HandOver): each made in
	/// the order asked and handed on to be written, one whose text could not be made kept as a failure and the rest made all
	/// the same, so none is dropped.
	/// </summary>
	[Fact]
	public void Saves_wanted_are_all_made_and_written_when_the_session_goes()
	{
		var wanted = new CSavesWanted();
		var writing = new CSavesWriting();
		var written = new System.Collections.Generic.List<string>();
		foreach (string name in new[] { "autosave", "menu", "broken", "last" })
		{
			wanted.Want(name, text =>
			{
				lock (written)
				{
					written.Add(name + " " + text.Text);
				}
			});
		}
		int made = 0;
		int marked = 0;
		wanted.MakeAll(() =>
		{
			made++;
			if (made == 3)
			{
				throw new InvalidOperationException("the game could not be read");
			}
			var text = new CSaveTextWriter();
			text.Int("made", made);
			return text;
		}, writing, () => marked++);
		writing.Wait();

		Assert.Equal(0, wanted.Count);
		Assert.Equal(4, marked);
		Assert.Equal(new[] { "autosave made=1\r\n", "menu made=2\r\n", "last made=4\r\n" }, written);
		Assert.True(writing.TryTakeFailure(out string line));
		Assert.StartsWith("Failed to write save file broken: System.InvalidOperationException: the game could not be read", line);
		Assert.False(writing.TryTakeFailure(out _));
	}

	/// <summary>A tree as text, to set two beside each other.</summary>
	private static string Tree(ClausewitzNode node)
	{
		var text = new StringBuilder();
		Append(node, 0);
		return text.ToString();

		void Append(ClausewitzNode at, int depth)
		{
			text.Append(' ', depth).Append(at.Key).Append('=').Append(at.Value).Append('\n');
			foreach (ClausewitzNode child in at.Children)
			{
				Append(child, depth + 1);
			}
		}
	}
}
