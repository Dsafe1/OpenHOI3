using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Diplomacy;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Politics;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A country's government and laws as galleries (<c>docs/mechanics/wiki.md</c>, section 4, <i>Government</i> and
/// <i>Laws</i>; section 5, <i>Galleries</i>): a box a row of the table, ordered by when each term began, the oldest first
/// and ties in the files' order; what each box holds; the rows of a gallery; the saved page's gallery; and the switch kept
/// with the player's settings.
/// </summary>
public class WikiGalleryTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"head_of_state" => "Head of State",
		"head_of_government" => "Head of Government",
		"foreign_minister" => "Foreign Minister",
		"armament_minister" => "Armament Minister",
		"economic_law" => "Economic Laws",
		"press_laws" => "Press Laws",
		"full_civilian_economy" => "Full Civilian Economy",
		"basic_mobilisation" => "Basic Mobilisation",
		"war_economy" => "War Economy",
		"total_economic_mobilisation" => "Total Economic Mobilisation",
		"free_press" => "Free Press",
		"propaganda_press" => "Propaganda Press",
		"national_socialist" => "National Socialist",
		_ => key,
	};

	private static long Hour(int year, int month, int day) => (long)new CDate(year, month, day).DayNumber * CGameState.HoursPerDay;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// Germany from 1 January 1936, on 1 January 1940: Hitler head of state and foreign minister from the start, Hess head
	/// of government but for 1938, Todt the Armament Minister from 1 March 1938 after Schacht and Göring; its economy to War
	/// Economy on 1 June 1937 and to Total Economic Mobilisation on 1 March 1939, its press laws never changed.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World()
	{
		var economy = new CLawGroup("economic_law", 1);
		foreach (string law in new[] { "full_civilian_economy", "basic_mobilisation", "war_economy", "total_economic_mobilisation" })
		{
			economy.Laws.Add(new CLaw("economic_law", new CModifier(law)) { Index = economy.Laws.Count });
		}
		var press = new CLawGroup("press_laws", 2);
		foreach (string law in new[] { "free_press", "propaganda_press" })
		{
			press.Laws.Add(new CLaw("press_laws", new CModifier(law)) { Index = press.Laws.Count });
		}
		var fascism = new CIdeologyGroup("fascism", 0, 0);
		fascism.Ideologies.Add("national_socialist");
		fascism.IdeologyColours["national_socialist"] = new CColor(0.5f, 0.25f, 0.125f);
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } })
		{
			GovernmentPositions = new[]
			{
				new CGovernmentPosition("head_of_state", 1, false), new CGovernmentPosition("head_of_government", 2, false),
				new CGovernmentPosition("foreign_minister", 3, true), new CGovernmentPosition("armament_minister", 4, true),
			},
			LawGroups = new[] { economy, press },
			IdeologyGroups = new[] { fascism },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		CCountry germany = state.Country(Ger)!;
		foreach (var (id, name, picture) in new[] { (1, "Adolf Hitler", "M1001"), (2, "Rudolf Hess", ""), (3, "Hjalmar Schacht", "M1003"),
			(4, "Hermann Göring", "M1004"), (5, "Fritz Todt", "M1005"), (6, "Franz von Papen", "M1006") })
		{
			germany.Ministers[id] = new CMinister(id, name) { Ideology = "national_socialist", Picture = picture };
		}
		germany.Government["head_of_state"] = germany.Ministers[1];
		germany.Government["head_of_government"] = germany.Ministers[2];
		germany.Government["foreign_minister"] = germany.Ministers[1];
		germany.Government["armament_minister"] = germany.Ministers[5];
		germany.Laws["economic_law"] = economy.Laws[3];
		germany.Laws["press_laws"] = press.Laws[1];
		state.Playthrough.Start(state);

		var record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER");
		Row("minister", Hour(1937, 5, 1), ger, Of("armament_minister"), 4, 3);
		Row("law", Hour(1937, 6, 1), ger, Of("economic_law"), Of("war_economy"), Of("basic_mobilisation"));
		Row("minister", Hour(1938, 1, 1), ger, Of("head_of_government"), 6, 2);
		Row("minister", Hour(1938, 3, 1), ger, Of("armament_minister"), 5, 4);
		Row("minister", Hour(1939, 1, 1), ger, Of("head_of_government"), 2, 6);
		Row("law", Hour(1939, 3, 1), ger, Of("economic_law"), Of("total_economic_mobilisation"), Of("war_economy"));
		foreach ((int month, int year) in new[] { (2, 1936), (2, 1937), (2, 1938), (2, 1939) })
		{
			Row("country_month", Hour(year, month, 1), ger, 100, 500, 0, 0, 0, 0, 0, 0, 0, 70000, 0, 0, 30000);
		}
		state.SetClock(Hour(1940, 1, 1));
		return (state, new CWiki(Localise));
	}

	private static CWikiPage Page(CGameState state, CWiki wiki, string address) => wiki.Page(state, CWikiAddress.Parse(address)!.Value)!;

	private static CWikiTable Table(CWikiPage page, string heading) => page.Sections.Single(s => s.Heading == heading).Blocks.Single(b => b.Table is not null).Table!;

	/// <summary>Each box's band - its row's first cell - in the gallery's order.</summary>
	private static string[] Bands(CWikiTable table) => table.Gallery!.Shown(table).Select(row => Says(table.Rows[row].Cells[table.Gallery.Band])).ToArray();

	/// <summary>A box's lines as their words, a cell's or its own.</summary>
	private static string[] Lines(CWikiTable table, int row) => table.Gallery!.Boxes[row].Lines.Select(l => Says(l.RunsOf(table.Rows[row].Cells))).ToArray();

	private static int RowOf(CWikiTable table, string first) => table.Rows.FindIndex(r => Says(r.Cells[0]) == first);

	[Fact]
	public void The_government_is_a_box_an_office_the_oldest_term_first_ties_in_the_files_order()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiTable government = Table(Page(state, wiki, "wiki://country/GER"), "Government");
		// The table keeps the files' order; the gallery shows the terms from the start first, then the Armament Minister's
		// of 1 March 1938 and the head of government's of 1 January 1939.
		Assert.Equal(new[] { "Head of State", "Head of Government", "Foreign Minister", "Armament Minister" }, government.Rows.Select(r => Says(r.Cells[0])));
		Assert.Equal(new[] { "Head of State", "Foreign Minister", "Armament Minister", "Head of Government" }, Bands(government));
		Assert.Equal(government.Rows.Count, government.Gallery!.Boxes.Count);
		// One box a post: Hitler holds two, and is in two boxes.
		Assert.Equal(2, government.Rows.Count(r => Says(r.Cells[1]) == "Adolf Hitler"));
	}

	[Fact]
	public void An_office_box_holds_the_portrait_the_name_the_party_the_personality_and_since_when()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiTable government = Table(Page(state, wiki, "wiki://country/GER"), "Government");
		CWikiGallery gallery = government.Gallery!;
		Assert.Equal(CWikiGalleries.EmptyPortrait, gallery.Placeholder);
		Assert.Equal("gfx/pictures/portraits/empty_position.tga", gallery.Placeholder);
		Assert.Equal(1, gallery.PictureLink);

		int todt = RowOf(government, "Armament Minister");
		CWikiGalleryBox box = gallery.Boxes[todt];
		Assert.Equal("gfx/pictures/portraits/M1005.tga", box.Picture);
		long days = CWikiRecord.DaysBetween(Hour(1938, 3, 1), Hour(1940, 1, 1));
		Assert.Equal(new[] { "Fritz Todt", "National Socialist", Says(government.Rows[todt].Cells[2]), $"Since 1 Mar 1938 ·\u00a0{CWikiWords.Figure(days)}\u00a0days" }, Lines(government, todt));
		// The name is the row's own cell - its link and what find in page marks - and the party carries its colour.
		Assert.Same(government.Rows[todt].Cells[1], box.Lines[0].RunsOf(government.Rows[todt].Cells));
		Assert.Equal(new CColor(0.5f, 0.25f, 0.125f), box.Lines[1].Swatch);
		Assert.True(box.Lines[2].Muted);

		// A term from the start says so and gives no day count, the record not knowing when it began.
		int hitler = RowOf(government, "Head of State");
		Assert.Equal("Since the start", Lines(government, hitler)[^1]);
		// A minister with no portrait has none of his own: the box draws the politics screen's empty post.
		Assert.Null(gallery.Boxes[RowOf(government, "Head of Government")].Picture);
	}

	[Fact]
	public void A_law_box_holds_a_pip_a_law_the_one_in_force_filled_since_when_and_what_it_replaced()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiTable laws = Table(Page(state, wiki, "wiki://country/GER"), "Laws");
		// Press laws unchanged since the start first, then the economy changed on 1 March 1939; the table in the files' order.
		Assert.Equal(new[] { "Economic Laws", "Press Laws" }, laws.Rows.Select(r => Says(r.Cells[0])));
		Assert.Equal(new[] { "Press Laws", "Economic Laws" }, Bands(laws));

		int economy = RowOf(laws, "Economic Laws");
		CWikiGalleryBox box = laws.Gallery!.Boxes[economy];
		Assert.Null(box.Picture);
		Assert.Null(laws.Gallery.Placeholder);
		Assert.Equal(4, box.Pips);
		Assert.Equal(3, box.Filled);
		Assert.Equal("Full Civilian Economy\nBasic Mobilisation\nWar Economy\nTotal Economic Mobilisation (in force)", box.PipsTip);
		long days = CWikiRecord.DaysBetween(Hour(1939, 3, 1), Hour(1940, 1, 1));
		Assert.Equal(new[] { "Total Economic Mobilisation", $"Since 1 Mar 1939 ·\u00a0{CWikiWords.Figure(days)}\u00a0days", "Before: War Economy (to 1 Mar 1939)", "changed twice" },
			Lines(laws, economy));
		// The whole chain on hover, the latest first; the table's cell keeps it too.
		Assert.Equal("Before it, the latest first:\nWar Economy (to 1 Mar 1939)\nBasic Mobilisation (to 1 Jun 1937)", box.Lines[2].Hover);
		Assert.Equal("War Economy (to 1 Mar 1939); Basic Mobilisation (to 1 Jun 1937)", Says(laws.Rows[economy].Cells[3]));

		int pressRow = RowOf(laws, "Press Laws");
		Assert.Equal(new[] { "Propaganda Press", "Since the start" }, Lines(laws, pressRow));
		Assert.Equal(1, laws.Gallery.Boxes[pressRow].Filled);
	}

	[Fact]
	public void A_past_page_shows_the_government_and_laws_as_they_stood_their_days_to_its_day()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://country/GER@1938-06-01");
		CWikiTable government = Table(page, "Government");
		// Von Papen heads the government from 1 January 1938, Todt arms it from 1 March.
		Assert.Equal(new[] { "Head of State", "Foreign Minister", "Head of Government", "Armament Minister" }, Bands(government));
		int papen = RowOf(government, "Head of Government");
		long days = CWikiRecord.DaysBetween(Hour(1938, 1, 1), Hour(1938, 6, 1));
		Assert.Equal($"Since 1 Jan 1938 ·\u00a0{CWikiWords.Figure(days)}\u00a0days", Lines(government, papen)[^1]);
		Assert.Equal("Franz von Papen", Lines(government, papen)[0]);
		Assert.Equal("gfx/pictures/portraits/M1006.tga", government.Gallery!.Boxes[papen].Picture);

		CWikiTable laws = Table(page, "Laws");
		int economy = RowOf(laws, "Economic Laws");
		Assert.Equal(2, laws.Gallery!.Boxes[economy].Filled);
		Assert.Equal(new[] { "War Economy", $"Since 1 Jun 1937 ·\u00a0{CWikiWords.Figure(CWikiRecord.DaysBetween(Hour(1937, 6, 1), Hour(1938, 6, 1)))}\u00a0days",
			"Before: Basic Mobilisation (to 1 Jun 1937)" }, Lines(laws, economy));
		// The name is the row's cell, whatever a past page makes of its link.
		Assert.Same(government.Rows[papen].Cells[1], government.Gallery.Boxes[papen].Lines[0].RunsOf(government.Rows[papen].Cells));
	}

	[Fact]
	public void Find_in_page_finds_what_a_box_shows_in_its_rows_cells()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://country/GER");
		CWikiTable government = Table(page, "Government");
		var found = CWikiFind.Find(page, "Fritz Todt");
		int todt = RowOf(government, "Armament Minister");
		Assert.Contains(found, m => ReferenceEquals(m.Holder, government.Gallery!.Boxes[todt].Lines[0].RunsOf(government.Rows[todt].Cells)) && m.Row == todt);
	}

	[Fact]
	public void Find_in_page_over_galleries_finds_a_boxs_own_lines_in_the_order_the_boxes_are_shown()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://country/GER");
		CWikiTable government = Table(page, "Government");
		int todt = RowOf(government, "Armament Minister");
		List<CWikiRun> ideology = government.Gallery!.Boxes[todt].Lines[1].Runs!;
		// The minister's party, "Since 1 Mar 1938 · N days": words of the box's own, found only where the window draws boxes.
		Assert.DoesNotContain(CWikiFind.Find(page, "National Socialist"), m => ReferenceEquals(m.Holder, ideology));
		Assert.Contains(CWikiFind.Find(page, "National Socialist", galleries: true), m => ReferenceEquals(m.Holder, ideology) && m.Row == todt);
		Assert.NotEmpty(CWikiFind.Find(page, "Since 1 Mar 1938", galleries: true));

		// Box by box in the order shown - the head of government's of 1939 last - not the table's.
		var since = CWikiFind.Find(page, "Since", galleries: true).Where(m => m.Row >= 0 && m.Opens.Count > 0 && ReferenceEquals(m.Opens[^1], government))
			.Select(m => m.Row).Distinct();
		Assert.Equal(government.Gallery.Shown(government), since);
		Assert.NotEqual(Enumerable.Range(0, government.Rows.Count), since);

		// A law's box: what it replaced, and how often the group changed.
		CWikiTable laws = Table(page, "Laws");
		int economy = RowOf(laws, "Economic Laws");
		Assert.Contains(CWikiFind.Find(page, "Before: War Economy", galleries: true), m => m.Row == economy);
		Assert.Contains(CWikiFind.Find(page, "changed twice", galleries: true), m => m.Row == economy);
		Assert.DoesNotContain(CWikiFind.Find(page, "changed twice"), m => m.Row == economy);
	}

	[Fact]
	public void A_row_of_boxes_holds_as_many_as_fit_in_the_width_at_its_top_and_is_centred_in_it()
	{
		const float box = CWikiGallery.BoxWidth, gap = CWikiGallery.Gap;
		// Below the infobox, a page 1,000 wide: six boxes, filling it.
		Assert.Equal(6, CWikiGallery.Across(1000, box, gap));
		Assert.Equal(0, CWikiGallery.Left(1000, 6, box, gap));
		// Beside it, the 344 the window leaves at the least: two, the 8 to spare shared either side.
		Assert.Equal(2, CWikiGallery.Across(344, box, gap));
		Assert.Equal(8, CWikiGallery.Left(344, 2, box, gap));
		// A last row of four below it, centred: (1,000 - 664) / 2.
		Assert.Equal(168, CWikiGallery.Left(1000, 4, box, gap));
		// A narrow window: one a row, never fewer, and never starting left of its width.
		Assert.Equal(1, CWikiGallery.Across(100, box, gap));
		Assert.Equal(0, CWikiGallery.Left(100, 1, box, gap));
	}

	[Fact]
	public void A_saved_page_writes_the_galleries_centred_each_portrait_given_once()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://country/GER");
		var asked = new List<string>();
		// Every picture a portrait of the files' 36 by 50.
		string html = new CWikiHtml(new CWikiWords(Localise), path =>
		{
			asked.Add(path);
			return Png(36, 50);
		}).Write(page, "1 January 1940");
		Assert.Contains("ul.gallery{list-style:none;margin:.5em 0 1em;padding:0;text-align:center}", html);
		Assert.Contains("li.gallerybox{display:inline-block;", html);
		Assert.DoesNotContain("<th>Holder</th>", html);
		// The boxes in the gallery's order.
		var bands = Regex.Matches(html, "<div class=\"gallery-band\">([^<]*)</div>").Select(m => m.Groups[1].Value).ToList();
		Assert.Equal(new[] { "Head of State", "Foreign Minister", "Armament Minister", "Head of Government", "Press Laws", "Economic Laws" }, bands);
		// Hitler's portrait, in two boxes, is given once in the style; his boxes name its class.
		Assert.Single(asked, "gfx/pictures/portraits/M1001.tga");
		string @class = Regex.Match(html, "<span class=\"portrait (g\\d+)\" style=\"width:72px;height:100px\"></span></div><div class=\"gallery-line\"><span class=\"link\" title=\"wiki://minister/GER-1\">").Groups[1].Value;
		Assert.NotEmpty(@class);
		Assert.Single(Regex.Matches(html, "\\." + @class + "\\{background-image:url\\("));
		Assert.Equal(2, Regex.Matches(html, "class=\"portrait " + @class + "\"").Count);
		// Hess, with none of his own, has the empty post's; the party's swatch, the pips, and the chain on hover.
		Assert.Contains(CWikiGalleries.EmptyPortrait, asked);
		Assert.Contains("<span class=\"swatch\" style=\"background:#804020\"></span>National Socialist", html);
		Assert.Contains("<span class=\"pip\"></span><span class=\"pip\"></span><span class=\"pip\"></span><span class=\"pip on\"></span>", html);
		Assert.Contains("title=\"Before it, the latest first:\nWar Economy (to 1 Mar 1939)\nBasic Mobilisation (to 1 Jun 1937)\"", html);

		// With the switch on tables, the tables, whole.
		string tables = new CWikiHtml(new CWikiWords(Localise), _ => Png(36, 50)) { Galleries = false }.Write(page, "1 January 1940");
		Assert.DoesNotContain("<ul class=\"gallery\">", tables);
		Assert.Contains("<th>Holder</th>", tables);
		Assert.Contains("War Economy<span class=\"muted\"> (to 1 Mar 1939)</span>; Basic Mobilisation", tables);
	}

	[Fact]
	public void The_switch_is_kept_with_the_players_settings_galleries_with_no_file()
	{
		Assert.True(CEnhancedSettings.Default.WikiGalleries);
		CEnhancedSettings tables = CEnhancedSettingsFile.Parse("wiki_galleries = no\n", "test", _ => { });
		Assert.False(tables.WikiGalleries);
		Assert.Contains("wiki_galleries = no\n", CEnhancedSettingsFile.Write(tables));
		Assert.Contains("wiki_galleries = yes\n", CEnhancedSettingsFile.Write(CEnhancedSettings.Default));
		Assert.True(CEnhancedSettingsFile.Parse(CEnhancedSettingsFile.Write(CEnhancedSettings.Default), "test", _ => { }).WikiGalleries);
	}

	private static byte[] Png(int width, int height)
	{
		var png = new byte[33];
		new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R' }.CopyTo(png, 0);
		png[19] = (byte)width;
		png[23] = (byte)height;
		return png;
	}
}
