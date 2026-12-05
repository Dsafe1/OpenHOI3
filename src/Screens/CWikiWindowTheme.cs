using System;
using ImGuiNET;
using OpenHOI3.Interface.Wiki;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The Wiki window's two looks for what is its own and not a page's - the frame and its title, the bar, the menu and its
/// popups, the tabs, Article and Talk, the scrollbar: <b>Classic</b>, the mod windows' look it was first drawn in, and
/// <b>Material</b>, a dark olive look after Material Design 3's, made with the library's own colours, measures and draw
/// list - no font, icon or picture of its own. A page is drawn the same in both: what is pushed for the chrome is
/// popped before the page is begun (<c>docs/mechanics/wiki.md</c>, section 5, <i>Themes</i>).
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- The looks ----------------------------------------------------------------------------------------------------

	/// <summary>Whether the chrome is drawn in the Material look, else the Classic: kept in the player's settings by the session.</summary>
	public bool Material { get; set; } = true;

	/// <summary>The look chosen in the menu, as it is chosen: for the session to write it down.</summary>
	public event Action<bool>? MaterialChanged;

	/// <summary>A look chosen in the menu, taken at the next frame's start, so that what a frame pushed it pops.</summary>
	private bool? _materialNext;

	/// <summary>How far down the window, from its top, the bar and the tabs reach, as last drawn: their backdrop's height.</summary>
	private float _chromeBottom;

	/// <summary>What the window's background was before the Material look's was pushed: the page's backdrop, kept.</summary>
	private Vec4 _pageBackdrop;

	// The Material palette, dark, from an olive seed.
	private static readonly Vec4 MdBar = Hex(0x1a1c15);
	private static readonly Vec4 MdWindow = Hex(0x12140e);
	private static readonly Vec4 MdText = Hex(0xe3e4d8);
	private static readonly Vec4 MdMuted = Hex(0xc5c8b9);
	private static readonly Vec4 MdDisabled = Hex(0x6f7266);
	private static readonly Vec4 MdBox = Hex(0x2a2d23);
	private static readonly Vec4 MdMenu = Hex(0x2a2d23);
	private static readonly Vec4 MdHover = Hex(0x33362c);
	private static readonly Vec4 MdBarHover = Hex(0x2e3127);
	private static readonly Vec4 MdOutline = Hex(0x45483c);
	private static readonly Vec4 MdPrimary = Hex(0xb9d27e);
	private static readonly Vec4 MdOnPrimary = Hex(0x263500);
	private static readonly Vec4 MdPrimaryContainer = Hex(0x3a4c12);
	private static readonly Vec4 MdOnPrimaryContainer = Hex(0xd5ee98);
	private static readonly Vec4 Clear = new(0, 0, 0, 0);

	private static Vec4 Hex(uint rgb, float alpha = 1f) =>
		new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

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
	private void ChooseLook(bool material) => _materialNext = material;

	/// <summary>A look chosen in the frame before taken, and told.</summary>
	private void TakeLook()
	{
		if (_materialNext is not { } next)
		{
			return;
		}
		_materialNext = null;
		if (Material != next)
		{
			Material = next;
			_chromeBottom = 0;
			MaterialChanged?.Invoke(next);
		}
	}

	private static int PushColours(params (ImGuiCol Col, Vec4 Colour)[] colours)
	{
		foreach ((ImGuiCol col, Vec4 colour) in colours)
		{
			ImGui.PushStyleColor(col, colour);
		}
		return colours.Length;
	}

	private static int PushVars(params (ImGuiStyleVar Var, float Value)[] vars)
	{
		foreach ((ImGuiStyleVar var, float value) in vars)
		{
			ImGui.PushStyleVar(var, value);
		}
		return vars.Length;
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
		if (!Material)
		{
			return (0, 0);
		}
		int colours = PushColours((ImGuiCol.WindowBg, MdWindow), (ImGuiCol.TitleBg, MdBar), (ImGuiCol.TitleBgActive, MdBar),
			(ImGuiCol.TitleBgCollapsed, MdBar), (ImGuiCol.Border, MdOutline), (ImGuiCol.Text, MdText), (ImGuiCol.ButtonHovered, MdBarHover),
			(ImGuiCol.ButtonActive, MdHover), (ImGuiCol.ResizeGrip, Hex(0x45483c, 0.5f)), (ImGuiCol.ResizeGripHovered, Hex(0xb9d27e, 0.6f)),
			(ImGuiCol.ResizeGripActive, MdPrimary));
		int vars = PushVars((ImGuiStyleVar.WindowRounding, 12f));
		return (colours, vars);
	}

	/// <summary>
	/// The bar, the tabs, the find bar and what drops from them: Material's colours, rounder shapes and a little more room,
	/// pushed after the window is begun and popped before the page is.
	/// </summary>
	private (int, int) PushChrome()
	{
		if (!Material)
		{
			return (0, 0);
		}
		int colours = PushColours((ImGuiCol.Text, MdText), (ImGuiCol.TextDisabled, MdMuted), (ImGuiCol.PopupBg, MdMenu),
			(ImGuiCol.Border, MdOutline), (ImGuiCol.Separator, MdOutline), (ImGuiCol.FrameBg, MdBox), (ImGuiCol.FrameBgHovered, MdHover),
			(ImGuiCol.FrameBgActive, MdHover), (ImGuiCol.Button, MdBox), (ImGuiCol.ButtonHovered, MdHover), (ImGuiCol.ButtonActive, MdOutline),
			(ImGuiCol.Header, MdPrimaryContainer), (ImGuiCol.HeaderHovered, MdHover), (ImGuiCol.HeaderActive, MdOutline),
			(ImGuiCol.Tab, MdBar), (ImGuiCol.TabHovered, MdBarHover), (ImGuiCol.TabSelected, MdBox), (ImGuiCol.TabDimmed, MdBar),
			(ImGuiCol.TabDimmedSelected, MdBox), (ImGuiCol.CheckMark, MdPrimary), (ImGuiCol.TextSelectedBg, Hex(0xb9d27e, 0.35f)),
			(ImGuiCol.ScrollbarBg, Clear), (ImGuiCol.ScrollbarGrab, MdOutline), (ImGuiCol.ScrollbarGrabHovered, MdDisabled),
			(ImGuiCol.ScrollbarGrabActive, MdPrimary));
		ImGuiStylePtr style = ImGui.GetStyle();
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, style.FramePadding + new Vec2(2, 3));
		ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, style.ItemSpacing + new Vec2(4, 0));
		int vars = 2 + PushVars((ImGuiStyleVar.FrameRounding, 8f), (ImGuiStyleVar.PopupRounding, 12f), (ImGuiStyleVar.ChildRounding, 12f),
			(ImGuiStyleVar.TabRounding, 8f), (ImGuiStyleVar.ScrollbarRounding, 12f));
		return (colours, vars);
	}

	/// <summary>The page's own window: its backdrop the window's as it was, and the scrollbar's Material shape - pushed around its begin alone.</summary>
	private (int, int) PushPageFrame()
	{
		if (!Material)
		{
			return (0, 0);
		}
		int colours = PushColours((ImGuiCol.ChildBg, _pageBackdrop), (ImGuiCol.ScrollbarBg, Clear), (ImGuiCol.ScrollbarGrab, MdOutline),
			(ImGuiCol.ScrollbarGrabHovered, MdDisabled), (ImGuiCol.ScrollbarGrabActive, MdPrimary));
		int vars = PushVars((ImGuiStyleVar.ScrollbarRounding, 12f), (ImGuiStyleVar.ScrollbarSize, 10f));
		return (colours, vars);
	}

	/// <summary>The bar's and the tabs' backdrop, the surface's colour across the window under its title, as high as they were last drawn.</summary>
	private void DrawChromeBackdrop()
	{
		if (!Material || _chromeBottom <= 0)
		{
			return;
		}
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		Vec2 at = ImGui.GetWindowPos(), size = ImGui.GetWindowSize();
		float border = ImGui.GetStyle().WindowBorderSize;
		float top = at.Y + ImGui.GetCursorStartPos().Y - ImGui.GetStyle().WindowPadding.Y;
		draw.PushClipRect(at, at + size, false);
		draw.AddRectFilled(new Vec2(at.X + border, top), new Vec2(at.X + size.X - border, at.Y + _chromeBottom), Ink(MdBar));
		draw.PopClipRect();
	}

	/// <summary>Where the chrome ends: the bar's backdrop is drawn down to here on the next frame.</summary>
	private void ChromeEnds() => _chromeBottom = ImGui.GetCursorScreenPos().Y - ImGui.GetWindowPos().Y;

	// ---- Material's controls ------------------------------------------------------------------------------------------

	/// <summary>
	/// A round icon button: no box while idle, a circle of a state layer under the pointer and a darker one pressed;
	/// <paramref name="filled"/> a filled primary circle (Go), <paramref name="open"/> the primary container's (the menu
	/// while it is open). Faded to the disabled colour where it cannot be pressed.
	/// </summary>
	private bool MaterialIconButton(string id, EBarIcon icon, string? tip, bool enabled, bool filled, bool open)
	{
		float side = ImGui.GetFrameHeight();
		ImGui.BeginDisabled(!enabled);
		bool pressed = ImGui.InvisibleButton("##" + id, new Vec2(side, side));
		bool hovered = ImGui.IsItemHovered(), held = ImGui.IsItemActive();
		ImGui.EndDisabled();
		Vec2 centre = ImGui.GetItemRectMin() + new Vec2(side / 2, side / 2);
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		Vec4 ink = enabled ? MdText : MdDisabled;
		if (filled)
		{
			draw.AddCircleFilled(centre, side / 2 - 3, Ink(Layer(MdPrimary, MdOnPrimary, held ? 0.16f : hovered ? 0.08f : 0f)), 32);
			ink = MdOnPrimary;
		}
		else if (open)
		{
			draw.AddCircleFilled(centre, side / 2, Ink(MdPrimaryContainer), 32);
			ink = MdOnPrimaryContainer;
		}
		else if (held || hovered)
		{
			draw.AddCircleFilled(centre, side / 2, Ink(held ? MdHover : MdBarHover), 32);
		}
		DrawBarIcon(icon, centre, filled ? side * 0.85f : side, Ink(ink));
		if (tip is not null && hovered)
		{
			Tooltip(tip);
		}
		return pressed;
	}

	/// <summary>
	/// The address box's pill, drawn before the box over it: the frame's height, fully round, wide enough for the box and
	/// Go at its right end; a shade lighter under the pointer and while it is typed into.
	/// </summary>
	private void DrawAddressPill(float width)
	{
		float side = ImGui.GetFrameHeight();
		Vec2 at = ImGui.GetCursorScreenPos(), end = at + new Vec2(width, side);
		bool over = ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(at, end);
		ImGui.GetWindowDrawList().AddRectFilled(at, end, Ink(over || _searching ? MdHover : MdBox), side / 2);
	}

	/// <summary>A copied address's toast, as Material's snackbar: dark words on the light surface, in a rounded box.</summary>
	private void DrawMaterialToast(string text)
	{
		Vec2 pad = new(12, 4);
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + pad.X);
		ImGui.SetCursorPosY(ImGui.GetCursorPosY() + pad.Y);
		Vec2 at = ImGui.GetCursorScreenPos();
		Vec2 size = ImGui.CalcTextSize(text);
		ImGui.GetWindowDrawList().AddRectFilled(at - pad, at + size + pad, Ink(MdText), 6);
		Coloured(MdBar, text);
		ImGui.Dummy(new Vec2(0, pad.Y));
	}

	/// <summary>A menu's frame - Material's 8 pixels over and under its items, 16 at their sides, no border - pushed around its begin.</summary>
	private (int, int) PushMenuFrame()
	{
		if (!Material)
		{
			return (0, 0);
		}
		float half = MenuItemGap() / 2;
		ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vec2(16 * Em, 8 * Em + half));
		return (0, 1 + PushVars((ImGuiStyleVar.PopupBorderSize, 0f), (ImGuiStyleVar.PopupRounding, 12f)));
	}

	/// <summary>The room between a menu's items: an item, with half of it above and below, is 48 pixels high.</summary>
	private static float MenuItemGap() => Math.Max(0, MathF.Round(48 * Em - ImGui.GetTextLineHeight()));

	/// <summary>
	/// A menu's items 48 pixels high and their highlight reaching its sides: the library widens an item's highlight by
	/// half the spacing between items, so the spacing is what makes the height, and twice the side padding its width.
	/// Pushed inside the menu, popped before it ends.
	/// </summary>
	private (int, int) PushMenuItems()
	{
		if (!Material)
		{
			return (0, 0);
		}
		ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vec2(32 * Em, MenuItemGap()));
		return (0, 1);
	}

	/// <summary>
	/// A popup of the chrome begun - the bar's menu, or with <paramref name="dialog"/> the new article's name, padded
	/// as Material's dialogs are - in the look's frame, its shadow under it.
	/// </summary>
	private bool BeginChromePopup(string id, bool dialog = false)
	{
		(int, int) frame = PushMenuFrame();
		if (Material && dialog)
		{
			ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vec2(24 * Em, 20 * Em));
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
	/// A faint shadow under a Material popup: three rings of translucent black just outside its edge, a pixel lower than
	/// they are wide, drawn on the popup's own list outside its clip.
	/// </summary>
	private void MenuShadow()
	{
		if (!Material)
		{
			return;
		}
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		Vec2 min = ImGui.GetWindowPos(), max = min + ImGui.GetWindowSize();
		draw.PushClipRect(new Vec2(-10000, -10000), new Vec2(10000, 10000), false);
		float[] alphas = { 0.30f, 0.16f, 0.07f };
		for (int i = 0; i < alphas.Length; i++)
		{
			float spread = i + 1;
			draw.AddRect(min - new Vec2(spread, spread - 1), max + new Vec2(spread, spread + 1), Ink(new Vec4(0, 0, 0, alphas[i])), 12 + spread, ImDrawFlags.None, 1f);
		}
		draw.PopClipRect();
	}

	/// <summary>A divider between a Material menu's items, 8 pixels from the items' highlights either side; the library's own in the Classic look.</summary>
	private void MenuSeparator()
	{
		if (!Material)
		{
			ImGui.Separator();
			return;
		}
		float back = Math.Max(0, MenuItemGap() / 2 - 8 * Em);
		ImGui.SetCursorPosY(ImGui.GetCursorPosY() - back);
		ImGui.Separator();
		ImGui.SetCursorPosY(ImGui.GetCursorPosY() - back);
	}

	/// <summary>
	/// A menu's item that is on or off, as Material's switch: its words, and at the menu's right a track of about 44 by
	/// 24 with its knob - filled in the primary colour with the knob at the right when on, outlined with a smaller knob at
	/// the left when off. Answers a click, which closes the menu as an item's does.
	/// </summary>
	private bool SwitchItem(string label, string id, bool on, out bool hovered)
	{
		float left = ImGui.GetCursorPosX(), right = left + ImGui.GetContentRegionAvail().X;
		bool clicked = ImGui.Selectable(label + "##" + id, false);
		hovered = ImGui.IsItemHovered();
		Vec2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
		float width = 44 * Em, height = 24 * Em;
		float after = left + ImGui.CalcTextSize(label).X + 24 * Em;
		// Placed at the menu's right; the room it takes asked for, so that the menu is wide enough for it.
		ImGui.SameLine(Math.Max(after, right - width));
		ImGui.Dummy(new Vec2(width, ImGui.GetTextLineHeight()));
		Vec2 track = new(ImGui.GetItemRectMin().X, (min.Y + max.Y) / 2 - height / 2);
		Vec2 end = track + new Vec2(width, height);
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		float radius = height / 2;
		if (on)
		{
			draw.AddRectFilled(track, end, Ink(MdPrimary), radius);
			Vec2 knob = new(end.X - radius, track.Y + radius);
			if (hovered)
			{
				draw.AddCircleFilled(knob, radius * 1.15f, Ink(Hex(0xb9d27e, 0.25f)), 24);
			}
			draw.AddCircleFilled(knob, radius * 0.75f, Ink(MdOnPrimary), 24);
		}
		else
		{
			draw.AddRectFilled(track, end, Ink(MdHover), radius);
			draw.AddRect(track, end, Ink(MdDisabled), radius, ImDrawFlags.None, 2 * Em);
			Vec2 knob = new(track.X + radius, track.Y + radius);
			if (hovered)
			{
				draw.AddCircleFilled(knob, radius * 1.15f, Ink(Hex(0xe3e4d8, 0.10f)), 24);
			}
			draw.AddCircleFilled(knob, radius * 0.5f, Ink(MdMuted), 24);
		}
		return clicked;
	}

	/// <summary>The menu's "Theme": Classic or Material, the one drawn marked; kept in the player's settings.</summary>
	private void DrawThemeMenu()
	{
		CWikiWords w = _wiki.Words;
		if (!BeginBarMenu(w.Text("WIKI_MENU_THEME", "Theme") + "##theme"))
		{
			return;
		}
		if (ImGui.Selectable(w.Text("WIKI_THEME_CLASSIC", "Classic") + "##themeclassic", !Material))
		{
			ChooseLook(false);
		}
		if (ImGui.Selectable(w.Text("WIKI_THEME_MATERIAL", "Material") + "##thememat", Material))
		{
			ChooseLook(true);
		}
		ImGui.EndMenu();
	}

	/// <summary>
	/// Inside the new article's popup, Material's field and buttons: the box a shade off the popup's surface, and the
	/// buttons as round-ended tonal ones.
	/// </summary>
	private (int, int) PushDialogControls()
	{
		if (!Material)
		{
			return (0, 0);
		}
		int colours = PushColours((ImGuiCol.FrameBg, MdHover), (ImGuiCol.FrameBgHovered, Layer(MdHover, MdText, 0.05f)),
			(ImGuiCol.FrameBgActive, Layer(MdHover, MdText, 0.05f)), (ImGuiCol.Button, MdPrimaryContainer),
			(ImGuiCol.ButtonHovered, Layer(MdPrimaryContainer, MdOnPrimaryContainer, 0.08f)),
			(ImGuiCol.ButtonActive, Layer(MdPrimaryContainer, MdOnPrimaryContainer, 0.16f)));
		int vars = PushVars((ImGuiStyleVar.FrameRounding, ImGui.GetFrameHeight() / 2));
		return (colours, vars);
	}
}
