using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A page of the Wiki saved as a web page (<c>docs/mechanics/wiki.md</c>, section 5, "Saving a page", <see cref="CWikiHtml"/>):
/// every kind of block written, what hides in the window shown - a fold's blocks, a capped table's every row - an
/// event's text behind a <c>details</c>, flags and pictures as <c>data:</c> pictures, and the game's words escaped.
/// </summary>
public class WikiHtmlTests
{
	private static readonly CWikiWords Words = new(key => key);

	/// <summary>A PNG's signature and header, of a size: what the writer reads a picture's size from.</summary>
	private static byte[] Png(int width, int height)
	{
		var png = new byte[33];
		new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R' }.CopyTo(png, 0);
		png[16] = (byte)(width >> 24);
		png[17] = (byte)(width >> 16);
		png[18] = (byte)(width >> 8);
		png[19] = (byte)width;
		png[23] = (byte)height;
		return png;
	}

	private static CWikiPage Page(out CWikiTable capped, out CWikiFold fold)
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), "Germany <& \"Reich\">")
		{
			Kind = "Country",
			Flag = "GER",
			InfoboxTitle = "German Reich",
			InfoboxFlag = "GER",
			Picture = "gfx/leaders/hitler.dds",
			From = new List<CWikiRun> { CWikiRun.Plain("A country of Europe"), CWikiRun.Plain("\n"), CWikiRun.Plain("(Redirected from Reich)") },
		};
		page.Infobox.Add(new CWikiInfoRow { Label = "Belligerents", Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = new() { new CWikiRun("Germany", new CWikiAddress(EWikiKind.Country, "GER"), "GER") }, Right = new() { new CWikiRun("Poland", Flag: "POL") } });
		page.Infobox.Add(new CWikiInfoRow { Label = "Capital", Value = new() { CWikiRun.Plain("Berlin") } });
		page.Lead.Add(CWikiRun.Plain("Germany fought "));
		page.Lead.Add(new CWikiRun("Poland", new CWikiAddress(EWikiKind.Country, "POL"), "POL"));
		page.Lead.Add(CWikiRun.Plain(" and "));
		page.Lead.Add(new CWikiRun("Poland", new CWikiAddress(EWikiKind.Country, "POL"), "POL"));
		page.Lead.Add(CWikiRun.Plain(" again; "));
		page.Lead.Add(new CWikiRun("bold", Bold: true));
		page.Lead.Add(new CWikiRun("aside", Muted: true));

		var history = new CWikiSection("History");
		history.Blocks.Add(new CWikiBlock { Subheading = "Before the war" });
		history.Blocks.Add(new CWikiBlock { Paragraph = new() { CWikiRun.Plain("Rearmed. "), new CWikiRun("The Anschluss", Detail: "Austria <joins>.") } });
		var timeline = new CWikiTimeline { Cap = 1 };
		timeline.Entries.Add(new CWikiEntry("1 September", new() { CWikiRun.Plain("War with Poland") }));
		timeline.Entries.Add(new CWikiEntry("1 September", new() { CWikiRun.Plain("An event") }, "The text of the event."));
		history.Blocks.Add(new CWikiBlock { Timeline = timeline });
		var list = new CWikiList { Inline = true, Cap = 1 };
		list.Items.Add(new() { CWikiRun.Plain("Italy") });
		list.Items.Add(new() { CWikiRun.Plain("Hungary") });
		history.Blocks.Add(new CWikiBlock { List = list });
		var bullets = new CWikiList();
		bullets.Items.Add(new() { new CWikiRun("Romania", FlagOnly: true, Flag: "ROM", Link: new CWikiAddress(EWikiKind.Country, "ROM")) });
		history.Blocks.Add(new CWikiBlock { List = bullets });
		page.Sections.Add(history);

		var battles = new CWikiSection("Battles");
		capped = new CWikiTable { Cap = 1, Sortable = true };
		capped.Columns.Add(("Battle", false));
		capped.Columns.Add(("Men lost", true));
		capped.Rows.Add((new() { new() { CWikiRun.Plain("Total") }, new() { CWikiRun.Plain("3,000") } }, true));
		capped.Rows.Add((new() { new() { new CWikiRun("Battle of Warsaw", new CWikiAddress(EWikiKind.Battle, "12")) }, new() { CWikiRun.Plain("1,000") } }, false));
		capped.Rows.Add((new() { new() { new CWikiRun("Battle of Łódź", Flag: "POL") }, new() { new CWikiRun("2,000", Muted: true) } }, false));
		fold = new CWikiFold { Label = "1939", Count = "2 battles", Link = CWikiAddress.OfYear(1939) };
		fold.Blocks.Add(new CWikiBlock { Table = capped, Note = "Men lost, a strength point a hundred men." });
		battles.Blocks.Add(new CWikiBlock { Fold = fold });
		page.Sections.Add(battles);

		var men = new CWikiSection("Men in the field");
		var chart = new CWikiChart { Unit = "Men" };
		chart.Lines.Add(("Germany", 0));
		chart.Lines.Add(("Poland", 1));
		chart.Points.Add((new CDate(1939, 9, 1).DayNumber, new long[] { 100_000, 80_000 }));
		chart.Points.Add((new CDate(1939, 10, 1).DayNumber, new long[] { 120_000, 10_000 }));
		men.Blocks.Add(new CWikiBlock { Chart = chart });
		var strip = new CWikiMapStrip();
		strip.Frames.Add(new CWikiMapFrame { Caption = "As it formed, 13 Sep 1939" });
		strip.Legend.Add((EWikiMapRole.Encircled, "Encircled"));
		men.Blocks.Add(new CWikiBlock { MapStrip = strip });
		page.Statistics.Add(men);
		page.Categories.Add(new CWikiRun("Countries", new CWikiAddress(EWikiKind.Category, "countries")));
		return page;
	}

	private static string Write(CWikiPage page, List<string>? asked = null, int[]? frames = null) =>
		new CWikiHtml(Words, path =>
		{
			asked?.Add(path);
			return path.Contains("ROM", StringComparison.Ordinal) ? null : Png(82, 52);
		}, (strip, frame) =>
		{
			if (frames is not null)
			{
				frames[0]++;
			}
			return Png(960, 640);
		}).Write(page, "1 October 1939");

	[Fact]
	public void A_page_with_no_line_under_its_title_writes_none()
	{
		string html = Write(new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), "Germany") { Kind = "Country" });
		Assert.Contains("<h1>Germany</h1>\n", html);
		Assert.DoesNotContain("class=\"from\"", html);
		// The page's kind is not written over its title.
		Assert.DoesNotContain("<div class=\"kind\">", html);
	}

	[Fact]
	public void A_page_is_one_web_page_with_its_title_line_infobox_contents_sections_statistics_and_categories_in_order()
	{
		string html = Write(Page(out _, out _));
		Assert.StartsWith("<!DOCTYPE html>", html);
		Assert.EndsWith("</html>\n", html);
		string[] order =
		{
			"<title>Germany &lt;&amp; &quot;Reich&quot;&gt; - the Wiki</title>",
			"<h1><img class=\"title-flag\"", "<div class=\"from\">A country of Europe<br>(Redirected from Reich)</div>",
			"<table class=\"infobox\">", "<div class=\"p lead\">", "<nav class=\"toc\">", "<h2 id=\"s1\">History</h2>",
			"<h2 id=\"s2\">Battles</h2>", "<h2 id=\"statistics\">Statistics</h2>", "<h3 id=\"t1\">Men in the field</h3>",
			"<div class=\"categories\">Categories: <span class=\"link\" title=\"wiki://category/countries\">Countries</span></div>",
			"<div class=\"saved\">Saved from the Wiki of this playthrough, wiki://country/GER, on 1 October 1939.</div>",
		};
		int at = 0;
		foreach (string part in order)
		{
			int found = html.IndexOf(part, at, StringComparison.Ordinal);
			Assert.True(found >= 0, $"Not found after {at}: {part}");
			at = found + part.Length;
		}
		// The contents: the sections numbered, the statistics' chapter and its sections under it.
		Assert.Contains("<a href=\"#s2\"><span class=\"toc-number\">2</span>Battles</a>", html);
		Assert.Contains("<a href=\"#t1\"><span class=\"toc-number\">3.1</span>Men in the field</a>", html);
	}

	[Fact]
	public void A_centred_title_and_its_line_are_centred_an_articles_are_not_and_the_categories_stand_at_the_right()
	{
		var main = new CWikiPage(CWikiAddress.Main, "Welcome")
		{
			From = new List<CWikiRun> { CWikiRun.Plain("The encyclopedia.") },
			TitleCentred = true,
		};
		string html = Write(main);
		Assert.Contains("<h1 style=\"text-align:center\">Welcome</h1>", html);
		Assert.Contains("<div class=\"from\" style=\"text-align:center\">The encyclopedia.</div>", html);

		string article = Write(Page(out _, out _));
		Assert.Contains("<h1><img class=\"title-flag\"", article);
		Assert.Contains("<div class=\"from\">A country of Europe", article);
		Assert.Contains(".categories{clear:both;border:1px solid var(--border);background:var(--box);padding:5px 8px;margin-top:1.6em;font-size:90%;text-align:right}", article);
	}

	[Fact]
	public void The_games_words_are_escaped_everywhere()
	{
		string html = Write(Page(out _, out _));
		Assert.Contains("<h1><img class=\"title-flag\" alt=\"\" src=\"data:image/png;base64,", html);
		Assert.Contains("Germany &lt;&amp; &quot;Reich&quot;&gt;</h1>", html);
		Assert.Contains("Austria &lt;joins&gt;.", html);
		Assert.DoesNotContain("<joins>", html);
		Assert.DoesNotContain("<&", html);
		Assert.Equal("a &lt;b&gt; &amp; &quot;c&quot; &#39;d&#39;", CWikiHtml.Escape("a <b> & \"c\" 'd'"));
	}

	[Fact]
	public void A_fold_is_open_with_its_blocks_and_a_capped_table_has_every_row_its_total_last()
	{
		string html = Write(Page(out _, out _));
		Assert.Contains("<details class=\"fold\" open><summary><span class=\"link\" title=\"wiki://year/1939\">1939</span> <span class=\"muted count\">2 battles</span></summary>", html);
		int warsaw = html.IndexOf("Battle of Warsaw", StringComparison.Ordinal);
		int lodz = html.IndexOf("Battle of Łódź", StringComparison.Ordinal);
		int total = html.IndexOf("<tr class=\"total\">", StringComparison.Ordinal);
		Assert.True(warsaw > 0 && lodz > warsaw && total > lodz, "every row, in the page's order, the total last");
		Assert.Contains("<th class=\"figure\">Men lost</th>", html);
		Assert.Contains("<td class=\"figure muted\">2,000</td>", html);
		Assert.Contains("<td class=\"figure\">3,000</td>", html);
		Assert.Contains("<div class=\"note\">Men lost, a strength point a hundred men.</div>", html);
		Assert.DoesNotContain("WIKI_SHOW_ALL", html);
		// A capped timeline and list in full: both entries, both items.
		Assert.Contains("War with Poland", html);
		Assert.Contains("Italy, Hungary", html);
	}

	[Fact]
	public void An_events_text_is_behind_a_details_a_timelines_repeated_date_is_blank()
	{
		string html = Write(Page(out _, out _));
		Assert.Contains("<details class=\"event\"><summary>An event</summary><div class=\"detail\">The text of the event.</div></details>", html);
		Assert.Contains("<details class=\"run\"><summary>The Anschluss</summary><span class=\"detail\">Austria &lt;joins&gt;.</span></details>", html);
		Assert.Contains("<tr><td class=\"when\">1 September</td><td>War with Poland</td></tr>", html);
		Assert.Contains("<tr><td class=\"when\"></td><td><details class=\"event\">", html);
	}

	[Fact]
	public void Running_text_links_a_page_once_and_has_no_flags_tables_flag_each_country()
	{
		string html = Write(Page(out _, out _));
		string lead = html[html.IndexOf("<div class=\"p lead\">", StringComparison.Ordinal)..];
		lead = lead[..lead.IndexOf("</div>", StringComparison.Ordinal)];
		Assert.Equal("<div class=\"p lead\">Germany fought <span class=\"link\" title=\"wiki://country/POL\">Poland</span> and Poland again; <b>bold</b><span class=\"muted\">aside</span>", lead);
		// The table's country has its flag, drawn by a class whose picture the style holds once.
		Assert.Contains("<td><span class=\"flag f", html);
		Assert.Contains("{background-image:url(data:image/png;base64,", html);
	}

	[Fact]
	public void Each_picture_is_asked_for_once_and_a_flag_alone_with_none_is_its_name()
	{
		var asked = new List<string>();
		string html = Write(Page(out _, out _), asked);
		Assert.Equal(asked.Distinct(StringComparer.OrdinalIgnoreCase).Count(), asked.Count);
		Assert.Contains("gfx/flags/GER.tga", asked);
		Assert.Contains("gfx/leaders/hitler.dds", asked);
		Assert.Contains("<img class=\"infobox-picture\" alt=\"\" src=\"data:image/png;base64,", html);
		// Romania has no flag: its name, a link.
		Assert.Contains("<li><span class=\"link\" title=\"wiki://country/ROM\">Romania</span></li>", html);
	}

	[Fact]
	public void A_chart_is_a_drawing_and_a_map_strip_its_frames_and_legend()
	{
		var frames = new int[1];
		string html = Write(Page(out _, out _), frames: frames);
		Assert.Equal(1, frames[0]);
		// Laid out as the window lays it out (wiki.md, section 5b): its unit and its lines' names over the plot, each name
		// after a stroke of its colour, and a line a side; each point's figures a title on hover.
		Assert.Contains("<svg class=\"chart\" viewBox=\"0 0 760 216\" role=\"img\" aria-label=\"Men\">", html);
		Assert.Equal(4, html.Split("stroke=\"#d33a2c\" stroke-width=\"2.5\"").Length + html.Split("stroke=\"#3366cc\" stroke-width=\"2.5\"").Length - 2);
		Assert.Contains(">Germany</text>", html);
		Assert.Contains("<polygon fill=\"transparent\"", html);
		Assert.Contains("<figure><img alt=\"\" src=\"data:image/png;base64,", html);
		Assert.Contains("<figcaption>As it formed, 13 Sep 1939</figcaption>", html);
		Assert.Contains("<span class=\"swatch\" style=\"background:#c42824\"></span>Encircled", html);
	}

	[Fact]
	public void A_main_page_is_two_columns_of_boxes_with_no_contents()
	{
		var page = new CWikiPage(CWikiAddress.Main, "Main page") { SplitAt = 1 };
		page.Sections.Add(new CWikiSection("Featured battle").Text(new() { CWikiRun.Plain("Kiev") }));
		page.Sections.Add(new CWikiSection("In the news").Text(new() { CWikiRun.Plain("Warsaw") }));
		page.Sections.Add(new CWikiSection("On this day").Text(new() { CWikiRun.Plain("Danzig") }));
		string html = Write(page);
		Assert.DoesNotContain("<nav class=\"toc\">", html);
		Assert.DoesNotContain("<table class=\"infobox\">", html);
		int left = html.IndexOf("<div class=\"column\">", StringComparison.Ordinal);
		int right = html.IndexOf("<div class=\"column\">", left + 1, StringComparison.Ordinal);
		int featured = html.IndexOf("Featured battle", StringComparison.Ordinal), news = html.IndexOf("In the news", StringComparison.Ordinal);
		Assert.True(left < featured && featured < right && right < news);
	}

	[Fact]
	public void A_file_name_is_the_title_and_the_date_with_what_a_file_may_not_hold_made_safe()
	{
		Assert.Equal("Battle of Łódź 1939-09-08", CWikiHtml.FileStem("Battle of Łódź", new CDate(1939, 9, 8)));
		Assert.Equal("A_B_ C_D_ 1940-05-10", CWikiHtml.FileStem("A/B:  C?D*", new CDate(1940, 5, 10)));
		Assert.Equal("Wiki 1940-05-10", CWikiHtml.FileStem(" .. ", new CDate(1940, 5, 10)));
		Assert.Equal(100 + 11, CWikiHtml.FileStem(new string('x', 300), new CDate(1940, 5, 10)).Length);
	}

	[Fact]
	public void A_charts_gridlines_on_half_steps_are_labelled_with_their_half()
	{
		var chart = new CWikiChart { Unit = "Divisions" };
		chart.Points.Add((0, new long[] { 3_000 }));
		chart.Points.Add((30, new long[] { 12_000 }));
		(double step, double top) = chart.ValueAxis();
		Assert.Equal((2_500.0, 12_500.0), (step, top));
		Assert.Equal(new[] { "0", "2500", "5000", "7500", "10k", "12.5k" }, Enumerable.Range(0, 6).Select(i => CWikiChart.AxisLabel(i * step)));
		Assert.Equal("12.5k", CWikiChart.AxisLabel(12_500));
		Assert.Equal("20k", CWikiChart.AxisLabel(20_000));
		Assert.Equal("1.25M", CWikiChart.AxisLabel(1_250_000));
		Assert.Equal("0.5", CWikiChart.AxisLabel(0.5));
	}

	[Fact]
	public void A_charts_steps_are_whole_counts()
	{
		foreach ((long most, double step, double top) in new[] { (1L, 1.0, 1.0), (2L, 1.0, 2.0), (3L, 1.0, 3.0), (7L, 2.0, 8.0), (12L, 5.0, 15.0), (120L, 25.0, 125.0) })
		{
			var chart = new CWikiChart { Unit = "Divisions" };
			chart.Points.Add((0, new long[] { 0 }));
			chart.Points.Add((30, new long[] { most }));
			Assert.Equal((step, top), chart.ValueAxis());
		}
	}

	[Fact]
	public void Two_pages_of_one_title_on_one_day_are_two_files_by_their_addresses()
	{
		var day = new CDate(1940, 1, 1);
		Assert.Equal("Berlin 1940-01-01 province-1861", CWikiHtml.FileStem("Berlin", day, new CWikiAddress(EWikiKind.Province, "1861")));
		Assert.Equal("Berlin 1940-01-01 leader-272", CWikiHtml.FileStem("Berlin", day, new CWikiAddress(EWikiKind.Leader, "272")));
		Assert.Equal("Main Page 1940-01-01 main", CWikiHtml.FileStem("Main Page", day, CWikiAddress.Main));
		Assert.Equal("Search 1940-01-01 search-a_b_c_d", CWikiHtml.FileStem("Search", day, new CWikiAddress(EWikiKind.Search, "a/b c d")));
	}

	[Fact]
	public void Two_filtered_views_whose_addresses_differ_past_the_cut_are_two_files()
	{
		var day = new CDate(1940, 1, 1);
		var first = new CWikiAddress(EWikiKind.Oob, "GER?kind=land&name=Panzer&type=armor_brigade&under=101");
		var second = new CWikiAddress(EWikiKind.Oob, "GER?kind=land&name=Panzer&type=armor_brigade&under=102");
		string a = CWikiHtml.FileStem("Order of battle of Germany", day, first), b = CWikiHtml.FileStem("Order of battle of Germany", day, second);
		Assert.NotEqual(a, b);
		// The id cut at forty letters, then eight hex digits of the whole address's hash; the same view is the same file.
		Assert.StartsWith("Order of battle of Germany 1940-01-01 oob-GER_kind=land&name=Panzer&type=armor_bri-", a);
		Assert.Matches("-[0-9a-f]{8}$", a);
		Assert.Equal(a, CWikiHtml.FileStem("Order of battle of Germany", day, first));
		// One that fits is not hashed.
		Assert.Equal("Order of battle of Germany 1940-01-01 oob-GER_kind=land", CWikiHtml.FileStem("Order of battle of Germany", day,
			new CWikiAddress(EWikiKind.Oob, "GER?kind=land")));
	}

	/// <summary>A dark look's colours, as the window would hand them: every figure apart, so that each is found where it belongs.</summary>
	private static readonly CWikiHtmlColours Dark = CWikiHtmlColours.Encyclopedia with
	{
		Name = "dark",
		Light = false,
		Surround = "#35363a",
		Page = "#101418",
		Text = "#eaecf0",
		Muted = "#a2a9b1",
		Quiet = "#a2a9b0",
		Link = "#88a3e8",
		Heading = "#f8f9fa",
		Border = "#54595d",
		BoxGround = "#1b1d21",
		Band = "#27292d",
		TitleBand = "#27292e",
		Front = ("#141a22", "#3e4a5a", "#1f2d40", "#eaecf1"),
		Featured = ("#14201a", "#3e5a4c", "#1f3a2d", "#eaecf2"),
		Grid = "rgba(255,255,255,0.12)",
		Sides = CWikiHtmlColours.WindowSides,
		Levels = CWikiHtmlColours.WindowLevelsOnDark,
	};

	[Fact]
	public void A_page_is_saved_in_the_colours_it_is_given_as_the_styles_first_rule_and_the_style_reads_them()
	{
		var page = Page(out _, out _);
		string light = Write(page);
		Assert.Contains("<style>\n:root{color-scheme:light;--surround:#f6f6f6;--page:#ffffff;--text:#202122;", light);
		Assert.Contains("--band:#e6dcc0;", light);

		string dark = new CWikiHtml(Words, _ => Png(82, 52)) { Colours = Dark }.Write(page, "1 October 1939");
		Assert.Contains("<style>\n:root{color-scheme:dark;--surround:#35363a;--page:#101418;--text:#eaecf0;--muted:#a2a9b1;--quiet:#a2a9b0;--link:#88a3e8;", dark);
		Assert.Contains("--heading:#f8f9fa;--border:#54595d;", dark);
		Assert.Contains("--box:#1b1d21;--band:#27292d;--title-band:#27292e;", dark);
		Assert.Contains("--front:#141a22;--front-edge:#3e4a5a;--front-band:#1f2d40;--front-ink:#eaecf1;--featured:#14201a;--featured-edge:#3e5a4c;--featured-band:#1f3a2d;--featured-ink:#eaecf2;", dark);
		Assert.Contains("--grid:rgba(255,255,255,0.12);", dark);
		// The rest of the style names no colour of its own: every one is the look's.
		int style = dark.IndexOf("}\n", dark.IndexOf(":root{", StringComparison.Ordinal), StringComparison.Ordinal);
		string rest = dark[style..dark.IndexOf("</style>", StringComparison.Ordinal)];
		Assert.DoesNotMatch("#[0-9a-fA-F]{3,6}[;}) ]", rest);
		Assert.Contains("body{margin:0;background:var(--surround);color:var(--text);", dark);
		Assert.Contains(".infobox .infobox-title{font-size:125%;font-weight:bold;text-align:center;padding:.2em;color:var(--heading);background:var(--title-band)}", dark);
	}

	[Fact]
	public void A_front_pages_featured_box_is_marked_for_its_colours()
	{
		var main = new CWikiPage(CWikiAddress.Main, "Welcome") { SplitAt = 1 };
		main.Sections.Add(new CWikiSection("In the news"));
		main.Sections.Add(new CWikiSection("Did you know") { Featured = true });
		string html = new CWikiHtml(Words, _ => null) { Colours = Dark }.Write(main, "1 October 1939");
		Assert.Contains("<div class=\"box\"><h2>In the news</h2>", html);
		Assert.Contains("<div class=\"box featured\"><h2>Did you know</h2>", html);
		Assert.Contains(".box.featured h2{background:var(--featured-band);color:var(--featured-ink);", html);
	}

	[Fact]
	public void A_charts_drawing_takes_the_colours_of_the_page_it_is_saved_in()
	{
		var d = new CWikiChartDrawing(100, 50);
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Line, Points = new double[] { 0, 0, 10, 10 }, Ink = EWikiInk.Side, Colour = 0, Stroke = 2 });
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(0, 0, 10, 10), Ink = EWikiInk.Level, Colour = 0 });
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Line, Points = new double[] { 0, 5, 10, 5 }, Ink = EWikiInk.Grid, Stroke = 1 });
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Text, Points = new double[] { 1, 1 }, Ink = EWikiInk.Heading, Text = "Corps" });

		string onWhite = CWikiChartSvg.Write(d, "Test");
		Assert.Contains("stroke=\"#d33a2c\"", onWhite);
		Assert.Contains("fill=\"#eaecf0\"", onWhite);
		Assert.Contains("stroke=\"#e2e4e8\"", onWhite);

		string onDark = CWikiChartSvg.Write(d, "Test", Dark);
		Assert.Contains("stroke=\"#f27366\"", onDark);
		Assert.Contains("fill=\"rgba(255,255,255,0.07)\"", onDark);
		Assert.Contains("stroke=\"rgba(255,255,255,0.12)\"", onDark);
		// A heading's words in the look's heading ink, which reads on the dark page.
		Assert.Contains("fill=\"#f8f9fa\">Corps", onDark);
	}

	[Fact]
	public void A_colour_is_written_as_css_opaque_or_translucent()
	{
		Assert.Equal("#e2a226", CWikiHtmlColours.Css(new System.Numerics.Vector4(0xe2 / 255f, 0xa2 / 255f, 0x26 / 255f, 1f)));
		Assert.Equal("rgba(255,255,255,0.04)", CWikiHtmlColours.Css(new System.Numerics.Vector4(1f, 1f, 1f, 0.04f)));
	}

	[Fact]
	public void A_pngs_size_is_read_from_its_header()
	{
		Assert.Equal((82, 52), CWikiHtml.PngSize(Png(82, 52)));
		Assert.Equal((0, 0), CWikiHtml.PngSize(new byte[40]));
	}
}
