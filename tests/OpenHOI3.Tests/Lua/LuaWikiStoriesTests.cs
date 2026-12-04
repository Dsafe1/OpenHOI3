using System;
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
/// A mod's story pattern in Lua (<c>docs/mechanics/wiki.md</c>, section 6.10): an article with <c>extends = "stories"</c>
/// answering its rule and its stories, read back whole - tabs and line breaks too, a text given as paragraphs joined.
/// </summary>
public sealed class LuaWikiStoriesTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "ohoi-luastories-" + Guid.NewGuid().ToString("N"));

	public LuaWikiStoriesTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "script", "openhoi", "wiki", "stories"));
		File.WriteAllText(Path.Combine(_root, "script", "autoexec.lua"), "");
	}

	public void Dispose() => Directory.Delete(_root, recursive: true);

	[Fact]
	public void A_story_pattern_answers_its_rule_and_its_stories()
	{
		File.WriteAllText(Path.Combine(_root, "script", "openhoi", "wiki", "stories", "guards.lua"),
			"return { extends = 'stories', title = 'WTEST_GUARDS', Build = function(player, id) return { definition = 'A division made\\ta guards division.', " +
			"stories = { { key = 10, title = 'Guards of [[wiki://unit/10]]', hook = 'the [[wiki://unit/10]] was made a guards division', " +
			"text = { 'It fought well.', 'It was made guards.' }, open = true, subject = 'wiki://unit/10', developing = 'guards since 1941' }, " +
			"{ key = 'x', title = 'Closed', text = 'Line one\\nline two' } } } end }");
		CDirectorySettings directories = CDirectorySettings.At(_root);
		using var scripts = new CAiScripts(directories, _ => { });
		var wiki = new CLuaWiki(scripts, directories);
		CModWikiEntry entry = wiki.Entries.Single();
		Assert.Equal("stories", entry.Extends);
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", false) },
			new[] { new CCountry { Tag = new CCountryTag("GER"), Name = "Germany", DefinitionFile = "" } });
		CModWikiContent content = wiki.Build(state, entry, "GER", "")!;
		Assert.Equal("A division made\ta guards division.", content.Definition);
		Assert.Equal(2, content.Stories.Count);
		CModWikiStory first = content.Stories[0];
		Assert.Equal("10", first.Key);
		Assert.Equal("the [[wiki://unit/10]] was made a guards division", first.Hook);
		Assert.Equal("It fought well. It was made guards.", first.Text);
		Assert.True(first.Open);
		Assert.Equal("wiki://unit/10", first.Subject);
		Assert.Equal("guards since 1941", first.Developing);
		Assert.False(content.Stories[1].Open);
		Assert.Equal("Line one\nline two", content.Stories[1].Text);
	}
}
