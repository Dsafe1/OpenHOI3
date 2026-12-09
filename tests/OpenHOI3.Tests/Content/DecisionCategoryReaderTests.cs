using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Checksum;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Rules;
using OpenHOI3.Content.Script;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// An enhanced game's decision categories: <c>openhoi_category</c> in a decision's block, the mod's
/// <c>interface/openhoi/decision_categories.txt</c>, and the category a decision resolves to.
/// </summary>
public class DecisionCategoryReaderTests
{
	private const string Tagged = "political_decisions = { reform = { openhoi_category = economy potential = { ai = yes } } }";

	private static List<CDecision> Read(string text, CScriptContext context, bool enhanced)
	{
		var decisions = new List<CDecision>();
		CDecisionReader.ReadFile(ScriptFixture.Parse(text, context), decisions, context, enhanced);
		return decisions;
	}

	private static CDecisionCategoryConfig Parse(string text, List<string>? warnings = null)
	{
		return CDecisionCategoryReader.Parse(text, CDecisionCategoryReader.FileName, w => warnings?.Add(w));
	}

	private static CDecision Decision(string name, string file = "decisions/misc.txt", string? category = null)
	{
		return new CDecision(name, EDecisionGroup.Political, file, 1) { Category = category };
	}

	[Fact]
	public void An_enhanced_game_reads_a_decisions_category()
	{
		CScriptContext context = ScriptFixture.Context();
		CDecision read = Assert.Single(Read(Tagged, context, enhanced: true));

		Assert.Equal("economy", read.Category);
		Assert.Single(read.Potential.Children);
		Assert.Equal(0, context.Problems.Count);
	}

	[Fact]
	public void A_faithful_game_reports_the_category_as_an_unknown_key()
	{
		CScriptContext context = ScriptFixture.Context();
		CDecision read = Assert.Single(Read(Tagged, context, enhanced: false));

		Assert.Null(read.Category);
		Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownKey));
	}

	[Fact]
	public void A_decisions_category_in_a_block_or_quoted_is_not_a_category()
	{
		CScriptContext context = ScriptFixture.Context();
		CDecision read = Assert.Single(Read(
			"political_decisions = { reform = { openhoi_category = { economy } \"openhoi_category\" = economy } }",
			context, enhanced: true));

		Assert.Null(read.Category);
		Assert.Single(ScriptFixture.Of(context, EScriptProblem.WrongShape));
		Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownKey));
	}

	[Fact]
	public void The_file_reads_every_key()
	{
		var warnings = new List<string>();
		CDecisionCategoryConfig config = Parse(@"
			group_quiet_at_bottom = yes
			fallback_category = misc
			category = {
				id = economy
				collapsed = yes
			}
			category = { id = war }", warnings);

		Assert.Empty(warnings);
		Assert.True(config.GroupQuietAtBottom);
		Assert.Equal("misc", config.FallbackCategory);
		Assert.Equal(new[] { "economy", "war" }, config.Categories.Select(c => c.Id));
		Assert.True(config.Categories[0].DefaultCollapsed);
		Assert.False(config.Categories[1].DefaultCollapsed);
		Assert.True(config.IsDefaultCollapsed("ECONOMY"));
		Assert.False(config.IsDefaultCollapsed("war"));
		Assert.False(config.IsDefaultCollapsed("undeclared"));
	}

	[Fact]
	public void An_empty_file_keeps_quiet_decisions_in_their_categories()
	{
		CDecisionCategoryConfig config = Parse("");

		Assert.False(config.GroupQuietAtBottom);
		Assert.Null(config.FallbackCategory);
		Assert.Empty(config.Categories);
	}

	[Fact]
	public void Unknown_keys_and_wrong_shapes_are_reported_and_ignored()
	{
		var warnings = new List<string>();
		CDecisionCategoryConfig config = Parse(@"
			colour = red
			group_quiet_at_bottom = maybe
			category = { collapsed = yes }
			category = { id = economy size = 3 }", warnings);

		Assert.Equal(4, warnings.Count);
		Assert.False(config.GroupQuietAtBottom);
		Assert.Equal("economy", Assert.Single(config.Categories).Id);
		Assert.All(warnings, w => Assert.StartsWith(CDecisionCategoryReader.FileName, w));
	}

	[Fact]
	public void A_category_declared_twice_keeps_its_first_place_and_updates_collapsed()
	{
		var warnings = new List<string>();
		CDecisionCategoryConfig config = Parse(@"
			category = { id = economy }
			category = { id = war }
			category = { id = ECONOMY collapsed = yes }", warnings);

		Assert.Single(warnings);
		Assert.Equal(new[] { "economy", "war" }, config.Categories.Select(c => c.Id));
		Assert.True(config.Categories[0].DefaultCollapsed);
	}

	[Fact]
	public void A_decision_resolves_by_its_own_category_then_fallback_then_file_stem()
	{
		CDecisionCategoryConfig config = Parse(@"
			fallback_category = misc
			category = { id = economy }
			category = { id = war }");

		Assert.Equal("economy", config.Resolve(Decision("eco_bonds", "decisions/economic_decisions.txt", " ECONOMY ")));
		Assert.Equal("own", config.Resolve(Decision("eco_bonds", "decisions/economic_decisions.txt", " own ")));
		Assert.Equal("misc", config.Resolve(Decision("tax", "decisions/economic_decisions.txt")));
		Assert.Equal("misc", config.Resolve(Decision("tax", "decisions/other.txt", "  ")));
	}

	/// <summary>
	/// The categories' file is read as a decisions' file is, a byte a character: an id with a letter past ASCII is the
	/// same word in both, whether the mod saved the two as Windows-1252 or as UTF-8.
	/// </summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void An_id_is_the_same_word_in_a_decisions_file_and_the_categories_file_however_both_were_saved(bool utf8)
	{
		Encoding encoding = utf8 ? new UTF8Encoding(encoderShouldEmitUTF8Identifier: false) : Encoding.Latin1;
		string root = Path.Combine(Path.GetTempPath(), "openhoi3-categories-bytes-" + Guid.NewGuid().ToString("N"));
		try
		{
			string configPath = Path.Combine(root, CDecisionCategoryReader.FileName);
			Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
			File.WriteAllText(configPath, "category = { id = caf\u00e9 collapsed = yes }", encoding);
			Directory.CreateDirectory(Path.Combine(root, "decisions"));
			File.WriteAllText(Path.Combine(root, "decisions", "brew.txt"),
				"diplomatic_decisions = { brew = { openhoi_category = caf\u00e9 } }", encoding);

			CDirectorySettings directories = CDirectorySettings.At(root);
			var warnings = new List<string>();
			CDecisionCategoryConfig config = CDecisionCategoryReader.Read(directories, enhanced: true, warnings.Add);
			CDecision brew = Assert.Single(CDecisionReader.ReadAll(directories, ScriptFixture.Context(), enhanced: true));

			Assert.Empty(warnings);
			CDecisionCategoryDefinition declared = Assert.Single(config.Categories);
			Assert.Equal(declared.Id, brew.Category);
			Assert.Equal(declared.Id, config.Resolve(brew));
			Assert.True(config.IsDefaultCollapsed(config.Resolve(brew)));
		}
		finally
		{
			if (Directory.Exists(root))
			{
				Directory.Delete(root, recursive: true);
			}
		}
	}

	[Fact]
	public void Without_a_fallback_a_decision_falls_in_its_files_category()
	{
		CDecisionCategoryConfig config = CDecisionCategoryConfig.Empty;

		Assert.Equal("economic_decisions", config.Resolve(Decision("tax", "decisions/economic_decisions.txt")));
		Assert.Equal(CDecisionCategoryConfig.OtherCategory, config.Resolve(Decision("tax", "")));
	}

	[Fact]
	public void The_file_is_read_from_the_folders_in_an_enhanced_game_only_and_never_changes_checksums()
	{
		string root = Path.Combine(Path.GetTempPath(), "openhoi3-categories-" + Guid.NewGuid().ToString("N"));
		try
		{
			Directory.CreateDirectory(root);
			CDirectorySettings directories = CDirectorySettings.At(root);
			Assert.Same(CDecisionCategoryConfig.Empty, CDecisionCategoryReader.Read(directories, enhanced: true, _ => { }));
			(int fileBefore, int fileCountBefore) = CFileChecksum.Compute(CChecksumSearchPath.For(directories));
			(byte[] playBefore, int playCountBefore) = CPlayChecksum.Compute(CChecksumSearchPath.ForPlay(directories), "test");

			string configPath = Path.Combine(root, CDecisionCategoryReader.FileName);
			Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
			File.WriteAllText(configPath,
				"group_quiet_at_bottom = yes\ncategory = { id = economy collapsed = yes }",
				Encoding.Latin1);

			Assert.Same(CDecisionCategoryConfig.Empty, CDecisionCategoryReader.Read(directories, enhanced: false, _ => { }));
			var warnings = new List<string>();
			CDecisionCategoryConfig read = CDecisionCategoryReader.Read(directories, enhanced: true, warnings.Add);
			Assert.Empty(warnings);
			Assert.True(read.GroupQuietAtBottom);
			CDecisionCategoryDefinition economy = Assert.Single(read.Categories);
			Assert.Equal("economy", economy.Id);
			Assert.True(economy.DefaultCollapsed);

			(int fileAfter, int fileCountAfter) = CFileChecksum.Compute(CChecksumSearchPath.For(directories));
			(byte[] playAfter, int playCountAfter) = CPlayChecksum.Compute(CChecksumSearchPath.ForPlay(directories), "test");
			Assert.Equal(fileBefore, fileAfter);
			Assert.Equal(fileCountBefore, fileCountAfter);
			Assert.Equal(playBefore, playAfter);
			Assert.Equal(playCountBefore, playCountAfter);
		}
		finally
		{
			if (Directory.Exists(root))
			{
				Directory.Delete(root, recursive: true);
			}
		}
	}

	/// <summary>
	/// The categories are the interface's, held with its types and not by a game: read as the types are loaded, in an
	/// enhanced game alone.
	/// </summary>
	[Fact]
	public void The_interfaces_types_hold_the_categories_in_an_enhanced_game_only()
	{
		string root = Path.Combine(Path.GetTempPath(), "openhoi3-categories-types-" + Guid.NewGuid().ToString("N"));
		try
		{
			string configPath = Path.Combine(root, CDecisionCategoryReader.FileName);
			Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
			File.WriteAllText(configPath, "fallback_category = misc\ncategory = { id = economy }", Encoding.Latin1);
			CDirectorySettings directories = CDirectorySettings.At(root);

			Assert.Same(CDecisionCategoryConfig.Empty, CGuiTypes.Load(directories, _ => { }).DecisionCategories);

			string rulesPath = Path.Combine(root, CRulesReader.FileName);
			Directory.CreateDirectory(Path.GetDirectoryName(rulesPath)!);
			File.WriteAllText(rulesPath, "", Encoding.Latin1);
			var warnings = new List<string>();
			CDecisionCategoryConfig held = CGuiTypes.Load(directories, warnings.Add).DecisionCategories;

			Assert.Empty(warnings);
			Assert.Equal("misc", held.FallbackCategory);
			Assert.Equal("economy", Assert.Single(held.Categories).Id);
		}
		finally
		{
			if (Directory.Exists(root))
			{
				Directory.Delete(root, recursive: true);
			}
		}
	}
}
