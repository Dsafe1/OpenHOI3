using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Charsets;
using OpenHOI3.Content.Mods;
using OpenHOI3.Content.Rules;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// A mod's own Lua written in UTF-8, as its <c>common/openhoi_enhanced.txt</c> says with <c>lua_encoding</c>, made the
/// game's character set as it is read - against <c>docs/mechanics/interface.md</c>, section 6, <i>Text of another
/// character set</i>, and <c>docs/enhanced.md</c>, <i>The shape</i>: each mod's files by its own file, and the fixes a
/// game goes without from the frontmost file that names them.
/// </summary>
public class ModLuaEncodingTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-luaencoding-" + Guid.NewGuid().ToString("N"));
	private readonly List<string> _reports = new();

	public ModLuaEncodingTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "tfh", "common"));
		Directory.CreateDirectory(Path.Combine(_root, "Documents"));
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

	private string Write(string relative, byte[] content)
	{
		string path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllBytes(path, content);
		return path;
	}

	private string Write(string relative, string content) => Write(relative, Encoding.UTF8.GetBytes(content));

	/// <summary>The install with BlackICE and a translation of it laid over it, each with the enhanced file given, or none.</summary>
	private CDirectorySettings Mods(string? blackIce, string? translation)
	{
		Write("tfh/mod/BlackICE.mod", "name = \"BlackICE\"\npath = \"tfh/mod/BlackICE\"\n");
		Write("tfh/mod/Translation.mod", "name = \"Translation\"\npath = \"tfh/mod/Translation\"\ndependencies = { \"BlackICE\" }\n");
		Directory.CreateDirectory(Path.Combine(_root, "tfh", "mod", "BlackICE", "common"));
		Directory.CreateDirectory(Path.Combine(_root, "tfh", "mod", "Translation", "common"));
		if (blackIce is not null)
		{
			Write("tfh/mod/BlackICE/common/openhoi_enhanced.txt", blackIce);
		}
		if (translation is not null)
		{
			Write("tfh/mod/Translation/common/openhoi_enhanced.txt", translation);
		}
		var warnings = new List<string>();
		IReadOnlyList<CMod> mods = CModReader.Select(_root, Path.Combine(_root, "Documents"),
			new[] { "mod/BlackICE.mod", "mod/Translation.mod" }, warnings.Add);
		Assert.Empty(warnings);
		return CDirectorySettings.At(_root, mods, Path.Combine(_root, "Documents"));
	}

	private static byte[] Gbk(string text)
	{
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		return Encoding.GetEncoding(936).GetBytes(text);
	}

	[Fact]
	public void ASubmodsFileThatSaysOnlyItsEncodingLeavesItsParentsFixesAsTheyWere()
	{
		CDirectorySettings directories = Mods("without = { minister_tech_decay }\n", "lua_encoding = \"utf-8\"\n");
		CRules rules = CRulesReader.Read(directories, _reports.Add);
		Assert.True(rules.Enhanced);
		Assert.False(rules.Has(EFix.MinisterTechDecay));
		Assert.Empty(_reports);
	}

	[Fact]
	public void ASubmodsFileThatNamesFixesSetsThemForBoth()
	{
		CDirectorySettings directories = Mods("without = { minister_tech_decay }\n", "lua_encoding = \"utf-8\"\nwithout = { }\n");
		Assert.True(CRulesReader.Read(directories, _reports.Add).Has(EFix.MinisterTechDecay));
	}

	[Fact]
	public void TheChoicesAreTheFrontmostFilesThatNamesThemEachKeyForItself()
	{
		// A submod's file that says only its fixes leaves its parent's choices as they were, and the other way round.
		CDirectorySettings directories = Mods("without = { minister_tech_decay }\nwith = { sub_surprise_per_ship }\n",
			"without = { }\n");
		CRules rules = CRulesReader.Read(directories, _reports.Add);
		Assert.True(rules.Has(EFix.MinisterTechDecay));
		Assert.True(rules.Chooses(EChoice.SubSurprisePerShip));
		Assert.Empty(_reports);
	}

	[Fact]
	public void ASubmodsFileThatNamesChoicesSetsThemForBoth()
	{
		CDirectorySettings directories = Mods("without = { minister_tech_decay }\nwith = { sub_surprise_per_ship ai_lends_no_units }\n",
			"with = { lone_brigade_takes_no_place }\n");
		CRules rules = CRulesReader.Read(directories, _reports.Add);
		Assert.False(rules.Has(EFix.MinisterTechDecay));
		Assert.Equal(new[] { EChoice.LoneBrigadeTakesNoPlace }, rules.With);
		Assert.Empty(_reports);
	}

	[Fact]
	public void AModThatSaysNothingWritesItsLuaInUtf8()
	{
		CDirectorySettings directories = Mods("without = { minister_tech_decay }\n", null);
		string file = Write("tfh/mod/Translation/script/openhoi/wiki/probe.lua", "lead = \"LUA UTF8 原样中文正文\"\n");
		var source = new CModLuaSource(directories, _reports.Add) { Charset = ECharset.ChineseSimplified };

		Assert.Equal(Encoding.ASCII.GetBytes("lead = \"LUA UTF8 ").Concat(Gbk("原样中文正文")).Concat(Encoding.ASCII.GetBytes("\"\n")),
			source.Read(file));
		Assert.Empty(_reports);
	}

	[Fact]
	public void EachModsLuaIsReadByItsOwnFile()
	{
		CDirectorySettings directories = Mods("without = { minister_tech_decay }\nlua_encoding = \"game\"\n", null);
		string translated = Write("tfh/mod/Translation/script/openhoi/wiki/probe.lua", "lead = \"原样\"\n");
		byte[] gbk = Encoding.ASCII.GetBytes("lead = \"").Concat(Gbk("原样")).Concat(Encoding.ASCII.GetBytes("\"\n")).ToArray();
		string original = Write("tfh/mod/BlackICE/script/openhoi/wiki/fuel.lua", gbk);
		var source = new CModLuaSource(directories, _reports.Add) { Charset = ECharset.ChineseSimplified };

		// BlackICE says its Lua is the game's set: run as its bytes; the translation says nothing and is UTF-8 made GBK.
		Assert.Equal(gbk, source.Read(original));
		Assert.Equal(gbk, source.Read(translated));
		Assert.Empty(_reports);
	}

	[Fact]
	public void AFileOfNothingButAsciiIsRunAsItIs()
	{
		CDirectorySettings directories = Mods(null, null);
		string file = Write("tfh/mod/Translation/script/openhoi/windows/page.lua", "return { title = 'X' }\n");
		// No character set given: the interface files would be asked for it, and a file of ASCII never asks.
		var source = new CModLuaSource(directories, _reports.Add);
		Assert.Equal(File.ReadAllBytes(file), source.Read(file));
	}

	[Fact]
	public void TheMarkIsDroppedTheEscapesAreTheGamesBytesAndWhatCannotBeKeptIsSaid()
	{
		CDirectorySettings directories = Mods(null, "lua_encoding = \"utf-8\"\n");
		string file = Write("tfh/mod/Translation/script/openhoi/wiki/probe.lua",
			new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes("a = \"§Y首页§!\"\nb = \"😀\"\nc = \"£\"\n")).ToArray());
		var source = new CModLuaSource(directories, _reports.Add) { Charset = ECharset.ChineseSimplified };

		byte[] read = source.Read(file);
		Assert.Equal(Encoding.ASCII.GetBytes("a = \"").Concat(new byte[] { 0xA7, (byte)'Y' }).Concat(Gbk("首页"))
			.Concat(new byte[] { 0xA7, (byte)'!' }).Concat(Encoding.ASCII.GetBytes("\"\nb = \"?\"\nc = \"")).Concat(new byte[] { 0xA3 })
			.Concat(Encoding.ASCII.GetBytes("\"\n")), read);
		string report = Assert.Single(_reports);
		Assert.Contains("probe.lua", report);
		Assert.Contains("2", report);
		Assert.Contains("GBK", report);
	}

	[Fact]
	public void AWesternGameMakesItWindows1252()
	{
		CDirectorySettings directories = Mods(null, null);
		string file = Write("tfh/mod/Translation/script/openhoi/windows/page.lua", "a = \"Ustaška – Armée\"\nb = \"中\"\n");
		var source = new CModLuaSource(directories, _reports.Add) { Charset = ECharset.Western };

		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		Assert.Equal(Encoding.GetEncoding(1252).GetBytes("a = \"Ustaška – Armée\"\nb = \"?\"\n"), source.Read(file));
		Assert.Contains("Windows-1252", Assert.Single(_reports));
	}

	[Fact]
	public void AFileInTheGamesSetByAModThatDidNotSaySoIsRunAsItsBytesAndSaid()
	{
		CDirectorySettings directories = Mods(null, null);
		byte[] gbk = Encoding.ASCII.GetBytes("a = \"").Concat(Gbk("首页")).Concat(Encoding.ASCII.GetBytes("\"\n")).ToArray();
		string file = Write("tfh/mod/Translation/script/openhoi/wiki/probe.lua", gbk);
		var source = new CModLuaSource(directories, _reports.Add) { Charset = ECharset.ChineseSimplified };

		Assert.Equal(gbk, source.Read(file));
		string report = Assert.Single(_reports);
		Assert.Contains("not UTF-8", report);
		Assert.Contains("lua_encoding = \"game\"", report);
	}

	[Fact]
	public void AnEncodingThereIsNoneOfIsSaidAndTheLuaReadAsUtf8()
	{
		CDirectorySettings directories = Mods(null, "lua_encoding = \"gbk\"\n");
		string file = Write("tfh/mod/Translation/script/openhoi/wiki/probe.lua", "a = \"原样\"\n");
		var source = new CModLuaSource(directories, _reports.Add) { Charset = ECharset.ChineseSimplified };

		Assert.Equal(Encoding.ASCII.GetBytes("a = \"").Concat(Gbk("原样")).Concat(Encoding.ASCII.GetBytes("\"\n")), source.Read(file));
		Assert.Contains("gbk", Assert.Single(_reports));
	}
}
