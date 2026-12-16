using System;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The video dialog's map (<c>docs/mechanics/video.md</c>, section 8, <i>The picker</i>): the world in the political colours
/// with the part the film will show marked on it, whatever the region and the zoom, and an area of the player's own drawn
/// there with the mouse.
/// </summary>
public sealed partial class CWikiVideoDialog
{
	/// <summary>How high the map is drawn off-screen, in pixels: half the base game's rows, so that it stands some closeness.</summary>
	private const int PickerRows = 1080;

	/// <summary>How near a corner takes hold of it, how large it is drawn, and how far a press is dragged before it means a rectangle, in shares of the text's size.</summary>
	private const float CornerReach = 0.6f, CornerMark = 0.25f, DragSlack = 0.25f;

	private static readonly Vec4 Shade = new(0f, 0f, 0f, 0.45f);

	/// <summary>What draws the Wiki's maps, the dialog's with them.</summary>
	public Func<CWikiMapRenderer?> Renderer { get; init; } = () => null;

	private static double Aspect => (double)FilmSize.X / FilmSize.Y;

	/// <summary>The map as the dialog shows it, made as it is opened; null until it is first drawn.</summary>
	private CWikiVideoPicker? _picker;

	/// <summary>The area drawn last, as it is typed, offered again under "Custom area" for the session; empty until one is.</summary>
	private string _custom = "";

	/// <summary>The part of the map the film shows, and the choices it was worked out for: a preset's reads the game.</summary>
	private CWikiMapView? _frame;
	private (string Region, CWikiMapView? Page, int Zoom) _framedFor;

	/// <summary>The world's scene and the hour it is of; and what its one picture is kept under.</summary>
	private CWikiMapScene? _world;
	private long _worldHour = -1;
	private readonly object _worldKey = new();

	/// <summary>"Custom area…" at the end of the regions: the one drawn last, or the region there is made the player's own to move and size.</summary>
	private bool CustomChoice(CWikiVideoPlan plan)
	{
		bool on = CWikiVideoBox.Parse(plan.Region) is not null;
		bool chosen = ImGui.Selectable(_w.Text("WIKI_VIDEO_AREA_CUSTOM_CHOICE", "Custom area…") + "##custom", on) && !on;
		if (ImGui.IsItemHovered())
		{
			CImGuiText.SetTooltip(_w.Text("WIKI_VIDEO_AREA_CUSTOM_TIP", "An area of your own, drawn on the map below."));
		}
		if (!chosen || _map() is not { } map || (CWikiVideoBox.Parse(_custom) ?? _frame) is not { } from)
		{
			return false;
		}
		SetCustom(plan, CWikiVideoBox.Inside(from, Aspect, map.Width, map.Height));
		return true;
	}

	/// <summary>An area of the player's own as the region, shown as it is: the zoom back at 100%.</summary>
	private void SetCustom(CWikiVideoPlan plan, CWikiMapView box)
	{
		plan.Region = _custom = CWikiVideoBox.Text(box);
		plan.Zoom = CWikiVideoFit.DefaultZoom;
	}

	/// <summary>
	/// The part of the map the film would show (<see cref="CWikiVideoFit.Framed"/>), worked out again as the choices change -
	/// a preset's, which reads the countries' capitals, only while no hours run, the last one standing until then.
	/// </summary>
	private void Reframe(CWikiVideoPlan plan, CMap map)
	{
		var wanted = (plan.Region, plan.PageView, plan.Zoom);
		if (wanted == _framedFor && _frame is not null || _gameBusy() && CWikiVideoBox.Parse(plan.Region) is null)
		{
			return;
		}
		bool page = plan.Region == CWikiVideoPlan.PageRegion;
		_frame = page && plan.PageView is null ? null
			: CWikiVideoFit.Framed(page ? plan.PageView : null, plan.Region, Math.Clamp(plan.Zoom, CWikiVideoFit.LeastZoom, CWikiVideoFit.MostZoom), Aspect, _state(), map, null);
		// Another region is brought into view; one drawn or moved by hand leaves the map where it is.
		if (_picker is { Held: EWikiVideoGrip.None } picker && wanted.Region != _framedFor.Region && _frame is { } frame)
		{
			picker.Show(frame);
		}
		_framedFor = wanted;
	}

	/// <summary>
	/// The world's scene at the film's last day - never past what the film may show - made again as that day changes, while no
	/// hours run.
	/// </summary>
	private CWikiMapScene? World(CWikiVideoPlan plan, CMap map)
	{
		long hour = CWikiVideoPlan.Hour(plan.To) is { } day
			? Math.Clamp(day + CGameState.HoursPerDay - 1, plan.RecordFrom, plan.RecordTo) : _worldHour < 0 ? plan.RecordTo : _worldHour;
		if ((_world is null || hour != _worldHour) && !_gameBusy())
		{
			_world = CWikiVideoWorld.Scene(new CWikiRecord(_state(), _w) { Map = map }, CWikiMapPlaces.Of(map), hour);
			_worldHour = hour;
		}
		return _world;
	}

	/// <summary>
	/// The map, <paramref name="width"/> wide: the film's part of it clear, the rest shaded. A drag draws the player's own
	/// area, or moves or sizes the one drawn; the wheel brings the map closer and the right button pulls it. True where the
	/// region became another.
	/// </summary>
	private bool DrawPicker(CWikiVideoPlan plan, float width)
	{
		if (_map() is not { } map || Renderer() is not { } renderer || map.Width <= 0 || map.Height <= 0)
		{
			return false;
		}
		if (_picker is null)
		{
			_picker = new CWikiVideoPicker(map.Width, map.Height, Aspect);
			_framedFor = default;
			_world = null;
			_worldHour = -1;
		}
		CWikiVideoPicker picker = _picker;
		Reframe(plan, map);

		var size = new Vec2(width, MathF.Round(width * map.Height / map.Width));
		Vec2 at = ImGui.GetCursorScreenPos();
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		IWikiMapPicture? picture = World(plan, map) is { } world
			? renderer.Draw(world, world.Moments[0], EWikiMapMode.Political, new Vector2I(PickerRows * map.Width / map.Height, PickerRows), _gameBusy(), _worldKey)
			: null;
		(double left, double top, double right, double bottom) = picker.Part;
		if (picture is null)
		{
			draw.AddRectFilled(at, at + size, ImGui.GetColorU32(ImGuiCol.FrameBg));
			ImGui.Dummy(size);
		}
		else
		{
			Widgets.Image(picture.Texture, size, new Vec2((float)left, (float)top), new Vec2((float)right, (float)bottom));
		}
		// Over the picture, what takes the mouse: a window is not dragged by a button.
		ImGui.SetCursorScreenPos(at);
		ImGui.InvisibleButton("##picker", size, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);
		bool changed = UsePicker(plan, picker, map, at, size);
		if (_frame is { } frame)
		{
			DrawFrame(draw, picker, frame, at, size, map.Width, corners: CWikiVideoBox.Parse(plan.Region) is not null);
		}
		draw.AddRect(at, at + size, ImGui.GetColorU32(ImGuiCol.Border));
		Muted(CWikiVideoBox.Parse(plan.Region) is not null
			? _w.Text("WIKI_VIDEO_PICKER_OWN", "Drag the area to move it, or a corner to size it; drag beside it, or with Shift, to draw another.")
			: _w.Text("WIKI_VIDEO_PICKER_HINT", "Drag to draw an area of your own. The wheel zooms, the right button moves the map."));
		return changed;
	}

	/// <summary>The mouse on the map; true where an area was drawn, moved or sized.</summary>
	private bool UsePicker(CWikiVideoPlan plan, CWikiVideoPicker picker, CMap map, Vec2 at, Vec2 size)
	{
		ImGuiIOPtr io = ImGui.GetIO();
		Vec2 share = (ImGui.GetMousePos() - at) / size;
		bool hovered = ImGui.IsItemHovered();
		if (hovered && io.MouseWheel != 0 && picker.Held == EWikiVideoGrip.None)
		{
			picker.Turn(share.X, share.Y, io.MouseWheel);
		}
		if (ImGui.IsItemActive() && ImGui.IsMouseDown(ImGuiMouseButton.Right) && picker.Held == EWikiVideoGrip.None)
		{
			picker.Pull(io.MouseDelta.X / size.X, io.MouseDelta.Y / size.Y);
		}
		(double x, double y) = picker.MapAt(share.X, share.Y);
		double pixel = picker.Across / size.X * ImGui.GetFontSize();
		// Only an area of the player's own is taken hold of, as it is shown: a zoom since is made part of it.
		CWikiMapView? own = CWikiVideoBox.Parse(plan.Region) is not null ? _frame : null;
		if (ImGui.IsItemActivated() && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
		{
			picker.Press(x, y, own, CornerReach * pixel, io.KeyShift, DragSlack * pixel);
		}
		EWikiVideoGrip grip = picker.Held != EWikiVideoGrip.None ? picker.Held
			: hovered ? CWikiVideoPicker.GripAt(x, y, own, CornerReach * pixel, io.KeyShift) : EWikiVideoGrip.None;
		switch (grip)
		{
			case EWikiVideoGrip.Move:
				ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
				break;
			case EWikiVideoGrip.CornerFalling:
				ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNWSE);
				break;
			case EWikiVideoGrip.CornerRising:
				ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNESW);
				break;
		}
		if (picker.Held == EWikiVideoGrip.None)
		{
			return false;
		}
		bool changed = false;
		if (picker.Drag(x, y) is { } box && (CWikiVideoBox.Text(box) != plan.Region || plan.Zoom != CWikiVideoFit.DefaultZoom))
		{
			SetCustom(plan, box);
			changed = true;
			// While the button still holds it, so that the map stays where it is under an area drawn on it.
			Reframe(plan, map);
		}
		if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
		{
			picker.Release();
		}
		return changed;
	}

	/// <summary>The film's part of the map left clear and edged, all beside it shaded; <paramref name="corners"/> marks the corners an area of the player's own is sized by.</summary>
	private static void DrawFrame(ImDrawListPtr draw, CWikiVideoPicker picker, CWikiMapView frame, Vec2 at, Vec2 size, int mapWidth, bool corners)
	{
		Vec2 On(double x, double y)
		{
			(double u, double v) = picker.PictureAt(x, y);
			return at + new Vec2((float)u, (float)v) * size;
		}
		uint shade = ImGui.GetColorU32(Shade), edge = ImGui.GetColorU32(Amber);
		draw.PushClipRect(at, at + size, true);
		float north = On(0, frame.Y + frame.Height).Y, south = On(0, frame.Y).Y, from = at.X;
		float clearTop = Math.Clamp(north, at.Y, at.Y + size.Y), clearBottom = Math.Clamp(south, at.Y, at.Y + size.Y);
		draw.AddRectFilled(at, new Vec2(at.X + size.X, clearTop), shade);
		draw.AddRectFilled(new Vec2(at.X, clearBottom), at + size, shade);
		foreach ((int west, int east) in CWikiVideoBox.Columns(frame, mapWidth))
		{
			float a = On(west, 0).X, b = On(east, 0).X;
			if (a > from)
			{
				draw.AddRectFilled(new Vec2(from, clearTop), new Vec2(a, clearBottom), shade);
			}
			from = Math.Max(from, b);
			draw.AddRect(new Vec2(a, north), new Vec2(b, south), edge, 0f, ImDrawFlags.None, 2f);
			if (corners)
			{
				float mark = CornerMark * ImGui.GetFontSize();
				foreach (Vec2 corner in new[] { new Vec2(a, north), new Vec2(b, north), new Vec2(a, south), new Vec2(b, south) })
				{
					draw.AddRectFilled(corner - new Vec2(mark, mark), corner + new Vec2(mark, mark), edge);
				}
			}
		}
		if (from < at.X + size.X)
		{
			draw.AddRectFilled(new Vec2(from, clearTop), new Vec2(at.X + size.X, clearBottom), shade);
		}
		draw.PopClipRect();
	}
}
