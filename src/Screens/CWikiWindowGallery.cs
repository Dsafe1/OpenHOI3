using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// A table's gallery in the Wiki's window (<c>docs/mechanics/wiki.md</c>, section 5, <i>Galleries</i>): its boxes in rows,
/// each row as many as fit in the width at its own top - beside the infobox the narrow width, below it the page's - and
/// centred in it.
/// </summary>
public sealed partial class CWikiWindow
{
	/// <summary>What a line's runs are drawn as the holder of, once the line has been marked where find found it: nothing found in it again.</summary>
	private static readonly object NoMarks = new();

	/// <summary>Each run list's lines as a box centres them, kept by the width and the font's size they were laid out at.</summary>
	private readonly ConditionalWeakTable<List<CWikiRun>, Tuple<float, float, List<CentredLine>>> _centred = new();

	/// <summary>Each page's categories as the line at its foot draws them, its label first: one list a page, so that its layout is kept.</summary>
	private readonly ConditionalWeakTable<List<CWikiRun>, List<CWikiRun>> _categoryLines = new();

	/// <summary>A line of runs laid out to be centred: its pieces, as wide as its ink, and each word's place and first character.</summary>
	private sealed record CentredLine(List<CWikiRun> Pieces, float Ink, float Wide, List<(string Text, float X, int From, EWikiFont? Face)> Words);

	/// <summary>
	/// A gallery's boxes, a row at a time: as many as fit in the width at the row's top, centred in it, the row as high as
	/// its highest box. Each box's contents are drawn first and its ground and border after, behind them, so that a box is
	/// laid out once a frame.
	/// </summary>
	private void DrawGallery(CWikiTable table, CWikiGallery gallery, Func<float> width)
	{
		int[] shown = gallery.Shown(table).ToArray();
		if (shown.Length == 0)
		{
			return;
		}
		float box = CWikiGallery.BoxWidth * Em, gap = CWikiGallery.Gap * Em;
		float left = ImGui.GetCursorPosX();
		ImGui.PushID(_id++);
		ImGui.Dummy(new Vec2(0, 2 * Em));
		Vec2 origin = ImGui.GetCursorScreenPos() - ImGui.GetCursorPos();
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		uint ground = ImGui.GetColorU32(BoxGround), border = ImGui.GetColorU32(ImGuiCol.Border);
		uint band = ImGui.GetColorU32(Look.Band);
		int at = 0;
		while (at < shown.Length)
		{
			float wide = width();
			int across = Math.Min(CWikiGallery.Across(wide, box, gap), shown.Length - at);
			float first = left + CWikiGallery.Left(wide, across, box, gap);
			float top = ImGui.GetCursorPosY(), bottom = top;
			var boxes = new (float X, float Band, int Found)[across];
			draw.ChannelsSplit(2);
			draw.ChannelsSetCurrent(1);
			try
			{
				for (int i = 0; i < across; i++)
				{
					float x = first + i * (box + gap);
					ImGui.PushID(shown[at + i]);
					try
					{
						(float bandBottom, float boxBottom, int found) = DrawGalleryBox(table, gallery, shown[at + i], x, top, box, origin);
						boxes[i] = (x, bandBottom, found);
						bottom = Math.Max(bottom, boxBottom);
					}
					finally
					{
						ImGui.PopID();
					}
				}
				draw.ChannelsSetCurrent(0);
				foreach ((float x, float bandBottom, int found) in boxes)
				{
					Vec2 min = origin + new Vec2(x, top), max = origin + new Vec2(x + box, bottom);
					draw.AddRectFilled(min, max, ground);
					draw.AddRectFilled(min, new Vec2(max.X, origin.Y + bandBottom), band);
					if (Look.BandRule)
					{
						draw.AddLine(new Vec2(min.X, origin.Y + bandBottom), new Vec2(max.X, origin.Y + bandBottom), border);
					}
					// What find found in a cell the box does not draw - a term's day, a law's whole chain - marks the box.
					if (found > 0)
					{
						draw.AddRectFilled(min, max, found > 1 ? CurrentInk : FoundInk);
					}
					draw.AddRect(min, max, border);
				}
			}
			finally
			{
				// Merged whatever a box's drawing did: a list left split draws nothing more of the window right.
				draw.ChannelsSetCurrent(0);
				draw.ChannelsMerge();
			}
			ImGui.SetCursorPos(new Vec2(left, bottom + gap));
			ImGui.Dummy(Vec2.Zero);
			at += across;
		}
		ImGui.PopID();
	}

	/// <summary>
	/// A box at a place in the window's content: the band, the picture or the pips, the lines. Where its band ends, where
	/// the box ends, and whether find found something in a cell it does not draw - 2 the place gone to.
	/// </summary>
	private (float Band, float Bottom, int Found) DrawGalleryBox(CWikiTable table, CWikiGallery gallery, int row, float x, float top, float box, Vec2 origin)
	{
		List<List<CWikiRun>> cells = table.Rows[row].Cells;
		CWikiGalleryBox content = gallery.Boxes[row];
		float pad = 6 * Em, inner = box - 2 * pad;
		float y = top + 3 * Em;
		if (gallery.Band >= 0 && gallery.Band < cells.Count)
		{
			ImGui.SetCursorPos(new Vec2(x + pad, y));
			PushFont(EWikiFont.Bold);
			ImGui.PushStyleColor(ImGuiCol.Text, HeadingInk);
			CentredRuns(cells[gallery.Band], x + pad, inner);
			ImGui.PopStyleColor();
			ImGui.PopFont();
			y = ImGui.GetCursorPosY();
		}
		float bandBottom = y + 2 * Em;
		y = bandBottom + 6 * Em;

		Texture2D? texture = (content.Picture is { } own ? _texture(own) : null) ?? (gallery.Placeholder is { } placeholder ? _texture(placeholder) : null);
		if (texture is not null)
		{
			// Twice the files' portrait, by the picture's own shape: a replacement drawn larger stays as sharp.
			Vector2 size = texture.GetSize();
			float high = CWikiGallery.PictureHeight * Em, wide = high * size.X / Math.Max(1f, size.Y);
			if (wide > inner)
			{
				(wide, high) = (inner, high * inner / wide);
			}
			ImGui.SetCursorPos(new Vec2(x + (box - wide) / 2, y));
			Widgets.Image(texture, new Vec2(wide, high), Vec2.Zero, Vec2.One);
			// The portrait leads where its name does.
			if (gallery.PictureLink >= 0 && gallery.PictureLink < cells.Count && cells[gallery.PictureLink].FirstOrDefault(r => r.Link is not null) is { Link: { } link } named)
			{
				if (ImGui.IsItemHovered())
				{
					ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
					_hoverNow = (link, named.Text, false);
				}
				if (ImGui.IsItemClicked(ImGuiMouseButton.Middle) || (ImGui.GetIO().KeyCtrl && ImGui.IsItemClicked(ImGuiMouseButton.Left)))
				{
					_goNew = (link, named.Text, ImGui.GetIO().KeyShift);
				}
				else if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
				{
					_go = link;
				}
			}
			y += high + 6 * Em;
		}
		else if (content.Pips > 0)
		{
			// A pip a law of the group, the one in force filled: smaller where a group has many.
			float step = Math.Min(15 * Em, inner / content.Pips), d = Math.Min(10 * Em, step - 3 * Em);
			float all = (content.Pips - 1) * step + d, px = x + (box - all) / 2;
			ImDrawListPtr draw = ImGui.GetWindowDrawList();
			uint filled = ImGui.GetColorU32(MarkInk), empty = ImGui.GetColorU32(Muted);
			for (int i = 0; i < content.Pips; i++)
			{
				Vec2 centre = origin + new Vec2(px + i * step + d / 2, y + d / 2 + 2 * Em);
				if (i == content.Filled)
				{
					draw.AddCircleFilled(centre, d / 2, filled);
				}
				else
				{
					draw.AddCircle(centre, d / 2 - 0.5f, empty, 0, 1.5f);
				}
			}
			ImGui.SetCursorPos(new Vec2(px, y));
			ImGui.Dummy(new Vec2(Math.Max(1, all), d + 4 * Em));
			if (content.PipsTip is { } tip && ImGui.IsItemHovered())
			{
				Tooltip(tip);
			}
			y += d + 10 * Em;
		}

		var drawn = new HashSet<int> { gallery.Band };
		foreach (CWikiGalleryLine line in content.Lines)
		{
			List<CWikiRun> runs = line.RunsOf(cells);
			if (line.Column >= 0)
			{
				drawn.Add(line.Column);
			}
			if (runs.Count == 0 && line.Swatch is null)
			{
				continue;
			}
			ImGui.SetCursorPos(new Vec2(x + pad, y));
			if (line.Muted)
			{
				ImGui.PushStyleColor(ImGuiCol.Text, Muted);
			}
			CentredRuns(runs, x + pad, inner, line.Swatch);
			if (line.Muted)
			{
				ImGui.PopStyleColor();
			}
			float after = ImGui.GetCursorPosY();
			if (line.Hover is { } hover && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(origin + new Vec2(x + pad, y), origin + new Vec2(x + pad + inner, after)))
			{
				Tooltip(hover);
			}
			y = after;
		}

		// A place found in a cell the box does not draw - a term's day as the table gives it, a law's earlier chain - marks the whole box.
		int found = 0;
		for (int c = 0; c < cells.Count; c++)
		{
			if (!drawn.Contains(c) && Marks(cells[c], EWikiFindIn.Runs) is { } marks)
			{
				found = Math.Max(found, marks.Any(m => m.Current) ? 2 : 1);
			}
		}
		if (found > 1)
		{
			_matchY = origin.Y + top - _pageScreenTop;
		}
		return (bandBottom, y + 5 * Em, found);
	}

	/// <summary>
	/// Runs centred in a width - or set flush against its right edge - a line at a time, broken at their spaces; a line too
	/// long for it - one word wider than the box - drawn from its left. What find found in them is marked as the runs' own;
	/// a swatch of a colour goes before the first line. The cursor ends under the last line, at <paramref name="left"/>.
	/// </summary>
	private void CentredRuns(List<CWikiRun> runs, float left, float width, CColor? swatch = null, bool flushRight = false)
	{
		float fontSize = ImGui.GetFontSize();
		if (!_centred.TryGetValue(runs, out Tuple<float, float, List<CentredLine>>? kept) || Math.Abs(kept.Item1 - width) > 0.5f || kept.Item2 != fontSize)
		{
			kept = Tuple.Create(width, fontSize, LayCentred(runs, width, swatch is null ? 0 : 15 * Em));
			_centred.AddOrUpdate(runs, kept);
		}
		List<(int Start, int End, bool Current)>? marks = Marks(runs, EWikiFindIn.Runs);
		Vec2 origin = ImGui.GetCursorScreenPos() - ImGui.GetCursorPos();
		float y = ImGui.GetCursorPosY(), line = ImGui.GetTextLineHeightWithSpacing();
		for (int l = 0; l < kept.Item3.Count; l++)
		{
			CentredLine laid = kept.Item3[l];
			float start = left + Math.Max(0, (width - laid.Ink) * (flushRight ? 1f : 0.5f));
			if (l == 0 && swatch is { } colour)
			{
				float side = 10 * Em, high = ImGui.GetTextLineHeight();
				Vec2 corner = origin + new Vec2(start, y + (high - side) / 2);
				ImGui.GetWindowDrawList().AddRectFilled(corner, corner + new Vec2(side, side), ImGui.GetColorU32(new Vec4(colour.R, colour.G, colour.B, 1f)));
				ImGui.GetWindowDrawList().AddRect(corner, corner + new Vec2(side, side), ImGui.GetColorU32(ImGuiCol.Border));
			}
			if (marks is not null)
			{
				foreach ((string text, float wordX, int from, EWikiFont? face) in laid.Words)
				{
					if (face is { } f)
					{
						PushFont(f);
					}
					Mark(marks, text, from, origin + new Vec2(start + wordX, y));
					if (face is not null)
					{
						ImGui.PopFont();
					}
				}
			}
			float firstX = laid.Words.Count > 0 ? laid.Words[0].X : 0;
			if (laid.Pieces.Count > 0 && laid.Pieces[0].Flag is not null && !laid.Pieces[0].FlagOnly)
			{
				firstX = Math.Max(0, firstX - 26 * Em);
			}
			ImGui.SetCursorPos(new Vec2(start + firstX, y));
			DrawRuns(laid.Pieces, laid.Wide - firstX + 8 * Em, holder: NoMarks);
			y += line;
		}
		ImGui.SetCursorPos(new Vec2(left, y));
		ImGui.Dummy(Vec2.Zero);
	}

	/// <summary>
	/// Runs broken into lines no wider than a width - a word wider than it alone on its line - each line's pieces of the
	/// runs, its ink's width and each word's place along it, the first line starting <paramref name="indent"/> along.
	/// </summary>
	private List<CentredLine> LayCentred(List<CWikiRun> runs, float width, float indent)
	{
		var lines = new List<CentredLine>();
		var pieces = new List<CWikiRun>();
		var words = new List<(string Text, float X, int From, EWikiFont? Face)>();
		float x = indent, ink = indent;
		int offset = 0;
		CWikiRun? source = null;
		void Break()
		{
			lines.Add(new CentredLine(pieces, ink, x, words));
			pieces = new List<CWikiRun>();
			words = new List<(string Text, float X, int From, EWikiFont? Face)>();
			x = ink = 0;
			source = null;
		}
		foreach (CWikiRun run in runs)
		{
			EWikiFont? face = run.Link is null && run.Detail is null ? FaceOf(run) : null;
			if (face is { } f)
			{
				PushFont(f);
			}
			// A country's flag goes before its name, as DrawRuns draws it, and the two keep together: where they do not fit after
			// what the line holds, both start the next. A name broken further, wider than the line, has its flag once, on its
			// first line - DrawRuns draws one before every piece that carries it. A line break in the runs starts a line.
			string[][] runLines = Words(run);
			bool flagged = run.Flag is not null && !run.FlagOnly, placed = false;
			if (flagged)
			{
				float name = runLines.Length > 0 ? ImGui.CalcTextSize(string.Concat(runLines[0]).TrimEnd()).X : 0;
				if (pieces.Count > 0 && x > 0 && x + 26 * Em + name > width + 0.5f)
				{
					Break();
				}
				x += 26 * Em;
				ink = x;
			}
			foreach (string word in runLines.SelectMany((l, i) => i == 0 ? l : l.Prepend("\n")))
			{
				if (word == "\n")
				{
					Break();
					offset++;
					continue;
				}
				float wide = ImGui.CalcTextSize(word).X, wordInk = ImGui.CalcTextSize(word.TrimEnd()).X;
				if (pieces.Count > 0 && x > 0 && x + wordInk > width + 0.5f)
				{
					Break();
				}
				if (ReferenceEquals(source, run))
				{
					pieces[^1] = pieces[^1] with { Text = pieces[^1].Text + word };
				}
				else
				{
					pieces.Add(flagged && placed ? run with { Text = word, Flag = null } : run with { Text = word });
					source = run;
					placed = true;
				}
				words.Add((word, x, offset, face));
				ink = x + wordInk;
				x += wide;
				offset += word.Length;
			}
			if (face is not null)
			{
				ImGui.PopFont();
			}
		}
		if (pieces.Count > 0 || lines.Count == 0)
		{
			Break();
		}
		return lines;
	}
}
