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

	/// <summary>A country over a corps holding a division, a fleet and an air wing, and an army over seven divisions.</summary>
	private static CWikiChart Kinds()
	{
		var top = new CWikiTreeNode { Key = 0, Name = "Country", Headquarters = true };
		var corps = new CWikiTreeNode { Key = 1, Name = "Corps", Size = 3, Headquarters = true, Tint = EWikiUnitTint.Headquarters };
		corps.Children.Add(new CWikiTreeNode { Key = 2, Name = "Division", Size = 2, Tint = EWikiUnitTint.Land });
		corps.Children.Add(new CWikiTreeNode { Key = 3, Name = "Fleet", Size = 2, Tint = EWikiUnitTint.Naval });
		corps.Children.Add(new CWikiTreeNode { Key = 4, Name = "Wing", Size = 1, Tint = EWikiUnitTint.Air });
		var army = new CWikiTreeNode { Key = 5, Name = "Army", Size = 4, Headquarters = true, Tint = EWikiUnitTint.Headquarters };
		for (int i = 0; i < CWikiTreeLayout.LeavesShown + 1; i++)
		{
			army.Children.Add(new CWikiTreeNode { Key = 10 + i, Name = $"Garrison {i}", Size = 2, Tint = EWikiUnitTint.Land });
		}
		top.Children.Add(corps);
		top.Children.Add(army);
		return new CWikiChart { Style = EWikiChartStyle.Tree, Tree = top };
	}

	[Fact]
	public void Each_box_is_tinted_by_its_kind_over_its_ground_and_a_key_names_the_kinds()
	{
		CWikiChartDrawing d = CWikiTreeLayout.Lay(Kinds(), Words);
		// Each unit's box: its ground, then over it the same rectangle in its kind's tint; the country's box is plain.
		EWikiUnitTint TintOf(double[] box)
		{
			int at = d.Shapes.FindIndex(s => s.Ink == EWikiInk.Ground && s.Points.SequenceEqual(box));
			CWikiShape next = d.Shapes[at + 1];
			return next.Ink == EWikiInk.Tint && next.Points.SequenceEqual(box) ? (EWikiUnitTint)next.Colour : EWikiUnitTint.None;
		}
		CWikiShape Named(string name) => d.Shapes.Single(s => s.Kind == EWikiShapeKind.Hit && s.Tip == name);
		double[] BoxOf(string name) => Boxes(d).Single(b => b[0] == Named(name).Points[0] && b[1] == Named(name).Points[1]);
		Assert.Equal(EWikiUnitTint.None, TintOf(BoxOf("Country")));
		Assert.Equal(EWikiUnitTint.Headquarters, TintOf(BoxOf("Corps")));
		Assert.Equal(EWikiUnitTint.Land, TintOf(BoxOf("Division")));
		Assert.Equal(EWikiUnitTint.Naval, TintOf(BoxOf("Fleet")));
		Assert.Equal(EWikiUnitTint.Air, TintOf(BoxOf("Wing")));
		int LandBoxes(CWikiChartDrawing drawing) => drawing.Shapes.Count(s => s.Ink == EWikiInk.Tint && s.Colour == (int)EWikiUnitTint.Land && s.Points[2] == CWikiTreeLayout.BoxWidth);
		Assert.Equal(1 + 7, LandBoxes(d));
		// The army's seven divisions, shut, are one stack of three boxes, each tinted as land, being all of one kind.
		Assert.Equal(1 + 3, LandBoxes(CWikiTreeLayout.Lay(Kinds(), Words, key => key == CWikiTreeLayout.LeavesKey(5) ? false : null)));
		// The key under the tree: each kind's words beside a small tinted box, in the order headquarters, land, naval, air.
		var key = d.Shapes.Where(s => s.Kind == EWikiShapeKind.Text).TakeLast(4).ToList();
		Assert.Equal(new[] { "Headquarters", "Land", "Naval", "Air" }, key.Select(s => s.Text));
		Assert.Equal(new[] { 1, 2, 3, 4 }, d.Shapes.Where(s => s.Ink == EWikiInk.Tint && s.Points[2] < CWikiTreeLayout.BoxWidth).Select(s => s.Colour));
		Assert.All(key, s => Assert.True(s.Points[1] > Boxes(d).Max(b => b[1] + b[3]) && s.Points[1] < d.Height));

		// A tree of the army alone has no fleet or wing, and its key names none.
		var alone = new CWikiTreeNode { Key = 0, Name = "Country", Headquarters = true };
		alone.Children.Add(Kinds().Tree!.Children[1]);
		CWikiChartDrawing army = CWikiTreeLayout.Lay(new CWikiChart { Style = EWikiChartStyle.Tree, Tree = alone }, Words);
		Assert.Equal(new[] { "Headquarters", "Land" }, army.Shapes.Where(s => s.Kind == EWikiShapeKind.Text).TakeLast(2).Select(s => s.Text));
		Assert.DoesNotContain(army.Shapes, s => s.Text is "Naval" or "Air");
	}

	[Fact]
	public void A_saved_page_writes_each_tint_as_a_faint_wash_over_the_box()
	{
		CWikiChartDrawing d = CWikiTreeLayout.Lay(Kinds(), Words);
		string svg = CWikiChartSvg.Write(d, "Army");
		Assert.Equal(new[] { "rgba(201,160,60,0.18)", "rgba(96,150,64,0.18)", "rgba(61,111,182,0.18)", "rgba(56,170,200,0.18)" }, CWikiHtmlColours.Encyclopedia.Tints);
		foreach (string tint in CWikiHtmlColours.Encyclopedia.Tints)
		{
			Assert.Contains($"width=\"{CWikiTreeLayout.BoxWidth}\" height=\"34\" fill=\"{tint}\">", svg);
		}
		// In a look's own colours, its own tints.
		var dark = CWikiHtmlColours.Encyclopedia with { Tints = new[] { "#111111", "#222222", "#333333", "#444444" } };
		Assert.Contains("fill=\"#333333\"", CWikiChartSvg.Write(d, "Army", dark));
	}
}
