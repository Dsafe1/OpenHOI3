using System;
using Godot;
using ImGuiNET;
using OpenHOI3.Interface.Windows;
using Vec2 = System.Numerics.Vector2;

namespace OpenHOI3.Screens;

/// <summary>
/// A Dear ImGui window with a title bar as a desktop's has it (<c>docs/mechanics/modwindows.md</c>, section 7, <i>The
/// title bar</i>) - the Wiki's, the mod window's and the AI debugger's: no collapse arrow, and left of the library's
/// close box a button that leaves the title bar alone and one that puts the window over the whole screen, a double
/// click on the bar doing as that one does. Which of the three ways it stands, and the place it goes back to, is
/// <see cref="CWindowFrame"/>'s.
///
/// The library has no way to add a button to its title bar. The two are ordinary buttons of the window, placed over
/// the bar with the window's clip widened to it for them - so a press on one is the button's, not the start of a drag -
/// and the cursor put back after. What is left of it: the window's contents count as reaching to the buttons, so a
/// double click on the resize grip, which fits a window to its contents, narrows it by a button's width at most.
///
/// Used as the library's own pair: <see cref="Begin"/>, the contents where it answers true, then <c>ImGui.End</c>
/// whatever it answered.
/// </summary>
public sealed class CImGuiWindowFrame
{
	private readonly CWindowFrame _frame = new();

	/// <summary>The frame of the process a window was last drawn over the whole screen in.</summary>
	private static ulong _fullFrame = ulong.MaxValue;

	/// <summary>How many times any window was put over the whole screen, and the count this one last saw.</summary>
	private static int _fulls;
	private int _fullsSeen;

	/// <summary>Whether the window, back from the whole screen for another's sake, is still to put itself in front.</summary>
	private bool _raise;

	/// <summary>How the window stands, or will from its next frame.</summary>
	public EWindowFrameState State => _frame.State;

	/// <summary>The state the window was last begun in.</summary>
	public EWindowFrameState DrawnAs { get; private set; } = EWindowFrameState.Normal;

	/// <summary>The window put in a state, as its button would: for a run a script drives.</summary>
	public void Set(EWindowFrameState state) => _frame.Set(state);

	/// <summary>The window as the player left it, its place the caller's to give before its next <see cref="Begin"/>.</summary>
	public void Reset() => _frame.Reset();

	/// <summary>The place the window goes back to, given by a caller that keeps it (<see cref="CWindowFrame.Remember"/>).</summary>
	public void Remember(Vec2 at, Vec2 size) => _frame.Remember(at, size);

	/// <summary>Whether a drag of the bar alone has moved the window since last asked (<see cref="CWindowFrame.TakeMoved"/>).</summary>
	public bool TakeMoved() => _frame.TakeMoved();

	/// <summary>
	/// Whether a window stood over the whole screen in this frame or the last: the pointer at the screen's edge is then
	/// on that window - on its scrollbar - and is not to scroll the map under it.
	/// </summary>
	public static bool CoversScreen => _fullFrame != ulong.MaxValue && Engine.GetProcessFrames() - _fullFrame <= 1;

	/// <summary>
	/// For a window of the library's that is not on this bar - a dialog - called before it is begun: put in front once
	/// where a window was put over the whole screen since it last asked. A full window is not brought forward by a
	/// click, so one that stood behind it as it filled the screen would stay there.
	/// </summary>
	public static void KeepInFront(ref int seen)
	{
		if (seen != _fulls)
		{
			seen = _fulls;
			ImGui.SetNextWindowFocus();
		}
	}

	/// <summary>
	/// The window begun, with its title and close box as <c>ImGui.Begin</c> takes them. Answers whether its contents are
	/// to be drawn: not where the library shows none of it, nor while its title bar stands alone.
	/// </summary>
	public bool Begin(string title, ref bool open, ImGuiWindowFlags flags = ImGuiWindowFlags.None)
	{
		ImGuiStylePtr style = ImGui.GetStyle();
		// The library's own measure of a title bar, in the font it is begun in.
		float bar = ImGui.GetFontSize() + style.FramePadding.Y * 2;
		(EWindowFrameState state, Vec2? at, Vec2? size) = _frame.Before(ImGui.GetIO().DisplaySize, bar);
		if (at is { } placed)
		{
			ImGui.SetNextWindowPos(placed, ImGuiCond.Always);
		}
		if (size is { } sized)
		{
			ImGui.SetNextWindowSize(sized, ImGuiCond.Always);
		}
		if (state == EWindowFrameState.Full && DrawnAs != EWindowFrameState.Full)
		{
			_fulls++;
			_fullsSeen = _fulls;
		}
		DrawnAs = state;
		if (_fullsSeen != _fulls)
		{
			// Another window was put over the whole screen since this one was last drawn.
			_fullsSeen = _fulls;
			if (state == EWindowFrameState.Full)
			{
				// One at a time: two would each hide the other for good. This one back to its place, and in front there.
				_frame.Set(EWindowFrameState.Normal);
				_raise = true;
			}
			else
			{
				// In front of it, once: a full window is not brought forward by a click, so this one would stay behind.
				ImGui.SetNextWindowFocus();
			}
		}
		else if (_raise && state != EWindowFrameState.Full)
		{
			_raise = false;
			ImGui.SetNextWindowFocus();
		}
		// The arrow is the library's collapse, which a bar whose double click fills the screen cannot keep.
		flags |= ImGuiWindowFlags.NoCollapse;
		int vars = 0;
		switch (state)
		{
			case EWindowFrameState.Full:
				// Not the library's to move or size, square to the screen, and behind every other window of the library's
				// whatever is clicked. Its place in the library's own file stays the one it goes back to.
				flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoBringToFrontOnFocus
					| ImGuiWindowFlags.NoSavedSettings;
				ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
				ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
				vars = 2;
				_fullFrame = Engine.GetProcessFrames();
				break;
			case EWindowFrameState.Minimised:
				// The library holds a window to a least height that is more than a title bar's, and higher by its corners'
				// rounding: both lowered, the bar alone square.
				flags |= ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse
					| ImGuiWindowFlags.NoSavedSettings;
				ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, new Vec2(style.WindowMinSize.X, 1f));
				ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
				vars = 2;
				break;
		}
		bool began = ImGui.Begin(title, ref open, flags);
		if (vars > 0)
		{
			ImGui.PopStyleVar(vars);
		}
		_frame.Drawn(ImGui.GetWindowPos(), ImGui.GetWindowSize());
		if (began)
		{
			DrawButtons(state, bar);
		}
		return began && state != EWindowFrameState.Minimised;
	}

	/// <summary>What a button of the bar shows.</summary>
	private enum EIcon
	{
		/// <summary>A line at the foot: the title bar alone.</summary>
		Minimise,

		/// <summary>A square: the whole screen.</summary>
		Full,

		/// <summary>A square before another: back to what it was.</summary>
		Restore,
	}

	/// <summary>The two buttons left of the close box, and the bar's double click.</summary>
	private void DrawButtons(EWindowFrameState state, float bar)
	{
		ImGuiStylePtr style = ImGui.GetStyle();
		Vec2 at = ImGui.GetWindowPos();
		float width = ImGui.GetWindowSize().X;
		// As the library places its close box: the font's size square, the frame's padding from the top and the right.
		float side = ImGui.GetFontSize();
		float step = side + style.ItemInnerSpacing.X;
		float closeLeft = at.X + width - style.FramePadding.X - side;
		float top = at.Y + style.FramePadding.Y;
		Vec2 barMax = at + new Vec2(width, bar);
		Vec2 cursor = ImGui.GetCursorScreenPos();
		bool over = false;
		ImGui.PushClipRect(at, barMax, false);
		if (Button("##frame_full", new Vec2(closeLeft - step, top), side,
			state == EWindowFrameState.Full ? EIcon.Restore : EIcon.Full, ref over))
		{
			_frame.ToggleFull();
		}
		if (Button("##frame_min", new Vec2(closeLeft - 2 * step, top), side,
			state == EWindowFrameState.Minimised ? EIcon.Restore : EIcon.Minimise, ref over))
		{
			_frame.Minimise();
		}
		ImGui.PopClipRect();
		ImGui.SetCursorScreenPos(cursor);
		// A double click on the bar itself, left of the buttons.
		if (!over && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left) && ImGui.IsWindowHovered()
			&& ImGui.IsMouseHoveringRect(at, new Vec2(closeLeft - 2 * step, barMax.Y), false))
		{
			_frame.BarDoubleClicked();
		}
	}

	/// <summary>
	/// A button of the bar's, drawn as the library draws its close box: nothing while idle, a disc of the button's hover
	/// colour under the pointer and of its pressed colour while held, the icon in the text's colour. Answers a press.
	/// </summary>
	private static bool Button(string id, Vec2 at, float side, EIcon icon, ref bool over)
	{
		ImGui.SetCursorScreenPos(at);
		bool pressed = ImGui.InvisibleButton(id, new Vec2(side, side));
		bool hovered = ImGui.IsItemHovered(), held = ImGui.IsItemActive();
		over |= hovered || held;
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		Vec2 centre = new(MathF.Floor(at.X + side / 2), MathF.Floor(at.Y + side / 2));
		if (hovered || held)
		{
			draw.AddCircleFilled(centre, MathF.Max(2f, side * 0.5f + 1f), ImGui.GetColorU32(held ? ImGuiCol.ButtonActive : ImGuiCol.ButtonHovered));
		}
		uint ink = ImGui.GetColorU32(ImGuiCol.Text);
		// As far from the centre as the close box's cross reaches; on the half pixel, for a line one pixel thick.
		float reach = MathF.Floor(side * 0.5f * 0.7071f - 1f);
		Vec2 mid = centre + new Vec2(0.5f, 0.5f);
		switch (icon)
		{
			case EIcon.Minimise:
				draw.AddLine(mid + new Vec2(-reach, reach), mid + new Vec2(reach, reach), ink, 1f);
				break;
			case EIcon.Full:
				draw.AddRect(mid - new Vec2(reach, reach), mid + new Vec2(reach, reach), ink, 0f, ImDrawFlags.None, 1f);
				break;
			case EIcon.Restore:
			{
				// The front square low and to the left; of the one behind it, the top and the right side.
				float off = MathF.Max(2f, MathF.Floor(reach * 0.5f));
				draw.AddRect(mid + new Vec2(-reach, -reach + off), mid + new Vec2(reach - off, reach), ink, 0f, ImDrawFlags.None, 1f);
				draw.PathLineTo(mid + new Vec2(-reach + off, -reach));
				draw.PathLineTo(mid + new Vec2(reach, -reach));
				draw.PathLineTo(mid + new Vec2(reach, reach - off));
				draw.PathStroke(ink, ImDrawFlags.None, 1f);
				break;
			}
		}
		return pressed;
	}
}
