using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using OpenHOI3.Sim.Notes;

namespace OpenHOI3.Interface.Wiki.Notes;

/// <summary>
/// A page of the player's notes read from its markup (<c>docs/mechanics/wiki.md</c>, section 8.1) into the page model
/// every page of the Wiki's is drawn from: a line a paragraph, headings, bold and italic, links, lists, tables, rules and
/// templates. What cannot be read is shown as typed, in red, with why - never guessed, never thrown. One a page made.
/// </summary>
public sealed class CWikiText
{
	/// <summary>How many steps in a list's item may stand: <c>***</c> the deepest.</summary>
	public const int DeepestList = 3;

	private readonly CWikiTextSource _source;
	private readonly CWikiWords _w;
	private readonly CWikiTemplates _templates;

	private readonly List<CWikiRun> _lead = new();
	private readonly List<CWikiSection> _sections = new();
	private CWikiSection? _section;
	private CWikiList? _list;
	private CWikiPage? _infobox;
	private readonly List<string> _categories = new();

	/// <summary>The player's articles' names, the longest first, which a bare <c>wiki://note/</c> address takes whole.</summary>
	private readonly List<string> _names;

	private CWikiText(CWikiTextSource source)
	{
		_source = source;
		_w = source.Words;
		_templates = new CWikiTemplates(source);
		_names = source.Notes?.All().Where(n => n.Article).Select(n => n.Title).OrderByDescending(n => n.Length).ToList() ?? new List<string>();
	}

	/// <summary>
	/// The page a text makes: <paramref name="address"/>, its title, its kind over the title and the line under it, then what
	/// its markup says - its lead, sections, infobox - and its categories of the player's as links at its foot.
	/// </summary>
	public static CWikiPage Build(CWikiAddress address, string title, string kind, List<CWikiRun> from, string text, CWikiTextSource source)
	{
		var reader = new CWikiText(source);
		reader.Read(text);
		CWikiPage? box = reader._infobox;
		var page = new CWikiPage(address, title)
		{
			Kind = kind,
			From = from,
			InfoboxTitle = box?.InfoboxTitle ?? "",
			InfoboxFlag = box?.InfoboxFlag,
			Picture = box?.Picture,
			PictureOr = box?.PictureOr,
			PictureSymbol = box?.PictureSymbol ?? false,
			MapProvince = box?.MapProvince ?? 0,
		};
		if (box is not null)
		{
			page.Infobox.AddRange(box.Infobox);
			page.InfoboxMap = box.InfoboxMap;
		}
		page.Lead.AddRange(reader._lead);
		page.Sections.AddRange(reader._sections);
		return page;
	}

	/// <summary>Whether a page made from markup says nothing: no lead, no section, no infobox.</summary>
	public static bool Empty(CWikiPage page) => page.Lead.Count == 0 && page.Sections.Count == 0 && !page.HasInfobox;

	/// <summary>
	/// A category's link. Its name and words stop at a line's end and at a <c>[</c>, so that a try from an unclosed link
	/// ends at the next one: a line of thousands of <c>[[Category:x</c> is read in its length's time, not its square's.
	/// </summary>
	private static readonly Regex CategoryLink = new(@"\[\[\s*[Cc]ategory\s*:([^\]|\[\r\n]+)(?:\|[^\]\[\r\n]*)?\]\]", RegexOptions.Compiled);

	/// <summary>The categories of the player's a text puts its page in, <c>[[Category:Name]]</c>, each once, case aside, in order.</summary>
	public static List<string> Categories(string text) => CategoryLink.Matches(text).Select(m => m.Groups[1].Value.Trim())
		.Where(name => name.Length > 0).DistinctBy(name => name.ToLowerInvariant()).ToList();

	// ---- The lines -------------------------------------------------------------------------------------------------

	/// <summary>
	/// A line's marks of a heading, counted by hand - the run of <c>=</c> it begins with, the run it ends with, the words
	/// between - or null where it is none: a line that does not end in <c>=</c>, or a lone <c>=</c>. A line of nothing but
	/// marks has one at its end and the rest at its start. (A pattern tried every split of a long run of marks that did
	/// not end in one: a line of 60,000 never finished.)
	/// </summary>
	private static (int Open, string Words, int Close)? HeadingMarks(string trimmed)
	{
		int open = 0;
		while (open < trimmed.Length && trimmed[open] == '=')
		{
			open++;
		}
		if (open == trimmed.Length)
		{
			return open >= 2 ? (open - 1, "", 1) : null;
		}
		int close = 0;
		while (trimmed[^(close + 1)] == '=')
		{
			close++;
		}
		return close == 0 ? null : (open, trimmed[open..^close].Trim(), close);
	}

	private void Read(string text)
	{
		string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
		for (int i = 0; i < lines.Length; i++)
		{
			string line = lines[i].TrimEnd();
			string trimmed = line.TrimStart();
			if (trimmed.Length == 0)
			{
				_list = null;
				continue;
			}
			if (trimmed[0] is '*' or '#')
			{
				ListItem(trimmed);
				continue;
			}
			_list = null;
			if (trimmed.StartsWith("{|", StringComparison.Ordinal))
			{
				i = Table(lines, i);
				continue;
			}
			if (Regex.IsMatch(trimmed, @"^-{4,}$"))
			{
				Emit(new CWikiBlock { Rule = true });
				continue;
			}
			if (trimmed[0] == '=' && HeadingMarks(trimmed) is { } heading)
			{
				Heading(trimmed, heading.Open, heading.Words, heading.Close);
				continue;
			}
			Paragraph(Inline(trimmed));
		}
	}

	/// <summary>
	/// A heading: <c>==</c> a section, <c>===</c> a subheading, <c>====</c> a bold line; its marks the same count on both
	/// sides. Any other is shown as typed, in red.
	/// </summary>
	private void Heading(string typed, int level, string between, int close)
	{
		string words = level == close && level is >= 2 and <= 4 ? PlainOf(Inline(between)) : "";
		if (words.Length == 0)
		{
			Paragraph(new List<object> { CWikiRun.Raw(typed, _w.Text("WIKI_TEXT_BAD_HEADING", "A heading is == Heading ==, === Heading === or ==== Heading ====.")) });
			return;
		}
		switch (level)
		{
			case 2:
				_section = new CWikiSection(words);
				_sections.Add(_section);
				break;
			case 3:
				Emit(new CWikiBlock { Subheading = words });
				break;
			default:
				Emit(new CWikiBlock { Paragraph = new List<CWikiRun> { new(words, Bold: true) } });
				break;
		}
	}

	/// <summary>The plain words of a line read: its runs' text, a picture's none.</summary>
	private static string PlainOf(List<object> pieces) => string.Concat(pieces.OfType<CWikiRun>().Select(r => r.Text)).Trim();

	/// <summary>A line's pieces in order: runs in paragraphs between them, a picture a block of its own.</summary>
	private void Paragraph(List<object> pieces)
	{
		var runs = new List<CWikiRun>();
		void Flush()
		{
			if (runs.Any(r => r.Text.Trim().Length > 0 || r.Spark is not null))
			{
				if (_section is null)
				{
					if (_lead.Count > 0)
					{
						_lead.Add(CWikiRun.Plain("\n"));
					}
					_lead.AddRange(runs);
				}
				else
				{
					Current().Blocks.Add(new CWikiBlock { Paragraph = runs.ToList() });
				}
			}
			runs.Clear();
		}
		foreach (object piece in pieces)
		{
			if (piece is CWikiRun run)
			{
				runs.Add(run);
			}
			else if (piece is CWikiBlock block)
			{
				Flush();
				Emit(block);
			}
		}
		Flush();
	}

	/// <summary>A block in the section under way: one with no heading opened before the first heading, the lead closed.</summary>
	private void Emit(CWikiBlock block) => Current().Blocks.Add(block);

	private CWikiSection Current()
	{
		if (_section is null)
		{
			_section = new CWikiSection("");
			_sections.Add(_section);
		}
		return _section;
	}

	/// <summary>A list's item: its marks' count its depth, the last whether it is numbered; one list of the lines that follow.</summary>
	private void ListItem(string trimmed)
	{
		int marks = 0;
		while (marks < trimmed.Length && trimmed[marks] is '*' or '#')
		{
			marks++;
		}
		bool numbered = trimmed[marks - 1] == '#';
		var runs = new List<CWikiRun>();
		if (marks > DeepestList)
		{
			runs.Add(CWikiRun.Raw(trimmed[..marks], _w.Text("WIKI_TEXT_DEEP_LIST", "A list goes three steps in at most.")));
		}
		foreach (object piece in Inline(trimmed[marks..].TrimStart()))
		{
			runs.Add(piece as CWikiRun ?? CWikiRun.Raw(Typed((CWikiBlock)piece), _w.Text("WIKI_TEXT_PICTURE_IN_LIST", "A map, a chart or a card stands on a line of its own, not in a list.")));
		}
		if (_list is null)
		{
			_list = new CWikiList();
			Emit(new CWikiBlock { List = _list });
		}
		_list.Items.Add(runs);
		_list.Depths.Add(Math.Min(marks, DeepestList) - 1);
		_list.Numbers.Add(numbered);
	}

	/// <summary>What a picture was written as, where it may not stand.</summary>
	private string Typed(CWikiBlock block) => block.MapStrip is not null ? "{{map}}" : block.Chart is not null ? "{{chart}}" : "{{card}}";

	// ---- Tables ----------------------------------------------------------------------------------------------------

	/// <summary>A table from the line that opens it to the one that closes it, or the text's end: the line it ended on.</summary>
	private int Table(string[] lines, int start)
	{
		bool sortable = lines[start].Contains("sortable", StringComparison.OrdinalIgnoreCase);
		string? caption = null;
		var rows = new List<(List<string> Cells, bool Headings)>();
		(List<string> Cells, bool Headings)? row = null;
		// The lines that go on with a cell, gathered and put in it once the next line is not one of them: a cell grown a
		// line at a time took the square of its length.
		StringBuilder? more = null;
		void Close()
		{
			if (more is not null && row is { } growing)
			{
				growing.Cells[^1] += more.ToString();
			}
			more = null;
		}
		int i = start + 1;
		for (; i < lines.Length; i++)
		{
			string line = lines[i].Trim();
			if (line.Length > 0 && !line.StartsWith('!') && !line.StartsWith('|') && row is { Cells.Count: > 0 })
			{
				// A line that begins no cell goes on with the cell before.
				(more ??= new StringBuilder()).Append(' ').Append(line);
				continue;
			}
			Close();
			if (line.StartsWith("|}", StringComparison.Ordinal))
			{
				break;
			}
			if (line.StartsWith("|+", StringComparison.Ordinal))
			{
				caption = line[2..].Trim();
			}
			else if (line.StartsWith("|-", StringComparison.Ordinal))
			{
				row = null;
			}
			else if (line.StartsWith('!') || line.StartsWith('|'))
			{
				bool headings = line[0] == '!';
				if (row is null)
				{
					row = (new List<string>(), headings);
					rows.Add(row.Value);
				}
				else if (!headings)
				{
					rows[^1] = row.Value with { Headings = false };
					row = rows[^1];
				}
				row.Value.Cells.AddRange(Cells(line[1..], headings));
			}
		}
		Close();
		// A row's cells past the most a table has are no columns: shown after it as typed, in red.
		var past = new List<string>();
		foreach ((List<string> Cells, bool Headings) r in rows.Where(r => r.Cells.Count > CWikiTable.MostColumns))
		{
			string mark = r.Headings ? "!!" : "||";
			past.Add(mark + " " + string.Join(" " + mark + " ", r.Cells.Skip(CWikiTable.MostColumns).Select(c => c.Trim())));
			r.Cells.RemoveRange(CWikiTable.MostColumns, r.Cells.Count - CWikiTable.MostColumns);
		}
		int columns = rows.Count == 0 ? 0 : rows.Max(r => r.Cells.Count);
		if (columns == 0)
		{
			return i;
		}
		var table = new CWikiTable { Fit = true, Sortable = sortable };
		bool headed = rows[0].Headings;
		var body = headed ? rows.Skip(1).ToList() : rows;
		var cells = body.Select(r => Enumerable.Range(0, columns).Select(c => c < r.Cells.Count ? r.Cells[c].Trim() : "").ToList()).ToList();
		var figures = Enumerable.Range(0, columns).Select(c => cells.Any(r => r[c].Length > 0) && cells.All(r => r[c].Length == 0 || Number(r[c]) is not null)).ToList();
		for (int c = 0; c < columns; c++)
		{
			string header = headed && c < rows[0].Cells.Count ? PlainOf(Inline(rows[0].Cells[c].Trim())) : "";
			table.Columns.Add((header, figures[c]));
		}
		foreach (List<string> r in cells)
		{
			// A cell made up to the row's width says nothing, and is not read.
			table.Rows.Add((r.Select(text => text.Length == 0 ? new List<CWikiRun>() : CellRuns(text)).ToList(), false));
			if (sortable)
			{
				table.Keys.Add(r.Select((text, c) => figures[c] ? (IComparable)(Number(text) ?? decimal.MinValue) : CWiki.Fold(text)).ToArray());
			}
		}
		Emit(new CWikiBlock { Table = table, Note = caption is null ? null : PlainOf(Inline(caption)) });
		if (past.Count > 0)
		{
			Paragraph(new List<object> { CWikiRun.Raw(string.Join(" ", past), _w.Text("WIKI_TEXT_WIDE_TABLE", "A table has at most $N$ columns: the cells past them are not shown in it.",
				("N", CWikiTable.MostColumns.ToString(CultureInfo.InvariantCulture)))) });
		}
		return i;
	}

	/// <summary>A table line's cells, apart by <c>||</c> - or <c>!!</c> on a line of headings - not inside a link or template.</summary>
	private static IEnumerable<string> Cells(string line, bool headings)
	{
		var cells = new List<string>();
		int depth = 0, start = 0;
		for (int i = 0; i + 1 < line.Length; i++)
		{
			char c = line[i], d = line[i + 1];
			if ((c == '[' && d == '[') || (c == '{' && d == '{'))
			{
				depth++;
				i++;
			}
			else if (depth > 0 && ((c == ']' && d == ']') || (c == '}' && d == '}')))
			{
				depth--;
				i++;
			}
			else if (depth == 0 && ((c == '|' && d == '|') || (headings && c == '!' && d == '!')))
			{
				cells.Add(line[start..i]);
				start = i + 2;
				i++;
			}
		}
		cells.Add(line[start..]);
		return cells;
	}

	/// <summary>A cell's runs: a picture in it is shown as typed, in red.</summary>
	private List<CWikiRun> CellRuns(string text) => Inline(text).Select(piece => piece as CWikiRun
		?? CWikiRun.Raw(Typed((CWikiBlock)piece), _w.Text("WIKI_TEXT_PICTURE_IN_TABLE", "A map, a chart or a card stands on a line of its own, not in a table."))).ToList();

	/// <summary>A cell's text as a figure - digits with commas, a sign, a point, a per cent - or null where it is words.</summary>
	private static decimal? Number(string text)
	{
		string t = text.Trim().Replace(",", "", StringComparison.Ordinal).Replace('−', '-').TrimEnd('%').Trim();
		return Regex.IsMatch(t, @"^[-+]?\d+(\.\d+)?$") && decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value) ? value : null;
	}

	// ---- A line's words ----------------------------------------------------------------------------------------------

	/// <summary>A run of apostrophes in a line: where, how many are words before its marks, and what it turns on or off.</summary>
	private sealed record Quote(int At, int Length, int Literal, bool Italic, bool Bold)
	{
		public bool ItalicBroken { get; set; }
		public bool BoldBroken { get; set; }
	}

	/// <summary>
	/// A line's pieces: its runs - plain, bold, italic, links - and the blocks its templates stand for, in order. A mark that
	/// is never closed on the line, a link or a template never closed, is shown as typed, in red.
	/// </summary>
	private List<object> Inline(string line)
	{
		var pieces = new List<object>();
		var quotes = Quotes(line);
		// The next run of apostrophes not yet passed: they are in the line's order, so a step past each is all the looking.
		int nextQuote = 0;
		bool bold = false, italic = false;
		var plain = new StringBuilder();
		void Flush()
		{
			if (plain.Length > 0)
			{
				pieces.Add(new CWikiRun(plain.ToString(), Bold: bold) { Italic = italic });
				plain.Clear();
			}
		}
		int i = 0;
		while (i < line.Length)
		{
			if (Starts(line, i, "[["))
			{
				Flush();
				int end = line.IndexOf("]]", i + 2, StringComparison.Ordinal);
				if (end < 0)
				{
					pieces.Add(CWikiRun.Raw(line[i..], _w.Text("WIKI_TEXT_OPEN_LINK", "A link is closed by ]].")));
					return pieces;
				}
				if (Link(line[i..(end + 2)], line[(i + 2)..end]) is { } link)
				{
					pieces.Add(link);
				}
				i = end + 2;
				continue;
			}
			if (Starts(line, i, "{{"))
			{
				Flush();
				int end = Closing(line, i);
				if (end < 0)
				{
					pieces.Add(CWikiRun.Raw(line[i..], _w.Text("WIKI_TEXT_OPEN_TEMPLATE", "A template is closed by }}.")));
					return pieces;
				}
				(List<CWikiRun>? runs, CWikiBlock? block, CWikiPage? infobox) = _templates.Expand(line[i..end]);
				if (infobox is not null)
				{
					if (_infobox is null)
					{
						_infobox = infobox;
					}
					else
					{
						pieces.Add(CWikiRun.Raw(line[i..end], _w.Text("WIKI_TEXT_ONE_INFOBOX", "A page has one infobox: the first is shown.")));
					}
				}
				else if (block is not null)
				{
					pieces.Add(block);
				}
				else if (runs is not null)
				{
					pieces.AddRange(runs.Select(r => r.Broken is null && r.Link is null ? r with { Bold = r.Bold || bold, Italic = r.Italic || italic } : r));
				}
				i = end;
				continue;
			}
			while (nextQuote < quotes.Count && quotes[nextQuote].At < i)
			{
				nextQuote++;
			}
			if (nextQuote < quotes.Count && quotes[nextQuote].At == i)
			{
				Quote quote = quotes[nextQuote];
				Flush();
				if (quote.Literal > 0)
				{
					plain.Append('\'', quote.Literal);
					Flush();
				}
				// The marks: closed in the line, they turn bold and italic on or off; else shown as typed, in red.
				string why = _w.Text("WIKI_TEXT_OPEN_QUOTES", "Bold is '''written so''' and italic ''so'', each closed on its line.");
				if (quote.Bold)
				{
					if (quote.BoldBroken)
					{
						pieces.Add(CWikiRun.Raw("'''", why));
					}
					else
					{
						bold = !bold;
					}
				}
				if (quote.Italic)
				{
					if (quote.ItalicBroken)
					{
						pieces.Add(CWikiRun.Raw("''", why));
					}
					else
					{
						italic = !italic;
					}
				}
				i = quote.At + quote.Length;
				continue;
			}
			// A bare address that begins a word is a link, as the plain notes had it; one to no page red, as in [[...]].
			if (Starts(line, i, CWikiAddress.Scheme) && (i == 0 || char.IsWhiteSpace(line[i - 1]) || line[i - 1] is '(' or '"' or '“'))
			{
				int end = CWikiNotes.AddressEnd(line, i, _names);
				if (end > i && CWikiAddress.Parse(line[i..end]) is { } bare)
				{
					Flush();
					pieces.Add(Missing(bare) is { } why ? CWikiRun.Raw(line[i..end], why) : new CWikiRun(line[i..end], bare));
					i = end;
					continue;
				}
			}
			plain.Append(line[i]);
			i++;
		}
		Flush();
		return pieces;
	}

	private static bool Starts(string line, int at, string what) => string.CompareOrdinal(line, at, what, 0, what.Length) == 0;

	/// <summary>Where a template that opens at <paramref name="start"/> closes - just after its <c>}}</c> - or -1.</summary>
	private static int Closing(string line, int start)
	{
		int depth = 0;
		for (int i = start; i + 1 < line.Length; i++)
		{
			if (line[i] == '{' && line[i + 1] == '{')
			{
				depth++;
				i++;
			}
			else if (line[i] == '}' && line[i + 1] == '}')
			{
				depth--;
				i++;
				if (depth == 0)
				{
					return i + 1;
				}
			}
		}
		return -1;
	}

	/// <summary>
	/// The runs of apostrophes of a line that are marks, outside links and templates: two italic, three bold, five both,
	/// four bold after an apostrophe, more both after the rest - and the last of a kind left open, shown as typed.
	/// </summary>
	private static List<Quote> Quotes(string line)
	{
		var quotes = new List<Quote>();
		int depth = 0;
		for (int i = 0; i < line.Length; i++)
		{
			if (i + 1 < line.Length && ((line[i] == '[' && line[i + 1] == '[') || (line[i] == '{' && line[i + 1] == '{')))
			{
				depth++;
				i++;
				continue;
			}
			if (i + 1 < line.Length && depth > 0 && ((line[i] == ']' && line[i + 1] == ']') || (line[i] == '}' && line[i + 1] == '}')))
			{
				depth--;
				i++;
				continue;
			}
			if (depth > 0 || line[i] != '\'')
			{
				continue;
			}
			int length = 0;
			while (i + length < line.Length && line[i + length] == '\'')
			{
				length++;
			}
			if (length >= 2)
			{
				quotes.Add(length switch
				{
					2 => new Quote(i, 2, 0, Italic: true, Bold: false),
					3 => new Quote(i, 3, 0, Italic: false, Bold: true),
					4 => new Quote(i, 4, 1, Italic: false, Bold: true),
					_ => new Quote(i, length, length - 5, Italic: true, Bold: true),
				});
			}
			i += length - 1;
		}
		if (quotes.Count(q => q.Italic) % 2 == 1)
		{
			quotes.Last(q => q.Italic).ItalicBroken = true;
		}
		if (quotes.Count(q => q.Bold) % 2 == 1)
		{
			quotes.Last(q => q.Bold).BoldBroken = true;
		}
		return quotes;
	}

	/// <summary>
	/// A link, <c>[[target]]</c> or <c>[[target|words]]</c>: to a page of the Wiki's by its address, to an article of the
	/// player's by its name, or a category of the player's - which puts the page in it and shows nothing. Null for a
	/// category; a run in red for what names nothing.
	/// </summary>
	private CWikiRun? Link(string typed, string inner)
	{
		int bar = inner.IndexOf('|');
		string target = (bar < 0 ? inner : inner[..bar]).Trim();
		string? words = bar < 0 ? null : inner[(bar + 1)..].Trim();
		if (words is { Length: 0 })
		{
			words = null;
		}
		bool shown = target.StartsWith(':');
		string named = shown ? target[1..].TrimStart() : target;
		if (named.StartsWith("category:", StringComparison.OrdinalIgnoreCase))
		{
			string category = named["category:".Length..].Trim();
			if (category.Length == 0)
			{
				return CWikiRun.Raw(typed, _w.Text("WIKI_TEXT_CATEGORY_NAME", "Give the category a name: [[Category:Campaign diaries]]."));
			}
			if (!shown)
			{
				_categories.Add(category);
				return null;
			}
			return new CWikiRun(words ?? category, CWikiNotes.PlayerCategory(category));
		}
		if (target.StartsWith(CWikiAddress.Scheme, StringComparison.OrdinalIgnoreCase))
		{
			if (CWikiAddress.Parse(target) is not { } address)
			{
				return CWikiRun.Raw(typed, _w.Text("WIKI_TEXT_BAD_ADDRESS", "That is no address of a page of the Wiki's."));
			}
			if (Missing(address) is { } why)
			{
				return CWikiRun.Raw(typed, why);
			}
			return new CWikiRun(words ?? Named(address) ?? target, address);
		}
		if (target.Length == 0 || target.Contains('/'))
		{
			return CWikiRun.Raw(typed, _w.Text("WIKI_TEXT_BAD_LINK", "A link is [[wiki://country/GER|words]], or [[the name of an article of yours]]."));
		}
		if (_source.Notes?.Get(CWikiNotes.Key(CWikiNotes.Article(target))) is not { Article: true } note)
		{
			return CWikiRun.Raw(typed, _w.Text("WIKI_TEXT_NO_ARTICLE", "You have no article of this name."));
		}
		return new CWikiRun(words ?? target, CWikiNotes.Article(note.Title));
	}

	/// <summary>A page's own name, where the record gives one: a country's, a commander's, a unit's, a province's, a war's, a battle's.</summary>
	private string? Named(CWikiAddress address) => address.Kind == EWikiKind.Note
		? _source.Notes?.Get(CWikiNotes.Key(address))?.Title
		// By the record the reader sees the page at (CWikiTextSource.RecordOf): a battle's name of its day, and none for
		// a page the reader has not got.
		: _source.RecordOf(address.Present) is { } r ? CWikiMarkup.Named(r, address) : null;

	/// <summary>
	/// Why a page's address names nothing, where the record can tell: a number of a battle, war, commander, unit, province
	/// or ship it does not hold, a country it has no page of, an article of the player's not written; null where it may.
	/// </summary>
	private string? Missing(CWikiAddress address)
	{
		string why = _w.Text("WIKI_TEXT_NO_PAGE", "There is no page at that address.");
		if (address.Kind == EWikiKind.Note)
		{
			return _source.Notes?.Get(CWikiNotes.Key(address.Present)) is { Article: true } ? null : _w.Text("WIKI_TEXT_NO_ARTICLE", "You have no article of this name.");
		}
		// A page the reader has not got under the Wiki's fog of war is told as one that is not there.
		if (_source.Hidden(address.Present))
		{
			return why;
		}
		if (_source.Record?.Invoke(0) is not { } r)
		{
			return null;
		}
		bool number = int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int id);
		bool there = address.Kind switch
		{
			EWikiKind.Battle => number && r.IsEngagement(id),
			EWikiKind.War => number && id >= 1 && id <= r.State.Wars.Count,
			EWikiKind.Leader => number && r.State.Leaders.ContainsKey(id),
			EWikiKind.Unit => number && !r.UnitName(id).StartsWith('#'),
			EWikiKind.Province => number && id > 0 && id < r.State.Provinces.Count,
			EWikiKind.Ship => number && !r.ShipName(id).StartsWith('#'),
			EWikiKind.Country => address.Id.Length > 0 && r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(address.Id.ToUpperInvariant())) is not null,
			_ => true,
		};
		return there ? null : why;
	}

	/// <summary>The categories of the player's a page's text names, its links: each as written first, in order.</summary>
	public static List<CWikiRun> CategoryLinks(string text)
	{
		var runs = new List<CWikiRun>();
		foreach (string name in Categories(text))
		{
			runs.Add(CWikiRun.Plain(" · "));
			runs.Add(new CWikiRun(name, CWikiNotes.PlayerCategory(name)));
		}
		return runs;
	}
}
