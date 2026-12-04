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
/// The Wiki on any date in its window (<c>docs/mechanics/wiki.md</c>, section 9): the date bar over a page, and a title and
/// its lines wrapped to the room the bar leaves.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- The Wiki on any date (wiki.md, section 9) -------------------------------------------------------------------

	/// <summary>A line a comparison shows gone, and one it shows new: the backgrounds of their words.</summary>
	private static readonly Vec4 DiffGone = new(0.78f, 0.22f, 0.22f, 0.40f), DiffNew = new(0.22f, 0.66f, 0.28f, 0.40f);

	/// <summary>
	/// The day typed into a page's date field, and the page and day it was typed for: a page as it stands is shown under a
	/// new day as the game goes on, and its field then shows that day.
	/// </summary>
	private string _asOfText = "";
	private (CWikiAddress Address, int Day)? _asOfFor;

	/// <summary>
	/// Under the line of a page kept for past days, its date as a control: back and on a month, the day as a field to type
	/// another into, "Today" for a past page, then "View history" and, for a past page, "Compare with today".
	/// </summary>
	private void DateBar(CWikiPage page)
	{
		CWikiAddress address = page.Address;
		if (!CWikiAsOf.Kept(address.Kind) || address.Kind == EWikiKind.Redirect || _today <= 0)
		{
			return;
		}
		CWikiWords w = _wiki.Words;
		int day = address.AsOfDay > 0 ? address.AsOfDay : _today;
		if (!Equals(_asOfFor, (address, day)))
		{
			_asOfFor = (address, day);
			_asOfText = CWikiAsOf.DayText(day);
		}
		CWikiAddress At(int wanted) => address.Present with { AsOfDay = wanted >= _today ? 0 : wanted };
		CDate date = CDate.FromDayNumber(day);
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vec2(4, 1));
		if (ImGui.SmallButton("< " + w.Text("WIKI_ASOF_MONTH_BACK", "Month") + "##asofback"))
		{
			Navigate(At(date.AddMonths(-1).DayNumber), remember: true);
		}
		if (ImGui.IsItemHovered())
		{
			Tooltip(w.Text("WIKI_ASOF_BACK_TIP", "This page as it read a month earlier"));
		}
		ImGui.SameLine();
		ImGui.SetNextItemWidth(ImGui.CalcTextSize("0000-00-00").X + 12);
		if (ImGui.InputText("##asof", ref _asOfText, 32, ImGuiInputTextFlags.EnterReturnsTrue))
		{
			if (CDate.TryParse(_asOfText.Trim().Replace('-', '.'), out CDate typed))
			{
				Navigate(At(typed.DayNumber), remember: true);
			}
			else
			{
				Toast(w.Text("WIKI_ASOF_BAD_DATE", "\"$TEXT$\" is not a date: write 1938-03-09.", ("TEXT", _asOfText)));
			}
		}
		if (ImGui.IsItemHovered())
		{
			Tooltip(w.Text("WIKI_ASOF_FIELD_TIP", "The day this page is read as of: type another and press Enter"));
		}
		ImGui.SameLine();
		bool past = address.AsOfDay > 0;
		ImGui.BeginDisabled(!past);
		if (ImGui.SmallButton(w.Text("WIKI_ASOF_MONTH_ON", "Month") + " >##asofon"))
		{
			Navigate(At(date.AddMonths(1).DayNumber), remember: true);
		}
		ImGui.SameLine();
		if (ImGui.SmallButton(w.Text("WIKI_ASOF_TODAY", "Today") + "##asoftoday"))
		{
			Navigate(address.Present, remember: true);
		}
		ImGui.EndDisabled();
		ImGui.SameLine();
		if (ImGui.SmallButton(w.Text("WIKI_ASOF_HISTORY", "View history") + "##asofhistory"))
		{
			Navigate(CWikiHistoryPage.Address(address), remember: true);
		}
		if (past)
		{
			ImGui.SameLine();
			if (ImGui.SmallButton(w.Text("WIKI_ASOF_COMPARE", "Compare with today") + "##asofcompare"))
			{
				Navigate(CWikiComparePage.Address(day, _today, address), remember: true);
			}
		}
		ImGui.PopStyleVar();
	}

	/// <summary>
	/// A page's title in its own font, marked where it was found, wrapped at a right edge in the window's coordinates;
	/// where its last line ends, in the same coordinates.
	/// </summary>
	private float Title(CWikiPage page, float right)
	{
		PushFont(EWikiFont.Title);
		float left = ImGui.GetCursorPosX();
		float last = WrappedLines(page, EWikiFindIn.Title, page.Title, Math.Max(1f, right - left), centre: false, null);
		ImGui.PopFont();
		return left + last;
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
