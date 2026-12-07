using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The Wiki on any date in its window (<c>docs/mechanics/wiki.md</c>, section 9): a past page's header and the link to a
/// page's history, and a title and its lines wrapped to the room left.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- The Wiki on any date (wiki.md, section 9) -------------------------------------------------------------------

	/// <summary>A line a comparison shows gone, and one it shows new: the backgrounds of their words.</summary>
	private static readonly Vec4 DiffGone = new(0.78f, 0.22f, 0.22f, 0.40f), DiffNew = new(0.22f, 0.66f, 0.28f, 0.40f);

	/// <summary>
	/// Under the line of a page as it read on a past day, its header centred in the width, as an encyclopedia's old
	/// revision: "Revision as of" the day in bold, and under it the links to its older, latest and newer revisions
	/// (<see cref="CWikiAsOf.Revision"/>).
	/// </summary>
	private void DrawRevision(CWikiPage page, float width)
	{
		if (page.Revision is not { } revision)
		{
			return;
		}
		float left = ImGui.GetCursorPosX();
		void Centred(List<CWikiRun> runs, EWikiFont font)
		{
			PushFont(font);
			float wide = ImGui.CalcTextSize(string.Concat(runs.Select(r => r.Text))).X;
			ImGui.PopFont();
			float offset = Math.Max(0, (width - wide) / 2);
			ImGui.SetCursorPosX(left + offset);
			DrawRuns(runs, width - offset);
		}
		ImGui.Dummy(new Vec2(0, 2 * Em));
		Centred(revision.Title, EWikiFont.Bold);
		Centred(revision.Steps, EWikiFont.Body);
		ImGui.SetCursorPosX(left);
		ImGui.Dummy(new Vec2(0, 2 * Em));
	}

	/// <summary>
	/// "View page history" at the right of the row over a page kept for past days - its tabs' row - a link to the months
	/// the record told something of it in (<see cref="CWikiHistoryPage"/>); <paramref name="right"/> the row's right edge in
	/// the window's coordinates.
	/// </summary>
	private void DrawHistoryLink(CWikiAddress page, float right)
	{
		if (!CWikiHistoryPage.Has(page) || _today <= 0)
		{
			return;
		}
		string word = _wiki.Words.Text("WIKI_VIEW_PAGE_HISTORY", "View page history");
		float after = ImGui.GetItemRectMax().X - ImGui.GetWindowPos().X + ImGui.GetScrollX() + 14 * Em;
		ImGui.SameLine(Math.Max(after, right - ImGui.CalcTextSize(word).X));
		// In the accent colour in a browser look, a link's in the Classic.
		Coloured(Browser ? Look.Accent : LinkColour, word);
		Clickable(CWikiHistoryPage.Address(page), word);
	}

	/// <summary>
	/// A page's title in its own font, marked where it was found, wrapped at a right edge in the window's coordinates -
	/// each line centred between the cursor and that edge on a page that asks for it (<see cref="CWikiPage.TitleCentred"/>);
	/// where its last line ends, in the same coordinates.
	/// </summary>
	private float Title(CWikiPage page, float right)
	{
		PushFont(EWikiFont.Title);
		float left = ImGui.GetCursorPosX(), width = Math.Max(1f, right - left);
		float last = WrappedLines(page, EWikiFindIn.Title, page.Title, width, centre: page.TitleCentred, null);
		ImGui.PopFont();
		return left + (page.TitleCentred ? Math.Max(last, (width + last) / 2) : last);
	}

	/// <summary>The muted line under a page's title (<see cref="CWikiPage.From"/>): centred under a centred title, else from the left.</summary>
	private void DrawFrom(CWikiPage page, float width)
	{
		ImGui.PushStyleColor(ImGuiCol.Text, Muted);
		if (page.TitleCentred && page.From.Count > 0)
		{
			CentredRuns(page.From, ImGui.GetCursorPosX(), width);
		}
		else
		{
			DrawRuns(page.From, width);
		}
		ImGui.PopStyleColor();
	}

	/// <summary>
	/// A plain text of a part, in the font pushed, broken at its spaces into lines no wider than a width - a word wider
	/// still alone on its line - each marked where it was found and drawn from where the cursor stands, or centred in the
	/// width; the width of its last line.
	/// </summary>
	private float WrappedLines(object holder, EWikiFindIn @in, string text, float width, bool centre, Vec4? colour)
	{
		List<(int Start, int End, bool Current)>? marks = Marks(holder, @in);
		float x = ImGui.GetCursorPosX(), last = 0;
		foreach ((int start, int length) in Breaks(text, width))
		{
			string line = text.Substring(start, length);
			last = ImGui.CalcTextSize(line).X;
			ImGui.SetCursorPosX(x + (centre ? Math.Max(0, (width - last) / 2) : 0));
			Mark(marks, line, start, ImGui.GetCursorScreenPos());
			if (colour is { } ink)
			{
				Coloured(ink, line);
			}
			else
			{
				ImGui.TextUnformatted(line);
			}
		}
		return last;
	}

	/// <summary>
	/// A text broken at its spaces into lines no wider than a width in the font pushed, each its first character and its
	/// length, the spaces between lines dropped; an empty text is one empty line.
	/// </summary>
	private static List<(int Start, int Length)> Breaks(string text, float width)
	{
		var lines = new List<(int Start, int Length)>();
		int start = 0, end = 0, i = 0;
		while (i < text.Length)
		{
			int wordStart = i;
			while (wordStart < text.Length && text[wordStart] == ' ')
			{
				wordStart++;
			}
			int wordEnd = wordStart;
			while (wordEnd < text.Length && text[wordEnd] != ' ')
			{
				wordEnd++;
				// Chinese, written without spaces, is a word a character (CWideText).
				if (OpenHOI3.Interface.Text.CWideText.BreaksAfter(text, wordEnd - 1))
				{
					break;
				}
			}
			if (wordStart == wordEnd)
			{
				break;
			}
			if (end > start && ImGui.CalcTextSize(text[start..wordEnd]).X > width)
			{
				lines.Add((start, end - start));
				start = wordStart;
			}
			end = wordEnd;
			i = wordEnd;
		}
		lines.Add((start, Math.Max(0, end - start)));
		return lines;
	}
}
