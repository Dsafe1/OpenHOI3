using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The credit in a video's bottom right corner (<c>docs/mechanics/video.md</c>, section 6, <i>The credit</i>): the engine as
/// the main menu names it and the mod played, or the base game; a long mod's name cut; its corner kept clear of the armies.
/// </summary>
public sealed class WikiVideoCreditTests
{
	private static readonly CWikiWords Words = new(key => key);

	[Fact]
	public void With_a_mod_the_credit_names_the_engine_its_play_checksum_and_the_mod()
	{
		Assert.Equal("OpenHOI3 3F9A-01C7 · BlackICE GitHub", CWikiVideoCredit.Text(Words, "", "3F9A-01C7", "BlackICE GitHub"));
	}

	[Fact]
	public void Without_a_mod_it_names_the_base_game()
	{
		Assert.Equal("OpenHOI3 FBB3-AB63 · Hearts of Iron III: Their Finest Hour", CWikiVideoCredit.Text(Words, "", "FBB3-AB63", null));
		Assert.Equal("OpenHOI3 FBB3-AB63 · Hearts of Iron III: Their Finest Hour", CWikiVideoCredit.Text(Words, null, "FBB3-AB63", "  "));
		// The play checksum not worked out: the name alone, as the main menu's label is before it.
		Assert.Equal("OpenHOI3 · Hearts of Iron III: Their Finest Hour", CWikiVideoCredit.Text(Words, "", null, null));
	}

	[Fact]
	public void An_exported_engine_says_its_version_before_the_checksum()
	{
		Assert.Equal("OpenHOI3 2026.12.01-28611e83 3F9A-01C7 · BlackICE GitHub",
			CWikiVideoCredit.Text(Words, "openhoi3-2026.12.01-28611e83", "3F9A-01C7", "BlackICE GitHub"));
	}

	[Fact]
	public void A_long_mod_name_is_cut_with_an_ellipsis()
	{
		string mod = "The Grand Campaign Overhaul: Total Realism Edition, Second Revised Release";
		string credit = CWikiVideoCredit.Text(Words, "", "3F9A-01C7", mod);
		Assert.Equal("OpenHOI3 3F9A-01C7 · The Grand Campaign Overhaul: Total Real…", credit);
		Assert.Equal(CWikiVideoCredit.MostModLetters, credit[(credit.IndexOf('·') + 2)..].Length);
		// Exactly as long as the most is kept whole; a space before the cut is not left before the ellipsis.
		Assert.Equal(new string('x', 40), CWikiVideoCredit.Clipped(new string('x', 40)));
		Assert.Equal(new string('x', 38) + "…", CWikiVideoCredit.Clipped(new string('x', 38) + " yyyyy"));
	}

	[Fact]
	public void The_words_are_the_localisations_where_it_has_them()
	{
		var words = new CWikiWords(key => key switch
		{
			"WIKI_VIDEO_CREDIT" => "$GAME$ - $ENGINE$",
			"WIKI_VIDEO_CREDIT_BASE" => "Their Finest Hour",
			_ => key,
		});
		Assert.Equal("Their Finest Hour - OpenHOI3 FBB3-AB63", CWikiVideoCredit.Text(words, "", "FBB3-AB63", null));
	}

	[Fact]
	public void No_army_is_written_over_the_credits_corner()
	{
		var view = new CWikiMapView(0, 0, 1920, 1080);
		string credit = CWikiVideoCredit.Text(Words, "", "3F9A-01C7", "BlackICE GitHub");
		(double cw, double ch) = CWikiVideoCredit.Corner(credit);
		// Armies standing in the bottom right corner, where the credit is written.
		var armies = new List<CWikiVideoArmy>
		{
			new(1, 2, 1_500_000, 1800, 60, new HashSet<int> { 1 }),
			new(2, 1, 900_000, 1700, 70, new HashSet<int> { 2 }),
		};
		var without = new CWikiVideoLabels(view);
		Assert.Contains(without.Place(armies, (_, _) => 1).Select(Box), b => Over(b, cw, ch));
		var placer = new CWikiVideoLabels(view) { CreditCorner = (cw, ch) };
		List<CWikiMapLabel> labels = placer.Place(armies, (x, _) => x > 1750 ? 1 : 2);
		Assert.Equal(2, labels.Count);
		Assert.DoesNotContain(labels.Select(Box), b => Over(b, cw, ch));
	}

	private static (double X, double Y, double W, double H) Box(CWikiMapLabel label)
	{
		(double w, double h) = CWikiVideoLabels.SizeOf(label.Text, label.Height);
		return (label.At.X, label.At.Y, w, h);
	}

	/// <summary>Whether a label's box covers the credit's corner, the view 1,080 high so a unit a map pixel, y counting north.</summary>
	private static bool Over((double X, double Y, double W, double H) b, double cw, double ch) =>
		b.X + b.W / 2 > 1920 - cw && b.Y - b.H / 2 < ch;
}
