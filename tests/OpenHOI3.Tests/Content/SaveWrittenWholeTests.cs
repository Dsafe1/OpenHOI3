using System;
using System.IO;
using System.Text;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// A save's file written whole beside where it goes and only then put in its place (<c>CSaveArchive.WriteWhole</c>): a
/// program ended in the writing leaves the file there as it was and no list shows a part of one, and an autosave's
/// oldest file goes only once the newest is whole (<c>docs/mechanics/savegame.md</c>, section 11).
/// </summary>
public sealed class SaveWrittenWholeTests : IDisposable
{
	private readonly string _folder = Path.Combine(Path.GetTempPath(), "openhoi3_savewhole_" + Guid.NewGuid().ToString("N"));

	public SaveWrittenWholeTests()
	{
		Directory.CreateDirectory(_folder);
	}

	public void Dispose()
	{
		Directory.Delete(_folder, recursive: true);
	}

	private static CSaveTextWriter Text()
	{
		var sweden = new CCountry { Tag = new CCountryTag("SWE"), Name = "Sverige åäö", DefinitionFile = "" };
		var state = new CGameState(new CDate(1936, 2, 1), new[] { new CProvince(0, "", isSea: false) }, new[] { sweden });
		state.Played.Add(sweden.Tag);
		return CSaveWriter.Make(state, key => key);
	}

	private string PathOf(string name) => Path.Combine(_folder, name);

	[Fact]
	public void A_save_is_written_beside_its_file_and_put_in_its_place_whole_the_bytes_as_ever()
	{
		CSaveTextWriter text = Text();
		string path = PathOf("Sweden1936_02_01_00.hoi3");
		File.WriteAllText(path, "the save before");
		bool sawItWhole = false;

		CSaveArchive.Write(text, path, compress: false, beforePlacing: () =>
		{
			// Whole beside it, and the file of its name still the one before.
			Assert.Equal(Encoding.Latin1.GetBytes(text.Text), File.ReadAllBytes(path + CSaveArchive.WritingSuffix));
			Assert.Equal("the save before", File.ReadAllText(path));
			// No list of saves shows the file being written.
			Assert.Equal(new[] { "Sweden1936_02_01_00.hoi3" }, CSaveFiles.List(new[] { _folder }));
			sawItWhole = true;
		});

		Assert.True(sawItWhole);
		Assert.Equal(Encoding.Latin1.GetBytes(text.Text), File.ReadAllBytes(path));
		Assert.False(File.Exists(path + CSaveArchive.WritingSuffix));
	}

	[Fact]
	public void A_writing_that_fails_leaves_the_file_there_as_it_was_and_nothing_beside_it()
	{
		string path = PathOf("kept.hoi3");
		File.WriteAllText(path, "the save before");

		Assert.Throws<IOException>(() => CSaveArchive.Write(Text(), path, compress: true,
			beforePlacing: () => throw new IOException("the program ended here")));

		Assert.Equal("the save before", File.ReadAllText(path));
		Assert.False(File.Exists(path + CSaveArchive.WritingSuffix));
	}

	[Fact]
	public void An_autosave_shifts_its_files_along_only_once_the_newest_is_whole()
	{
		for (int i = 0; i < CAutosave.Files.Length; i++)
		{
			File.WriteAllText(PathOf(CAutosave.Files[i]), $"save {i}");
		}
		// The file being written cannot be made: the writing fails before it is whole.
		Directory.CreateDirectory(PathOf(CAutosave.Files[0] + CSaveArchive.WritingSuffix));

		Assert.ThrowsAny<Exception>(() => CAutosave.Write(Text(), _folder, CAutosave.Files, compress: false));

		// The three as they were: the oldest not deleted, none shifted.
		for (int i = 0; i < CAutosave.Files.Length; i++)
		{
			Assert.Equal($"save {i}", File.ReadAllText(PathOf(CAutosave.Files[i])));
		}

		Directory.Delete(PathOf(CAutosave.Files[0] + CSaveArchive.WritingSuffix));
		CSaveTextWriter text = Text();
		CAutosave.Write(text, _folder, CAutosave.Files, compress: false);

		Assert.Equal(Encoding.Latin1.GetBytes(text.Text), File.ReadAllBytes(PathOf(CAutosave.Files[0])));
		Assert.Equal("save 0", File.ReadAllText(PathOf(CAutosave.Files[1])));
		Assert.Equal("save 1", File.ReadAllText(PathOf(CAutosave.Files[2])));
		Assert.False(File.Exists(PathOf(CAutosave.Files[0] + CSaveArchive.WritingSuffix)));
	}
}
