using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The conditions a <c>when</c> may hold, all of which must (<c>docs/mechanics/uilanguage.md</c>, section 13.2); each a
/// key of the <c>when</c>. <c>of</c> names the element <c>state</c> and <c>frame</c> are asked of, where not the node.
/// </summary>
public static class CUiConditions
{
	/// <summary>A fact's name and the value asked for: any.</summary>
	public static readonly CUiSchema Facts = new("a fact", Enumerable.Empty<CUiKey>()) { Open = true };

	/// <summary>Two days of a year, each a month and a day; the second may be in the next year.</summary>
	public static readonly CUiSchema Season = new("a season", new[]
	{
		CUiKeys.List("from", CUiValueTypes.Number) with { Doc = "a month and a day: { 12 1 }" },
		CUiKeys.List("to", CUiValueTypes.Number),
	});

	public static IReadOnlyList<CUiKey> All { get; } = new[]
	{
		CUiKeys.Name("density") with { Doc = "that density is chosen" },
		CUiKeys.Name("theme") with { Doc = "that theme is chosen; a theme's children count as it" },
		CUiKeys.Length("screen_narrower") with { Doc = "the canvas is narrower" },
		CUiKeys.Length("screen_wider") with { Doc = "the canvas is wider" },
		CUiKeys.Block("season", _ => Season) with { Doc = "today, by the player's own clock, is from the one day of the year to the other, both counted", Capability = "season" },
		new CUiKey("state")
		{
			Types = new[] { CUiValueTypes.Name },
			Doc = "the node, or `of`, is in that state",
		},
		CUiKeys.Name("of") with { Capability = "state", Doc = "the element `state` and `frame` are asked of" },
		CUiKeys.Either(CUiKeys.Integer("frame", least: 1), CUiKeys.List("frame", CUiValueTypes.Number))
			with { Doc = "the element shows that frame, from one, or one of those in a list" },
		CUiKeys.Integer("rows", least: 0) with { Doc = "a list has that many rows" },
		CUiKeys.Integer("rows_over", least: 0) with { Doc = "a list has more rows than that" },
		CUiKeys.Name("shows") with { Doc = "the window has that element and its screen shows it" },
		CUiKeys.Block("fact", _ => Facts) with { Doc = "a fact is that" },
		CUiKeys.Text("data") with { Doc = "a page's data has something there that is not false, empty or nought" },
		CUiKeys.Name("screen_open") with { Doc = "that country screen is open, by the names a page's host takes; `any`, one of them is" },
		CUiKeys.Text("page_open") with { Doc = "that native page's window is up, by the page's name" },
		new CUiKey("not") { Types = new[] { CUiValueTypes.Block }, Block = r => r.ConditionsSchema, IsWhen = true, Doc = "none of those inside hold" },
	};
}
