using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page as the lines a comparison of two days sets side by side (<c>docs/mechanics/wiki.md</c>, section 9): its
/// infobox a line a row, its lead and paragraphs a line a sentence, a table a line a row, a timeline a line an entry, a
/// list a line an item - each with the part of the page it stands in. Charts, maps and pictures are not lines: what they
/// draw is in the page's figures already.
/// </summary>
public static class CWikiPageText
{
	private static readonly Regex Sentence = new(@"(?<=[.!?])\s+(?=[A-Z0-9“""(])", RegexOptions.Compiled);

	/// <summary>The page's lines, each with the heading of the part it stands in.</summary>
	public static List<(string Part, string Line)> Lines(CWikiPage page, CWikiWords w)
	{
		var lines = new List<(string Part, string Line)>();
		string infobox = w.Text("WIKI_COMPARE_INFOBOX", "Infobox"), lead = w.Text("WIKI_COMPARE_LEAD", "Lead");
		foreach (CWikiInfoRow row in page.Infobox)
		{
			string value = row.Value is null ? "" : Text(row.Value);
			string text = row.Band ? $"— {row.Label} —"
				: row.Left is not null ? $"{Text(row.Left)} | {(row.Right is null ? "" : Text(row.Right))}"
				: $"{row.Label}: {value}";
			Add(lines, infobox, text);
		}
		foreach (string sentence in Sentences(Text(page.Lead)))
		{
			Add(lines, lead, sentence);
		}
		foreach (CWikiSection section in page.Sections.Concat(page.Statistics).Concat(page.Trivia))
		{
			Blocks(lines, section.Heading, section.Blocks);
		}
		return lines;
	}

	private static void Blocks(List<(string Part, string Line)> lines, string part, IEnumerable<CWikiBlock> blocks)
	{
		foreach (CWikiBlock block in blocks)
		{
			if (block.Subheading is { } sub)
			{
				part = sub;
			}
			if (block.Paragraph is { } paragraph)
			{
				foreach (string sentence in Sentences(Text(paragraph)))
				{
					Add(lines, part, sentence);
				}
			}
			if (block.Note is { } note)
			{
				Add(lines, part, note);
			}
			if (block.Table is { } table)
			{
				foreach (var row in table.Rows)
				{
					Add(lines, part, string.Join(" | ", row.Cells.Select(Text)));
				}
			}
			if (block.Timeline is { } timeline)
			{
				foreach (CWikiEntry entry in timeline.Entries)
				{
					Add(lines, part, $"{entry.When}: {Text(entry.Runs)}");
				}
			}
			if (block.List is { } list)
			{
				foreach (var item in list.Items)
				{
					Add(lines, part, "• " + Text(item));
				}
			}
			if (block.Fold is { } fold)
			{
				Blocks(lines, part, fold.Blocks);
			}
		}
	}

	private static void Add(List<(string Part, string Line)> lines, string part, string line)
	{
		string tidy = CWikiRecord.Tidy(line);
		if (tidy.Length > 0)
		{
			lines.Add((part, tidy));
		}
	}

	/// <summary>Runs as one text, a country shown by its flag alone by its name.</summary>
	public static string Text(IReadOnlyList<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static IEnumerable<string> Sentences(string text) => Sentence.Split(text.Replace('\n', ' ')).Where(s => s.Trim().Length > 0);
}
