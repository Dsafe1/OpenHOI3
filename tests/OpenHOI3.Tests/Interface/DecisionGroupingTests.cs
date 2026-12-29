using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Folding an enhanced game's decision list into categories, and what each group's header says.
/// </summary>
public class DecisionGroupingTests
{
	private static readonly Func<string, string> Unlocalised = key => key;

	private static CDecisionOffer Offer(string name, string file, bool mayTake = true,
		string? category = null)
	{
		return new CDecisionOffer(new CDecision(name, EDecisionGroup.Political, $"decisions/{file}.txt", 1) { Category = category }, mayTake);
	}

	private static CDecisionCategoryConfig Config(bool quietAtBottom, params CDecisionCategoryDefinition[] categories)
	{
		return new CDecisionCategoryConfig(categories, quietAtBottom, fallbackCategory: null);
	}

	private static CDecisionCategoryDefinition Category(string id, bool collapsed = false)
	{
		return new CDecisionCategoryDefinition(id, collapsed);
	}

	private static HashSet<string> Set(params string[] names) => new(names, StringComparer.Ordinal);

	private static string[] Names(CDecisionGroup group) => group.Items.Select(i => i.Decision.Name).ToArray();

	[Fact]
	public void Declared_categories_come_first_in_their_order_then_the_rest_by_name_then_the_quiet()
	{
		CDecisionCategoryConfig config = Config(true,
			Category("war"),
			Category("economy", collapsed: true));
		var offered = new[]
		{
			Offer("tax", "misc", category: "economy"),
			Offer("ignored_one", "zeta"),
			Offer("war_plan", "misc", category: "war"),
			Offer("bonds", "misc", category: "Economy"),
			Offer("treaty", "Beta"),
			Offer("alliance", "alpha"),
			Offer("reform", "zeta", mayTake: false),
			Offer("tagged", "zeta", category: "ECONOMY"),
			Offer("war_late", "misc", mayTake: false, category: "war"),
		};

		List<CDecisionGroup> groups = CDecisionGrouping.Build(config, offered, Set("ignored_one", "war_late"));

		Assert.Equal(new[] { "war", "economy", "alpha", "Beta", "zeta", CDecisionGroupText.QuietCategoryId },
			groups.Select(g => g.Id));
		Assert.Equal(new[] { "war_plan" }, Names(groups[0]));
		Assert.Equal(new[] { "tax", "bonds", "tagged" }, Names(groups[1]));
		Assert.True(groups[1].DefaultCollapsed);
		Assert.False(groups[0].DefaultCollapsed);
		Assert.Equal(new[] { "reform" }, Names(groups[4]));
		Assert.Equal(0, groups[4].AvailableCount);
		Assert.Equal(1, groups[4].TotalCount);
		Assert.All(groups.Take(5), g => Assert.Equal(EDecisionGroupAlert.AllActive, g.AlertState));
		Assert.All(groups.Take(5), g => Assert.False(g.IsQuietGroup));

		CDecisionGroup quiet = groups[^1];
		Assert.True(quiet.IsQuietGroup);
		Assert.True(quiet.DefaultCollapsed);
		Assert.Equal(EDecisionGroupAlert.AllQuiet, quiet.AlertState);
		Assert.True(quiet.NextCountsOnClick);
		Assert.Equal(new[] { "ignored_one", "war_late" }, Names(quiet));
		Assert.Equal(1, quiet.AvailableCount);
		Assert.Equal(2, quiet.TotalCount);
	}

	[Fact]
	public void Empty_groups_are_left_out_and_nothing_quiet_makes_no_quiet_group()
	{
		CDecisionCategoryConfig config = Config(true, Category("war"), Category("economy"));

		List<CDecisionGroup> groups = CDecisionGrouping.Build(config, new[] { Offer("tax", "misc", category: "economy") }, Set());

		CDecisionGroup group = Assert.Single(groups);
		Assert.Equal("economy", group.Id);
		Assert.False(group.NextCountsOnClick);
		Assert.Empty(CDecisionGrouping.Build(config, Array.Empty<CDecisionOffer>(), Set()));
	}

	[Fact]
	public void Kept_in_their_categories_quiet_decisions_make_a_group_mixed_or_all_quiet()
	{
		CDecisionCategoryConfig config = Config(false, Category("economy"));
		var offered = new[]
		{
			Offer("tax", "misc", category: "economy"),
			Offer("bonds", "misc", mayTake: false, category: "economy"),
			Offer("treaty", "diplomacy"),
		};

		List<CDecisionGroup> groups = CDecisionGrouping.Build(config, offered, Set("bonds", "treaty"));

		Assert.Equal(new[] { "economy", "diplomacy" }, groups.Select(g => g.Id));
		Assert.Equal(EDecisionGroupAlert.Mixed, groups[0].AlertState);
		Assert.False(groups[0].NextCountsOnClick);
		Assert.Equal(1, groups[0].AvailableCount);
		Assert.Equal(1, groups[0].ActiveAvailableCount);
		Assert.True(groups[0].HasActiveAvailable);
		Assert.Equal(EDecisionGroupAlert.AllQuiet, groups[1].AlertState);
		Assert.True(groups[1].NextCountsOnClick);
		Assert.Equal(1, groups[1].AvailableCount);
		Assert.Equal(0, groups[1].ActiveAvailableCount);
		Assert.False(groups[1].HasActiveAvailable);
		Assert.DoesNotContain(groups, g => g.IsQuietGroup);
	}

	[Fact]
	public void The_quiet_state_is_the_same_when_no_offered_decision_changed()
	{
		var offered = new[] { Offer("tax", "economic"), Offer("bonds", "economic") };

		Assert.True(CDecisionGrouping.SameQuietState(offered, Set("tax", "elsewhere"), Set("tax")));
		Assert.False(CDecisionGrouping.SameQuietState(offered, Set("tax"), Set("tax", "bonds")));
		Assert.False(CDecisionGrouping.SameQuietState(offered, Set("tax"), Set()));
		Assert.True(CDecisionGrouping.SameQuietState(Array.Empty<CDecisionOffer>(), Set("a"), Set()));
	}

	[Fact]
	public void A_category_is_named_by_the_localisation_or_by_its_id()
	{
		var texts = new Dictionary<string, string>
		{
			["OPENHOI_DECISION_CAT_ECONOMY"] = "Economy",
			["OPENHOI_DECISION_CAT_Mixed_Case"] = "Mixed",
			["OPENHOI_DECISION_CAT_QUIET"] = "Quiet File",
			["OPENHOI_DECISION_GROUP_QUIET"] = "Hidden",
		};
		Func<string, string> localise = key => texts.TryGetValue(key, out string? text) ? text : key;

		Assert.Equal("Economy", CDecisionGroupText.CategoryTitle(localise, "economy"));
		Assert.Equal("Mixed", CDecisionGroupText.CategoryTitle(localise, "Mixed_Case"));
		Assert.Equal("Quiet File", CDecisionGroupText.CategoryTitle(localise, "quiet", isQuietGroup: false));
		Assert.Equal("Hidden", CDecisionGroupText.CategoryTitle(localise, CDecisionGroupText.QuietCategoryId));
		// The quietened group has no word of the mod's but its key's: with none it shows the key, as any missing text.
		Assert.Equal(CDecisionGroupText.QuietCategoryKey,
			CDecisionGroupText.CategoryTitle(Unlocalised, CDecisionGroupText.QuietCategoryId));
		Assert.Equal(CDecisionGroupText.QuietCategoryKey,
			CDecisionGroupText.CategoryTitle(_ => "", CDecisionGroupText.QuietCategoryId));
		Assert.Equal("war plans of 1939", CDecisionGroupText.CategoryTitle(Unlocalised, "_war__plans-of--1939_"));
		Assert.Equal("economy", CDecisionGroupText.CategoryTitle(_ => "", "economy"));
	}

	[Fact]
	public void The_header_says_whether_it_is_folded_and_its_counts()
	{
		CDecisionCategoryConfig config = Config(true, Category("economy"));
		var offered = new[]
		{
			Offer("tax", "misc", category: "economy"),
			Offer("bonds", "misc", mayTake: false, category: "economy"),
			Offer("quiet_one", "misc", category: "economy"),
			Offer("quiet_two", "misc", mayTake: false, category: "economy"),
		};
		List<CDecisionGroup> groups = CDecisionGrouping.Build(config, offered, Set("quiet_one", "quiet_two"));

		Assert.Equal("[-] economy (1/2)", CDecisionGroupText.HeaderLabel(Unlocalised, groups[0], collapsed: false));
		Assert.Equal("[+] economy (1/2)", CDecisionGroupText.HeaderLabel(Unlocalised, groups[0], collapsed: true));
		Assert.Equal("[-] economy", CDecisionGroupText.TitleLabel(Unlocalised, groups[0], collapsed: false));
		Assert.Equal("(1/2)", CDecisionGroupText.CountLabel(groups[0]));
		Func<string, string> quietNamed = key => key == CDecisionGroupText.QuietCategoryKey ? "Left out" : key;
		Assert.Equal("[+] Left out (2)", CDecisionGroupText.HeaderLabel(quietNamed, groups[1], collapsed: true));
		Assert.Equal("[+] Left out", CDecisionGroupText.TitleLabel(quietNamed, groups[1], collapsed: true));
		Assert.Equal("(2)", CDecisionGroupText.CountLabel(groups[1]));

		CTooltip toggle = CDecisionGroupText.ToggleTooltip(Unlocalised, groups[0], collapsed: false);
		Assert.Equal("economy (1/2)", toggle.Text);
		Assert.Equal("", toggle.Delayed);
		Assert.Equal("Left out (2)", CDecisionGroupText.ToggleTooltip(quietNamed, groups[1], collapsed: true).Text);
	}

	[Fact]
	public void A_normal_category_named_like_the_quiet_id_stays_distinct_from_the_quiet_group()
	{
		CDecisionCategoryConfig config = Config(true);
		var offered = new[]
		{
			Offer("active_one", CDecisionGroupText.QuietCategoryId),
			Offer("muted_one", "misc"),
		};

		List<CDecisionGroup> groups = CDecisionGrouping.Build(config, offered, Set("muted_one"));

		Assert.Equal(2, groups.Count);
		Assert.False(groups[0].IsQuietGroup);
		Assert.True(groups[1].IsQuietGroup);
		Assert.Equal("[-] quiet (1/1)", CDecisionGroupText.HeaderLabel(Unlocalised, groups[0], collapsed: false));
		Assert.Equal($"[+] {CDecisionGroupText.QuietCategoryKey} (1)",
			CDecisionGroupText.HeaderLabel(Unlocalised, groups[1], collapsed: true));
	}

	[Fact]
	public void The_alert_marks_and_tooltips_follow_the_groups_state()
	{
		Assert.Equal("X", CDecisionGroupText.AlertMark(EDecisionGroupAlert.AllActive));
		Assert.Equal("-", CDecisionGroupText.AlertMark(EDecisionGroupAlert.Mixed));
		Assert.Equal("", CDecisionGroupText.AlertMark(EDecisionGroupAlert.AllQuiet));

		var texts = new Dictionary<string, string>
		{
			[CDecisionGroupText.GroupAlertOnKey] = "All $COUNT$ count",
			[CDecisionGroupText.GroupAlertMixedKey] = "Some of $COUNT$ count",
			[CDecisionGroupText.GroupAlertOffKey] = "None of $COUNT$ count",
			[CDecisionGroupText.GroupAlertHintKey] = "Click to switch all",
		};
		Func<string, string> localise = key => texts.TryGetValue(key, out string? text) ? text : key;

		CTooltip on = CDecisionGroupText.AlertTooltip(localise, EDecisionGroupAlert.AllActive, 4);
		Assert.Equal("All 4 count", on.Text);
		Assert.Equal("Click to switch all", on.Delayed);
		Assert.Equal("Some of 4 count", CDecisionGroupText.AlertTooltip(localise, EDecisionGroupAlert.Mixed, 4).Text);
		Assert.Equal("None of 12 count", CDecisionGroupText.AlertTooltip(localise, EDecisionGroupAlert.AllQuiet, 12).Text);
		CTooltip missing = CDecisionGroupText.AlertTooltip(Unlocalised, EDecisionGroupAlert.AllQuiet, 3);
		Assert.Equal("", missing.Text);
		Assert.Equal("", missing.Delayed);

		// A translated hint without a translated main text yields an empty tooltip rather than stray dashes.
		Func<string, string> hintOnly = key => key == CDecisionGroupText.GroupAlertHintKey ? "Click to switch all" : key;
		Assert.Equal(CTooltip.Empty, CDecisionGroupText.AlertTooltip(hintOnly, EDecisionGroupAlert.AllQuiet, 3));
	}
}
