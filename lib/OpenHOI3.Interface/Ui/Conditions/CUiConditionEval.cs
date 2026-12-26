using System;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Conditions;

/// <summary>
/// Whether a <c>when</c>'s conditions hold, all of them (<c>docs/mechanics/uilanguage.md</c>, section 13.2): an axis's
/// context, the canvas's width, a state, a frame, a count of rows, a fact, a page's data, and <c>not</c> - none of those
/// inside holding. A key that is no condition - a key the when sets on its owner - is not asked. <c>state</c> and
/// <c>frame</c> are asked of <c>of</c>, or of the node itself.
/// </summary>
public static class CUiConditionEval
{
	/// <summary>Axes the look resolves as a tree is built, beside the canvas's width: a when of these alone never changes while a tree stands.</summary>
	private static readonly string[] AtBuild = { "density", "theme", "screen_narrower", "screen_wider", "season" };

	public static bool Holds(CUiWhen when, IUiConditions conditions, CUiLook? look = null) => Holds(when.Conditions, conditions, look);

	public static bool Holds(CUiProps props, IUiConditions conditions, CUiLook? look = null)
	{
		string of = props.Text("of");
		foreach (CUiProp prop in props.All)
		{
			bool holds = prop.Key switch
			{
				"density" or "theme" => conditions.Is(prop.Key, prop.Value.Text),
				"screen_narrower" => conditions.CanvasWidth < Figure(prop.Value, look),
				"screen_wider" => conditions.CanvasWidth > Figure(prop.Value, look),
				"season" => InSeason(prop.Value.Block, conditions.Today, look),
				"state" => conditions.InState(of, prop.Value.Text),
				"frame" => prop.Value.Form == EUiValueForm.List
					? prop.Value.Items.Any(item => conditions.Frame(of) == (int)Figure(item, look))
					: conditions.Frame(of) == (int)Figure(prop.Value, look),
				"rows" => conditions.Rows(of) == (int)Figure(prop.Value, look),
				"rows_over" => conditions.Rows(of) > (int)Figure(prop.Value, look),
				"shows" => conditions.Shows(prop.Value.Text),
				"fact" => Facts(prop.Value, conditions),
				"data" => conditions.Data(prop.Value.Text),
				"screen_open" or "page_open" => conditions.IsOpen(prop.Key, prop.Value.Text),
				"not" => prop.Value.Block is not { } inner || !AnyHolds(inner, conditions, look),
				_ => true,
			};
			if (!holds)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>Whether a when of these conditions is settled once the look and the canvas are: its block is made again only when they change.</summary>
	public static bool SettledAtBuild(CUiProps conditions) =>
		conditions.All.All(prop => AtBuild.Contains(prop.Key, StringComparer.OrdinalIgnoreCase)
			|| (prop.Key == "not" && prop.Value.Block is { } inner && SettledAtBuild(inner)));

	/// <summary><c>not</c>: true where any one of the conditions inside holds.</summary>
	private static bool AnyHolds(CUiProps inner, IUiConditions conditions, CUiLook? look)
	{
		string of = inner.Text("of");
		foreach (CUiProp prop in inner.All.Where(prop => prop.Key != "of"))
		{
			var one = new CUiProps(new() { prop });
			if (of.Length > 0 && prop.Key is "state" or "frame" or "rows" or "rows_over")
			{
				one = new CUiProps(new() { prop, new CUiProp("of", inner.Get("of")!, prop.Line) });
			}
			if (Holds(one, conditions, look))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether a day is from one of the year to another, both counted; past the year's end where the second is the earlier.</summary>
	private static bool InSeason(CUiProps? season, (int Month, int Day) today, CUiLook? look)
	{
		int Day(string key, int without) => season?.Get(key) is { Items.Count: 2 } day
			? (int)Figure(day.Items[0], look) * 100 + (int)Figure(day.Items[1], look) : without;
		int from = Day("from", 101), to = Day("to", 1231), now = today.Month * 100 + today.Day;
		return from <= to ? now >= from && now <= to : now >= from || now <= to;
	}

	private static bool Facts(CUiValue value, IUiConditions conditions)
	{
		foreach (CUiProp fact in value.Block?.All ?? CUiProps.Empty.All)
		{
			string? published = conditions.Fact(fact.Key);
			string wanted = fact.Value.Form == EUiValueForm.Bool ? (fact.Value.IsTrue ? "yes" : "no") : fact.Value.Text;
			// `none`: nobody has published it, or it was taken back.
			if (wanted.Equals("none", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(published))
			{
				continue;
			}
			if (published is null || !published.Equals(wanted, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
		}
		return true;
	}

	private static double Figure(CUiValue value, CUiLook? look) =>
		value.Form == EUiValueForm.Number ? value.Number : look?.NumberOf(value) ?? value.Number;
}
