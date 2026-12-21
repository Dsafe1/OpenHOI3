using System.Linq;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// The top bar's figure of section 14.1 from file to display list: the style a theme gives every figure, the change it
/// declares, the figure written by its screen and rolled to its new value, character by character.
/// </summary>
public class UiTopBarFigureTests
{
	private const string Files = """
		theme = { name = "black_ice" tokens = {
			colour = { figure_up = "#85C775CC" figure_down = "#F55C47CC" white = "#F2EDE3" }
			font = { mono = { file = "gfx/fonts/bi_mono.ttf" } }
			text = { figure = { font = mono size = 20 colour = @colour.white } }
			motion = { figure = { time = 0.28 ease = out_cubic } quick = { time = 0.12 } }
			number = { figure_calm = 0.5 }
		} }
		style = {
			name = "figure"
			text = { as = @text.figure codes = theme fit = shrink least = 10 }
			change = { kind = roll as = @motion.figure stagger = 0.045 from = right calm = @number.figure_calm
					   up   = { together = { flash = { colour = @colour.figure_up time = 0.4 }
											 lift = { of = node by = 1.5 as = @motion.quick } } }
					   down = { flash = { colour = @colour.figure_down time = 0.4 } } }
		}
		window = { name = "topbar" row = { gap = 6 align = centre
			icon = { name = "icon_ic_small" draw = own width = 20 height = 20 }
			text = { name = "ic_number" style = figure width = 120 }
		} }
		""";

	[Fact]
	public void A_figure_written_by_its_screen_rolls_to_its_new_value_from_the_right_with_its_digits_tabular()
	{
		var files = new UiFiles(Files);
		var conditions = new CUiConditionSet(files.Look());
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["topbar"], conditions, files.Problems.Add);
		string written = "46968";
		var layout = new CUiLayoutBuilder(new CUiStyleSheet(files.Look()), conditions)
		{
			Words = node => node.Name == "ic_number" ? written : null,
		};
		CUiBox root = layout.Build(tree);
		CUiLayout.Run(root, new CUiLayoutOptions(UiLayoutTests.Measure), 1920, 1080);
		files.NoProblems();
		int figure = tree.Find("ic_number")!.Id;
		CUiComputedStyle style = layout.Styles[figure];
		Assert.True(style.Text.Tabular);                    // the default wherever a roll stands
		var change = new CUiValueChange(style.Change, files.Look());
		change.Write(written, 0);
		written = "47012";
		change.Write(written, 1);
		var builder = new CUiDrawListBuilder(tree, root, layout.Styles, files.Look())
		{
			Measure = UiLayoutTests.Measure,
			Changes = node => node == figure ? change.Frame(1.1) : null,
		};
		CUiDrawList list = builder.Build();
		var runs = list.Before(figure).OfType<CUiDrawText>().ToList();
		// The first digit stands still; the four that changed each draw the old leaving and the new arriving.
		Assert.Equal(9, runs.Count);
		Assert.Equal(new[] { "4", "6", "7", "9", "0", "6", "1", "8", "2" }, runs.Select(run => run.Text));
		Assert.Equal((0.0, 0.0), runs[0].Offset);
		Assert.True(runs[7].Offset.Y < 0 && runs[7].Offset.Y > -1);      // the 8, first from the right, leaving upwards for a rise
		Assert.Equal((0.0, 0.0), runs[1].Offset);                        // the 6, last, not yet begun
		// Lifted together with its flash, for a rise: the node is drawn raised.
		Assert.IsType<CUiDrawTransform>(list.Before(figure)[0]);
		Assert.Equal(EUiDirection.Up, change.Frame(1.1).Direction);
	}
}
