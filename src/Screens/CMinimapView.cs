using System;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Map;

namespace OpenHOI3.Screens;

/// <summary>
/// The minimap at the lower right of the in-game screen, as the original makes it out of <c>menubar.gui</c>'s three top-level
/// icons: <c>minimap_bg</c>, the picture <c>minimap_pic</c> - a fixed picture of the whole map that no map mode, date or
/// owner changes - and <c>minimap_overlay</c>, the day and night slid along it by the hour; over them the camera's view as
/// a white frame a pixel wide, cut at the picture's edges; and a left press inside the picture taking the camera there
/// at once, its height left alone. No drag, no tooltip, no way to shut it; hidden while a country screen is up. See
/// <c>docs/mechanics/minimap.md</c>.
/// </summary>
public partial class CMinimapView : Control
{
	private const string Background = "minimap_bg";
	private const string Picture = "minimap_pic";
	private const string Overlay = "minimap_overlay";

	private CGuiContext _gui = null!;
	private CMapView _map = null!;
	private CGuiIcon? _picture;
	private CGuiIcon? _overlay;
	private CMinimapFrameLine _frame = null!;
	private int _hour = -1;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext gui, CMapView map)
	{
		_gui = gui;
		_map = map;
	}

	public override void _Ready()
	{
		Name = "Minimap";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		// The background reaches up behind the lower part of the map modes' buttons on the bar below it (menubar.gui), which
		// the original, drawing them over it, lets take the press; so it lets the mouse through, and the bar's shadow under it
		// keeps a press on the frame off the map.
		if (Icon(Background) is { } background)
		{
			background.MouseFilter = MouseFilterEnum.Ignore;
		}
		_picture = Icon(Picture);
		_overlay = Icon(Overlay);
		TakePicture();
		TakeMapLook();
		_gui.MapLookChanged += TakeMapLook;
		if (_gui.UiLanguage is { } language)
		{
			language.LookChanged += TakePicture;
			TreeExiting += () => language.LookChanged -= TakePicture;
		}
		_frame = new CMinimapFrameLine { Name = "Frame" };
		AddChild(_frame);
		if (_picture is not null)
		{
			// The picture takes the press; what lies over it lets the mouse through.
			_picture.GuiInput += PictureInput;
		}
		_map.CameraMoved += UpdateFrame;
		Resized += UpdateFrame;
		UpdateFrame();
	}

	public override void _ExitTree()
	{
		_map.CameraMoved -= UpdateFrame;
		_gui.MapLookChanged -= TakeMapLook;
	}

	/// <summary>
	/// The picture the theme has in place of the declared one (<c>docs/mechanics/uilanguage.md</c>, section 8.2), in that
	/// one's room; the declared one where it has none.
	/// </summary>
	private void TakePicture()
	{
		if (_picture is not { GuiType: CGuiIconType { Sprite: var declared } } || _gui.UiLanguage is not { } language)
		{
			return;
		}
		string named = language.Look.Picture(declared);
		if (named != declared && language.Pictures.Find(named).Texture is { } texture)
		{
			_picture.ShowPicture(texture);
			_themed = true;
		}
		else if (_themed)
		{
			_picture.ShowSprite();
			_themed = false;
		}
	}

	private bool _themed;

	private const string GradeCode = @"shader_type canvas_item;
uniform vec3 dark;
uniform vec3 light;
void fragment() {
	COLOR.rgb = mix(dark, light, dot(texture(TEXTURE, UV).rgb, vec3(0.299, 0.587, 0.114)));
}";

	/// <summary>The picture drawn between the map look's two colours by its own light, where it gives them (mapdraw.md, section 9).</summary>
	private void TakeMapLook()
	{
		if (_picture is null)
		{
			return;
		}
		if (_gui.MapLook.Minimap is not { } grade)
		{
			_picture.DrawThrough(null);
			return;
		}
		var material = new ShaderMaterial { Shader = _grade ??= new Shader { Code = GradeCode } };
		material.SetShaderParameter("dark", new Vector3(grade.Dark.X, grade.Dark.Y, grade.Dark.Z));
		material.SetShaderParameter("light", new Vector3(grade.Light.X, grade.Light.Y, grade.Light.Z));
		_picture.DrawThrough(material);
	}

	private Shader? _grade;

	/// <summary>The picture's upper left corner on the screen - where a province's tooltip stands - or null where there is none.</summary>
	public Vector2? Corner => _picture?.GetGlobalRect().Position;

	/// <summary>The picture on the screen, or null where there is none.</summary>
	public Rect2? PictureRect => _picture?.GetGlobalRect();

	/// <summary>The picture where it rests, whatever carries the minimap for the moment.</summary>
	public Rect2? RestingRect => _picture?.GetRect();

	/// <summary>The picture's middle in the minimap's own pixels, unscaled, or its own middle where there is none.</summary>
	public Vector2 PictureMiddle => _picture is { } picture ? picture.GetRect().GetCenter() : Size / 2f;

	/// <summary>The hour of the day, which slides the overlay: set every hour, as the original sets it.</summary>
	public void SetHour(int hour)
	{
		if (hour == _hour)
		{
			return;
		}
		_hour = hour;
		_overlay?.SetFrame(hour);
	}

	private CGuiIcon? Icon(string name)
	{
		if (_gui.Types.Find(name) is not CGuiIconType type)
		{
			Content.CDiagnostics.Problem($"interface: no file declares the minimap's icon '{name}'");
			return null;
		}
		var icon = new CGuiIcon();
		icon.Initialise(type, _gui);
		AddChild(icon);
		return icon;
	}

	/// <summary>
	/// The frame worked out again from the camera - its place, its height and the picture's place - as the original does
	/// whenever one of them changes.
	/// </summary>
	private void UpdateFrame()
	{
		if (_picture is null || !IsInsideTree())
		{
			return;
		}
		System.Numerics.Vector2 camera = _map.CameraOnMap;
		System.Numerics.Vector2 mapSize = _map.MapSize;
		// In the minimap's own terms, which its frame line draws in: where a mod's interface carries the minimap - moves and
		// scales it with its sway - the frame goes with it, and is not left where the screen had it (frontendlook.md,
		// section 10).
		Rect2 rect = GetGlobalTransform().AffineInverse() * _picture.GetGlobalRect();
		var corner = new System.Numerics.Vector2(rect.Position.X, rect.Position.Y);
		var size = new System.Numerics.Vector2(rect.Size.X, rect.Size.Y);
		System.Numerics.Vector2[] corners = CMinimapFrame.Corners(camera.X, camera.Y, _map.CameraHeight, mapSize.X, mapSize.Y,
			corner, size);
		System.Numerics.Vector2[] segments = CMinimapFrame.Clip(corners, corner, size);
		var points = new Vector2[segments.Length];
		for (int index = 0; index < segments.Length; index++)
		{
			points[index] = new Vector2(segments[index].X, segments[index].Y);
		}
		_frame.SetSegments(points);
	}

	/// <summary>A left press strictly inside the picture takes the camera there; nothing else does anything.</summary>
	private void PictureInput(InputEvent input)
	{
		if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press || _picture is null)
		{
			return;
		}
		Go(_picture, press.Position);
		_picture.AcceptEvent();
	}

	/// <summary>
	/// The same press while the game's hours run beside the frame, when the interface is held and every other click waits for
	/// them: this one moves the camera alone and asks nothing of the game, so it is taken at once. False where the picture is
	/// not what lies under the pointer.
	/// </summary>
	public bool PressWhileHeld(InputEventMouseButton press)
	{
		if (_picture is null || !_picture.IsVisibleInTree() || GetViewport().GuiGetHoveredControl() != _picture)
		{
			return false;
		}
		Go(_picture, _picture.GetGlobalTransformWithCanvas().AffineInverse() * press.Position);
		return true;
	}

	/// <summary>The camera taken to a point of the picture, in the picture's own pixels.</summary>
	private void Go(CGuiIcon picture, Vector2 local)
	{
		Rect2 rect = picture.GetGlobalRect();
		System.Numerics.Vector2 mapSize = _map.MapSize;
		Vector2 mouse = picture.GetGlobalTransform() * local;
		if (CMinimapFrame.Press(new System.Numerics.Vector2(mouse.X, mouse.Y),
			new System.Numerics.Vector2(rect.Position.X, rect.Position.Y), new System.Numerics.Vector2(rect.Size.X, rect.Size.Y),
			mapSize.X, mapSize.Y, out float x, out float y))
		{
			_map.JumpTo(x, y);
		}
	}
}
