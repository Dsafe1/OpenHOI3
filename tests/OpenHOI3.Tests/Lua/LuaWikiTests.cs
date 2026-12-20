using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Windows;
using OpenHOI3.Lua;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// What mods add to the Wiki, against <c>docs/mechanics/wiki.md</c>, section 7: an article for each file of
/// <c>script/openhoi/wiki</c>, by category and order; one that adds to the Wiki's own pages; its content read back from
/// the Lua with its tabs and line breaks whole; a file that fails being none; and a mod window's page opening the Wiki.
/// </summary>
public sealed class LuaWikiTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "ohoi-luawiki-" + Guid.NewGuid().ToString("N"));
	private readonly List<string> _reports = new();
	private static readonly CCountryTag Ger = new("GER");

	public LuaWikiTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "script", "openhoi", "wiki"));
		Directory.CreateDirectory(Path.Combine(_root, "script", "openhoi", "windows"));
		System.IO.File.WriteAllText(Path.Combine(_root, "script", "autoexec.lua"), "");
	}

	public void Dispose() => Directory.Delete(_root, recursive: true);

	private void Write(string folder, string name, string lua)
	{
		string file = Path.Combine(_root, "script", "openhoi", folder, name + ".lua");
		Directory.CreateDirectory(Path.GetDirectoryName(file)!);
		System.IO.File.WriteAllText(file, lua);
	}

	private static CGameState State()
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
		return new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", false) }, new[] { germany });
	}

	[Fact]
	public void AnArticleIsAFileAndItsContentComesBackWhole()
	{
		Write("wiki", "help/fuel", "return { title = 'BICE_WIKI_FUEL', category = 'BICE_WIKI_HELP', order = 20, " +
			"Build = function(player, id) return { lead = 'Fuel runs the [[wiki://country/' .. player .. '|army]].\\nA second line.', " +
			"infobox = { { 'Kind', 'Help' }, 'Band' }, " +
			"sections = { { heading = 'How', text = { 'one\\ttab', 'two' }, table = { columns = { 'A', 'B' }, rows = { { '1', 'x' }, { '2', 'y' } } } }, " +
			"{ heading = 'Figures', statistics = true, text = 'in the chapter' } } } end }");
		Write("wiki", "help/air", "return { title = 'BICE_WIKI_AIR', category = 'BICE_WIKI_HELP', order = 10, Build = function() return {} end }");
		Write("wiki", "country_fuel", "return { extends = 'Country', Build = function(player, id) return { sections = { { heading = 'Fuel of ' .. id } } } end }");
		Write("wiki", "broken", "return { title = 'NO_BUILD' }");
		CDirectorySettings directories = CDirectorySettings.At(_root);
		using var scripts = new CAiScripts(directories, _reports.Add);
		var wiki = new CLuaWiki(scripts, directories, _reports.Add);

		Assert.Equal(new[] { "country_fuel", "help/air", "help/fuel" }, wiki.Entries.Select(e => e.Name));
		Assert.Equal("country", wiki.Entries[0].Extends);
		Assert.False(wiki.Entries[0].IsArticle);
		Assert.Contains(_reports, report => report.Contains("broken") && report.Contains("Build"));

		CModWikiContent content = wiki.Build(State(), wiki.Entries.Single(e => e.Name == "help/fuel"), "GER", "")!;
		Assert.Equal("Fuel runs the [[wiki://country/GER|army]].\nA second line.", content.Lead);
		Assert.Equal(new[] { ("Kind", "Help"), ("Band", "") }, content.Infobox);
		Assert.Equal("How", content.Sections[0].Heading);
		Assert.Equal(new[] { "one\ttab", "two" }, content.Sections[0].Paragraphs);
		Assert.Equal(new[] { "A", "B" }, content.Sections[0].Columns);
		Assert.Equal(new[] { "2", "y" }, content.Sections[0].Rows[1]);
		Assert.True(content.Sections[1].Statistics);
		Assert.Equal("Fuel of GER", wiki.Build(State(), wiki.Entries[0], "GER", "GER")!.Sections.Single().Heading);
	}

	[Fact]
	public void AnArticleReadsTheGameThroughTheEnginesHelpers()
	{
		Write("wiki", "flags", "return { extends = 'country', Build = function(player, id) " +
			"return { sections = { { heading = 'Flags', text = table.concat(OpenHOI3.CountryFlags(id), ',') } } } end }");
		CDirectorySettings directories = CDirectorySettings.At(_root);
		using var scripts = new CAiScripts(directories, _reports.Add);
		var windows = new CLuaWindows(scripts, directories, key => key, _reports.Add);
		var wiki = new CLuaWiki(scripts, directories, _reports.Add, windows.Bind);
		CGameState state = State();
		state.Country(Ger)!.Flags.Set("anschluss_done");
		Assert.Equal("anschluss_done", wiki.Build(state, wiki.Entries.Single(), "GER", "GER")!.Sections.Single().Paragraphs.Single());
	}

	[Fact]
	public void AModWindowsPageOpensAPageOfTheWiki()
	{
		Write("windows", "generals", "return { Draw = function() if OpenHOI3.ImGui.Button('Open') then OpenHOI3.Wiki.Open('wiki://leader/272') end end }");
		CDirectorySettings directories = CDirectorySettings.At(_root);
		using var scripts = new CAiScripts(directories, _reports.Add);
		var windows = new CLuaWindows(scripts, directories, key => key, _reports.Add);
		Assert.Null(windows.TakeWikiOpen());
		var canvas = new CRecordingCanvas();
		canvas.Pressed.Add("Open");
		windows.Draw(windows.Pages.Single(), Ger, canvas);
		Assert.Equal("wiki://leader/272", windows.TakeWikiOpen());
		Assert.Null(windows.TakeWikiOpen());
	}

	[Fact]
	public void AModWindowsPageCentresTheMapOnAProvince()
	{
		Write("windows", "units", "return { Draw = function() " +
			"if OpenHOI3.ImGui.Button('Move to') then OpenHOI3.Map.CentreOn(1861) end " +
			"if OpenHOI3.ImGui.Button('Nowhere') then OpenHOI3.Map.CentreOn(nil) end end }");
		CDirectorySettings directories = CDirectorySettings.At(_root);
		using var scripts = new CAiScripts(directories, _reports.Add);
		var windows = new CLuaWindows(scripts, directories, key => key, _reports.Add);
		Assert.Equal(0, windows.TakeMapCentre());
		var canvas = new CRecordingCanvas();
		canvas.Pressed.Add("Move to");
		windows.Draw(windows.Pages.Single(), Ger, canvas);
		Assert.Equal(1861, windows.TakeMapCentre());
		Assert.Equal(0, windows.TakeMapCentre());
		// A unit being built stands in no province: asked for none, the map stays.
		canvas.Pressed.Clear();
		canvas.Pressed.Add("Nowhere");
		windows.Draw(windows.Pages.Single(), Ger, canvas);
		Assert.Equal(0, windows.TakeMapCentre());
		Assert.Empty(_reports);
	}
}
