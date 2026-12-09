using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page of the Wiki written out as one web page that holds everything it shows (<c>docs/mechanics/wiki.md</c>, section
/// 5, "Saving a page"): styled as an encyclopedia's article - its kind, its title, the line under it, its infobox floating
/// on the right, its lead, its contents, its sections, its statistics' chapter, its categories at the foot - with every
/// fold open, a capped table, list or timeline in full, an event's text behind a <c>&lt;details&gt;</c> the reader opens,
/// muted words greyed, flags and pictures as <c>data:</c> pictures, charts as drawings of their own, a hint's "[?]" a
/// footnote's marker with its text on hover and in a list of notes at the foot. A link to another
/// page of the Wiki is coloured as a link and holds its address in its hover text: the file stands alone, and the other
/// pages are not in it. Reads the page's model alone, never the game, so it may be written while hours run. Every word
/// of the game's is escaped.
/// </summary>
public sealed class CWikiHtml
{
	private readonly CWikiWords _words;
	private readonly Func<string, byte[]?> _picture;
	private readonly Func<CWikiMapStrip, CWikiMapFrame, byte[]?>? _mapFrame;

	/// <summary>Each picture asked for, as a <c>data:</c> address, null where there is none: a flag is asked for once a file.</summary>
	private readonly Dictionary<string, (string Uri, int Width, int Height)?> _pictures = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Each country's flag that a run draws, by its tag, and the class its picture is given once in the style.</summary>
	private readonly Dictionary<string, string?> _flagClasses = new(StringComparer.Ordinal);
	private readonly List<(string Class, string Uri)> _flagStyles = new();

	/// <summary>The page's galleries, written as the window shows them, into the same text as the rest.</summary>
	private readonly CWikiHtmlGallery _gallery;

	/// <summary>The pages linked so far in the running text being written: linked the first time each is named, as the window does.</summary>
	private readonly HashSet<CWikiAddress> _linked = new();

	private StringBuilder _out = new();

	/// <summary>The texts behind the page's "[?]" markers, in the order written: the list of notes at its foot.</summary>
	private readonly List<string> _hints = new();
	private int _hintsListed;

	/// <summary>
	/// <paramref name="picture"/> gives a picture's PNG by what the page names it by - a flag's path
	/// (<c>gfx/flags/GER.tga</c>), a file's path below the install, a sprite's name - or null where it has none;
	/// <paramref name="mapFrame"/> a small map's frame painted (<see cref="CWikiMapPainter"/>) as a PNG, or none drawn.
	/// </summary>
	public CWikiHtml(CWikiWords words, Func<string, byte[]?> picture, Func<CWikiMapStrip, CWikiMapFrame, byte[]?>? mapFrame = null)
	{
		_words = words;
		_picture = picture;
		_mapFrame = mapFrame;
		_gallery = new CWikiHtmlGallery(Picture, PictureClass, runs => Runs(runs, prose: false));
	}

	/// <summary>The colours the page is written in: the window's look's, or the light encyclopedia's with none given.</summary>
	public CWikiHtmlColours Colours { get; init; } = CWikiHtmlColours.Encyclopedia;

	/// <summary>The flag of a country, by its tag, as the window finds it.</summary>
	public static string FlagPath(string tag) => $"gfx/flags/{tag}.tga";

	/// <summary>The size a small map's frame is painted at, 3:2, as the window paints it.</summary>
	public const int MapWidth = 960, MapHeight = 640;

	/// <summary>
	/// A file's name for a page, without its extension: its title and the game's date (<c>Battle of Kiev 1941-09-26</c>),
	/// what a file name may not hold made '_', and no longer than a hundred letters.
	/// </summary>
	public static string FileStem(string title, CDate date)
	{
		string safe = SafeName(title, 100);
		if (safe.Length == 0)
		{
			safe = "Wiki";
		}
		return string.Create(CultureInfo.InvariantCulture, $"{safe} {date.Year:0000}-{date.Month:00}-{date.Day:00}");
	}

	/// <summary>How many letters of a page's id a file's name holds before it is cut (<see cref="FileStem(string, CDate, CWikiAddress)"/>).</summary>
	public const int IdLetters = 40;

	/// <summary>
	/// A file's name for a page, as <see cref="FileStem(string, CDate)"/>, with the page's address after the date
	/// (<c>Berlin 1940-01-01 leader-272</c>): two pages of one title saved on one day - the province Berlin and the
	/// commander Berlin - are two files, and one page saved twice on a day is one. An id longer than <see cref="IdLetters"/>
	/// is cut there and the first eight hex digits of a SHA-256 of the whole of it follow: two views of an order of
	/// battle whose filters differ only past the cut are two files (<c>Order of battle of Germany 1940-01-01
	/// oob-GER_kind=land&amp;name=…-1a2b3c4d</c>).
	/// </summary>
	public static string FileStem(string title, CDate date, CWikiAddress address)
	{
		string kind = address.Kind.ToString().ToLowerInvariant();
		string id = SafeName(address.Id, IdLetters).Replace(' ', '_');
		if (SafeName(address.Id, int.MaxValue).Length > IdLetters)
		{
			id += "-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(address.Id)), 0, 4).ToLowerInvariant();
		}
		return FileStem(title, date) + " " + (id.Length == 0 ? kind : kind + "-" + id);
	}

	/// <summary>
	/// A text with what a file name may not hold made '_', its spaces closed up, and no longer than <paramref name="most"/>
	/// letters; a name of the game's as it is drawn, its š a š (<see cref="CWindows1252.ToDisplay"/>).
	/// </summary>
	internal static string SafeName(string text, int most)
	{
		var name = new StringBuilder();
		foreach (char c in CWindows1252.ToDisplay(text))
		{
			name.Append(c < 32 || "<>:\"/\\|?*".Contains(c) ? '_' : c);
		}
		string safe = string.Join(' ', name.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)).Trim('.', ' ');
		return safe.Length > most ? safe[..most].TrimEnd('.', ' ') : safe;
	}

	/// <summary>A text as a web page holds it: <c>&amp;</c>, <c>&lt;</c>, <c>&gt;</c> and both quotes escaped.</summary>
	public static string Escape(string text)
	{
		var escaped = new StringBuilder(text.Length + 16);
		foreach (char c in CWindows1252.ToDisplay(text))
		{
			escaped.Append(c switch
			{
				'&' => "&amp;",
				'<' => "&lt;",
				'>' => "&gt;",
				'"' => "&quot;",
				'\'' => "&#39;",
				_ => c.ToString(),
			});
		}
		return escaped.ToString();
	}

	/// <summary>A text escaped, its line breaks kept.</summary>
	private static string Lines(string text) => Escape(text).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "<br>", StringComparison.Ordinal);

	/// <summary>
	/// The page as a web page, whole: <paramref name="savedOn"/> the game's date it was saved on, said at its foot with
	/// its address.
	/// </summary>
	public string Write(CWikiPage page, string savedOn)
	{
		_out = new StringBuilder();
		_hints.Clear();
		_hintsListed = 0;
		_linked.Clear();
		_flagClasses.Clear();
		_flagStyles.Clear();
		_gallery.Clear();
		Body(page);
		WriteTalk();
		_out.Append("<div class=\"saved\">")
			.Append(Escape(_words.Text("WIKI_SAVED_FOOTER", "Saved from the Wiki of this playthrough, $ADDRESS$, on $DATE$.",
				("ADDRESS", page.Address.ToString()), ("DATE", savedOn))))
			.Append("</div>\n");
		string body = _out.ToString();

		var html = new StringBuilder(body.Length + 8192);
		html.Append("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n")
			.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n")
			.Append("<title>").Append(Escape(page.Title)).Append(" - ").Append(Escape(_words.Text("WIKI_SAVED_SITE", "the Wiki"))).Append("</title>\n")
			.Append("<style>\n").Append(Colours.Root()).Append(Style).Append(CWikiHtmlGallery.Style);
		foreach ((string @class, string uri) in _flagStyles)
		{
			html.Append('.').Append(@class).Append("{background-image:url(").Append(uri).Append(")}\n");
		}
		html.Append("</style>\n</head>\n<body>\n<main class=\"page\">\n").Append(body).Append("</main>\n</body>\n</html>\n");
		return html.ToString();
	}

	private void Body(CWikiPage page)
	{
		string centred = page.TitleCentred ? " style=\"text-align:center\"" : "";
		_out.Append("<h1").Append(centred).Append('>');
		if (page.Flag is { } flag && Picture(FlagPath(flag)) is { } titleFlag)
		{
			_out.Append("<img class=\"title-flag\" alt=\"\" src=\"").Append(titleFlag.Uri).Append("\">");
		}
		_out.Append(Escape(page.Title)).Append("</h1>\n");
		if (page.From.Count > 0)
		{
			_out.Append("<div class=\"from\"").Append(centred).Append('>');
			Runs(page.From, prose: false);
			_out.Append("</div>\n");
		}
		// A past page's header, centred: its day, and the steps to its other revisions.
		if (page.Revision is { } revision)
		{
			_out.Append("<div class=\"revision\"><div>");
			Runs(revision.Title, prose: false);
			_out.Append("</div><div>");
			Runs(revision.Steps, prose: false);
			_out.Append("</div></div>\n");
		}
		// The lines under the title, where the page does not hold them in its line already (CWiki.NotesInBody).
		bool notesInFrom = CWiki.NotesInBody;
		if (!notesInFrom)
		{
			foreach (List<CWikiRun> note in page.Hatnotes)
			{
				_out.Append("<div class=\"hatnote\">");
				Runs(note, prose: false);
				_out.Append("</div>\n");
			}
		}
		bool front = page.SplitAt > 0;
		if (page.HasInfobox && !front && page.ModPage is null)
		{
			Infobox(page);
		}
		_linked.Clear();
		if (page.Lead.Count > 0)
		{
			_out.Append(page.LeadCentred ? "<div class=\"p lead\" style=\"text-align:center\">" : "<div class=\"p lead\">");
			Runs(page.Lead, prose: !page.LeadCentred);
			_out.Append("</div>\n");
		}
		// A filtered page saved: which filters, and how much they show - the bar's choices are the window's to make.
		if (page.Filters is { Reset: not null } filters)
		{
			_out.Append("<div class=\"note\">").Append(Escape(filters.Summary(_words))).Append("</div>\n");
		}
		if (page.ModPage is not null)
		{
			_out.Append("<div class=\"note\">")
				.Append(Escape(_words.Text("WIKI_SAVED_MOD_PAGE", "This page is drawn by a mod's script, which a saved page cannot run.")))
				.Append("</div>\n");
			Categories(page);
			return;
		}
		if (front)
		{
			Front(page);
			Categories(page);
			return;
		}
		Contents(page);
		int heading = 0;
		foreach (CWikiSection section in page.Sections)
		{
			heading++;
			// A page of notes' section with no heading - what stood before its first, after a list or a table - has none.
			if (section.Heading.Length > 0)
			{
				_out.Append("<h2 id=\"s").Append(heading).Append("\">").Append(Escape(section.Heading)).Append(HintMark(section.Hint)).Append("</h2>\n");
			}
			_linked.Clear();
			Blocks(section.Blocks, box: false);
		}
		if (page.Statistics.Count > 0)
		{
			_out.Append("<h2 id=\"statistics\">").Append(Escape(_words.Text("WIKI_SECTION_STATISTICS", "Statistics"))).Append("</h2>\n");
			int statistic = 0;
			foreach (CWikiSection section in page.Statistics)
			{
				statistic++;
				_out.Append("<h3 id=\"t").Append(statistic).Append("\">").Append(Escape(section.Heading)).Append(HintMark(section.Hint)).Append("</h3>\n");
				_linked.Clear();
				Blocks(section.Blocks, box: false);
			}
		}
		if (page.Trivia.Count > 0)
		{
			_out.Append("<h2 id=\"trivia\">").Append(Escape(CWikiTrivia.Heading(_words))).Append("</h2>\n");
			int trivium = 0;
			foreach (CWikiSection section in page.Trivia)
			{
				trivium++;
				// A section of trivia with no heading - a country's list - stands under the chapter's own.
				if (section.Heading.Length > 0)
				{
					_out.Append("<h3 id=\"v").Append(trivium).Append("\">").Append(Escape(section.Heading)).Append(HintMark(section.Hint)).Append("</h3>\n");
				}
				_linked.Clear();
				Blocks(section.Blocks, box: false);
			}
		}
		// The succession and navigation boxes, under no heading, after the trivia.
		if (page.Footer.Count > 0)
		{
			_linked.Clear();
			Blocks(page.Footer, box: false);
		}
		Categories(page);
	}

	/// <summary>A main page: two columns of boxes, the sections before <see cref="CWikiPage.SplitAt"/> on the left.</summary>
	private void Front(CWikiPage page)
	{
		_out.Append("<div class=\"front\">\n");
		foreach (IEnumerable<CWikiSection> column in new[] { page.Sections.Take(page.SplitAt), page.Sections.Skip(page.SplitAt) })
		{
			_out.Append("<div class=\"column\">\n");
			foreach (CWikiSection section in column)
			{
				_out.Append(section.Featured ? "<div class=\"box featured\"><h2>" : "<div class=\"box\"><h2>").Append(Escape(section.Heading)).Append(HintMark(section.Hint)).Append("</h2>\n");
				Blocks(section.Blocks, box: true);
				_out.Append("</div>\n");
			}
			_out.Append("</div>\n");
		}
		_out.Append("</div>\n");
	}

	/// <summary>The contents, open, each line leading to its heading: on a page of two sections and statistics or more.</summary>
	private void Contents(CWikiPage page)
	{
		if (page.Sections.Count(s => s.Heading.Length > 0) + page.Statistics.Count + page.Trivia.Count < 2)
		{
			return;
		}
		_out.Append("<nav class=\"toc\"><div class=\"toc-title\">").Append(Escape(_words.Text("WIKI_CONTENTS", "Contents"))).Append("</div>\n<ul>\n");
		int number = 0;
		for (int i = 0; i < page.Sections.Count; i++)
		{
			if (page.Sections[i].Heading.Length == 0)
			{
				continue;
			}
			ContentsLine((++number).ToString(CultureInfo.InvariantCulture), "s" + (i + 1), page.Sections[i].Heading);
			_out.Append("</li>\n");
		}
		if (page.Statistics.Count > 0)
		{
			string chapter = (page.Sections.Count + 1).ToString(CultureInfo.InvariantCulture);
			ContentsLine(chapter, "statistics", _words.Text("WIKI_SECTION_STATISTICS", "Statistics"));
			_out.Append("\n<ul>\n");
			for (int i = 0; i < page.Statistics.Count; i++)
			{
				ContentsLine($"{chapter}.{i + 1}", "t" + (i + 1), page.Statistics[i].Heading);
				_out.Append("</li>\n");
			}
			_out.Append("</ul></li>\n");
		}
		if (page.Trivia.Count > 0)
		{
			string chapter = (page.Sections.Count + (page.Statistics.Count > 0 ? 2 : 1)).ToString(CultureInfo.InvariantCulture);
			ContentsLine(chapter, "trivia", CWikiTrivia.Heading(_words));
			// Its sections with a heading, numbered among themselves; none of them, no list under the chapter's line.
			var headed = Enumerable.Range(0, page.Trivia.Count).Where(i => page.Trivia[i].Heading.Length > 0).ToList();
			if (headed.Count > 0)
			{
				_out.Append("\n<ul>\n");
				for (int n = 0; n < headed.Count; n++)
				{
					ContentsLine($"{chapter}.{n + 1}", "v" + (headed[n] + 1), page.Trivia[headed[n]].Heading);
					_out.Append("</li>\n");
				}
				_out.Append("</ul>");
			}
			_out.Append("</li>\n");
		}
		_out.Append("</ul></nav>\n");
	}

	private void ContentsLine(string number, string anchor, string heading) =>
		_out.Append("<li><a href=\"#").Append(anchor).Append("\"><span class=\"toc-number\">").Append(number).Append("</span>")
			.Append(Escape(heading)).Append("</a>");

	/// <summary>
	/// A "[?]" as a footnote's marker, as an encyclopedia's article writes one: raised, its text on hover and in the list
	/// of notes at the page's foot (<see cref="Hints"/>), which it links to and which links back; nothing for no hint.
	/// </summary>
	private string HintMark(string? hint)
	{
		if (hint is null)
		{
			return "";
		}
		_hints.Add(hint);
		string n = _hints.Count.ToString(CultureInfo.InvariantCulture);
		return "<sup class=\"hint\" id=\"hint-ref-" + n + "\"><a href=\"#hint-" + n + "\" title=\"" + Escape(hint) + "\">"
			+ Escape(_words.Text("WIKI_HINT_MARK", "[?]")) + "</a></sup>";
	}

	/// <summary>
	/// The texts behind the page's markers not yet listed, numbered, each linking back to its marker: under "Notes" before
	/// the categories, and after the player's own notes those their <c>{{note|…}}</c> made.
	/// </summary>
	private void Hints()
	{
		if (_hintsListed == _hints.Count)
		{
			return;
		}
		_out.Append(_hintsListed == 0 ? "<h2 id=\"notes\">" + Escape(_words.Text("WIKI_HINTS_HEADING", "Notes")) + "</h2>\n" : "")
			.Append("<ol class=\"hints\" start=\"").Append(_hintsListed + 1).Append("\">\n");
		for (int i = _hintsListed; i < _hints.Count; i++)
		{
			string n = (i + 1).ToString(CultureInfo.InvariantCulture);
			_out.Append("<li id=\"hint-").Append(n).Append("\"><a href=\"#hint-ref-").Append(n).Append("\">^</a> ").Append(Lines(_hints[i])).Append("</li>\n");
		}
		_out.Append("</ol>\n");
		_hintsListed = _hints.Count;
	}

	/// <summary>The list of notes, then the categories: the page's foot.</summary>
	private void Categories(CWikiPage page)
	{
		Hints();
		if (page.Categories.Count == 0)
		{
			return;
		}
		_out.Append("<div class=\"categories\">").Append(Escape(_words.Text("WIKI_CATEGORIES", "Categories: ")));
		Runs(page.Categories, prose: false);
		_out.Append("</div>\n");
	}

	private void Infobox(CWikiPage page)
	{
		_out.Append("<table class=\"infobox\">\n");
		if (page.InfoboxTitle.Length > 0)
		{
			_out.Append("<tr><th colspan=\"2\" class=\"infobox-title\">").Append(Escape(page.InfoboxTitle)).Append("</th></tr>\n");
		}
		if (page.InfoboxFlag is { } flag && Picture(FlagPath(flag)) is { } flagPicture)
		{
			_out.Append("<tr><td colspan=\"2\" class=\"infobox-image\"><img class=\"infobox-flag\" alt=\"\" src=\"").Append(flagPicture.Uri).Append("\"></td></tr>\n");
		}
		// Its own picture, else the one shown where it has none (a province's terrain).
		if (((page.Picture is { } path ? Picture(path) : null) ?? (page.PictureOr is { } other ? Picture(other) : null)) is { } picture)
		{
			_out.Append("<tr><td colspan=\"2\" class=\"infobox-image\">");
			if (page.PictureSymbol && picture.Width > 0 && picture.Height > 0)
			{
				// A counter's symbol without its frame: the middle of the picture, 120 wide, as the window shows it.
				double across = CCounterIcons.Right - CCounterIcons.Left, down = CCounterIcons.Bottom - CCounterIcons.Top;
				double width = 120, height = width * (picture.Height * down) / (picture.Width * across);
				double wholeWidth = width / across, wholeHeight = height / down;
				_out.Append(string.Create(CultureInfo.InvariantCulture,
					$"<span class=\"symbol\" style=\"width:{width:0.#}px;height:{height:0.#}px;background-image:url({picture.Uri});background-size:{wholeWidth:0.#}px {wholeHeight:0.#}px;background-position:{-CCounterIcons.Left * wholeWidth:0.#}px {-CCounterIcons.Top * wholeHeight:0.#}px\"></span>"));
			}
			else
			{
				_out.Append("<img class=\"infobox-picture\" alt=\"\" src=\"").Append(picture.Uri).Append("\">");
			}
			_out.Append("</td></tr>\n");
		}
		if (page.InfoboxMap is { Moments.Count: > 0 } map)
		{
			// The map under the picture, its caption under it, then the legend of its scene's own mode.
			CWikiMapStrip strip = CWikiMapStrip.Of(map);
			_out.Append("<tr><td colspan=\"2\" class=\"infobox-image\">");
			MapPicture(strip, strip.Frames[0]);
			_out.Append("<div class=\"infobox-caption\">").Append(Escape(strip.Frames[0].Caption)).Append("</div>");
			var legend = map.LegendIn(map.Mode ?? EWikiMapMode.Mixed, map.Moments[0]).ToList();
			if (legend.Count > 0)
			{
				_out.Append("<div class=\"legend\">");
				foreach ((CWikiMapShade shade, string label) in legend)
				{
					(byte r, byte g, byte b) = CWikiMapPainter.Colour(shade);
					_out.Append(string.Create(CultureInfo.InvariantCulture, $"<span class=\"swatch\" style=\"background:#{r:x2}{g:x2}{b:x2}\"></span>"))
						.Append(Escape(label)).Append(' ');
				}
				_out.Append("</div>");
			}
			_out.Append("</td></tr>\n");
		}
		foreach (CWikiInfoRow row in page.Infobox)
		{
			if (row.Band)
			{
				_out.Append("<tr><th colspan=\"2\" class=\"infobox-band\">").Append(Escape(row.Label)).Append("</th></tr>\n");
			}
			else if (row.Left is not null && row.Right is not { Count: > 0 })
			{
				_out.Append("<tr><td colspan=\"2\">");
				Runs(row.Left, prose: false);
				_out.Append("</td></tr>\n");
			}
			else if (row.Left is not null)
			{
				_out.Append("<tr><td class=\"infobox-half\">");
				Runs(row.Left, prose: false);
				_out.Append("</td><td class=\"infobox-half\">");
				Runs(row.Right!, prose: false);
				_out.Append("</td></tr>\n");
			}
			else
			{
				_out.Append("<tr><th class=\"infobox-label\">").Append(Escape(row.Label)).Append("</th><td>");
				if (row.Value is not null)
				{
					Runs(row.Value, prose: false);
				}
				_out.Append("</td></tr>\n");
			}
		}
		_out.Append("</table>\n");
	}

	/// <summary>A section's blocks in order; in a main page's box each paragraph links what it names, as the window does.</summary>
	private void Blocks(IEnumerable<CWikiBlock> blocks, bool box)
	{
		foreach (CWikiBlock block in blocks)
		{
			if (box)
			{
				_linked.Clear();
			}
			if (block.Subheading is not null)
			{
				_out.Append("<h4>").Append(Escape(block.Subheading)).Append(HintMark(block.Hint)).Append("</h4>\n");
			}
			else if (block.Hint is not null)
			{
				// A block with no subheading has its marker at its top right.
				_out.Append("<div class=\"hint-at\">").Append(HintMark(block.Hint)).Append("</div>\n");
			}
			if (block.Headline is { } headline)
			{
				// A paper's headline: the lead's as large as a section's heading, the others as a subheading.
				_out.Append(headline.Lead ? "<h3 class=\"headline\">" : "<h4 class=\"headline\">");
				Runs(headline.Runs, prose: false);
				_out.Append(headline.Lead ? "</h3>\n" : "</h4>\n");
			}
			if (block.Paragraph is not null)
			{
				_out.Append("<div class=\"p\">");
				Runs(block.Paragraph, prose: true);
				_out.Append("</div>\n");
			}
			if (block.Timeline is { } timeline)
			{
				Timeline(timeline);
			}
			if (block.List is { } list)
			{
				List(list);
			}
			if (block.Table is { } table)
			{
				Table(table);
			}
			if (block.Chart is { } chart)
			{
				Chart(chart);
			}
			if (block.Fold is { } fold)
			{
				_out.Append("<details class=\"fold\" open><summary>");
				if (fold.Link is { } link)
				{
					Link(link, Escape(fold.Label));
				}
				else
				{
					_out.Append(Escape(fold.Label));
				}
				if (fold.Count.Length > 0)
				{
					_out.Append(" <span class=\"muted count\">").Append(Escape(fold.Count)).Append("</span>");
				}
				_out.Append("</summary>\n<div class=\"fold-body\">\n");
				Blocks(fold.Blocks, box);
				_out.Append("</div></details>\n");
			}
			if (block.MapStrip is { } strip)
			{
				MapStrip(strip);
			}
			if (block.MapSlider is { Moments.Count: > 0 } slider)
			{
				// A page holds no slider: its last moment, as a strip of one.
				var last = new CWikiMapScene { View = slider.View, Mode = slider.Mode };
				last.Layers.AddRange(slider.Layers);
				last.Moments.Add(slider.Moments[^1]);
				last.Legend.AddRange(slider.Legend);
				last.Sides.AddRange(slider.Sides);
				foreach ((string tag, CWikiMapShade colour) in slider.Countries)
				{
					last.Countries[tag] = colour;
				}
				MapStrip(CWikiMapStrip.Of(last));
			}
			if (block.Rule)
			{
				_out.Append("<hr>\n");
			}
			if (block.Card is { } card)
			{
				Card(card, block.CardFooter ?? "");
			}
			if (block.Note is not null)
			{
				_out.Append("<div class=\"note\">").Append(Lines(block.Note)).Append("</div>\n");
			}
		}
	}

	/// <summary>
	/// A page's card in another page (<c>wiki.md</c>, section 8.1): its kind, its infobox, its lead's first sentence and its
	/// footer in a box, as the window paints a card.
	/// </summary>
	private void Card(CWikiPage page, string footer)
	{
		_out.Append("<div class=\"card\">\n");
		if (page.Kind.Length > 0)
		{
			_out.Append("<div class=\"kind\">").Append(Escape(page.Kind)).Append("</div>\n");
		}
		Infobox(page);
		_out.Append("<div class=\"p\">");
		Runs(CWikiCard.LeadSentence(page.Lead), prose: false);
		_out.Append("</div>\n<div class=\"card-footer\">").Append(Escape(footer)).Append("</div>\n</div>\n");
	}

	/// <summary>Every entry, the date blank where the entry before gave it; an event's text behind its title.</summary>
	private void Timeline(CWikiTimeline timeline)
	{
		_out.Append("<table class=\"timeline\">\n");
		string? last = null;
		foreach (CWikiEntry entry in timeline.Entries)
		{
			_out.Append("<tr><td class=\"when\">");
			if (entry.When != last)
			{
				if (entry.WhenLink is { } link)
				{
					Link(link, Escape(entry.When));
				}
				else
				{
					_out.Append(Escape(entry.When));
				}
			}
			last = entry.When;
			_out.Append("</td><td>");
			if (entry.Detail is { } detail)
			{
				_out.Append("<details class=\"event\"><summary>");
				Runs(entry.Runs, prose: false);
				_out.Append("</summary><div class=\"detail\">").Append(Lines(detail)).Append("</div></details>");
			}
			else
			{
				Runs(entry.Runs, prose: false);
			}
			_out.Append("</td></tr>\n");
		}
		_out.Append("</table>\n");
	}

	/// <summary>Every item: inline, one line of them with commas; else a bullet each.</summary>
	private void List(CWikiList list)
	{
		if (list.Inline)
		{
			_out.Append("<div class=\"p\">");
			for (int i = 0; i < list.Items.Count; i++)
			{
				if (i > 0)
				{
					_out.Append(", ");
				}
				Runs(list.Items[i], prose: false);
			}
			_out.Append("</div>\n");
			return;
		}
		if (list.Depths.Count == 0 && list.Numbers.Count == 0)
		{
			_out.Append("<ul>\n");
			foreach (List<CWikiRun> item in list.Items)
			{
				_out.Append("<li>");
				Runs(item, prose: false);
				_out.Append("</li>\n");
			}
			_out.Append("</ul>\n");
			return;
		}
		// A list of the player's notes: its items' depths and numbers as nested lists, each opened at its first item.
		var open = new Stack<string>();
		for (int i = 0; i < list.Items.Count; i++)
		{
			int depth = list.DepthOf(i);
			string kind = i < list.Numbers.Count && list.Numbers[i] ? "ol" : "ul";
			while (open.Count > depth + 1 || (open.Count == depth + 1 && open.Peek() != kind))
			{
				_out.Append("</li></").Append(open.Pop()).Append(">\n");
			}
			if (open.Count == depth + 1)
			{
				_out.Append("</li>\n");
			}
			while (open.Count < depth + 1)
			{
				string tag = open.Count == depth ? kind : "ul";
				_out.Append('<').Append(tag).Append(">\n");
				open.Push(tag);
				if (open.Count < depth + 1)
				{
					_out.Append("<li class=\"bare\">");
				}
			}
			_out.Append("<li>");
			Runs(list.Items[i], prose: false);
		}
		while (open.Count > 0)
		{
			_out.Append("</li></").Append(open.Pop()).Append(">\n");
		}
	}

	/// <summary>
	/// Every row, in the order the page made them, a total last; a figure's column at the right; none with no rows. A table
	/// with a gallery is written as its gallery, as the window draws it.
	/// </summary>
	private void Table(CWikiTable table)
	{
		if (table.Rows.Count == 0)
		{
			return;
		}
		if (table.Gallery is { } gallery)
		{
			_gallery.Write(_out, table, gallery);
			return;
		}
		_out.Append(table.Fit ? "<table class=\"wikitable\">\n" : "<table class=\"wikitable wide\">\n");
		if (table.Columns.Any(c => c.Header.Length > 0))
		{
			_out.Append("<thead><tr>");
			foreach ((string header, bool figure) in table.Columns)
			{
				_out.Append(figure ? "<th class=\"figure\">" : "<th>").Append(Escape(header)).Append("</th>");
			}
			_out.Append("</tr></thead>\n");
		}
		_out.Append("<tbody>\n");
		foreach (bool totals in new[] { false, true })
		{
			foreach ((List<List<CWikiRun>> cells, bool total) in table.Rows)
			{
				if (total != totals)
				{
					continue;
				}
				_out.Append(total ? "<tr class=\"total\">" : "<tr>");
				for (int i = 0; i < table.Columns.Count; i++)
				{
					List<CWikiRun> cell = i < cells.Count ? cells[i] : new List<CWikiRun>();
					if (table.Columns[i].Figure)
					{
						bool muted = !total && cell.Count > 0 && cell.All(r => r.Muted);
						_out.Append(muted ? "<td class=\"figure muted\">" : "<td class=\"figure\">")
							.Append(Escape(string.Concat(cell.Select(r => r.Text)))).Append(string.Concat(cell.Select(r => HintMark(r.Hint)))).Append("</td>");
					}
					else
					{
						_out.Append(table.Fit ? "<td class=\"fit\">" : "<td>");
						Runs(cell, prose: false);
						_out.Append("</td>");
					}
				}
				_out.Append("</tr>\n");
			}
		}
		_out.Append("</tbody></table>\n");
	}

	/// <summary>
	/// A map's frame painted, and where its moment has overlays, they over it as an SVG of the picture's size
	/// (<see cref="CWikiMapSvg"/>), the two in a box of the picture's: nothing where it paints none.
	/// </summary>
	private void MapPicture(CWikiMapStrip strip, CWikiMapFrame frame)
	{
		if (_mapFrame?.Invoke(strip, frame) is not { Length: > 0 } png)
		{
			return;
		}
		string image = "<img alt=\"\" src=\"data:image/png;base64," + Convert.ToBase64String(png) + "\">";
		string svg = strip.Scene is { } scene && frame.Moment is { } moment ? CWikiMapSvg.Overlay(scene, moment, MapWidth, MapHeight) : "";
		_out.Append(svg.Length == 0 ? image : "<div class=\"mapbox\">" + image + svg + "</div>");
	}

	/// <summary>
	/// A strip's frames, each with its caption, and the legend of its shades: one alone as a large picture, several as an
	/// encyclopedia's gallery - side by side in a row, two or three, whatever the window lays them out as (a slider, a
	/// switch), so that a saved page keeps every moment.
	/// </summary>
	private void MapStrip(CWikiMapStrip strip)
	{
		if (_mapFrame is null || strip.Frames.Count == 0)
		{
			return;
		}
		_out.Append(strip.Frames.Count switch
		{
			1 => "<div class=\"maps\">\n",
			3 => "<div class=\"maps gallery gallery-3\">\n",
			_ => "<div class=\"maps gallery\">\n",
		});
		// The legend of the mode the frames are painted in - a scene's, the mixed where it names none - as the window gives it.
		EWikiMapMode mode = strip.Mode ?? strip.Scene?.Mode ?? EWikiMapMode.Mixed;
		List<(CWikiMapShade Shade, string Label)> LegendOf(CWikiMapMoment? moment) => strip.Scene is { } scene
			? scene.LegendIn(mode, moment).ToList()
			: strip.Legend.Select(entry => (CWikiMapShade.Of(entry.Role), moment?.Label(entry.Role, entry.Label) ?? entry.Label)).ToList();
		void Legend(List<(CWikiMapShade Shade, string Label)> legend)
		{
			_out.Append("<div class=\"legend\">");
			foreach ((CWikiMapShade shade, string label) in legend)
			{
				(byte r, byte g, byte b) = CWikiMapPainter.Colour(shade);
				_out.Append(string.Create(CultureInfo.InvariantCulture, $"<span class=\"swatch\" style=\"background:#{r:x2}{g:x2}{b:x2}\"></span>"))
					.Append(Escape(label)).Append(' ');
			}
			_out.Append("</div>");
		}
		// A legend under each frame where its moments name the sides apart - a war's, as each side's leader changed.
		List<(CWikiMapShade Shade, string Label)> whole = LegendOf(null);
		bool each = whole.Count > 0 && strip.Frames.Any(frame => frame.Moment is { } moment
			&& !LegendOf(moment).Select(entry => entry.Label).SequenceEqual(whole.Select(entry => entry.Label)));
		foreach (CWikiMapFrame frame in strip.Frames)
		{
			_out.Append("<figure>");
			MapPicture(strip, frame);
			_out.Append("<figcaption>").Append(Escape(frame.Caption));
			if (each)
			{
				Legend(LegendOf(frame.Moment));
			}
			_out.Append("</figcaption></figure>\n");
		}
		if (whole.Count > 0 && !each)
		{
			Legend(whole);
			_out.Append('\n');
		}
		_out.Append("</div>\n");
	}

	/// <summary>
	/// A chart as a drawing, as the window draws it: laid out once (<see cref="CWikiChartLayout"/>) at the saved page's
	/// width and written as SVG, its figures on hover as the shapes' titles.
	/// </summary>
	private void Chart(CWikiChart chart)
	{
		if (!CWikiChartLayout.Drawable(chart))
		{
			return;
		}
		CWikiChartDrawing d = CWikiChartLayout.Lay(chart, CWikiChartLayout.PageWidth, _words);
		string svg = CWikiChartSvg.Write(d, chart.Unit, Colours);
		// A tree at its own width, which may be wider than the page: in a strip that scrolls across.
		_out.Append(chart.Style == EWikiChartStyle.Tree
			? "<div class=\"tree\">" + svg.Replace("<svg class=\"chart\"", string.Create(CultureInfo.InvariantCulture, $"<svg class=\"chart\" style=\"width:{d.Width:0}px;max-width:none\"")) + "</div>"
			: svg);
	}

	/// <summary>A sparkline in the text: a small drawing a word's size, its last point a red dot, what it is as its title.</summary>
	private void Spark(CWikiSpark spark)
	{
		double[] p = spark.Points();
		if (p.Length < 2)
		{
			return;
		}
		var c = CultureInfo.InvariantCulture;
		var points = new StringBuilder();
		for (int i = 0; i + 1 < p.Length; i += 2)
		{
			points.Append(string.Create(c, $"{p[i]:0.#},{p[i + 1]:0.#} "));
		}
		_out.Append(string.Create(c, $"<svg class=\"spark\" viewBox=\"-2 -1 {CWikiSpark.Width + 4} {CWikiSpark.Height + 2}\" width=\"{CWikiSpark.Width + 4}\" height=\"{CWikiSpark.Height + 2}\" role=\"img\"><title>"))
			.Append(Escape(spark.Tip)).Append("</title><polyline fill=\"none\" stroke=\"").Append(Colours.Base).Append("\" stroke-width=\"1.2\" points=\"").Append(points.ToString().TrimEnd())
			.Append(string.Create(c, $"\"/><circle r=\"2\" fill=\"{Colours.Sides[0]}\" cx=\"{p[^2]:0.#}\" cy=\"{p[^1]:0.#}\"/></svg>"));
	}

	/// <summary>
	/// Runs as text: a flag before a country's name where it is no running text, a country as its flag alone where it is
	/// asked for, words in bold, muted words greyed, a link coloured with its address on hover - in running text only the
	/// first time its page is named - and an entry with a longer text behind it a <c>&lt;details&gt;</c> that opens to it.
	/// </summary>
	private void Runs(IReadOnlyList<CWikiRun> runs, bool prose)
	{
		// A run's "[?]" is written after its words, as the next run begins or as the runs end.
		string? hint = null;
		foreach (CWikiRun run in runs)
		{
			_out.Append(HintMark(hint));
			hint = run.Hint;
			if (run.Spark is { } spark)
			{
				Spark(spark);
				continue;
			}
			if (run.FlagOnly && run.Flag is { } only && FlagClass(only) is { } onlyClass)
			{
				string tip = run.Link is { } onlyLink ? $"{run.Text} ({onlyLink})" : run.Text;
				_out.Append("<span class=\"flag ").Append(onlyClass).Append("\" role=\"img\" aria-label=\"").Append(Escape(run.Text))
					.Append("\" title=\"").Append(Escape(tip)).Append("\"></span>");
				continue;
			}
			if (run.Flag is { } flag && !prose && FlagClass(flag) is { } flagClass)
			{
				_out.Append("<span class=\"flag ").Append(flagClass).Append("\"></span>");
			}
			CWikiAddress? link = run.Link is { } named && (!prose || _linked.Add(named)) ? named : null;
			string text = Lines(run.Text);
			if (run.Broken is { } why)
			{
				// Markup of the player's notes that could not be read: as typed, in red, why on hover.
				_out.Append("<span class=\"broken\" title=\"").Append(Escape(why)).Append("\">").Append(text).Append("</span>");
				continue;
			}
			if (CWikiRun.IsWebAddress(run.Url))
			{
				// A web address outside the Wiki: a link the file's reader may follow, an http or https one alone.
				_out.Append("<a href=\"").Append(Escape(run.Url!)).Append("\" title=\"").Append(Escape(run.Url!)).Append("\">").Append(text).Append("</a>");
				continue;
			}
			if (run.Italic && link is null && run.Detail is null)
			{
				text = "<i>" + text + "</i>";
			}
			if (run.Detail is { } detail)
			{
				_out.Append("<details class=\"run\"><summary>");
				if (link is { } target)
				{
					Link(target, text);
				}
				else
				{
					_out.Append(text);
				}
				_out.Append("</summary><span class=\"detail\">").Append(Lines(detail)).Append("</span></details>");
				continue;
			}
			if (link is { } address)
			{
				Link(address, text);
			}
			else if (run.Bold)
			{
				_out.Append("<b>").Append(text).Append("</b>");
			}
			else if (run.Muted)
			{
				_out.Append("<span class=\"muted\">").Append(text).Append("</span>");
			}
			else
			{
				_out.Append(text);
			}
		}
		_out.Append(HintMark(hint));
	}

	/// <summary>A link to another page of the Wiki: coloured as one, its address its hover text; not followed, the page not being in the file.</summary>
	private void Link(CWikiAddress address, string escapedText) =>
		_out.Append("<span class=\"link\" title=\"").Append(Escape(address.ToString())).Append("\">").Append(escapedText).Append("</span>");

	/// <summary>The class a country's flag is drawn by, its picture given once in the style; null where it has no flag.</summary>
	private string? FlagClass(string tag)
	{
		if (_flagClasses.TryGetValue(tag, out string? kept))
		{
			return kept;
		}
		string? @class = null;
		if (Picture(FlagPath(tag)) is { } picture)
		{
			@class = PictureClass("f", picture.Uri);
		}
		_flagClasses[tag] = @class;
		return @class;
	}

	/// <summary>A picture's <c>data:</c> address given once in the style, under a class of <paramref name="prefix"/> and a number.</summary>
	private string PictureClass(string prefix, string uri)
	{
		string @class = prefix + _flagStyles.Count.ToString(CultureInfo.InvariantCulture);
		_flagStyles.Add((@class, uri));
		return @class;
	}

	/// <summary>A picture as a <c>data:</c> address and its size in pixels, asked for once; null where there is none.</summary>
	private (string Uri, int Width, int Height)? Picture(string path)
	{
		if (_pictures.TryGetValue(path, out var kept))
		{
			return kept;
		}
		(string, int, int)? picture = null;
		if (_picture(path) is { Length: > 0 } png)
		{
			(int width, int height) = PngSize(png);
			picture = ("data:image/png;base64," + Convert.ToBase64String(png), width, height);
		}
		_pictures[path] = picture;
		return picture;
	}

	/// <summary>A PNG's width and height, from its header; nought where it is no PNG.</summary>
	public static (int Width, int Height) PngSize(byte[] png)
	{
		if (png.Length < 24 || png[0] != 0x89 || png[1] != (byte)'P' || png[2] != (byte)'N' || png[3] != (byte)'G')
		{
			return (0, 0);
		}
		static int At(byte[] b, int i) => (b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3];
		return (At(png, 16), At(png, 20));
	}

	/// <summary>
	/// An encyclopedia's article's look: a page in a box, serif headings over a rule, a boxed infobox and tables - every
	/// colour a custom property of <see cref="CWikiHtmlColours.Root"/>, written before it.
	/// </summary>
	private const string Style = """
		*{-webkit-print-color-adjust:exact;print-color-adjust:exact}
		body{margin:0;background:var(--surround);color:var(--text);font-family:"Liberation Sans",Arial,"Helvetica Neue",Helvetica,sans-serif;font-size:15px;line-height:1.6}
		.page{max-width:1120px;margin:0 auto;background:var(--page);padding:18px 32px 28px;border:1px solid var(--faint);border-top:0;overflow:hidden}
		.kind{color:var(--muted);font-size:13px}
		h1{font-family:"Linux Libertine","Georgia","Times New Roman",serif;font-weight:normal;font-size:1.9em;line-height:1.3;margin:0;padding-bottom:2px;border-bottom:1px solid var(--border)}
		.title-flag{height:.8em;margin-right:.35em;border:1px solid var(--flag-edge);vertical-align:baseline}
		.from{color:var(--muted);font-size:13px;margin:6px 0 14px}
		.hatnote{color:var(--muted);font-style:italic;padding-left:1.6em;margin-bottom:.5em}
		.revision{text-align:center;font-size:13px;margin:0 0 14px}
		h2{font-family:"Linux Libertine","Georgia","Times New Roman",serif;font-weight:normal;font-size:1.5em;line-height:1.3;margin:1em 0 .25em;padding-bottom:2px;border-bottom:1px solid var(--border);overflow:hidden}
		h3{font-size:1.15em;font-weight:bold;margin:.9em 0 .2em}
		h4{font-size:1em;font-weight:bold;margin:.7em 0 .1em;color:var(--heading)}
		.p{margin:.4em 0 .6em}
		.link{color:var(--link)}
		.muted{color:var(--quiet)}
		.broken{color:var(--broken)}
		hr{border:0;border-top:1px solid var(--border);margin:.8em 0}
		.card{display:inline-block;width:24em;border:1px solid var(--border);background:var(--page);padding:.6em .8em;margin:.4em 0;overflow:hidden}
		.card .infobox{float:none;width:auto;margin:.3em 0}
		.card-footer{color:var(--quiet);font-size:85%;border-top:1px solid var(--faint);margin-top:.4em;padding-top:.2em}
		li.bare{list-style:none}
		.note{color:var(--muted);font-size:90%;margin:.1em 0 .8em}
		sup.hint{font-size:75%;font-family:"Liberation Sans",Arial,sans-serif;font-weight:normal;line-height:1;margin-left:.15em}
		sup.hint a{color:var(--link);text-decoration:none}
		.hint-at{text-align:right;line-height:1;margin-bottom:-.2em}
		ol.hints{font-size:90%;color:var(--text)}
		ol.hints a{color:var(--link);text-decoration:none;margin-right:.3em}
		.flag{display:inline-block;width:22px;height:15px;margin-right:4px;vertical-align:-2px;background-size:100% 100%;border:1px solid var(--flag-edge);box-sizing:border-box}
		.infobox{float:right;clear:right;width:22em;margin:.3em 0 1em 1.4em;border:1px solid var(--border);background:var(--box);font-size:88%;line-height:1.5;border-spacing:3px;padding:.2em}
		.infobox th,.infobox td{vertical-align:top;padding:.15em .3em;text-align:left}
		.infobox .infobox-title{font-size:125%;font-weight:bold;text-align:center;padding:.2em;color:var(--heading);background:var(--title-band)}
		.infobox .infobox-band{background:var(--band);color:var(--heading);text-align:center}
		.infobox .infobox-label{width:38%;padding-right:.6em;color:var(--heading)}
		.infobox .infobox-half{width:50%}
		.infobox .infobox-image{text-align:center;padding:.4em}
		.infobox-flag{width:138px;border:1px solid var(--flag-edge)}
		.infobox-picture{max-width:100%;height:150px}
		.infobox .infobox-image>img:not([class]),.infobox .infobox-image>.mapbox{width:0;min-width:100%}
		.symbol{display:inline-block;background-repeat:no-repeat}
		.toc{display:table;border:1px solid var(--border);background:var(--box);padding:7px 18px 7px 12px;font-size:95%;margin:.8em 0 .6em}
		.toc-title{font-weight:bold;text-align:center;margin-bottom:.2em}
		.toc ul{list-style:none;margin:0;padding:0}
		.toc ul ul{margin-left:2em}
		.toc a{color:var(--link);text-decoration:none}
		.toc-number{color:var(--text);padding-right:.6em}
		table.wikitable{background:var(--box);border:1px solid var(--border);border-collapse:collapse;margin:.5em 0 1em;font-size:93%}
		table.wikitable.wide{width:auto;min-width:50%}
		.wikitable th,.wikitable td{border:1px solid var(--border);padding:.2em .5em;vertical-align:top}
		.wikitable th{background:var(--th);text-align:center}
		.wikitable tr:nth-child(even) td{background:var(--stripe)}
		.wikitable .figure{text-align:right;white-space:nowrap}
		.wikitable td.fit{white-space:nowrap}
		.wikitable tr.total td{font-weight:bold;background:var(--total);color:var(--heading)}
		table.timeline{border-collapse:collapse;margin:.3em 0 .7em}
		.timeline td{vertical-align:top;padding:0 .9em .1em 0}
		.timeline td.when{color:var(--muted);white-space:nowrap;min-width:7.5em}
		details.fold{margin:.4em 0}
		details.fold>summary{font-weight:bold;cursor:pointer;color:var(--heading)}
		details.fold>summary::marker{color:var(--mark)}
		details.fold>summary .count{font-weight:normal}
		.fold-body{margin-left:1.1em}
		details.event>summary{cursor:pointer}
		details.run{display:inline}
		details.run>summary{display:inline;cursor:pointer}
		details.run>summary::before{content:"\25B8\00A0";color:var(--mark)}
		details.run[open]>summary::before{content:"\25BE\00A0"}
		.detail{display:block;color:var(--muted);border-left:2px solid var(--flag-edge);padding-left:.6em;margin:.2em 0 .4em .2em}
		.maps{clear:both;margin:1em 0}
		.maps figure{width:80%;margin:0 auto 1em;text-align:center}
		.maps img{width:100%;border:1px solid var(--border);display:block}
		.maps figcaption{color:var(--muted);font-size:90%;margin-top:.2em}
		.maps.gallery{display:flex;flex-wrap:wrap;gap:.5em;justify-content:center}
		.maps.gallery figure{flex:0 0 calc(50% - .5em);margin:0;padding:4px;box-sizing:border-box;background:var(--box);border:1px solid var(--faint)}
		.maps.gallery-3 figure{flex-basis:calc(33.3% - .5em)}
		.maps.gallery figcaption{text-align:left;font-size:85%}
		.maps.gallery .legend{flex-basis:100%}
		.mapbox{position:relative}
		.mapbox img{width:100%;display:block;border:1px solid var(--border);box-sizing:border-box}
		.mapbox svg{position:absolute;left:0;top:0;width:100%;height:100%}
		.infobox-caption{color:var(--muted);font-size:90%;text-align:left;margin-top:.2em}
		.legend{text-align:center;color:var(--muted);font-size:90%}
		.swatch{display:inline-block;width:.8em;height:.8em;border:1px solid var(--border);margin:0 .3em 0 .9em;vertical-align:-1px}
		svg.chart{display:block;width:100%;max-width:760px;height:auto;margin:.4em 0 .2em;font-family:inherit;overflow:visible}
		div.tree{overflow-x:auto;max-width:100%}
		svg.spark{display:inline-block;vertical-align:-2px;margin:0 .15em}
		svg.chart .label,svg.chart .unit{paint-order:stroke;stroke:var(--page);stroke-width:3px;stroke-linejoin:round}
		svg.chart .name{font-size:11px}
		svg.chart .grid{stroke:var(--grid);stroke-width:1}
		svg.chart .base{stroke:var(--base);stroke-width:1}
		svg.chart text{font-size:12px}
		svg.chart .axis{fill:var(--quiet)}
		svg.chart .unit{fill:var(--text)}
		.front{display:grid;grid-template-columns:58fr 42fr;gap:14px;align-items:start}
		.box{border:1px solid var(--front-edge);background:var(--front);padding:0 .9em .5em;margin-bottom:14px}
		.box h2{font-family:inherit;font-weight:bold;font-size:1.05em;background:var(--front-band);color:var(--front-ink);margin:0 -.9em .4em;padding:.25em .9em;border-bottom:1px solid var(--front-edge)}
		.box.featured{border-color:var(--featured-edge);background:var(--featured)}
		.box.featured h2{background:var(--featured-band);color:var(--featured-ink);border-bottom-color:var(--featured-edge)}
		.categories{clear:both;border:1px solid var(--border);background:var(--box);padding:5px 8px;margin-top:1.6em;font-size:90%;text-align:right}
		.talk{margin-top:1.6em;padding:.4em 1em .6em;border:1px solid var(--border);background:var(--talk)}
		.saved{clear:both;color:var(--quiet);font-size:80%;margin-top:.8em}
		@media screen and (max-width:760px){.infobox{float:none;margin:0 auto 1em}.front{grid-template-columns:1fr}}
		@media print{body{background:var(--page)}.page{border:0;max-width:none;padding:0}}

		""";

	/// <summary>
	/// The player's own notes on the page, written after everything of the Wiki's and before the line it was saved on, in a
	/// box of their own headed as the player's (<c>docs/mechanics/wiki.md</c>, section 8); null for none.
	/// </summary>
	public CWikiSection? Talk { get; set; }

	private void WriteTalk()
	{
		if (Talk is not { } talk)
		{
			return;
		}
		_out.Append("<div class=\"talk\">\n")
			.Append("<h2 id=\"talk\">").Append(Escape(talk.Heading)).Append("</h2>\n");
		_linked.Clear();
		Blocks(talk.Blocks, box: false);
		// The player's own "[?]" listed in their box, after the Wiki's.
		Hints();
		_out.Append("</div>\n");
	}
}
