using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content;
using OpenHOI3.Content.Ui;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>
/// The files found over an install's layers (<c>docs/mechanics/uilanguage.md</c>, section 6): <c>interface/openhoi/ui</c>
/// however deep, every <c>.ui</c> file, in an enhanced game alone; with none, nothing is read.
/// </summary>
public sealed class UiLoaderTests : IDisposable
{
	private readonly string _root;

	public UiLoaderTests()
	{
		_root = Path.Combine(Path.GetTempPath(), "openhoi3-ui-tests-" + Guid.NewGuid().ToString("N"));
		foreach (string folder in new[] { "interface", "gfx", "localisation", "tfh/interface" })
		{
			Directory.CreateDirectory(Path.Combine(_root, folder));
		}
	}

	public void Dispose()
	{
		try
		{
			Directory.Delete(_root, recursive: true);
		}
		catch (IOException)
		{
		}
	}

	private void Write(string relative, string text)
	{
		string path = Path.Combine(_root, relative);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, text);
	}

	[Fact]
	public void A_faithful_game_reads_nothing_even_where_the_folder_is_there()
	{
		Write("interface/openhoi/ui/a.ui", "style = { name = key }");
		var problems = new List<string>();
		Assert.Same(CUiSet.None, CUiLoader.Load(CDirectorySettings.At(_root), problem: problems.Add));
		Assert.Empty(problems);
	}

	[Fact]
	public void An_enhanced_game_without_the_folder_reads_nothing()
	{
		Write("common/openhoi_enhanced.txt", "");
		Assert.Same(CUiSet.None, CUiLoader.Load(CDirectorySettings.At(_root), problem: _ => { }));
	}

	[Fact]
	public void Every_ui_file_of_every_layer_is_read_however_deep_the_frontmost_layer_first()
	{
		Write("common/openhoi_enhanced.txt", "");
		Write("interface/openhoi/ui/theme.ui", "style = { name = key }\nstyle = { name = plate }");
		Write("interface/openhoi/ui/screens/diplomacy/rows.ui", "window = { name = row_window column = { } }");
		Write("interface/openhoi/ui/notes.txt", "this = is not read");
		Write("interface/openhoi/ui/shaders/rust.shade", "shade rust;");
		Write("tfh/interface/openhoi/ui/theme.ui", "style = { name = KEY }");
		var problems = new List<string>();
		CUiSet set = CUiLoader.Load(CDirectorySettings.At(_root), problem: problems.Add);
		Assert.Empty(problems);
		Assert.Equal(3, set.Files.Count);
		Assert.Equal("tfh/interface/openhoi/ui/theme.ui", set.Styles["key"].File);
		Assert.Equal(0, set.Styles["key"].Layer);
		Assert.Equal("interface/openhoi/ui/theme.ui", set.Styles["plate"].File);
		Assert.Equal("interface/openhoi/ui/screens/diplomacy/rows.ui", set.Windows["row_window"].File);
	}

	[Fact]
	public void A_fault_in_a_layers_file_is_reported_with_its_path_and_line()
	{
		Write("common/openhoi_enhanced.txt", "");
		Write("interface/openhoi/ui/a.ui", "\nstyle = { name = key colur = \"#000000\" }");
		var problems = new List<string>();
		CUiLoader.Load(CDirectorySettings.At(_root), problem: problems.Add);
		Assert.Equal("interface/openhoi/ui/a.ui:2: `colur` is no key of a style; passed over", Assert.Single(problems));
	}
}
