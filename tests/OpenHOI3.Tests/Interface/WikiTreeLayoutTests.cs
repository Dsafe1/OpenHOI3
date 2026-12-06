using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// An order of battle drawn as a tree (<c>docs/mechanics/wiki.md</c>, section 5b): names broken to their boxes, what opens
/// by default within its budget, and boxes that never overlap however much is open.
/// </summary>
public class WikiTreeLayoutTests
{
	private static readonly CWikiWords Words = new(key => key);

	[Fact]
	public void A_name_breaks_at_spaces_and_hyphens_and_one_too_long_is_cut_short()
	{
		Assert.Equal(new[] { "10. Infanterie-", "Division" }, CWikiTreeLayout.Lines("10. Infanterie-Division", out bool whole));
		Assert.True(whole);
		Assert.Equal(new[] { "OB West" }, CWikiTreeLayout.Lines("OB West", out _));
		List<string> cut = CWikiTreeLayout.Lines("43rd Independent Gurkha Infantry Brigade", out whole);
		Assert.False(whole);
		Assert.Equal(CWikiTreeLayout.MostLines, cut.Count);
		Assert.EndsWith("…", cut[^1]);
		Assert.All(cut, line => Assert.True(line.Length <= CWikiTreeLayout.LineChars));
		// A word longer than a line is cut across lines.
		Assert.Equal(new[] { "Unterseebootsflot", "tille" }, CWikiTreeLayout.Lines("Unterseebootsflottille", out _));
	}

	/// <summary>A country over <paramref name="theatres"/> theatres, each over two armies of three corps, each corps over four divisions.</summary>
	private static CWikiChart Army(int theatres)
	{
		int key = 1;
		CWikiTreeNode Node(string name, int size, bool headquarters) => new()
		{
			Key = key++, Name = name, Size = size, Headquarters = headquarters, Rank = headquarters ? "General" : "", Commander = "Somebody",
			Place = headquarters ? "Somewhere" : "", Link = new CWikiAddress(EWikiKind.Unit, key.ToString()),
		};
		var top = new CWikiTreeNode { Key = 0, Name = "Country", Headquarters = true };
		for (int t = 0; t < theatres; t++)
		{
			CWikiTreeNode theatre = Node($"Theatre {t}", 6, true);
			top.Children.Add(theatre);
			for (int a = 0; a < 2; a++)
			{
				CWikiTreeNode army = Node($"Army {t}.{a}", 4, true);
				theatre.Children.Add(army);
				for (int c = 0; c < 3; c++)
				{
					CWikiTreeNode corps = Node($"Corps {t}.{a}.{c}", 3, true);
					army.Children.Add(corps);
					for (int d = 0; d < 4; d++)
					{
						corps.Children.Add(Node($"Division {t}.{a}.{c}.{d}", 2, false));
					}
				}
			}
		}
		return new CWikiChart { Style = EWikiChartStyle.Tree, Tree = top };
	}

	private static List<double[]> Boxes(CWikiChartDrawing d) => d.Shapes
		.Where(s => s.Kind == EWikiShapeKind.Rect && s.Ink == EWikiInk.Ground && s.Points[2] == CWikiTreeLayout.BoxWidth).Select(s => s.Points).ToList();

	[Fact]
	public void Whole_levels_open_by_default_while_their_boxes_fit_the_budget()
	{
		// One theatre: 1 + 1 + 2 + 6 + 24 boxes, all within the budget, all open.
		CWikiChart small = Army(1);
		Assert.Equal(34, Boxes(CWikiTreeLayout.Lay(small, Words)).Count);
		// Three: the country, its theatres and their armies (1 + 3 + 6), and their corps (18) - the divisions (72) would pass it.
		CWikiChart large = Army(3);
		HashSet<int> open = CWikiTreeLayout.OpenByDefault(large.Tree!);
		Assert.Equal(28, Boxes(CWikiTreeLayout.Lay(large, Words)).Count);
		CWikiTreeNode corps = large.Tree!.Children[0].Children[0].Children[0];
		Assert.DoesNotContain(corps.Key, open);
		// Opened by a click on its plus, a corps shows its four divisions; the theatre's minus shuts all under it.
		Assert.Equal(32, Boxes(CWikiTreeLayout.Lay(large, Words, key => key == corps.Key ? true : null)).Count);
		CWikiTreeNode theatre = large.Tree!.Children[0];
		Assert.Equal(28 - 2 - 6, Boxes(CWikiTreeLayout.Lay(large, Words, key => key == theatre.Key ? false : null)).Count);
		CWikiChartDrawing d = CWikiTreeLayout.Lay(large, Words);
		Assert.Contains(d.Shapes, s => s.Toggle == corps.Key && s.Opens && s.Tip!.StartsWith("Show what it commands"));
		Assert.Contains(d.Shapes, s => s.Toggle == theatre.Key && !s.Opens && s.Tip == "Hide what it commands");
		// What a reader chose stays as chosen: a box opened that the default opens too is open still, never shut by a flip.
		Assert.Equal(28, Boxes(CWikiTreeLayout.Lay(large, Words, key => key == theatre.Key ? true : null)).Count);
	}

	[Fact]
	public void No_two_boxes_overlap_however_much_is_open_and_the_top_is_over_its_children()
	{
		CWikiChart chart = Army(4);
		CWikiChartDrawing d = CWikiTreeLayout.Lay(chart, Words, _ => true);
		List<double[]> boxes = Boxes(d);
		Assert.Equal(1 + 4 * (1 + 2 * (1 + 3 * (1 + 4))), boxes.Count);
		for (int i = 0; i < boxes.Count; i++)
		{
			double[] a = boxes[i];
			Assert.True(a[0] >= 0 && a[0] + a[2] <= d.Width && a[1] + a[3] <= d.Height);
			for (int j = i + 1; j < boxes.Count; j++)
			{
				double[] b = boxes[j];
				bool apart = a[0] + a[2] <= b[0] || b[0] + b[2] <= a[0] || a[1] + a[3] <= b[1] || b[1] + b[3] <= a[1];
				Assert.True(apart, $"boxes {i} and {j} overlap");
			}
		}
		// The top's box is over the middle of its theatres', and the drawing's eye starts there.
		double[] topBox = boxes.Single(b => b[1] == boxes.Min(x => x[1]));
		Assert.Equal(topBox[0] + topBox[2] / 2, d.Focus, 3);
		// Each box opens its unit's page.
		Assert.Contains(d.Shapes, s => s.Kind == EWikiShapeKind.Hit && s.Link == new CWikiAddress(EWikiKind.Unit, "3"));
	}

	[Fact]
	public void A_headquarters_whose_own_words_set_its_width_is_laid_out_though_its_bounds_round_apart()
	{
		// Its place's thirteen letters reach wider than its one column of units, so its width is its own words'; worked
		// back from that width, the right end of where its line down may stand comes out a hair left of the left end.
		var top = new CWikiTreeNode { Key = 0, Name = "Country", Headquarters = true, Place = "Thirteen char" };
		for (int i = 0; i < 4; i++)
		{
			top.Children.Add(new CWikiTreeNode { Key = i + 1, Name = $"Division {i}", Size = 2 });
		}
		CWikiChartDrawing d = CWikiTreeLayout.Lay(new CWikiChart { Style = EWikiChartStyle.Tree, Tree = top }, Words);
		List<double[]> boxes = Boxes(d);
		Assert.Equal(5, boxes.Count);
		double[] topBox = boxes.Single(b => b[1] == boxes.Min(x => x[1]));
		Assert.Equal(topBox[0] + topBox[2] / 2, d.Focus, 6);
	}
}
