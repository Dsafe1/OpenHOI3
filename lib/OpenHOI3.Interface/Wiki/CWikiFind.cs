using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Find in page (<c>docs/mechanics/wiki.md</c>, section 5): where a text stands on a page, walked in the order the window
/// draws it - the title, the line under it, the infobox, the lead, the sections, the statistics - every text a reader
/// can open included, whatever is open now: a fold's blocks, a capped table's, list's or timeline's rest, an event's
/// text, the text behind a "[?]" (a hint's match is in <see cref="EWikiFindIn.Hint"/>, its holder the section, block or
/// run, which the window pins open to show it). Case and accents aside, as the search folds them (<see cref="CWiki.Fold"/>): "lodz" finds "Łódź". And the
/// parts of a page that open and shut, each numbered in that order (<see cref="Parts"/>), which the window keeps what
/// is open by, so that a part keeps its number however much else is open and when the page is made again.
/// </summary>
public static class CWikiFind
{
	/// <summary>Every place <paramref name="text"/> stands on the page, in its order; none for a text of spaces.</summary>
	public static List<CWikiFindMatch> Find(CWikiPage page, string text)
	{
		var found = new List<CWikiFindMatch>();
		string needle = Fold(text.Trim(), out _);
		if (needle.Length == 0)
		{
			return found;
		}
		var opens = new List<object>();
		int row = -1;
		void Text(object holder, EWikiFindIn @in, string? haystack)
		{
			if (haystack is null)
			{
				return;
			}
			foreach ((int start, int length) in In(haystack, needle))
			{
				found.Add(new CWikiFindMatch(holder, @in, start, length, opens.ToArray(), row));
			}
		}
		void Runs(List<CWikiRun>? runs)
		{
			if (runs is null)
			{
				return;
			}
			Text(runs, EWikiFindIn.Runs, RunsText(runs));
			// The longer texts behind its runs, after it, as the window draws them under it.
			foreach (CWikiRun run in runs)
			{
				if (run.Detail is { } detail)
				{
					opens.Add(run);
					Text(run, EWikiFindIn.Detail, detail);
					opens.RemoveAt(opens.Count - 1);
				}
				Text(run, EWikiFindIn.Hint, run.Hint);
			}
		}
		void Blocks(List<CWikiBlock> blocks)
		{
			foreach (CWikiBlock block in blocks)
			{
				Text(block, EWikiFindIn.Subheading, block.Subheading);
				Runs(block.Headline?.Runs);
				Runs(block.Paragraph);
				if (block.Timeline is { } timeline)
				{
					for (int i = 0; i < timeline.Entries.Count; i++)
					{
						CWikiEntry entry = timeline.Entries[i];
						bool past = timeline.Cap > 0 && i >= timeline.Cap;
						if (past)
						{
							opens.Add(timeline);
						}
						Runs(entry.Runs);
						if (entry.Detail is { } detail)
						{
							opens.Add(entry);
							Text(entry, EWikiFindIn.Detail, detail);
							opens.RemoveAt(opens.Count - 1);
						}
						if (past)
						{
							opens.RemoveAt(opens.Count - 1);
						}
					}
				}
				if (block.List is { } list)
				{
					for (int i = 0; i < list.Items.Count; i++)
					{
						bool past = list.Cap > 0 && i >= list.Cap;
						if (past)
						{
							opens.Add(list);
						}
						Runs(list.Items[i]);
						if (past)
						{
							opens.RemoveAt(opens.Count - 1);
						}
					}
				}
				if (block.Table is { } table)
				{
					opens.Add(table);
					for (int i = 0; i < table.Rows.Count; i++)
					{
						row = i;
						foreach (List<CWikiRun> cell in table.Rows[i].Cells)
						{
							Runs(cell);
						}
					}
					row = -1;
					opens.RemoveAt(opens.Count - 1);
				}
				if (block.Fold is { } fold)
				{
					Text(fold, EWikiFindIn.Label, fold.Label);
					opens.Add(fold);
					Blocks(fold.Blocks);
					opens.RemoveAt(opens.Count - 1);
				}
				// A pinned hint is drawn under the block, before its printed note.
				Text(block, EWikiFindIn.Hint, block.Hint);
				Text(block, EWikiFindIn.Note, block.Note);
			}
		}
		void Section(CWikiSection section)
		{
			Text(section, EWikiFindIn.Heading, section.Heading);
			Blocks(section.Blocks);
			// A section's hint is drawn pinned after its blocks, where its note stood.
			Text(section, EWikiFindIn.Hint, section.Hint);
		}
		Text(page, EWikiFindIn.Title, page.Title);
		Runs(page.From);
		Text(page, EWikiFindIn.InfoboxTitle, page.InfoboxTitle);
		foreach (CWikiInfoRow info in page.Infobox)
		{
			if (info.Band || (info.Left is null && info.Value is not null))
			{
				Text(info, EWikiFindIn.InfoLabel, info.Label);
			}
			Runs(info.Left);
			Runs(info.Right);
			Runs(info.Value);
		}
		Runs(page.Lead);
		foreach (CWikiSection section in page.Sections)
		{
			Section(section);
		}
		foreach (CWikiSection section in page.Statistics)
		{
			Section(section);
		}
		foreach (CWikiSection section in page.Trivia)
		{
			Section(section);
		}
		// The page's foot - its navigation boxes - last, as the window draws it.
		Blocks(page.Footer);
		return found;
	}

	/// <summary>
	/// The parts of a page that open and shut - folds, tables, timelines and lists, the entries and runs with a longer
	/// text behind them, and the sections, blocks and runs with a hint, which is pinned open - each by reference, numbered from 0 in the order <see cref="Find"/> walks the page.
	/// </summary>
	public static Dictionary<object, int> Parts(CWikiPage page)
	{
		var parts = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
		void Add(object part) => parts.TryAdd(part, parts.Count);
		void Runs(List<CWikiRun>? runs)
		{
			foreach (CWikiRun run in runs ?? new List<CWikiRun>())
			{
				if (run.Detail is not null || run.Hint is not null)
				{
					Add(run);
				}
			}
		}
		void Blocks(List<CWikiBlock> blocks)
		{
			foreach (CWikiBlock block in blocks)
			{
				Runs(block.Paragraph);
				if (block.Timeline is { } timeline)
				{
					Add(timeline);
					foreach (CWikiEntry entry in timeline.Entries)
					{
						Runs(entry.Runs);
						if (entry.Detail is not null)
						{
							Add(entry);
						}
					}
				}
				if (block.List is { } list)
				{
					Add(list);
					foreach (List<CWikiRun> item in list.Items)
					{
						Runs(item);
					}
				}
				if (block.Table is { } table)
				{
					Add(table);
					foreach ((List<List<CWikiRun>> cells, _) in table.Rows)
					{
						foreach (List<CWikiRun> cell in cells)
						{
							Runs(cell);
						}
					}
				}
				if (block.Fold is { } fold)
				{
					Add(fold);
					Blocks(fold.Blocks);
				}
				if (block.Hint is not null)
				{
					Add(block);
				}
			}
		}
		void Section(CWikiSection section)
		{
			if (section.Hint is not null)
			{
				Add(section);
			}
			Blocks(section.Blocks);
		}
		Runs(page.From);
		foreach (CWikiInfoRow info in page.Infobox)
		{
			Runs(info.Left);
			Runs(info.Right);
			Runs(info.Value);
		}
		Runs(page.Lead);
		foreach (CWikiSection section in page.Sections)
		{
			Section(section);
		}
		foreach (CWikiSection section in page.Statistics)
		{
			Section(section);
		}
		foreach (CWikiSection section in page.Trivia)
		{
			Section(section);
		}
		Blocks(page.Footer);
		return parts;
	}

	/// <summary>A list of runs as the one text <see cref="Find"/> reads it in: their texts one after another, a flag alone counting for nothing.</summary>
	public static string RunsText(IReadOnlyList<CWikiRun> runs)
	{
		var text = new StringBuilder();
		foreach (CWikiRun run in runs)
		{
			if (!run.FlagOnly)
			{
				text.Append(run.Text);
			}
		}
		return text.ToString();
	}

	/// <summary>Where a folded text stands in a text, by the text's own characters: each place, none overlapping the one before.</summary>
	public static IEnumerable<(int Start, int Length)> In(string haystack, string foldedNeedle)
	{
		if (foldedNeedle.Length == 0 || haystack.Length == 0)
		{
			yield break;
		}
		string folded = Fold(haystack, out int[] from);
		int at = 0;
		while ((at = folded.IndexOf(foldedNeedle, at, StringComparison.Ordinal)) >= 0)
		{
			int end = at + foldedNeedle.Length;
			int start = from[at];
			// The character after the last one folded into the match: a letter folded into two ("ß") ends where it does.
			int stop = end < folded.Length ? from[end] : haystack.Length;
			yield return (start, Math.Max(1, stop - start));
			at = end;
		}
	}

	/// <summary>
	/// A text folded as the search folds it (<see cref="CWiki.Fold"/>), a character at a time so that each folded character
	/// knows the character of the text it came from.
	/// </summary>
	public static string Fold(string text, out int[] from)
	{
		var folded = new StringBuilder(text.Length);
		var origin = new List<int>(text.Length);
		for (int i = 0; i < text.Length; i++)
		{
			if (text[i] < 128)
			{
				folded.Append(char.ToLowerInvariant(text[i]));
				origin.Add(i);
				continue;
			}
			string one = char.IsSurrogate(text[i]) ? text[i].ToString() : CWiki.Fold(text[i].ToString());
			foreach (char c in one)
			{
				folded.Append(c);
				origin.Add(i);
			}
		}
		from = origin.ToArray();
		return folded.ToString();
	}
}
