using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>What the main menu asked of the language (<c>docs/mechanics/uilanguage.md</c>, sections 9.3, 13.2, 15.1 and 15.3).</summary>
public class UiMainMenuTests
{
	[Theory]
	[InlineData(12, 1, true)]
	[InlineData(12, 31, true)]
	[InlineData(1, 6, true)]
	[InlineData(1, 7, false)]
	[InlineData(11, 30, false)]
	[InlineData(6, 15, false)]
	public void A_season_goes_past_the_years_end_and_counts_both_its_days(int month, int day, bool there)
	{
		var files = new UiFiles("""
			window = { name = w stack = {
				rule = { name = snow when = { season = { from = { 12 1 } to = { 1 6 } } } }
				rule = { name = leaves when = { season = { from = { 9 1 } to = { 11 30 } } } } } }
			""");
		files.NoProblems();
		var conditions = new CUiConditionSet(files.Look()) { Today = (month, day) };
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], conditions, files.Problems.Add, files.Look());
		Assert.Equal(there, tree.Find("snow")!.IsPresent(conditions));
		Assert.Equal((month, day) == (11, 30), tree.Find("leaves")!.IsPresent(conditions));
	}

	[Fact]
	public void A_style_stands_up_by_its_state_and_eases_there()
	{
		var files = new UiFiles("""
			style = { name = plate layers = { body = { kind = fill colour = "#101010" } } hover = { raise = 1 } focus = { raise = 1 } transition = { time = 1 ease = linear } }
			""");
		files.NoProblems();
		var sheet = new CUiStyleSheet(files.Look());
		CUiComputedStyle rest = sheet.Compute("plate"), focus = sheet.Compute("plate", new HashSet<string> { "focus" });
		Assert.Equal((0.0, 1.0), (rest.Raise, focus.Raise));
		Assert.False(rest.LooksAs(focus));
		var tween = new CUiStyleTween(rest);
		tween.Aim(focus, new HashSet<string> { "focus" }, 10);
		Assert.Equal(0.25, tween.At(10.25).Raise, 6);
		Assert.Equal(1, tween.State("focus", 11.5), 6);
	}

	[Fact]
	public void An_effect_is_drawn_by_an_item_of_its_own_with_its_own_keys_over_those_of_the_effect_it_uses()
	{
		var files = new UiFiles("""
			effect = { name = barrage kind = flak rate = 2 behind = "gfx/name.png" }
			window = { name = w stack = { width = 400 height = 300 effect = { use = barrage rate = 0.5 width = fill height = 100 opacity = 0.5 } } }
			""");
		files.NoProblems();
		(CUiTree tree, var builder, var root) = UiLayoutBuilderTests.Lay(files, "w");
		CUiDrawList list = new CUiDrawListBuilder(tree, root, builder.Styles, files.Look()).Build();
		CUiDrawEffect effect = Assert.Single(list.Commands.OfType<CUiDrawEffect>());
		Assert.Equal(("flak", 0.5, "gfx/name.png"), (effect.Kind, effect.Keys.Get("rate")!.Number, effect.Keys.Text("behind")));
		Assert.Equal((new CUiRect(0, 0, 400, 100), new CUiRect(0, 0, 400, 300), 0.5), (effect.Rect, effect.Within, effect.Alpha));
		Assert.Single(CUiCanvasPlan.Build(list.Commands).Walk().Where(item => item.Kind == EUiCanvasItem.Effect));
	}
}
