using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.BattlePlans;
using OpenHOI3.Content.Mods;
using OpenHOI3.Content.Rules;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The settings a mod's new version takes over at its first start from the versions its <c>openhoi_settings_from</c>
/// lines name (<c>docs/mechanics/settings.md</c>, section 3): the version played last, once, nothing written over. And
/// the saved battle plans it takes over from them (<c>docs/mechanics/battleplans.md</c>, section 15).
/// </summary>
public sealed class SettingsCarryTests : IDisposable
{
	private static readonly DateTime Day = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	private readonly string _root;
	private readonly string _documents;

	public SettingsCarryTests()
	{
		_root = Path.Combine(Path.GetTempPath(), "openhoi3-settingscarry-" + Guid.NewGuid().ToString("N"));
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

	/// <summary>The mod "Mod 3", which takes settings from "Mod 2" and "Mod 1", and the mods given with it.</summary>
	private CDirectorySettings Start(bool enhanced = true, string? with = null)
	{
		string folder = Path.Combine(Game, "tfh", "mod", "Mod 3");
		Directory.CreateDirectory(folder);
		File.WriteAllText(folder + ".mod", "name = \"Mod 3\"\npath = \"tfh/mod/Mod 3\"\nuser_dir = \"Mod 3\"\n"
			+ "openhoi_settings_from = \"Mod 2\"\nopenhoi_settings_from = \"Mod 1\"\nopenhoi_settings_from = \"mod 1\"\n");
		if (enhanced)
		{
			string rules = Path.Combine(folder, CRulesReader.FileName.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(rules)!);
			File.WriteAllText(rules, "");
		}
		var values = new List<string> { "mod/Mod 3.mod" };
		if (with is not null)
		{
			Directory.CreateDirectory(Path.Combine(Game, "tfh", "mod", with));
			File.WriteAllText(Path.Combine(Game, "tfh", "mod", with + ".mod"),
				$"name = \"{with}\"\npath = \"tfh/mod/{with}\"\nuser_dir = \"{with}\"\ndependencies = {{ \"Mod 3\" }}\n");
			values.Insert(0, $"mod/{with}.mod");
		}
		var warnings = new List<string>();
		IReadOnlyList<CMod> mods = CModReader.Select(Game, _documents, values, warnings.Add);
		Assert.Empty(warnings);
		return CDirectorySettings.At(Game, mods, _documents);
	}

	private void Put(string userDir, string file, string text, int day = 0)
	{
		string path = Path.Combine(_documents, userDir, file);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, text);
		File.SetLastWriteTimeUtc(path, Day.AddDays(day));
	}

	private string Got(string file, string userDir = "Mod 3") => File.ReadAllText(Path.Combine(_documents, userDir, file));

	private bool Has(string file) => File.Exists(Path.Combine(_documents, "Mod 3", file));

	[Fact]
	public void TheLinesAreReadInOrderEachOnce()
	{
		Assert.Equal(new[] { "Mod 2", "Mod 1" }, Start().Mods.Single().SettingsFrom);
	}

	[Fact]
	public void AFirstStartTakesAllThreeFilesAndNothingElse()
	{
		Put("Mod 2", "settings.txt", "autosave=\"MONTHLY\"");
		Put("Mod 2", "openhoi_settings.txt", "edge_scrolling = no");
		Put("Mod 2", "messagetypes_custom.txt", "messages");
		Put("Mod 2", "console_history.txt", "history");
		CDirectorySettings start = Start();

		(string Folder, IReadOnlyList<string> Files) carried = Assert.NotNull(CSettingsCarry.Carry(start));

		Assert.Equal(Path.Combine(_documents, "Mod 2"), carried.Folder);
		Assert.Equal(3, carried.Files.Count);
		Assert.Equal("MONTHLY", CUserSettingsReader.Read(CUserSettingsReader.DefaultPath(start)).Autosave);
		Assert.False(CEnhancedSettingsFile.Read(CEnhancedSettingsFile.DefaultPath(start)).EdgeScrolling);
		Assert.Equal("messages", Got("messagetypes_custom.txt"));
		Assert.False(Has("console_history.txt"));
	}

	[Fact]
	public void TheVersionPlayedLastIsTakenWhateverTheOrderAndNoFileOfAnother()
	{
		Put("Mod 2", "settings.txt", "two", day: 1);
		Put("Mod 2", "messagetypes_custom.txt", "two", day: 1);
		Put("Mod 1", "settings.txt", "one", day: 2);

		Assert.NotNull(CSettingsCarry.Carry(Start()));

		Assert.Equal("one", Got("settings.txt"));
		Assert.False(Has("messagetypes_custom.txt"));
	}

	[Fact]
	public void AVersionStartedBeforeKeepsItsOwn()
	{
		Put("Mod 2", "settings.txt", "two", day: 5);
		Put("Mod 2", "openhoi_settings.txt", "two", day: 5);
		Put("Mod 3", "settings.txt", "three");

		Assert.Null(CSettingsCarry.Carry(Start()));

		Assert.Equal("three", Got("settings.txt"));
		Assert.False(Has("openhoi_settings.txt"));
	}

	[Fact]
	public void AFileAlreadyThereIsNotWrittenOver()
	{
		Put("Mod 2", "settings.txt", "two");
		Put("Mod 2", "messagetypes_custom.txt", "two");
		Put("Mod 3", "messagetypes_custom.txt", "three");

		Assert.Equal(new[] { "settings.txt" }, Assert.NotNull(CSettingsCarry.Carry(Start())).Files);
		Assert.Equal("three", Got("messagetypes_custom.txt"));
	}

	[Fact]
	public void WithNoEarlierVersionPlayedNothingIsTaken()
	{
		Assert.Null(CSettingsCarry.Carry(Start()));
		Assert.False(Has("settings.txt"));
	}

	[Fact]
	public void AGameThatIsNotEnhancedTakesNothing()
	{
		Put("Mod 2", "settings.txt", "two");
		Assert.Null(CSettingsCarry.Carry(Start(enhanced: false)));
		Assert.False(Has("settings.txt"));
	}

	[Fact]
	public void WithTwoModsTheJoinedFolderOfTheEarlierVersionIsTaken()
	{
		Put("Mod 2", "settings.txt", "alone", day: 5);
		Put("Mod 2_Sub", "settings.txt", "joined");

		Assert.NotNull(CSettingsCarry.Carry(Start(with: "Sub")));

		Assert.Equal("joined", Got("settings.txt", "Mod 3_Sub"));
	}

	[Fact]
	public void TheSavedPlansOfEveryCountryAreTakenAndTheEarlierVersionKeepsThem()
	{
		Put("Mod 2", "settings.txt", "two");
		Put("Mod 2", "battle plans/GER/East.pln", "east");
		Put("Mod 2", "battle plans/SOV/West.pln", "west");
		CDirectorySettings start = Start();

		Assert.Equal((Path.Combine(_documents, "Mod 2"), 2), Assert.NotNull(CBattlePlanCarry.Carry(start)));

		Assert.Equal("east", File.ReadAllText(Path.Combine(CBattlePlanCarry.SavedFolder(start), "GER", "East.pln")));
		Assert.Equal("west", Got("battle plans/SOV/West.pln"));
		Assert.Equal("east", Got("battle plans/GER/East.pln", "Mod 2"));
		Assert.Equal(new[] { "battle plans" },
			Directory.GetFileSystemEntries(Path.Combine(_documents, "Mod 3")).Select(Path.GetFileName));
	}

	[Fact]
	public void AVersionStartedBeforeStillTakesThePlans()
	{
		Put("Mod 2", "settings.txt", "two");
		Put("Mod 2", "battle plans/GER/East.pln", "east");
		Put("Mod 3", "settings.txt", "three", day: 5);

		Assert.NotNull(CBattlePlanCarry.Carry(Start()));

		Assert.True(Has("battle plans/GER/East.pln"));
	}

	[Fact]
	public void PlansComeFromTheVersionPlayedLastThatHasSomeAndAreNotMixed()
	{
		Put("Mod 1", "settings.txt", "one", day: 1);
		Put("Mod 1", "battle plans/GER/East.pln", "one");
		Put("Mod 2", "settings.txt", "two", day: 2);

		Assert.Equal(Path.Combine(_documents, "Mod 1"), Assert.NotNull(CBattlePlanCarry.Carry(Start())).Folder);

		Directory.Delete(Path.Combine(_documents, "Mod 3"), recursive: true);
		Put("Mod 2", "battle plans/GER/North.pln", "two");
		Assert.Equal(Path.Combine(_documents, "Mod 2"), Assert.NotNull(CBattlePlanCarry.Carry(Start())).Folder);
		Assert.False(Has("battle plans/GER/East.pln"));
	}

	[Fact]
	public void DeletedPlansDoNotComeBack()
	{
		Put("Mod 2", "settings.txt", "two");
		Put("Mod 2", "battle plans/GER/East.pln", "east");
		Assert.NotNull(CBattlePlanCarry.Carry(Start()));
		File.Delete(Path.Combine(_documents, "Mod 3", "battle plans", "GER", "East.pln"));

		Assert.Null(CBattlePlanCarry.Carry(Start()));

		Assert.False(Has("battle plans/GER/East.pln"));
	}

	[Fact]
	public void ACopyBrokenOffIsMadeAgainWhole()
	{
		Put("Mod 2", "settings.txt", "two");
		Put("Mod 2", "battle plans/GER/East.pln", "east");
		Put("Mod 3", "openhoi_battle_plans_part/GER/East.pln", "ea");

		Assert.NotNull(CBattlePlanCarry.Carry(Start()));

		Assert.Equal("east", Got("battle plans/GER/East.pln"));
		Assert.False(Has("openhoi_battle_plans_part/GER/East.pln"));
	}

	[Fact]
	public void WithNoPlansSavedNothingIsTaken()
	{
		Put("Mod 2", "settings.txt", "two");
		Assert.Null(CBattlePlanCarry.Carry(Start()));
		Directory.CreateDirectory(Path.Combine(_documents, "Mod 2", "battle plans", "GER"));
		Assert.Null(CBattlePlanCarry.Carry(Start()));
		Assert.False(Directory.Exists(Path.Combine(_documents, "Mod 3")));
	}

	[Fact]
	public void AGameThatIsNotEnhancedTakesNoPlans()
	{
		Put("Mod 2", "settings.txt", "two");
		Put("Mod 2", "battle plans/GER/East.pln", "east");
		Assert.Null(CBattlePlanCarry.Carry(Start(enhanced: false)));
	}
}
