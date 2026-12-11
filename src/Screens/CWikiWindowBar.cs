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
/// The Wiki window's bar: back and forward, refresh, home, the address box with its lens and what it finds, go, and the
/// menu - share, a new article, a random article, the text's size and the pages' switches - and the toast a copied address
/// raises.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- The bar ------------------------------------------------------------------------------------------------------

	/// <summary>Whether the bar's menu is to be opened on the next frame as if its button were pressed: <c>--wikitry=menu</c>.</summary>
	private bool _menuWanted;

	private void DrawBar()
	{
		CWikiWords w = _wiki.Words;
		CWikiTab tab = Tab;
		Export.Frame();
		// Disabled where there is nowhere to go.
		if (IconButton("back", EBarIcon.Back, null, enabled: tab.Back.Count > 0))
		{
			Step(forward: false);
		}
		ImGui.SameLine();
		if (IconButton("forward", EBarIcon.Forward, null, enabled: tab.Forward.Count > 0))
		{
			Step(forward: true);
		}
		ImGui.SameLine();
		if (IconButton("refresh", EBarIcon.Refresh, w.Text("WIKI_BAR_REFRESH", "Refresh")))
		{
			_built.RemoveAll(b => b.Address.Equals(tab.Current));
			_failures.Remove(tab.Current);
			tab.Want();
		}
		ImGui.SameLine();
		if (IconButton("home", EBarIcon.Home, w.Text("WIKI_BAR_HOME", "Home")))
		{
			Navigate(CWiki.Home, remember: true);
		}
		ImGui.SameLine();
		ImGuiStylePtr style = ImGui.GetStyle();
		float side = ImGui.GetFrameHeight();
		// A browser look's box is a pill that holds Go at its right end: drawn first, the box over it without a frame of its own.
		float pill = 0;
		if (Browser)
		{
			pill = Math.Max(160 + side, ImGui.GetContentRegionAvail().X - side - style.ItemSpacing.X);
			DrawAddressPill(pill);
			ImGui.SetNextItemWidth(pill - side);
			ImGui.PushStyleColor(ImGuiCol.FrameBg, Clear);
			ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, Clear);
			ImGui.PushStyleColor(ImGuiCol.FrameBgActive, Clear);
		}
		else
		{
			float buttons = 2 * side + 2 * style.ItemSpacing.X + 4;
			ImGui.SetNextItemWidth(Math.Max(160, ImGui.GetContentRegionAvail().X - buttons));
		}
		// The lens at the box's left, in the room a wider padding leaves before its text.
		float lens = side;
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vec2(lens, style.FramePadding.Y));
		bool entered = ImGui.InputTextWithHint("##address", w.Text("WIKI_BAR_HINT", "An address, or a name to search for"), ref _address, 256,
			ImGuiInputTextFlags.EnterReturnsTrue);
		CImGuiText.Typed(_address);
		ImGui.PopStyleVar();
		if (Browser)
		{
			ImGui.PopStyleColor(3);
		}
		Vec2 box = ImGui.GetItemRectMin();
		DrawBarIcon(EBarIcon.Lens, box + new Vec2(lens * 0.55f, ImGui.GetItemRectSize().Y / 2), lens, ImGui.GetColorU32(ImGuiCol.TextDisabled));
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
		_foundWidth = Browser ? pill : ImGui.GetItemRectSize().X;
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
		// A browser look's Go in the pill's end, against the box.
		ImGui.SameLine(0, Browser ? 0 : -1);
		if (IconButton("go", EBarIcon.Go, w.Text("WIKI_BAR_GO", "Go")) || entered)
		{
			GoToAddress();
		}
		ImGui.SameLine();
		DrawMenu();
		DrawNewArticle();
		OpenRandom();
		if (_toast.Length > 0 && Time.GetTicksMsec() - _toastAt > 3000)
		{
			_toast = "";
		}
		if (_toast.Length > 0)
		{
			if (Browser)
			{
				DrawMaterialToast(_toast);
			}
			else
			{
				Disabled(_toast);
			}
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
			? new() : _wiki.Search(_simulation.State, _address, 10, _player);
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
	/// The menu at the bar's right, "☰": "Share" - the page's address copied, the page saved as a web page or a picture,
	/// its card, a war's squares, a map video (<see cref="CWikiExport"/>, <see cref="DrawShareItems"/>) - "New article",
	/// "Random article", "Font size" - small, normal or large for every page, kept with the player's settings (<see cref="CImGuiTypeface.WikiSize"/>)
	/// - "Theme" - the window and its pages Classic, Light or Dark, kept with the player's settings (<see cref="Look"/>) -
	/// the explanations shown, and last "About the Wiki" (<see cref="DrawAboutItem"/>).
	/// </summary>
	private void DrawMenu()
	{
		CWikiWords w = _wiki.Words;
		CWikiTab tab = Tab;
		if (IconButton("menu", EBarIcon.Menu, w.Text("WIKI_BAR_MENU", "Menu"), open: ImGui.IsPopupOpen("ohp_menu")) || _menuWanted)
		{
			// Or opened by --wikitry=menu, for a picture of it.
			_menuWanted = false;
			ImGui.OpenPopup("ohp_menu");
		}
		// Under the button, its right edge on the button's.
		ImGui.SetNextWindowPos(new Vec2(ImGui.GetItemRectMax().X, ImGui.GetItemRectMax().Y + 2), ImGuiCond.Appearing, new Vec2(1, 0));
		if (!BeginChromePopup("ohp_menu"))
		{
			return;
		}
		// The items' height and side padding of a browser look, for the menu and its submenus.
		(int, int) items = PushMenuItems();
		if (BeginBarMenu(w.Text("WIKI_MENU_SHARE", "Share") + "##share"))
		{
			if (ImGui.Selectable(w.Text("WIKI_BAR_COPY", "Copy link") + "##copy"))
			{
				ImGui.SetClipboardText(tab.Current.ToString());
				Toast(w.Text("WIKI_COPIED", "Copied $ADDRESS$", ("ADDRESS", tab.Current.ToString())));
			}
			// The page as a web page, or a picture of the window - not the page before while one is made - and what it shares.
			Export.DrawItems(tab.Stale ? null : tab.Page, MadeOn(tab));
			ImGui.EndMenu();
		}
		DrawNewArticleItem();
		DrawRandomItem();
		if (BeginBarMenu(w.Text("WIKI_MENU_FONT_SIZE", "Font size") + "##textsize"))
		{
			string[] names =
			{
				w.Text("WIKI_TEXT_SMALL", "Small"), w.Text("WIKI_TEXT_NORMAL", "Normal"), w.Text("WIKI_TEXT_LARGE", "Large"),
			};
			for (int i = 0; i < names.Length; i++)
			{
				if (ImGui.Selectable(names[i] + "##size" + i, CImGuiTypeface.WikiSize == i))
				{
					CImGuiTypeface.SetWikiSize(i);
					SettingChosen();
				}
			}
			ImGui.EndMenu();
		}
		DrawThemeMenu();
		MenuSeparator();
		DrawHintsSwitch();
		MenuSeparator();
		DrawAboutItem();
		Pop(items);
		ImGui.EndPopup();
	}

	/// <summary>
	/// A drawn icon of the bar's: the typeface has no glyph for a refresh, a menu or a lens, and its arrow (U+2192) is too
	/// small to read on a button; back, forward and home are drawn too, so that the six read as one set - the typeface's
	/// "&lt;", "&gt;" and house (U+2302) came out thin beside the others.
	/// </summary>
	private enum EBarIcon
	{
		Back,
		Forward,
		Refresh,
		Home,
		Go,
		Menu,
		Lens,
	}

	/// <summary>
	/// A square button of the bar's with an icon drawn on it, what it does on hover if anything; answers a press. Faded
	/// where it cannot be pressed - the library fades the button and, through the style's alpha, the icon on it. In the
	/// Light and Dark looks a round one instead (<see cref="MaterialIconButton"/>), the menu's marked while open.
	/// </summary>
	private bool IconButton(string id, EBarIcon icon, string? tip, bool enabled = true, bool open = false)
	{
		if (Browser)
		{
			return MaterialIconButton(id, icon, tip, enabled, open);
		}
		float side = ImGui.GetFrameHeight();
		ImGui.BeginDisabled(!enabled);
		bool pressed = ImGui.Button("##" + id, new Vec2(side, side));
		Vec2 min = ImGui.GetItemRectMin();
		DrawBarIcon(icon, min + new Vec2(side / 2, side / 2), side, ImGui.GetColorU32(ImGuiCol.Text));
		if (tip is not null && ImGui.IsItemHovered())
		{
			Tooltip(tip);
		}
		ImGui.EndDisabled();
		return pressed;
	}

	/// <summary>
	/// An icon drawn about a centre, for a button <paramref name="side"/> high: a chevron, an open circle with its arrow, a
	/// house, an arrow, three bars, or a lens.
	/// </summary>
	private static void DrawBarIcon(EBarIcon icon, Vec2 centre, float side, uint colour)
	{
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		float stroke = Math.Max(1.4f, side * 0.075f);
		switch (icon)
		{
			case EBarIcon.Back:
			case EBarIcon.Forward:
			{
				// A chevron, its point the way it goes.
				float half = side * 0.2f, reach = side * 0.1f * (icon == EBarIcon.Back ? -1 : 1);
				draw.PathLineTo(centre + new Vec2(-reach, -half));
				draw.PathLineTo(centre + new Vec2(reach, 0));
				draw.PathLineTo(centre + new Vec2(-reach, half));
				draw.PathStroke(colour, ImDrawFlags.None, stroke);
				break;
			}
			case EBarIcon.Home:
			{
				// A roof wider than its walls, the walls and the floor, and a filled door.
				float eaves = side * 0.25f, wall = side * 0.16f;
				float apex = centre.Y - side * 0.25f, eave = centre.Y - side * 0.02f, floor = centre.Y + side * 0.22f;
				// Where the walls meet the roof's slope.
				float meet = apex + (eave - apex) * wall / eaves;
				draw.PathLineTo(new Vec2(centre.X - eaves, eave));
				draw.PathLineTo(new Vec2(centre.X, apex));
				draw.PathLineTo(new Vec2(centre.X + eaves, eave));
				draw.PathStroke(colour, ImDrawFlags.None, stroke);
				draw.PathLineTo(new Vec2(centre.X - wall, meet));
				draw.PathLineTo(new Vec2(centre.X - wall, floor));
				draw.PathLineTo(new Vec2(centre.X + wall, floor));
				draw.PathLineTo(new Vec2(centre.X + wall, meet));
				draw.PathStroke(colour, ImDrawFlags.None, stroke);
				float door = side * 0.05f;
				draw.AddRectFilled(new Vec2(centre.X - door, floor - side * 0.13f), new Vec2(centre.X + door, floor), colour);
				break;
			}
			case EBarIcon.Refresh:
			{
				// Clockwise, from just past the top round to it, the arrow at the top pointing on along the circle.
				float radius = side * 0.24f;
				float start = -MathF.PI / 2 + 0.75f, end = MathF.PI * 1.5f - 0.15f;
				draw.PathArcTo(centre, radius, start, end, 24);
				draw.PathStroke(colour, ImDrawFlags.None, stroke);
				Vec2 tip = centre + new Vec2(MathF.Cos(end), MathF.Sin(end)) * radius;
				Vec2 along = new(-MathF.Sin(end), MathF.Cos(end)), outward = new(MathF.Cos(end), MathF.Sin(end));
				float head = side * 0.16f;
				draw.AddTriangleFilled(tip + along * head * 1.1f, tip + outward * head - along * head * 0.2f, tip - outward * head - along * head * 0.2f, colour);
				break;
			}
			case EBarIcon.Go:
			{
				// A shaft and a filled head, pointing right.
				float half = side * 0.26f, head = side * 0.17f;
				Vec2 tip = centre + new Vec2(half, 0);
				draw.AddLine(centre - new Vec2(half, 0), tip - new Vec2(head * 0.8f, 0), colour, stroke);
				draw.AddTriangleFilled(tip, tip - new Vec2(head * 1.2f, head), tip - new Vec2(head * 1.2f, -head), colour);
				break;
			}
			case EBarIcon.Menu:
			{
				// Three bars on whole pixels, so that each is sharp.
				float half = MathF.Round(side * 0.24f), gap = MathF.Round(side * 0.18f), thick = MathF.Max(1, MathF.Round(stroke));
				Vec2 middle = new(MathF.Round(centre.X), MathF.Round(centre.Y));
				for (int i = -1; i <= 1; i++)
				{
					Vec2 at = middle + new Vec2(0, i * gap);
					draw.AddRectFilled(new Vec2(at.X - half, at.Y), new Vec2(at.X + half, at.Y + thick), colour);
				}
				break;
			}
			case EBarIcon.Lens:
			{
				float radius = side * 0.2f;
				Vec2 glass = centre - new Vec2(radius * 0.3f, radius * 0.3f);
				draw.AddCircle(glass, radius, colour, 20, stroke);
				Vec2 diagonal = new(0.7071f, 0.7071f);
				draw.AddLine(glass + diagonal * radius, glass + diagonal * radius * 2.1f, colour, stroke * 1.3f);
				break;
			}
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
				Coloured(Browser ? Look.InkMuted : Muted, kind);
			}
			// Kept while a row is held, until its release opens it. The press takes the keys from the address box, so the
			// list stands on this alone; and the library's plain hover answers no while an item - the row pressed - is held.
			_overFound = held || ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
		}
		ImGui.EndChild();
		ImGui.PopStyleColor();
	}
}
