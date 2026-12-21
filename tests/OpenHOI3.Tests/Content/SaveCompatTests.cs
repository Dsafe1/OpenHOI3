using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Mods;
using OpenHOI3.Content.Rules;
using OpenHOI3.Content.Saves;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// A mod's <c>openhoi_save_compat</c> lines and the folders of saves they give the lobby (<c>docs/mechanics/mods.md</c>,
/// section 1; <c>docs/mechanics/frontend.md</c>, section 3): read and not reported, each the earlier version's player
/// folder in the mod's place, the enhanced game's folder of saves below it, and none where the game is not enhanced.
/// </summary>
public sealed class SaveCompatTests : IDisposable
{
	private readonly string _root;
	private readonly string _documents;

	public SaveCompatTests()
	{
		_root = Path.Combine(Path.GetTempPath(), "openhoi3-savecompat-" + Guid.NewGuid().ToString("N"));
		_documents = Path.Combine(_root, "Documents", "Hearts of Iron III");
		foreach (string folder in new[] { "interface", "gfx", "localisation" })
		{
			Directory.CreateDirectory(Path.Combine(Game, folder));
		}
		Directory.CreateDirectory(_documents);
	}

	public void Dispose()
	{
		try
		{
			Directory.Delete(_root, recursive: true);
		}
		catch (IOException)
		{
			// A locked file must not fail the test that already passed.
		}
	}

	private string Game => Path.Combine(_root, "game");

	/// <summary>A descriptor tfh/mod/&lt;file&gt;.mod for a folder of that name, with the lines given; enhanced where asked.</summary>
	private void Descriptor(string file, bool enhanced, params string[] lines)
	{
		string folder = Path.Combine(Game, "tfh", "mod", file);
		Directory.CreateDirectory(folder);
		File.WriteAllText(folder + ".mod", $"name = \"{file}\"\npath = \"tfh/mod/{file}\"\n" + string.Join("\n", lines) + "\n");
		if (enhanced)
		{
			string rules = Path.Combine(folder, CRulesReader.FileName.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(rules)!);
			File.WriteAllText(rules, "");
		}
	}

	private CDirectorySettings Select(params string[] values)
	{
		var warnings = new List<string>();
		IReadOnlyList<CMod> mods = CModReader.Select(Game, _documents, values, warnings.Add);
		Assert.Empty(warnings);
		return CDirectorySettings.At(Game, mods, _documents);
	}

	private string Saves(string userFolder) => Path.Combine(_documents, userFolder, "save games", "openhoi");

	[Fact]
	public void TheLinesAreReadInOrderEachOnceAndNotReported()
	{
		Descriptor("Mod 1.1", enhanced: false, "user_dir = \"Mod 1.1\"", "openhoi_save_compat = \"Mod 1.0.1\"",
			"openhoi_save_compat = \"Mod 1.0\"", "openhoi_save_compat = \"mod 1.0\"");
		var warnings = new List<string>();

		CMod mod = CModReader.Select(Game, _documents, new[] { "mod/Mod 1.1.mod" }, warnings.Add).Single();

		Assert.Empty(warnings);
		Assert.Equal(new[] { "Mod 1.0.1", "Mod 1.0" }, mod.SaveCompatible);
	}

	[Fact]
	public void ALineNamingNoFolderIsReported()
	{
		Descriptor("Mod", enhanced: false, "openhoi_save_compat = \"\"");
		var warnings = new List<string>();

		CMod mod = CModReader.Select(Game, _documents, new[] { "mod/Mod.mod" }, warnings.Add).Single();

		Assert.Null(mod.SaveCompatible);
		Assert.Contains(warnings, w => w.Contains("'openhoi_save_compat' names no folder"));
	}

	[Fact]
	public void EachEarlierVersionsFolderOfSavesIsGivenInTheFilesOrder()
	{
		Descriptor("Mod 1.1", enhanced: true, "user_dir = \"Mod 1.1\"", "openhoi_save_compat = \"Mod 1.0.1\"",
			"openhoi_save_compat = \"Mod 1.1\"", "openhoi_save_compat = \"Mod 1.0\"");

		IReadOnlyList<CSaveCompatFolder> folders = CSaveCompat.Folders(Select("mod/Mod 1.1.mod"));

		// The mod's own folder is never one of them.
		Assert.Equal(new[] { "Mod 1.0.1", "Mod 1.0" }, folders.Select(f => f.UserDir));
		Assert.Equal(new[] { Saves("Mod 1.0.1"), Saves("Mod 1.0") }, folders.Select(f => f.Folder));
	}

	[Fact]
	public void WithTwoModsTheEarlierVersionTakesItsModsPlaceInTheJoinedFolder()
	{
		Descriptor("Base 2", enhanced: true, "user_dir = \"Base 2\"", "openhoi_save_compat = \"Base 1\"");
		Descriptor("Sub", enhanced: false, "user_dir = \"Sub\"", "dependencies = { \"Base 2\" }");

		CSaveCompatFolder folder = Assert.Single(CSaveCompat.Folders(Select("mod/Sub.mod", "mod/Base 2.mod")));

		// The dependency is mounted behind, so its user_dir comes first in the join.
		Assert.Equal(Saves("Base 1_Sub"), folder.Folder);
	}

	[Fact]
	public void AGameThatIsNotEnhancedHasNone()
	{
		Descriptor("Mod 1.1", enhanced: false, "user_dir = \"Mod 1.1\"", "openhoi_save_compat = \"Mod 1.0\"");

		Assert.Empty(CSaveCompat.Folders(Select("mod/Mod 1.1.mod")));
	}

	[Fact]
	public void AnEarlierVersionsSavesAreListedFromItsFolder()
	{
		Descriptor("Mod 1.1", enhanced: true, "user_dir = \"Mod 1.1\"", "openhoi_save_compat = \"Mod 1.0\"");
		Directory.CreateDirectory(Saves("Mod 1.0"));
		File.WriteAllText(Path.Combine(Saves("Mod 1.0"), "Germany1936_01_01_00.hoi3"), "date=\"1936.1.1.1\"\n");

		CSaveCompatFolder folder = Assert.Single(CSaveCompat.Folders(Select("mod/Mod 1.1.mod")));

		Assert.Equal(new[] { "Germany1936_01_01_00.hoi3" }, CSaveFiles.List(new[] { folder.Folder }));
	}
}
