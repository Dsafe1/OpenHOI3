using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A campaign's figures of men on its maps (<c>docs/mechanics/wiki.md</c>, section 5a): each wholly on its own side's land,
/// so that none straddles the front where it bends in under the figure between its middle and an end.
/// </summary>
public class WikiCampaignLabelTests
{
	[Fact]
	public void A_figure_is_moved_off_a_front_that_bends_in_under_it_between_its_middle_and_an_end()
	{
		var view = new CWikiMapView(0, 0, 600, 400);
		// The first side's land west of x 200 and a notch of it east of that, under the second's figure's middle row; the
		// second's land to x 500; the sea east of it.
		int ProvinceAt(int x, int y) => x < 200 ? 1 : x < 260 && y >= 185 && y < 195 ? 5 : x < 500 ? 3 : 4;
		var borders = new CWikiMapBorders();
		borders.Sides[1] = 1;
		borders.Sides[5] = 1;
		borders.Sides[3] = 2;
		var armies = new[]
		{
			new CWikiVideoArmy(1, 2, 3_137_624, 100, 200, new HashSet<int> { 1 }),
			new CWikiVideoArmy(2, 1, 6_119_398, 310, 200, new HashSet<int> { 2 }),
		};
		var placer = new CWikiVideoLabels(view) { HeightShare = CWikiCampaignMap.LabelShare };
		(double half, double tall) = CWikiCampaignMap.Reach(6_119_398, placer.HeightOf(6_119_398));
		// Where it stands, its middle and both its ends - all the rule asked until 4 December 2026 - are on its land, but the
		// notch is under its glyphs.
		Assert.Equal(new[] { 3, 3, 3 }, new[] { ProvinceAt((int)(310 - 0.6 * 163), 200), ProvinceAt(310, 200), ProvinceAt((int)(310 + 0.6 * 163), 200) });
		Assert.True(310 - half < 260 && 200 - tall < 195);

		List<CWikiMapLabel> labels = CWikiCampaignMap.Labels(view, ProvinceAt, id => id == 4, borders, armies).Items;

		Assert.Equal(new[] { "6,119,398", "3,137,624" }, labels.Select(l => l.Text));
		foreach ((CWikiMapLabel label, int side) in labels.Zip(new[] { 2, 1 }))
		{
			(double h, double t) = CWikiCampaignMap.Reach(label.Text == "6,119,398" ? 6_119_398 : 3_137_624, label.Height);
			for (double x = label.At.X - h; x <= label.At.X + h; x += 1)
			{
				for (double y = label.At.Y - t; y <= label.At.Y + t; y += 1)
				{
					Assert.Equal(side, borders.Sides.GetValueOrDefault(ProvinceAt((int)Math.Round(x), (int)Math.Round(y))));
				}
			}
		}
		// Moved no further than it needs: off the notch, near where it stood.
		Assert.InRange(Math.Abs(labels[0].At.X - 310) + Math.Abs(labels[0].At.Y - 200), 1, 60);
	}
}
