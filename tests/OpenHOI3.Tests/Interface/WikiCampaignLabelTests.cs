using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A campaign's figures of men on its maps (<c>docs/mechanics/wiki.md</c>, section 5a): each wholly on its own side's land,
/// so that none straddles the front where it bends in under the figure between its middle and an end; the turn of its most
/// men, its infobox's strength; and its infobox map's plain caption.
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

	[Fact]
	public void A_campaigns_strength_is_its_most_men_from_its_opening_to_its_end()
	{
		const long Day = OpenHOI3.Sim.CGameState.HoursPerDay;
		var men = new SortedDictionary<long, long[]>
		{
			[0] = new long[] { 900, 900 },
			[30 * Day] = new long[] { 500, 300 },
			[60 * Day] = new long[] { 300, 500 },
			[90 * Day] = new long[] { 100, 100 },
			[120 * Day] = new long[] { 2_000, 0 },
		};
		// Opened on day 10 and ended on day 100: the turn before it and the one after it are never its peak, however many
		// they counted; of two as many, the earlier.
		Assert.Equal(30 * Day, CWikiCampaignMap.Peak(men, 10 * Day, 100 * Day));
		// Fought between two turns, it has none; nor where no turn within it counted any men.
		Assert.Null(CWikiCampaignMap.Peak(men, 10 * Day, 20 * Day));
		men[30 * Day] = new long[2];
		men[60 * Day] = new long[2];
		men[90 * Day] = new long[2];
		Assert.Null(CWikiCampaignMap.Peak(men, 10 * Day, 100 * Day));
	}

	[Fact]
	public void A_campaigns_infobox_map_is_captioned_by_its_date_alone()
	{
		var w = new CWikiWords(key => key);
		var scene = new CWikiMapScene { View = new CWikiMapView(0, 0, 600, 400) };
		foreach ((long hour, string caption) in new[] { (100L, "As it opened, 1 Mar 1942; men then"), (2_000L, "The campaign map as of 1 Feb 1945; men then") })
		{
			var moment = new CWikiMapMoment { Hour = hour, Caption = caption, Name = "step" };
			moment.Layers.Add(new CWikiMapBorders());
			scene.Moments.Add(moment);
		}

		CWikiMapScene infobox = CWikiCampaignMap.Infobox(w, scene, scene.Moments[1]);

		CWikiMapMoment shown = Assert.Single(infobox.Moments);
		Assert.Equal("The campaign map as of " + w.ShortDate(2_000) + ".", shown.Caption);
		Assert.Equal(2_000, shown.Hour);
		Assert.Same(scene.Moments[1].Layers[0], Assert.Single(shown.Layers));
		Assert.Equal(EWikiMapMode.Mixed, infobox.Mode);
		// The page's own strip keeps its moments as they were.
		Assert.Equal("The campaign map as of 1 Feb 1945; men then", scene.Moments[1].Caption);
	}
}
