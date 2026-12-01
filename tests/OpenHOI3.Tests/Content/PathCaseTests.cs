using System;
using System.IO;
using OpenHOI3.Content;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The install's files name each other with whatever case came to hand - <c>interface/arrows.gfx</c> asks for
/// <c>gfx/fx/arrow.fx</c>, which is <c>gfx/FX/arrow.fx</c> - and on a file system that tells case apart only
/// <see cref="CPathCase"/> finds them. Where the file system does not (Windows, macOS), the cases hold all the same.
/// </summary>
public class PathCaseTests : IDisposable
{
	private readonly string _root;

	public PathCaseTests()
	{
		_root = Path.Combine(Path.GetTempPath(), "openhoi3-tests-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(Path.Combine(_root, "tfh", "gfx", "FX"));
		Directory.CreateDirectory(Path.Combine(_root, "tfh", "interface"));
		Directory.CreateDirectory(Path.Combine(_root, "gfx", "interface"));
		Directory.CreateDirectory(Path.Combine(_root, "localisation"));
		File.WriteAllText(Path.Combine(_root, "tfh", "gfx", "FX", "arrow.fx"), "tfh");
		File.WriteAllText(Path.Combine(_root, "gfx", "interface", "Button_Big.dds"), "dds");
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
		GC.SuppressFinalize(this);
	}

	[Fact]
	public void A_path_as_it_is_on_disk_is_itself()
	{
		string path = Path.Combine(_root, "tfh", "gfx", "FX", "arrow.fx");
		Assert.Equal(path, CPathCase.Find(path));
	}

	[Fact]
	public void A_folder_and_a_file_in_another_case_are_found()
	{
		string found = CPathCase.Find(Path.Combine(_root, "tfh", "gfx", "fx", "ARROW.fx"))!;
		Assert.NotNull(found);
		Assert.Equal("tfh", File.ReadAllText(found));
	}

	[Fact]
	public void Nothing_by_that_name_with_any_case_is_null()
	{
		Assert.Null(CPathCase.Find(Path.Combine(_root, "tfh", "gfx", "fx", "nothing.fx")));
		Assert.Null(CPathCase.Find(Path.Combine(_root, "nowhere", "arrow.fx")));
		Assert.Equal(Path.Combine(_root, "nowhere"), CPathCase.Correct(Path.Combine(_root, "nowhere")));
	}

	[Fact]
	public void A_file_made_after_its_folder_was_listed_is_found()
	{
		Assert.Null(CPathCase.Find(Path.Combine(_root, "localisation", "NEW.csv")));
		File.WriteAllText(Path.Combine(_root, "localisation", "New.csv"), "x");
		Directory.SetLastWriteTimeUtc(Path.Combine(_root, "localisation"), DateTime.UtcNow.AddSeconds(1));
		Assert.NotNull(CPathCase.Find(Path.Combine(_root, "localisation", "NEW.csv")));
	}

	[Fact]
	public void The_checksum_reads_a_folder_named_in_another_case_as_the_game_does()
	{
		var search = new OpenHOI3.Content.Checksum.CChecksumSearchPath(new[] { Path.Combine(_root, "tfh"), _root });
		Assert.Equal(0, search.First("gfx/fx/arrow.fx"));
		Assert.Equal("tfh", System.Text.Encoding.ASCII.GetString(search.Read("gfx/fx/arrow.fx")!));
		Assert.Contains("arrow.fx", search.Names("gfx/fx"));
	}

	[Fact]
	public void A_save_named_with_what_Windows_refuses_is_refused_off_Windows_too()
	{
		if (OperatingSystem.IsWindows())
		{
			return;
		}
		foreach (string name in new[] { "Germany: 1939.hoi3", "why?.hoi3", "a\\b.hoi3" })
		{
			string path = Path.Combine(_root, "save games", name);
			Assert.Throws<IOException>(() => OpenHOI3.Content.Saves.CSaveFiles.Write(null!, key => key, path));
			Assert.False(File.Exists(path));
		}
	}

	[Fact]
	public void The_layers_resolve_a_game_path_without_case()
	{
		CDirectorySettings directories = CDirectorySettings.At(_root);
		Assert.Equal("tfh", File.ReadAllText(directories.Resolve("gfx\\fx\\arrow.fx")));
		Assert.Equal("dds", File.ReadAllText(directories.ResolveTexture("gfx/interface/button_big.tga")!));
	}
}
