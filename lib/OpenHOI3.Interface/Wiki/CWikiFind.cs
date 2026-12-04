using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Find in page (<c>docs/mechanics/wiki.md</c>, section 5): where a text stands on a page, walked in the order the window
/// draws it - the title, the line under it, the infobox, the lead, the sections, the statistics - every text a reader
/// can open included, whatever is open now: a fold's blocks, a capped table's, list's or timeline's rest, an event's
/// text, the text behind a "[?]" (a hint's match is in <see cref="EWikiFindIn.Hint"/>, its holder the section, block or
/// run, which the window pins open to show it), a map's captions and the names of a slider's steps (going to one steps the
/// map to its moment), and a table shown as a gallery read as its boxes show it, their own lines too. Case and accents
/// aside, as the search folds them (<see cref="CWiki.Fold"/>): "lodz" finds "Łódź". And the
/// parts of a page that open and shut, each numbered in that order (<see cref="Parts"/>), which the window keeps what
/// is open by, so that a part keeps its number however much else is open and when the page is made again.
/// </summary>
public static class CWikiFind
{
	/// <summary>
	/// Every place <paramref name="text"/> stands on the page, in its order; none for a text of spaces. With
	/// <paramref name="galleries"/>, a table with a gallery is read as the window draws its gallery: box by box in the order
	/// shown, each box's band, its lines - a cell of the row or the box's own words, "Since 12 May 1941 · 964 days" - then
	/// the cells it does not draw. A table's column headings are not read: in a gallery there is nothing to go to.
	/// </summary>
	public static List<CWikiFindMatch> Find(CWikiPage page, string text, bool galleries = false)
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
		// A moment of a map shown a moment at a time: its caption, then its step's name; the scene to be stepped to it.
		void Moment(CWikiMapScene scene, CWikiMapMoment moment)
		{
			opens.Add(scene);
			Text(moment, EWikiFindIn.Caption, moment.Caption);
			Text(moment, EWikiFindIn.StepName, moment.Name);
			opens.RemoveAt(opens.Count - 1);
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
					if (galleries && table.Gallery is { } gallery)
					{
						// As its gallery shows it: box by box in the order shown, each box's band, then its lines - a cell of
						// its row or the box's own words - then the cells it does not draw; a row with no box after them all.
						var shown = gallery.Shown(table).ToList();
						foreach (int i in shown.Concat(Enumerable.Range(0, table.Rows.Count).Except(shown)))
						{
							row = i;
							List<List<CWikiRun>> cells = table.Rows[i].Cells;
							var drawn = new HashSet<int>();
							if (shown.Contains(i))
							{
								if (gallery.Band >= 0 && gallery.Band < cells.Count && drawn.Add(gallery.Band))
								{
									Runs(cells[gallery.Band]);
								}
								foreach (CWikiGalleryLine line in gallery.Boxes[i].Lines)
								{
									if (line.Column < 0)
									{
										Runs(line.Runs);
									}
									else if (line.Column < cells.Count && drawn.Add(line.Column))
									{
										Runs(cells[line.Column]);
									}
								}
							}
							for (int c = 0; c < cells.Count; c++)
							{
								if (!drawn.Contains(c))
								{
									Runs(cells[c]);
								}
							}
						}
					}
					else
					{
						for (int i = 0; i < table.Rows.Count; i++)
						{
							row = i;
							foreach (List<CWikiRun> cell in table.Rows[i].Cells)
							{
								Runs(cell);
							}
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
				if (block.MapStrip is { } strip)
				{
					// A strip stepped through or switched shows a moment at a time: going to one steps its scene to it.
					bool stepped = strip.Scene is not null && strip.Layout is EWikiMapLayout.Slider or EWikiMapLayout.Switch;
					foreach (CWikiMapFrame frame in strip.Frames)
					{
						if (stepped && frame.Moment is { } moment)
						{
							Moment(strip.Scene!, moment);
						}
						else
						{
							Text(frame, EWikiFindIn.Caption, frame.Caption);
						}
					}
				}
				if (block.MapSlider is { } slider)
				{
					foreach (CWikiMapMoment moment in slider.Moments)
					{
						Moment(slider, moment);
					}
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
		// The infobox's map's caption, held by its scene: its moment may be a strip's too, drawn and found there again.
		if (page.InfoboxMap is { Moments.Count: > 0 } map)
		{
			Text(map, EWikiFindIn.Caption, map.Moments[0].Caption);
		}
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
