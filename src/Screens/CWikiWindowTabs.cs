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
/// The Wiki window's tabs (<see cref="CWikiTab"/>): opened, closed, shown and drawn over the page.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- The tabs -----------------------------------------------------------------------------------------------------

	/// <summary>A tab opened after the one shown, at a link; shown at once with <paramref name="front"/>, else left behind it as a browser does.</summary>
	private void OpenTab(CWikiAddress address, string text, bool front)
	{
		// A command has no page to open a tab for: it is run.
		if (address.Kind == EWikiKind.Export)
		{
			RunCommand(address);
			return;
		}
		var tab = new CWikiTab(_nextTab++, address) { Named = text, ScrollWanted = 0 };
		Load(tab);
		_tabs.Insert(_active + 1, tab);
		if (front)
		{
			_active++;
			_selectTab = tab;
			TabShown();
		}
	}

	/// <summary>A tab closed; the last one closed hides the window, as a browser's does, and is kept for the top bar's button.</summary>
	private void CloseTab(CWikiTab tab)
	{
		if (_tabs.Count == 1)
		{
			_shown = false;
			return;
		}
		int index = _tabs.IndexOf(tab);
		if (index < 0)
		{
			return;
		}
		_tabs.RemoveAt(index);
		if (index < _active || _active == _tabs.Count)
		{
			_active--;
		}
		_selectTab = Tab;
		TabShown();
	}

	/// <summary>Another tab shown: the address box says its address.</summary>
	private void TabShown()
	{
		_address = Tab.Current.ToString();
		_found.Clear();
		Load(Tab);
	}

	/// <summary>
	/// The tabs as a save keeps them (<see cref="Content.Saves.CSaveWikiTabs"/>; wiki.md, section 5): each tab's address, a
	/// past revision's day with it, its title and how far down its page stood, and which is in front. Read on the frame's
	/// thread, as every save is written.
	/// </summary>
	public Content.Saves.CSavedWikiTabs KeptTabs() => new(
		_tabs.Select(tab => new Content.Saves.CSavedWikiTab(tab.Current.ToString(), tab.Title, (int)MathF.Round(Math.Clamp(tab.ScrollWanted ?? tab.Scroll, 0f, 10_000_000f)))).ToList(),
		_active);

	/// <summary>
	/// The tabs a save kept, in place of the one at the main page: each at its address, titled as it was and scrolled
	/// to where it stood once drawn, the one in front shown. No page is made here - the front one's is when the window is
	/// shown, the others' when each is chosen. An address this build does not read, or a command's, is left out; with
	/// none left the window keeps its one tab. Before the window is first shown.
	/// </summary>
	public void TakeUpTabs(Content.Saves.CSavedWikiTabs kept)
	{
		var tabs = new List<CWikiTab>();
		int front = 0;
		for (int i = 0; i < kept.Tabs.Count; i++)
		{
			Content.Saves.CSavedWikiTab saved = kept.Tabs[i];
			if (CWikiAddress.Parse(saved.Address) is not { } address || address.Kind == EWikiKind.Export)
			{
				continue;
			}
			if (i <= kept.Front)
			{
				front = tabs.Count;
			}
			tabs.Add(new CWikiTab(_nextTab++, address) { Named = saved.Title, ScrollWanted = Math.Max(0, saved.Scroll) });
		}
		if (tabs.Count == 0)
		{
			return;
		}
		_tabs.Clear();
		_tabs.AddRange(tabs);
		_active = Math.Min(front, _tabs.Count - 1);
		_selectTab = Tab;
		_address = Tab.Current.ToString();
	}

	/// <summary>A new tab at the main page, in front: the bar's "+", or Ctrl+T.</summary>
	private void NewTab() => OpenTab(CWiki.Home, _wiki.Words.Text("WIKI_KIND_MAIN", "Main page"), front: true);

	/// <summary>
	/// The tabs above the page, as a browser's: each titled by its page's title, shortened, its address on hover; a click
	/// shows one, its cross or the middle button closes it; a "+" after them opens a new one at the main page.
	/// </summary>
	private void DrawTabs()
	{
		if (!ImGui.BeginTabBar("ohp_tabs", ImGuiTabBarFlags.FittingPolicyScroll | ImGuiTabBarFlags.TabListPopupButton))
		{
			return;
		}
		CWikiTab? close = null;
		int shown = -1;
		for (int i = 0; i < _tabs.Count; i++)
		{
			CWikiTab tab = _tabs[i];
			bool open = true;
			string title = tab.Title.Length > 30 ? tab.Title[..29].TrimEnd() + "…" : tab.Title;
			// A tab whose page is being made, and has been a moment: its title faded after an ellipsis.
			bool spinning = tab.Spinning;
			if (spinning)
			{
				title = "… " + title;
				ImGui.PushStyleColor(ImGuiCol.Text, Browser ? Look.InkMuted : Muted);
			}
			// The library's own tooltip of a clipped tab is not shown: the window's below says the title already, and its address.
			ImGuiTabItemFlags flags = ImGuiTabItemFlags.NoTooltip | (tab == _selectTab ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None);
			bool selected = ImGui.BeginTabItem(title + "###wikitab" + tab.Id, ref open, flags);
			if (spinning)
			{
				ImGui.PopStyleColor();
			}
			if (ImGui.IsItemHovered() || _forcedTabTip && tab == Tab)
			{
				Tooltip(tab.Title + "\n" + tab.Current + (spinning ? "\n" + _wiki.Words.Text("WIKI_LOADING", "Loading…") : ""));
				if (ImGui.IsMouseReleased(ImGuiMouseButton.Middle))
				{
					close = tab;
				}
			}
			if (selected)
			{
				shown = i;
				ImGui.EndTabItem();
			}
			if (!open)
			{
				close = tab;
			}
		}
		bool plus = ImGui.TabItemButton("+##newtab", ImGuiTabItemFlags.Trailing | ImGuiTabItemFlags.NoTooltip);
		if (ImGui.IsItemHovered())
		{
			Tooltip(_wiki.Words.Text("WIKI_NEW_TAB", "New tab (Ctrl+T)"));
		}
		ImGui.EndTabBar();
		// A tab the window chose is shown once the bar has it chosen; until then what the bar says is the frame before's.
		if (_selectTab is not null)
		{
			if (shown >= 0 && _tabs[shown] == _selectTab)
			{
				_selectTab = null;
			}
		}
		else if (shown >= 0 && shown != _active)
		{
			_active = shown;
			TabShown();
		}
		if (close is not null)
		{
			CloseTab(close);
		}
		if (plus)
		{
			NewTab();
		}
	}
}
