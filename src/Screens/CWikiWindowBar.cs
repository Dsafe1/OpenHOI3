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
/// The Wiki window's bar: back and forward, the player's country, the address box and what it finds, the text's size, and
/// the toast a copied address raises.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- The bar ------------------------------------------------------------------------------------------------------

	private void DrawBar()
	{
		CWikiWords w = _wiki.Words;
		CWikiTab tab = Tab;
		ImGui.BeginDisabled(tab.Back.Count == 0);
		if (ImGui.Button("<##back"))
		{
			Step(forward: false);
		}
		ImGui.EndDisabled();
		ImGui.SameLine();
		ImGui.BeginDisabled(tab.Forward.Count == 0);
		if (ImGui.Button(">##forward"))
		{
			Step(forward: true);
		}
		ImGui.EndDisabled();
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_HOME", "Home") + "##home"))
		{
			Navigate(CWiki.Home, remember: true);
		}
		ImGui.SameLine();
		DrawRandom();
		ImGui.SameLine();
		float buttons = ImGui.CalcTextSize(w.Text("WIKI_BAR_GO", "Go") + w.Text("WIKI_BAR_COPY", "Copy link") + w.Text("WIKI_BAR_REFRESH", "Refresh") + "Aa"
			+ w.Text("WIKI_BAR_SAVE", "Save") + w.Text("WIKI_BAR_NEW_NOTE", "New article")).X + 12 * ImGui.GetStyle().FramePadding.X + 6 * ImGui.GetStyle().ItemSpacing.X + 4;
		ImGui.SetNextItemWidth(Math.Max(160, ImGui.GetContentRegionAvail().X - buttons));
		bool entered = ImGui.InputTextWithHint("##address", w.Text("WIKI_BAR_HINT", "An address, or a name to search for"), ref _address, 256,
			ImGuiInputTextFlags.EnterReturnsTrue);
		_searching = ImGui.IsItemActive();
		// The search's index made as the box is clicked into, not at the first letter typed: the one wait is at the click.
		// A click on a frame the game is held - hours running, or a page being made - owes it to the first frame it is free.
		if (ImGui.IsItemActivated())
		{
			_warmOwed = true;
		}
		if (_warmOwed && !_gameBusy())
		{
			_warmOwed = false;
			_wiki.WarmSearch(_simulation.State);
		}
		_foundAt = new Vec2(ImGui.GetItemRectMin().X, ImGui.GetItemRectMax().Y + 2) - ImGui.GetWindowPos();
		_foundWidth = ImGui.GetItemRectSize().X;
		if (ImGui.IsItemEdited())
		{
			AddressEdited();
		}
		if (_searching && _found.Count > 0)
		{
			if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
			{
				_foundIndex = Math.Min(_found.Count - 1, _foundIndex + 1);
			}
			else if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
			{
				_foundIndex = Math.Max(-1, _foundIndex - 1);
			}
			else if (ImGui.IsKeyPressed(ImGuiKey.Escape))
			{
				_found.Clear();
			}
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_GO", "Go") + "##go") || entered)
		{
			GoToAddress();
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_COPY", "Copy link") + "##copy"))
		{
			ImGui.SetClipboardText(tab.Current.ToString());
			Toast(w.Text("WIKI_COPIED", "Copied $ADDRESS$", ("ADDRESS", tab.Current.ToString())));
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_REFRESH", "Refresh") + "##refresh"))
		{
			_built.RemoveAll(b => b.Address.Equals(tab.Current));
			_failures.Remove(tab.Current);
			tab.Want();
		}
		ImGui.SameLine();
		DrawSizeMenu();
		// Save: the page as a web page, or a picture of the window (CWikiExport) - not the page before while one is made.
		ImGui.SameLine();
		Export.Draw(tab.Stale ? null : tab.Page, MadeOn(tab));
		ImGui.SameLine();
		DrawNewArticle();
		if (_toast.Length > 0 && Time.GetTicksMsec() - _toastAt > 3000)
		{
			_toast = "";
		}
		if (_toast.Length > 0)
		{
			Disabled(_toast);
		}
	}

	/// <summary>The address box's text changed: the search's names under it, ten, while no hours run.</summary>
	private void AddressEdited()
	{
		_foundIndex = -1;
		if (_gameBusy() && !_address.StartsWith(CWikiAddress.Scheme, StringComparison.OrdinalIgnoreCase))
		{
			// Run once the game is not held; said only where hours hold it, a page being made being a moment's wait.
			_searchOwed = true;
			if (_making is null)
			{
				Toast(_wiki.Words.Text("WIKI_SEARCH_WAITS", "The search waits while the game runs."));
			}
		}
		_found = _address.StartsWith(CWikiAddress.Scheme, StringComparison.OrdinalIgnoreCase) || _gameBusy() || _address.Trim().Length == 0
			? new() : _wiki.Search(_simulation.State, _address, 10);
	}

	/// <summary>Enter in the address box, or Go: the address's page, else the name chosen or of that name, else the search's results.</summary>
	private void GoToAddress()
	{
		string asked = _address.Trim();
		if (CWikiAddress.Parse(asked) is { } address)
		{
			Navigate(address, remember: true);
		}
		else if (_foundIndex >= 0 && _foundIndex < _found.Count)
		{
			Navigate(_found[_foundIndex].Address, remember: true);
		}
		else if (_found.FirstOrDefault(f => string.Equals(f.Name, asked, StringComparison.CurrentCultureIgnoreCase)) is { Name: not null } named)
		{
			Navigate(named.Address, remember: true);
		}
		else if (asked.Length > 0 && CWikiAddress.Parse(CWikiAddress.Scheme + "search/" + asked) is { } results)
		{
			Navigate(results, remember: true);
		}
		else if (_found.Count > 0)
		{
			Navigate(_found[0].Address, remember: true);
		}
		else
		{
			Toast(_wiki.Words.Text("WIKI_NOTHING_FOUND", "Nothing found for \"$TEXT$\".", ("TEXT", _address)));
		}
	}

	/// <summary>
	/// "Aa": the text's size, small, normal or large, for every page, kept for the program's run (<see cref="CImGuiTypeface.WikiSize"/>);
	/// and galleries or tables, kept with the player's settings (<see cref="Galleries"/>).
	/// </summary>
	private void DrawSizeMenu()
	{
		CWikiWords w = _wiki.Words;
		if (ImGui.Button("Aa##textsize"))
		{
			ImGui.OpenPopup("ohp_textsize");
		}
		if (ImGui.IsItemHovered())
		{
			Tooltip(w.Text("WIKI_BAR_TEXT_SIZE_GALLERY", "The text's size, and government and laws as a gallery or a table"));
		}
		if (ImGui.BeginPopup("ohp_textsize"))
		{
			DrawHintsSwitch();
			string[] names =
			{
				w.Text("WIKI_TEXT_SMALL", "Small"), w.Text("WIKI_TEXT_NORMAL", "Normal"), w.Text("WIKI_TEXT_LARGE", "Large"),
			};
			for (int i = 0; i < names.Length; i++)
			{
				if (ImGui.Selectable(names[i] + "##size" + i, CImGuiTypeface.WikiSize == i))
				{
					CImGuiTypeface.SetWikiSize(i);
				}
			}
			// And, for every page, government and laws as galleries or as tables (CWikiWindowGallery).
			DrawGallerySwitch();
			ImGui.EndPopup();
		}
	}

	private void Toast(string text)
	{
		_toast = text;
		_toastAt = Time.GetTicksMsec();
	}

	/// <summary>
	/// The names found for what is typed, in a list over the page under the address box while the box or the list has
	/// the keys or the mouse: a row a page, its kind on the right; the arrows choose one, Enter or a click opens it.
	/// </summary>
	private void DrawFound()
	{
		if (_found.Count == 0 || !(_searching || _overFound))
		{
			_overFound = false;
			return;
		}
		ImGui.SetCursorPos(_foundAt);
		ImGui.PushStyleColor(ImGuiCol.ChildBg, ImGui.GetStyle().Colors[(int)ImGuiCol.PopupBg]);
		if (ImGui.BeginChild("ohp_found", new Vec2(_foundWidth, 0), ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
		{
			float inner = ImGui.GetContentRegionAvail().X;
			bool held = false;
			for (int i = 0; i < _found.Count; i++)
			{
				(CWikiAddress address, string name, string kind) = _found[i];
				float y = ImGui.GetCursorPosY();
				if (ImGui.Selectable($"{name}##found{address}", i == _foundIndex))
				{
					_go = address;
				}
				held |= ImGui.IsItemActive();
				ImGui.SetCursorPos(new Vec2(Math.Max(ImGui.CalcTextSize(name).X + 16, inner - ImGui.CalcTextSize(kind).X), y));
				Coloured(Muted, kind);
			}
			// Kept while a row is held, until its release opens it. The press takes the keys from the address box, so the
			// list stands on this alone; and the library's plain hover answers no while an item - the row pressed - is held.
			_overFound = held || ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
		}
		ImGui.EndChild();
		ImGui.PopStyleColor();
	}
}
