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
/// Find in page in the Wiki's window: the bar, the finds in a page's parts, the step between them, and each marked where it
/// is drawn.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- Find in page -------------------------------------------------------------------------------------------------

	/// <summary>
	/// The find bar, under the address bar: a box, "3 of 17", the previous and the next, and a cross. Enter goes to the
	/// next place, Shift and Enter the one before, Escape shuts it; each place gone to is opened - its fold, its table's
	/// rest, its event's text - and scrolled to.
	/// </summary>
	private void DrawFindBar()
	{
		CWikiWords w = _wiki.Words;
		if (_findFocus)
		{
			ImGui.SetKeyboardFocusHere();
			_findFocus = false;
		}
		bool escape = ImGui.IsKeyPressed(ImGuiKey.Escape, false);
		ImGui.SetNextItemWidth(260 * Em);
		bool entered = ImGui.InputTextWithHint("##find", w.Text("WIKI_FIND_HINT", "Find in page"), ref _findText, 128,
			ImGuiInputTextFlags.EnterReturnsTrue | (_findSelectAll ? ImGuiInputTextFlags.AutoSelectAll : ImGuiInputTextFlags.None));
		if (ImGui.IsItemActive())
		{
			_findSelectAll = false;
		}
		if (escape && (ImGui.IsItemActive() || ImGui.IsItemDeactivated()))
		{
			CloseFind();
			return;
		}
		if (ImGui.IsItemEdited())
		{
			Refind(go: true);
		}
		if (entered)
		{
			FindStep(ImGui.GetIO().KeyShift ? -1 : 1);
			// Enter lets the box go; it keeps the keys, for the next Enter.
			_findFocus = true;
		}
		ImGui.SameLine();
		if (ImGui.ArrowButton("##findprevious", ImGuiDir.Up))
		{
			FindStep(-1);
		}
		ImGui.SameLine();
		if (ImGui.ArrowButton("##findnext", ImGuiDir.Down))
		{
			FindStep(1);
		}
		ImGui.SameLine();
		if (_matches.Count > 0)
		{
			ImGui.TextUnformatted(w.Text("WIKI_FIND_OF", "$N$ of $COUNT$", ("N", CWikiWords.Figure(_match + 1)), ("COUNT", CWikiWords.Figure(_matches.Count))));
		}
		else if (_findText.Trim().Length > 0)
		{
			Coloured(Muted, w.Text("WIKI_FIND_NONE", "Not found"));
		}
		ImGui.SameLine();
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(8, ImGui.GetContentRegionAvail().X - ImGui.GetFrameHeight()));
		if (ImGui.Button("x##findclose", new Vec2(ImGui.GetFrameHeight(), 0)))
		{
			CloseFind();
		}
	}

	private void CloseFind()
	{
		_finding = false;
		_matches.Clear();
		_matchesAt.Clear();
		_match = -1;
		_matchedPage = null;
	}

	/// <summary>The places found again where find is open: the tables drawn as galleries, or no longer, read as now drawn.</summary>
	private void RefindShown()
	{
		if (_finding)
		{
			Refind(go: false);
		}
	}

	/// <summary>The places found on the page shown, again: as the text changes, going to the first; as the page changes, staying.</summary>
	private void Refind(bool go)
	{
		CWikiPage? page = Tab.Page;
		_matchedPage = page;
		// A table drawn as its gallery read as its boxes show it.
		_matches = page is null ? new() : CWikiFind.Find(page, _findText, _galleries);
		_matchesAt = new Dictionary<(object Holder, EWikiFindIn In), List<int>>(EqualityComparer<(object Holder, EWikiFindIn In)>.Create(
			(a, b) => ReferenceEquals(a.Holder, b.Holder) && a.In == b.In, k => HashCode.Combine(RuntimeHelpers.GetHashCode(k.Holder), k.In)));
		for (int i = 0; i < _matches.Count; i++)
		{
			(object, EWikiFindIn) key = (_matches[i].Holder, _matches[i].In);
			if (!_matchesAt.TryGetValue(key, out List<int>? list))
			{
				_matchesAt[key] = list = new List<int>();
			}
			list.Add(i);
		}
		_match = _matches.Count > 0 ? 0 : -1;
		if (go && _match >= 0)
		{
			GoToMatch();
		}
	}

	private void FindStep(int by)
	{
		if (_matches.Count == 0)
		{
			return;
		}
		_match = ((_match + by) % _matches.Count + _matches.Count) % _matches.Count;
		GoToMatch();
	}

	/// <summary>The place found gone to: what hides it opened - its folds, its timeline's, list's or table's rest, its event's text, its hint pinned - and the page scrolled to it once drawn.</summary>
	private void GoToMatch()
	{
		CWikiFindMatch match = _matches[_match];
		CWikiPage? page = Tab.Page;
		if (page is null)
		{
			return;
		}
		_drawing = page;
		foreach (object part in match.Opens)
		{
			if (part is CWikiMapScene scene)
			{
				// A map shown a moment at a time stepped to the moment found, and stopped.
				if (match.Holder is CWikiMapMoment moment && scene.Moments.IndexOf(moment) is >= 0 and int index)
				{
					_sliders.GetValue(scene, _ => new((0, false, 0))).Value = (index, false, 0);
				}
				continue;
			}
			string key = PartKey(part);
			switch (part)
			{
				case CWikiFold fold:
					if (fold.Open == Expanded(key))
					{
						Flip(key);
					}
					break;
				case CWikiTable table:
					// A row past the cap in the order shown, sorted or not; a total row is always shown.
					int[] order = Order(table, key);
					int at = Array.IndexOf(order, match.Row);
					if (table.Cap > 0 && order.Length > table.Cap && at >= table.Cap && !Expanded(key))
					{
						Flip(key);
					}
					break;
				default:
					if (!Expanded(key))
					{
						Flip(key);
					}
					break;
			}
		}
		// A hint found is pinned open, as a fold is opened, to be drawn and marked.
		if (match.In == EWikiFindIn.Hint && !HintPinned(match.Holder))
		{
			Flip(HintKey(match.Holder));
		}
		_drawing = null;
		_findScroll = true;
		_findScrollFrames = 0;
		_findSettle = null;
	}

	/// <summary>The page scrolled to the place gone to, once it has been drawn, where it is not in sight already.</summary>
	private void ScrollToMatch()
	{
		if (!_findScroll)
		{
			return;
		}
		if (_matchY is { } y)
		{
			float top = ImGui.GetScrollY(), height = ImGui.GetWindowHeight();
			if (y < top + 8 || y > top + height - 3 * ImGui.GetTextLineHeightWithSpacing())
			{
				ImGui.SetScrollY(Math.Max(0, y - height * 0.3f));
			}
			// Followed until it stands still two frames running: in a long table rows above it drawn for the first time
			// take their wrapped heights and push it down after the first scroll.
			if (_findSettle is { } before && Math.Abs(before - y) < 1 || ++_findScrollFrames > 30)
			{
				_findScroll = false;
				_findSettle = null;
			}
			else
			{
				_findSettle = y;
			}
		}
		else if (++_findScrollFrames > 30)
		{
			_findScroll = false;
		}
	}

	/// <summary>The places found in a text of a part, as ranges of its characters, and whether each is the one gone to; null with none.</summary>
	private List<(int Start, int End, bool Current)>? Marks(object holder, EWikiFindIn @in)
	{
		if (_carding || !_finding || _matches.Count == 0 || !_matchesAt.TryGetValue((holder, @in), out List<int>? found))
		{
			return null;
		}
		return found.Select(i => (_matches[i].Start, _matches[i].Start + _matches[i].Length, i == _match)).ToList();
	}

	/// <summary>
	/// The places found in a piece of text about to be drawn at a point - a word, from a character of its part's text -
	/// marked behind it, amber, the one gone to stronger; and where that one is, noted for the scroll.
	/// </summary>
	private void Mark(List<(int Start, int End, bool Current)>? marks, string piece, int from, Vec2 at)
	{
		if (marks is null)
		{
			return;
		}
		float height = ImGui.GetTextLineHeight();
		foreach ((int start, int end, bool current) in marks)
		{
			int a = Math.Max(start, from), b = Math.Min(end, from + piece.Length);
			if (a >= b)
			{
				continue;
			}
			float x0 = ImGui.CalcTextSize(piece[..(a - from)]).X, x1 = ImGui.CalcTextSize(piece[..(b - from)]).X;
			ImGui.GetWindowDrawList().AddRectFilled(at + new Vec2(x0 - 1, 0), at + new Vec2(x1 + 1, height), current ? CurrentInk : FoundInk, 2f);
			if (current && a == start)
			{
				_matchY = at.Y - _pageScreenTop;
			}
		}
	}

	/// <summary>A line of plain text of a part, marked where it was found, before it is drawn at a point in the font pushed.</summary>
	private void MarkLine(object holder, EWikiFindIn @in, string text, Vec2 at) => Mark(Marks(holder, @in), text, 0, at);
}
