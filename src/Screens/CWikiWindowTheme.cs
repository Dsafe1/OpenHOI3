using System;
using System.Collections.Generic;
using ImGuiNET;
using OpenHOI3.Interface.Wiki;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The Wiki window's four looks (<see cref="CWikiPalette"/>): <b>Classic</b>, the mod windows' look it was first drawn
/// in, window and pages alike; and <b>Light</b>, <b>Dark</b> and <b>Army</b>, the window's own controls - the frame and its title, the
/// bar, the menu and its popups, the tabs, Article and Talk, the scrollbar - as a browser's in Material Design 3's
/// shapes, made with the library's own colours, measures and draw list, no font, icon or picture of its own, round a page
/// in an encyclopedia's colours. What is pushed for the controls is popped before the page is begun, and the page's
/// colours are pushed inside it (<c>docs/mechanics/wiki.md</c>, section 5, <i>Themes</i>).
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- The looks ----------------------------------------------------------------------------------------------------

	/// <summary>The look the window and its pages are drawn in: kept in the player's settings by the session.</summary>
	public CWikiPalette Look { get; set; } = CWikiPalette.Dark;

	/// <summary>The look's name, as it is chosen in the menu: for the session to write it down.</summary>
	public event Action<string>? LookChanged;

	/// <summary>Whether the window's controls are drawn as a browser's (Light, Dark and Army), else as the library's (Classic).</summary>
	private bool Browser => Look.Browser;

	/// <summary>A look chosen in the menu, taken at the next frame's start, so that what a frame pushed it pops.</summary>
	private CWikiPalette? _lookNext;

	/// <summary>How far down the window, from its top, the bar and the tabs reach, as last drawn: their backdrop's height.</summary>
	private float _chromeBottom;

	/// <summary>What the window's background was before a browser look's was pushed: the Classic page's backdrop, kept.</summary>
	private Vec4 _pageBackdrop;

	/// <summary>The style's colours the page's pushed over, as they were: a mod's page is drawn in them, as in its window.</summary>
	private readonly List<(ImGuiCol Col, Vec4 Colour)> _underPage = new();

	private static readonly Vec4 Clear = new(0, 0, 0, 0);

	/// <summary>A colour as the draw list takes it, not faded by the style's alpha.</summary>
	private static uint Ink(Vec4 colour) => ImGui.ColorConvertFloat4ToU32(colour);

	/// <summary>A state layer: a colour with a share of another laid over it, as Material marks hover and press.</summary>
	private static Vec4 Layer(Vec4 under, Vec4 over, float share)
	{
		Vec4 laid = Vec4.Lerp(under, over, share);
		laid.W = 1f;
		return laid;
	}

	/// <summary>The look chosen in the menu: taken at the next frame's start.</summary>
	private void ChooseLook(CWikiPalette look) => _lookNext = look;

	/// <summary>A look chosen in the frame before taken, and told.</summary>
	private void TakeLook()
	{
		if (_lookNext is not { } next)
		{
			return;
		}
		_lookNext = null;
		if (Look != next)
		{
			Look = next;
			_chromeBottom = 0;
			LookChanged?.Invoke(next.Name);
		}
	}

	/// <summary>
	/// A look's colours as each push gives them, in the order pushed, made once for the look the first time it is drawn in
	/// and kept for the window's life - so that a frame pushes them without making anything (a frame used to make a dozen
	/// lists of them, some 3 KB to collect every frame the window was shown).
	/// </summary>
	private sealed class LookColours
	{
		public required CWikiPalette Look { get; init; }

		/// <summary>The window's frame and title (<see cref="PushFrameLook"/>).</summary>
		public required (ImGuiCol Col, Vec4 Colour)[] Frame { get; init; }

		/// <summary>The bar, the tabs, the find bar and their popups (<see cref="PushChrome"/>).</summary>
		public required (ImGuiCol Col, Vec4 Colour)[] Chrome { get; init; }

		/// <summary>The page's window's scrollbar, after its backdrop, which is pushed on its own (<see cref="PushPageFrame"/>).</summary>
		public required (ImGuiCol Col, Vec4 Colour)[] PageFrame { get; init; }

		/// <summary>The page's own colours (<see cref="PushPage"/>), for a look with a page of its own.</summary>
		public required (ImGuiCol Col, Vec4 Colour)[] Page { get; init; }

		/// <summary>The new article's field and buttons (<see cref="PushDialogControls"/>).</summary>
		public required (ImGuiCol Col, Vec4 Colour)[] Dialog { get; init; }
	}

	/// <summary>The looks' colours made so far: four at most, one a look drawn in.</summary>
	private readonly List<LookColours> _lookColours = new();

	/// <summary>The look's colours, made the first time it is asked for.</summary>
	private LookColours ColoursOf(CWikiPalette look)
	{
		foreach (LookColours made in _lookColours)
		{
			if (ReferenceEquals(made.Look, look))
			{
				return made;
			}
		}
		LookColours colours = MakeColours(look);
		_lookColours.Add(colours);
		return colours;
	}

	private static LookColours MakeColours(CWikiPalette p)
	{
		Vec4 border = p.Border ?? p.Muted, field = p.PageField ?? p.BoxGround, control = p.Control ?? p.BoxGround;
		Vec4 hover = p.ControlHover ?? control, pressed = p.ControlPressed ?? hover;
		return new LookColours
		{
			Look = p,
			Frame = new[]
			{
				(ImGuiCol.WindowBg, p.Window), (ImGuiCol.TitleBg, p.Window), (ImGuiCol.TitleBgActive, p.Window),
				(ImGuiCol.TitleBgCollapsed, p.Window), (ImGuiCol.Border, p.Outline), (ImGuiCol.Text, p.Ink), (ImGuiCol.ButtonHovered, p.Hover),
				(ImGuiCol.ButtonActive, p.Pressed), (ImGuiCol.ResizeGrip, p.InkDisabled with { W = 0.5f }),
				(ImGuiCol.ResizeGripHovered, p.Accent with { W = 0.6f }), (ImGuiCol.ResizeGripActive, p.Accent),
			},
			Chrome = new[]
			{
				(ImGuiCol.Text, p.Ink), (ImGuiCol.TextDisabled, p.InkMuted), (ImGuiCol.PopupBg, p.Menu),
				(ImGuiCol.Border, p.Outline), (ImGuiCol.Separator, p.Outline), (ImGuiCol.FrameBg, p.Box), (ImGuiCol.FrameBgHovered, p.Hover),
				(ImGuiCol.FrameBgActive, p.Hover), (ImGuiCol.Button, p.Box), (ImGuiCol.ButtonHovered, p.Hover), (ImGuiCol.ButtonActive, p.Pressed),
				(ImGuiCol.Header, p.Hover), (ImGuiCol.HeaderHovered, p.Hover), (ImGuiCol.HeaderActive, p.Pressed),
				(ImGuiCol.Tab, p.Bar), (ImGuiCol.TabHovered, p.Hover), (ImGuiCol.TabSelected, p.Window), (ImGuiCol.TabDimmed, p.Bar),
				(ImGuiCol.TabDimmedSelected, p.Window), (ImGuiCol.CheckMark, p.Accent), (ImGuiCol.TextSelectedBg, p.Accent with { W = 0.35f }),
				(ImGuiCol.ScrollbarBg, Clear), (ImGuiCol.ScrollbarGrab, p.Pressed), (ImGuiCol.ScrollbarGrabHovered, p.InkDisabled),
				(ImGuiCol.ScrollbarGrabActive, p.InkMuted),
			},
			PageFrame = new[]
			{
				(ImGuiCol.ScrollbarBg, Clear), (ImGuiCol.ScrollbarGrab, p.Pressed), (ImGuiCol.ScrollbarGrabHovered, p.InkDisabled),
				(ImGuiCol.ScrollbarGrabActive, p.InkMuted),
			},
			Page = new[]
			{
				(ImGuiCol.Text, p.Text ?? p.Heading), (ImGuiCol.TextDisabled, p.Muted), (ImGuiCol.ChildBg, Clear), (ImGuiCol.PopupBg, p.Popup ?? p.BoxGround),
				(ImGuiCol.Border, border), (ImGuiCol.BorderShadow, Clear), (ImGuiCol.Separator, border), (ImGuiCol.SeparatorHovered, p.Link),
				(ImGuiCol.SeparatorActive, p.Link), (ImGuiCol.FrameBg, field), (ImGuiCol.FrameBgHovered, field), (ImGuiCol.FrameBgActive, field),
				(ImGuiCol.Button, control), (ImGuiCol.ButtonHovered, hover), (ImGuiCol.ButtonActive, pressed), (ImGuiCol.Header, hover),
				(ImGuiCol.HeaderHovered, hover), (ImGuiCol.HeaderActive, pressed), (ImGuiCol.CheckMark, p.Link), (ImGuiCol.SliderGrab, p.Link),
				(ImGuiCol.SliderGrabActive, p.Link), (ImGuiCol.TableHeaderBg, p.TableHeader ?? p.Band), (ImGuiCol.TableBorderStrong, border),
				(ImGuiCol.TableBorderLight, border), (ImGuiCol.TableRowBg, Clear), (ImGuiCol.TableRowBgAlt, p.Stripe ?? Clear),
				(ImGuiCol.TextSelectedBg, p.Link with { W = 0.3f }), (ImGuiCol.ScrollbarBg, Clear), (ImGuiCol.ScrollbarGrab, p.Pressed),
				(ImGuiCol.ScrollbarGrabHovered, p.InkDisabled), (ImGuiCol.ScrollbarGrabActive, p.InkMuted),
			},
			Dialog = new[]
			{
				(ImGuiCol.FrameBg, p.Field), (ImGuiCol.FrameBgHovered, Layer(p.Field, p.Ink, 0.04f)),
				(ImGuiCol.FrameBgActive, Layer(p.Field, p.Ink, 0.04f)), (ImGuiCol.Button, p.Hover), (ImGuiCol.ButtonHovered, p.Pressed),
				(ImGuiCol.ButtonActive, p.InkDisabled),
			},
		};
	}

	private static int PushColours((ImGuiCol Col, Vec4 Colour)[] colours)
	{
		foreach ((ImGuiCol col, Vec4 colour) in colours)
		{
			ImGui.PushStyleColor(col, colour);
		}
		return colours.Length;
	}

	private static void Pop((int Colours, int Vars) pushed)
	{
		ImGui.PopStyleColor(pushed.Colours);
		ImGui.PopStyleVar(pushed.Vars);
	}

	/// <summary>The window's frame, its title and its background, pushed before it is begun and popped once it is.</summary>
	private (int, int) PushFrameLook()
	{
		_pageBackdrop = ImGui.GetStyle().Colors[(int)ImGuiCol.WindowBg];
		if (!Browser)
		{
			return (0, 0);
		}
		int colours = PushColours(ColoursOf(Look).Frame);
		ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 12f);
		return (colours, 1);
	}

	/// <summary>
	/// The bar, the tabs, the find bar and what drops from them: the look's colours, rounder shapes and a little more room,
	/// pushed after the window is begun and popped before the page is.
	/// </summary>
	private (int, int) PushChrome()
	{
		if (!Browser)
		{
			return (0, 0);
		}
		int colours = PushColours(ColoursOf(Look).Chrome);
		ImGuiStylePtr style = ImGui.GetStyle();
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, style.FramePadding + new Vec2(2, 3));
		ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, style.ItemSpacing + new Vec2(4, 0));
		ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 8f);
		ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 8f);
		ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 12f);
		ImGui.PushStyleVar(ImGuiStyleVar.TabRounding, 8f);
		ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, 12f);
		return (colours, 7);
	}

	/// <summary>
	/// The chrome's look round a popup of its own (<see cref="PushChrome"/>) - the infobox's, a table's or a picture's menu -
	/// pushed only while it is open, opened this frame included (the library marks a popup open as it is asked to open): a
	/// frame where none is shown pushes nothing for it. Asked in the popup's own place, as its begin is.
	/// </summary>
	private (int, int) PushChromeFor(string popup) => ImGui.IsPopupOpen(popup) ? PushChrome() : (0, 0);

	/// <summary>
	/// The page's own window: its backdrop the look's page colour - the window's as it was in the Classic look - and the
	/// scrollbar's rounder shape, pushed around its begin alone.
	/// </summary>
	private (int, int) PushPageFrame()
	{
		if (!Browser)
		{
			return (0, 0);
		}
		ImGui.PushStyleColor(ImGuiCol.ChildBg, Look.Page ?? _pageBackdrop);
		int colours = 1 + PushColours(ColoursOf(Look).PageFrame);
		ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, 12f);
		ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, 10f);
		return (colours, 2);
	}

	/// <summary>
	/// The page's colours over the style's, pushed inside the page's window - and around a page's preview - and popped
	/// before it ends: its words, its borders and tables, its tooltips, the buttons and fields on it, a frame's edge a
	/// pixel wide so that a field shows on a light page. Nothing in the Classic look, whose page is the style's. What the
	/// style held is kept, for a mod's page to be drawn in (<see cref="PushUnderPage"/>).
	/// </summary>
	private (int, int) PushPage()
	{
		if (!Look.OwnPage)
		{
			return (0, 0);
		}
		(ImGuiCol Col, Vec4 Colour)[] colours = ColoursOf(Look).Page;
		_underPage.Clear();
		ImGuiStylePtr style = ImGui.GetStyle();
		foreach ((ImGuiCol col, _) in colours)
		{
			_underPage.Add((col, style.Colors[(int)col]));
		}
		int pushed = PushColours(colours);
		ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
		return (pushed, 1);
	}

	/// <summary>The style's colours as they were under the page's, pushed back - for a mod's page, drawn as in its own window.</summary>
	private (int, int) PushUnderPage()
	{
		if (!Look.OwnPage || _underPage.Count == 0)
		{
			return (0, 0);
		}
		foreach ((ImGuiCol col, Vec4 colour) in _underPage)
		{
			ImGui.PushStyleColor(col, colour);
		}
		ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
		return (_underPage.Count, 1);
	}

	/// <summary>The bar's and the tabs' backdrop, the strip's colour across the window under its title, as high as they were last drawn.</summary>
	private void DrawChromeBackdrop()
	{
		if (!Browser || _chromeBottom <= 0)
		{
			return;
		}
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		Vec2 at = ImGui.GetWindowPos(), size = ImGui.GetWindowSize();
		float border = ImGui.GetStyle().WindowBorderSize;
		float top = at.Y + ImGui.GetCursorStartPos().Y - ImGui.GetStyle().WindowPadding.Y;
		draw.PushClipRect(at, at + size, false);
		draw.AddRectFilled(new Vec2(at.X + border, top), new Vec2(at.X + size.X - border, at.Y + _chromeBottom), Ink(Look.Bar));
		draw.PopClipRect();
	}

	/// <summary>Where the chrome ends: the bar's backdrop is drawn down to here on the next frame.</summary>
	private void ChromeEnds() => _chromeBottom = ImGui.GetCursorScreenPos().Y - ImGui.GetWindowPos().Y;

	// ---- A browser look's controls ------------------------------------------------------------------------------------

	/// <summary>
	/// A round icon button: no box while idle, a circle of the hover layer under the pointer and a deeper one pressed;
	/// <paramref name="open"/> the hover layer's circle kept (the menu while it is open). Faded to the disabled colour
	/// where it cannot be pressed.
	/// </summary>
	private bool MaterialIconButton(string id, EBarIcon icon, string? tip, bool enabled, bool open)
	{
		float side = ImGui.GetFrameHeight();
		ImGui.BeginDisabled(!enabled);
		bool pressed = ImGui.InvisibleButton("##" + id, new Vec2(side, side));
		bool hovered = ImGui.IsItemHovered(), held = ImGui.IsItemActive();
		ImGui.EndDisabled();
		Vec2 centre = ImGui.GetItemRectMin() + new Vec2(side / 2, side / 2);
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		Vec4 ink = enabled ? Look.Ink : Look.InkDisabled;
		if (held || hovered || open)
		{
			draw.AddCircleFilled(centre, side / 2, Ink(held ? Look.Pressed : Look.Hover), 32);
		}
		DrawBarIcon(icon, centre, side, Ink(ink));
		if (tip is not null && hovered)
		{
			Tooltip(tip);
		}
		return pressed;
	}

	/// <summary>
	/// The address box's pill, drawn before the box over it: the frame's height, fully round, wide enough for the box and
	/// Go at its right end; a shade apart under the pointer, and ringed in the accent while it is typed into.
	/// </summary>
	private void DrawAddressPill(float width)
	{
		float side = ImGui.GetFrameHeight();
		Vec2 at = ImGui.GetCursorScreenPos(), end = at + new Vec2(width, side);
		bool over = ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(at, end);
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		draw.AddRectFilled(at, end, Ink(over && !_searching ? Look.BoxHover : Look.Box), side / 2);
		if (_searching)
		{
			draw.AddRect(at, end, Ink(Look.Accent), side / 2, ImDrawFlags.None, 2 * Em);
		}
	}

	/// <summary>A copied address's toast, as Material's snackbar: the strip's colour on the controls' ink, in a rounded box.</summary>
	private void DrawMaterialToast(string text)
	{
		Vec2 pad = new(12, 4);
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + pad.X);
		ImGui.SetCursorPosY(ImGui.GetCursorPosY() + pad.Y);
		Vec2 at = ImGui.GetCursorScreenPos();
		Vec2 size = ImGui.CalcTextSize(text);
		ImGui.GetWindowDrawList().AddRectFilled(at - pad, at + size + pad, Ink(Look.Ink), 6);
		Coloured(Look.Bar, text);
		ImGui.Dummy(new Vec2(0, pad.Y));
	}

	/// <summary>A menu's frame - 6 pixels over and under its items, 12 at their sides, no border, rounded 8 - pushed around its begin.</summary>
	private (int, int) PushMenuFrame()
	{
		if (!Browser)
		{
			return (0, 0);
		}
		float half = MenuItemGap() / 2;
		ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vec2(12 * Em, 6 * Em + half));
		ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
		ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 8f);
		return (0, 3);
	}

	/// <summary>The room between a menu's items: an item, with half of it above and below, is 30 pixels high.</summary>
	private static float MenuItemGap() => Math.Max(0, MathF.Round(30 * Em - ImGui.GetTextLineHeight()));

	/// <summary>
	/// A menu's items 30 pixels high and their highlight reaching its sides: the library widens an item's highlight by
	/// half the spacing between items, so the spacing is what makes the height, and twice the side padding its width.
	/// Pushed inside the menu, popped before it ends.
	/// </summary>
	private (int, int) PushMenuItems()
	{
		if (!Browser)
		{
			return (0, 0);
		}
		ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vec2(24 * Em, MenuItemGap()));
		return (0, 1);
	}

	/// <summary>
	/// A popup of the chrome begun - the bar's menu, or with <paramref name="dialog"/> the new article's name, padded
	/// as Material's dialogs are - in the look's frame, its shadow under it.
	/// </summary>
	private bool BeginChromePopup(string id, bool dialog = false)
	{
		(int, int) frame = PushMenuFrame();
		if (Browser && dialog)
		{
			ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vec2(16 * Em, 12 * Em));
			frame.Item2++;
		}
		bool open = ImGui.BeginPopup(id);
		Pop(frame);
		if (open)
		{
			MenuShadow();
		}
		return open;
	}

	/// <summary>A submenu of the bar's menu, in the menu's frame and with its shadow; ended with <c>ImGui.EndMenu</c>.</summary>
	private bool BeginBarMenu(string label)
	{
		(int, int) frame = PushMenuFrame();
		bool open = ImGui.BeginMenu(label);
		Pop(frame);
		if (open)
		{
			MenuShadow();
		}
		return open;
	}

	/// <summary>
	/// A faint shadow under a browser look's popup: three rings of translucent black just outside its edge, a pixel lower
	/// than they are wide, drawn on the popup's own list outside its clip - half as dark in the Light look.
	/// </summary>
	private void MenuShadow()
	{
		if (!Browser)
		{
			return;
		}
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		Vec2 min = ImGui.GetWindowPos(), max = min + ImGui.GetWindowSize();
		draw.PushClipRect(new Vec2(-10000, -10000), new Vec2(10000, 10000), false);
		for (int i = 0; i < ShadowAlphas.Length; i++)
		{
			float spread = i + 1;
			draw.AddRect(min - new Vec2(spread, spread - 1), max + new Vec2(spread, spread + 1), Ink(new Vec4(0, 0, 0, ShadowAlphas[i] * Look.Shadow)), 8 + spread, ImDrawFlags.None, 1f);
		}
		draw.PopClipRect();
	}

	/// <summary>How dark each of a popup's shadow's rings is, the innermost first, before the look's own share.</summary>
	private static readonly float[] ShadowAlphas = { 0.30f, 0.16f, 0.07f };

	/// <summary>A divider between a browser look's menu items, 4 pixels from the items' highlights either side; the library's own in the Classic look.</summary>
	private void MenuSeparator()
	{
		if (!Browser)
		{
			ImGui.Separator();
			return;
		}
		float back = Math.Max(0, MenuItemGap() / 2 - 4 * Em);
		ImGui.SetCursorPosY(ImGui.GetCursorPosY() - back);
		ImGui.Separator();
		ImGui.SetCursorPosY(ImGui.GetCursorPosY() - back);
	}

	/// <summary>
	/// A menu's item that is on or off, as Material's switch: its words, and at the menu's right a track of about 32 by
	/// 18 with its knob - filled in the accent with a knob of the window's colour at the right when on, outlined with a
	/// smaller knob at the left when off. Answers a click, which closes the menu as an item's does.
	/// </summary>
	private bool SwitchItem(string label, string id, bool on, out bool hovered)
	{
		float left = ImGui.GetCursorPosX(), right = left + ImGui.GetContentRegionAvail().X;
		bool clicked = ImGui.Selectable(label + "##" + id, false);
		hovered = ImGui.IsItemHovered();
		Vec2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
		float width = 32 * Em, height = 18 * Em;
		float after = left + ImGui.CalcTextSize(label).X + 20 * Em;
		// Placed at the menu's right; the room it takes asked for, so that the menu is wide enough for it.
		ImGui.SameLine(Math.Max(after, right - width));
		ImGui.Dummy(new Vec2(width, ImGui.GetTextLineHeight()));
		Vec2 track = new(ImGui.GetItemRectMin().X, (min.Y + max.Y) / 2 - height / 2);
		Vec2 end = track + new Vec2(width, height);
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		float radius = height / 2;
		if (on)
		{
			draw.AddRectFilled(track, end, Ink(Look.Accent), radius);
			Vec2 knob = new(end.X - radius, track.Y + radius);
			if (hovered)
			{
				draw.AddCircleFilled(knob, radius * 1.15f, Ink(Look.Accent with { W = 0.25f }), 24);
			}
			draw.AddCircleFilled(knob, radius * 0.75f, Ink(Look.Window), 24);
		}
		else
		{
			draw.AddRectFilled(track, end, Ink(Look.Hover), radius);
			draw.AddRect(track, end, Ink(Look.InkDisabled), radius, ImDrawFlags.None, 1.5f * Em);
			Vec2 knob = new(track.X + radius, track.Y + radius);
			if (hovered)
			{
				draw.AddCircleFilled(knob, radius * 1.15f, Ink(Look.Ink with { W = 0.10f }), 24);
			}
			draw.AddCircleFilled(knob, radius * 0.5f, Ink(Look.InkMuted), 24);
		}
		return clicked;
	}

	/// <summary>The menu's "Theme": Classic, Light, Dark or Army, the one drawn marked; kept in the player's settings.</summary>
	private void DrawThemeMenu()
	{
		CWikiWords w = _wiki.Words;
		if (!BeginBarMenu(w.Text("WIKI_MENU_THEME", "Theme") + "##theme"))
		{
			return;
		}
		(CWikiPalette Look, string Word)[] looks =
		{
			(CWikiPalette.Classic, w.Text("WIKI_THEME_CLASSIC", "Classic")),
			(CWikiPalette.Light, w.Text("WIKI_THEME_LIGHT", "Light")),
			(CWikiPalette.Dark, w.Text("WIKI_THEME_DARK", "Dark")),
			(CWikiPalette.Army, w.Text("WIKI_THEME_ARMY", "Army")),
		};
		foreach ((CWikiPalette look, string word) in looks)
		{
			if (ImGui.Selectable(word + "##theme" + look.Name, Look == look))
			{
				ChooseLook(look);
			}
		}
		ImGui.EndMenu();
	}

	/// <summary>
	/// Inside the new article's popup, Material's field and buttons: the box a shade apart from the popup's surface, and
	/// the buttons round-ended, in the hover layer's grey.
	/// </summary>
	private (int, int) PushDialogControls()
	{
		if (!Browser)
		{
			return (0, 0);
		}
		int colours = PushColours(ColoursOf(Look).Dialog);
		ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, ImGui.GetFrameHeight() / 2);
		return (colours, 1);
	}
}
