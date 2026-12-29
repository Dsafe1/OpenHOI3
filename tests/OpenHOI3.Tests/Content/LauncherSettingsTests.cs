using System;
using System.IO;
using OpenHOI3.Content.Launch;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// What the launcher remembers and where it looks for an install (<c>docs/launcher.md</c>, section 6): its file read back
/// as written, a path's backslashes and a user name's letters with it; Steam's list of libraries; the places looked in.
/// </summary>
public sealed class LauncherSettingsTests : IDisposable
{
	private readonly LauncherFixture _fixture = new();

	public void Dispose() => _fixture.Dispose();

	[Fact]
	public void TheFileIsReadBackAsWritten()
	{
		string file = Path.Combine(_fixture.Root, "appdata", "OpenHOI3", "launcher.txt");
		var settings = new CLauncherSettings(@"C:\Users\Jürgen\Spiele\Hearts of Iron 3", new[] { "mod/BlackICE GitHub.mod", "mod/Sub-mod.mod" });
		CLauncherSettingsFile.Write(file, settings);
		CLauncherSettings read = CLauncherSettingsFile.Read(file);
		Assert.Equal(settings.Install, read.Install);
		Assert.Equal(settings.Mods, read.Mods);
	}

	[Fact]
	public void NoFileIsAFirstRun()
	{
		CLauncherSettings read = CLauncherSettingsFile.Read(Path.Combine(_fixture.Root, "none.txt"));
		Assert.Null(read.Install);
		Assert.Empty(read.Mods);
		Assert.False(read.OwnEngine);
	}

	[Fact]
	public void PlayingOnTheLaunchersOwnEngineIsRememberedAndNoCommandLineChangesIt()
	{
		string file = Path.Combine(_fixture.Root, "appdata", "OpenHOI3", "launcher.txt");
		CLauncherSettingsFile.Write(file, new CLauncherSettings(@"C:\Game", new[] { "mod/BlackICE 16.0rc5.mod" }, OwnEngine: true));
		CLauncherSettings read = CLauncherSettingsFile.Read(file);
		Assert.True(read.OwnEngine);
		Assert.Contains("own_engine = yes", File.ReadAllText(file));
		Assert.True(CLauncherArguments.Read(new[] { "--mod=mod/Other.mod" }).Over(read).OwnEngine);

		CLauncherSettingsFile.Write(file, read with { OwnEngine = false });
		Assert.DoesNotContain("own_engine", File.ReadAllText(file));
		Assert.False(CLauncherSettingsFile.Read(file).OwnEngine);
	}

	[Theory]
	[InlineData(EGraphicsDriver.Direct3D12, "graphics_driver = d3d12")]
	[InlineData(EGraphicsDriver.Vulkan, "graphics_driver = vulkan")]
	[InlineData(EGraphicsDriver.Direct3D11, "graphics_driver = opengl3_angle")]
	[InlineData(EGraphicsDriver.OpenGl, "graphics_driver = opengl3")]
	public void TheGraphicsDriverIsRememberedAndNoCommandLineChangesIt(EGraphicsDriver driver, string line)
	{
		string file = Path.Combine(_fixture.Root, "appdata", "OpenHOI3", "launcher.txt");
		CLauncherSettingsFile.Write(file, new CLauncherSettings(@"C:\Game", new[] { "mod/A.mod" }, Driver: driver));
		CLauncherSettings read = CLauncherSettingsFile.Read(file);
		Assert.Equal(driver, read.Driver);
		Assert.Contains(line + "\n", File.ReadAllText(file));
		Assert.Equal(driver, CLauncherArguments.Read(new[] { "--mod=mod/Other.mod" }).Over(read).Driver);

		CLauncherSettingsFile.Write(file, read with { Driver = EGraphicsDriver.Automatic });
		Assert.DoesNotContain("graphics_driver", File.ReadAllText(file));
		Assert.Equal(EGraphicsDriver.Automatic, CLauncherSettingsFile.Read(file).Driver);
	}

	[Fact]
	public void AGraphicsDriverNotKnownIsAutomatic()
	{
		string file = Path.Combine(_fixture.Root, "launcher.txt");
		File.WriteAllText(file, "graphics_driver = metal\n");
		Assert.Equal(EGraphicsDriver.Automatic, CLauncherSettingsFile.Read(file).Driver);
	}

	[Fact]
	public void SteamsLibrariesAreItsPathLines()
	{
		const string vdf = "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"C:\\\\Program Files (x86)\\\\Steam\"\n"
			+ "\t\t\"label\"\t\t\"\"\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"D:\\\\SteamLibrary\"\n\t\t\"apps\"\n\t\t{\n\t\t\t\"25890\"\t\t\"1\"\n\t\t}\n\t}\n}\n";
		Assert.Equal(new[] { @"C:\Program Files (x86)\Steam", @"D:\SteamLibrary" }, CInstallSearch.LibraryPaths(vdf));
	}

	[Fact]
	public void TheRememberedInstallIsLookedInFirstAndTheFirstInstallTaken()
	{
		string launcher = Path.Combine(_fixture.Root, "launcher");
		Directory.CreateDirectory(launcher);
		var candidates = CInstallSearch.Candidates(Path.Combine(_fixture.Root, "gone"), launcher, new[] { _fixture.Root });
		Assert.Equal(Path.Combine(_fixture.Root, "gone"), candidates[0]);
		Assert.Equal(launcher, candidates[1]);
		Assert.Equal(Path.Combine(_fixture.Root, "steamapps", "common", CInstallSearch.SteamFolder), candidates[^1]);
		Assert.Null(CInstallSearch.Find(candidates));
		Assert.Equal(Path.GetFullPath(_fixture.Game), CInstallSearch.Find(new[] { Path.Combine(_fixture.Root, "gone"), _fixture.Game }));
	}

	[Fact]
	public void TheCommandLineNamesAnInstallAndModsOverThoseRemembered()
	{
		CLauncherArguments given = CLauncherArguments.Read(new[]
		{
			"--install=\"C:\\Games\\Hearts of Iron 3\"", "--mod=mod/BlackICE 16.0.mod", "--mod=mod\\Sub-mod.mod",
			"--mod=mod/BlackICE 16.0.mod", "--mod=", "--something=else", "--engine=D:\\engine",
		});
		Assert.Equal(@"C:\Games\Hearts of Iron 3", given.Install);
		Assert.Equal(new[] { "mod/BlackICE 16.0.mod", "mod/Sub-mod.mod" }, given.Mods);
		Assert.Equal(@"D:\engine", given.Engine);

		var remembered = new CLauncherSettings(@"E:\Other", new[] { "mod/Last played.mod" });
		CLauncherSettings over = given.Over(remembered);
		Assert.Equal(@"C:\Games\Hearts of Iron 3", over.Install);
		Assert.Equal(given.Mods, over.Mods);
	}

	[Fact]
	public void WithNothingNamedTheLauncherComesUpOnWhatItRemembers()
	{
		CLauncherArguments given = CLauncherArguments.Read(Array.Empty<string>());
		Assert.Null(given.Install);
		Assert.Null(given.Engine);
		Assert.Empty(given.Mods);

		var remembered = new CLauncherSettings(@"E:\Other", new[] { "mod/Last played.mod" });
		Assert.Equal(remembered, given.Over(remembered));
		// An install named alone keeps the remembered ticks.
		CLauncherSettings named = CLauncherArguments.Read(new[] { "--install=F:\\Game" }).Over(remembered);
		Assert.Equal(@"F:\Game", named.Install);
		Assert.Equal(remembered.Mods, named.Mods);
	}
}
