using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Godot;
using ImGuiNET;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.MapInspect;

namespace OpenHOI3.MapInspector;

/// <summary>
/// The map edited in the inspector (<c>docs/mapeditor.md</c>): what the mouse and the keys do, and what is drawn again as a
/// change is made, undone and done again. What is changed and saved is <see cref="CMapEditor"/>'s.
/// </summary>
public sealed partial class CMapInspector
{
	/// <summary>How near a point's mark the mouse takes it, in pixels of the canvas.</summary>
	private const float Grip = 9f;

	/// <summary>How long a frame may be spent on the ground's pictures: a change of many tiles is drawn over some frames.</summary>
	private const ulong GroundMs = 8;

	private CMapEditor? _editor;
	private CGroundPictures? _ground;
	private readonly HashSet<int> _groundDue = new();
	private readonly Dictionary<EInspectorView, (Image Picture, byte[] Numbers)> _numbers = new();
	private readonly HashSet<EInspectorView> _numbersDue = new();
	private EMapTool _tool = EMapTool.Choose;
	private byte _terrainNumber, _climateNumber = 110;
	private int _brush = 3;
	private bool _hold = true;
	private bool _painting;
	private int _heldTo;
	private (double X, double Y) _paintedTo;
	private (EMapPoint Kind, int Nth)? _dragged;

	/// <summary>The one palette number the pixel view shows, every other left clear; null for all.</summary>
	private byte? _onlyNumber;

	private string BackupFolder => Path.Combine(_directories.UserFolder, "map", "openhoi", "backups");

	/// <summary>Editing begun on the folder the map was read from.</summary>
	private void BeginEditing()
	{
		string folder = _directories.Mods[0].Folder!;
		_editor = new CMapEditor(_content.Report, folder);
		_ground = Facts.TerrainBitmap is null ? null : new CGroundPictures(Facts);
		_terrainNumber = CMapColours.Of(_content.Report).Where(colour => colour.Terrain is { IsWater: false }).MaxBy(colour => colour.Pixels)?.Index ?? 0;
		_mapView.PlanInput = EditInput;
		// A press on the window's cross asks first, where something is not saved.
		GetTree().AutoAcceptQuit = false;
		GD.Print($"Map editor: editing {folder}");
	}

	public override void _Notification(int what)
	{
		if (what == NotificationWMCloseRequest && _editor is not null)
		{
			Leave(EMapLeave.Quit);
		}
	}

	/// <summary>A tool taken up, the map looked at as it was - but to paint climate, which nothing but its own picture shows.</summary>
	private void Use(EMapTool tool)
	{
		EndPainting();
		_tool = tool;
		(_draft, _leg) = (null, null);
		Pick(null);
		ShowAll();
		ShowBorders();
		if (tool == EMapTool.Climate && Facts.HasClimates && Facts.Climates[_climateNumber] is null && Facts.Climates.FirstOrDefault(climate => climate is not null) is { } first)
		{
			_climateNumber = (byte)first.Index;
		}
		if (tool == EMapTool.Climate && _view != EInspectorView.ClimatePixels)
		{
			Look(EInspectorView.ClimatePixels);
		}
	}

	/// <summary>What the map hands over first: true where the editor has it and the map is to do nothing.</summary>
	private bool EditInput(InputEvent input)
	{
		if (_editor is null || _tool == EMapTool.Choose)
		{
			return false;
		}
		switch (input)
		{
			case InputEventMouseButton { Pressed: true, CtrlPressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel when HasBrush:
				_brush = Math.Clamp(_brush + (wheel.ButtonIndex == MouseButton.WheelUp ? 1 : -1), 1, CBrush.Largest);
				return true;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press when _tool == EMapTool.Points:
				return TakePoint(press.Position);
			case InputEventMouseButton or InputEventMouseMotion when _tool is EMapTool.Borders or EMapTool.Coast or EMapTool.Split or EMapTool.Merge:
				return ShapeInput(input);
			case InputEventMouseButton or InputEventMouseMotion when _tool is EMapTool.River or EMapTool.Stretch or EMapTool.Ways:
				return RiverInput(input);
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press:
				(float x, float y) = _mapView.WorldAt(press.Position);
				_painting = true;
				_heldTo = Facts.ProvinceAt((int)MathF.Floor(x), (int)MathF.Floor(y));
				_paintedTo = (x, y);
				_editor.BeginStroke(Painted);
				PaintAt(x, y);
				return true;
			case InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left } when _painting:
				EndPainting();
				return true;
			case InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left } release when _dragged is not null:
				DropPoint(release.Position);
				return true;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } pick when _tool != EMapTool.Points:
				PickAt(pick.Position);
				return true;
			case InputEventMouseMotion motion when _painting:
				(float east, float north) = _mapView.WorldAt(motion.Position);
				foreach ((double at, double up) in CBrush.Between(_paintedTo, (east, north)))
				{
					PaintAt(at, up);
				}
				_paintedTo = (east, north);
				return false;
			default:
				return false;
		}
	}

	/// <summary>Whether the tool paints with the brush.</summary>
	private bool HasBrush => _tool is EMapTool.Terrain or EMapTool.Climate or EMapTool.Borders or EMapTool.Coast || _tool == EMapTool.Split && !_cutting;

	private EMapPicture Painted => _tool == EMapTool.Climate ? EMapPicture.Climate : EMapPicture.Terrain;

	private byte PaintNumber => _tool == EMapTool.Climate ? _climateNumber : _terrainNumber;

	/// <summary>The brush set down at a place of the map.</summary>
	private void PaintAt(double x, double y)
	{
		CMap map = Facts.Map;
		IEnumerable<int> places = CBrush.Pixels(x, y, _brush).Where(at => at.Y >= 0 && at.Y < map.Height)
			.Select(at => (X: (at.X % map.Width + map.Width) % map.Width, at.Y))
			.Where(at => !_hold || _heldTo <= 0 || Facts.ProvinceAt(at.X, at.Y) == _heldTo).Select(at => at.Y * map.Width + at.X);
		Show(_editor!.Paint(places, PaintNumber), whole: false);
	}

	private void EndPainting()
	{
		if (_painting)
		{
			_painting = false;
			Show(_editor?.EndStroke(), whole: true);
		}
	}

	/// <summary>The paint under the mouse taken for the brush.</summary>
	private void PickAt(Vector2 screen)
	{
		(float x, float y) = _mapView.WorldAt(screen);
		CMap map = Facts.Map;
		byte number = _editor!.NumberAt(Painted, ((int)MathF.Floor(x) % map.Width + map.Width) % map.Width, (int)MathF.Floor(y));
		if (_tool == EMapTool.Climate)
		{
			_climateNumber = number;
		}
		else
		{
			_terrainNumber = number;
		}
	}

	// ------------------------------------------------------------------------------------------------------------- points

	/// <summary>The points of the province chosen that may be moved.</summary>
	private IEnumerable<(EMapPoint Kind, int Nth)> MovablePoints()
	{
		if (!Facts.OnMap(_province))
		{
			yield break;
		}
		if (!Facts.IsSea(_province))
		{
			yield return (EMapPoint.Units, 0);
		}
		// A sea zone's units stand where its name does.
		yield return (EMapPoint.Name, 0);
		for (int nth = 0; nth < Facts.Buildings(_province).Count; nth++)
		{
			yield return (EMapPoint.Building, nth);
		}
	}

	/// <summary>The half pixel between where a point is written and where its mark stands.</summary>
	private const double Half = 0.5;

	private bool TakePoint(Vector2 screen)
	{
		(float x, float y) = _mapView.WorldAt(screen);
		float reach = Grip / _mapView.View.Zoom;
		(EMapPoint Kind, int Nth, double Away)? nearest = null;
		foreach ((EMapPoint kind, int nth) in MovablePoints())
		{
			(double px, double py) = _editor!.Point(_province, kind, nth).At;
			double away = Math.Sqrt(Math.Pow(Shown(kind, px) - x, 2) + Math.Pow(Shown(kind, py) - y, 2));
			if (away <= reach && (nearest is null || away < nearest.Value.Away))
			{
				nearest = (kind, nth, away);
			}
		}
		if (nearest is not { } taken)
		{
			return false;
		}
		_dragged = (taken.Kind, taken.Nth);
		return true;
	}

	/// <summary>Where a coordinate of a point is marked: units and names are cut to their pixel, and marked in its middle.</summary>
	private static double Shown(EMapPoint kind, double at) => (kind is EMapPoint.Units or EMapPoint.Name ? Math.Floor(at) : at) + Half;

	private void DropPoint(Vector2 screen)
	{
		if (_dragged is not { } point)
		{
			return;
		}
		_dragged = null;
		(float x, float y) = _mapView.WorldAt(screen);
		bool cut = point.Kind is EMapPoint.Units or EMapPoint.Name;
		MovePoint(point.Kind, point.Nth, cut ? Math.Floor(x) : x - Half, cut ? Math.Floor(y) : y - Half);
	}

	private void MovePoint(EMapPoint kind, int nth, double x, double y) => Show(_editor!.MovePoint(_province, kind, nth, x, y), whole: true);

	// ------------------------------------------------------------------------------------------------- what is drawn again

	/// <summary>A change shown: the ground's and the pixel views' pictures, the province's sheet, and with the whole of it the colours and the list.</summary>
	private void Show(CMapTouched? touched, bool whole)
	{
		if (touched is null)
		{
			return;
		}
		if (_ground is { } ground)
		{
			_groundDue.UnionWith(ground.Touched(touched));
		}
		CMap map = Facts.Map;
		void Renumber(EInspectorView view, Func<int, byte> number)
		{
			if (_numbers.TryGetValue(view, out (Image Picture, byte[] Numbers) numbers))
			{
				foreach (int at in touched.Pixels)
				{
					numbers.Numbers[(map.Height - 1 - at / map.Width) * map.Width + at % map.Width] = number(at);
				}
				_numbersDue.Add(view);
			}
		}
		if (touched.Picture is { } picture)
		{
			Renumber(picture switch { EMapPicture.Climate => EInspectorView.ClimatePixels, EMapPicture.Rivers => EInspectorView.Rivers, _ => EInspectorView.TerrainPixels },
				at => _editor!.NumberAt(picture, at % map.Width, at / map.Width));
		}
		if (touched.Shapes)
		{
			Renumber(EInspectorView.Provinces, at => _views.Slot(Facts.Raster[at]));
			ShowBorders();
		}
		if (whole && !Facts.OnMap(_province))
		{
			// The one looked at is gone: undone, or taken in by another.
			Choose(0);
		}
		else if (_province > 0 && touched.Provinces.Contains(_province) && (whole || !touched.Shapes))
		{
			_sheet = CProvinceSheet.Of(_content.Report, _province, Called(_province), _content.World);
			Mark();
		}
		if (!whole)
		{
			return;
		}
		ShowRivers(touched);
		_views.Refresh();
		if (touched.Colour is not null)
		{
			_pixelColours.Clear();
		}
		if (CInspectorViews.ByPixel(_view))
		{
			_legend = _views.Legend(_view);
			if (touched.Colour is not null)
			{
				Look(_view);
			}
		}
		else if (_view != EInspectorView.Plain)
		{
			Look(_view);
		}
	}

	/// <summary>What a frame sends to the graphics card of what changed since the last.</summary>
	private void DrawChanges()
	{
		foreach (EInspectorView picture in _numbersDue)
		{
			(Image image, byte[] numbers) = _numbers[picture];
			image.SetData(Facts.Map.Width, Facts.Map.Height, false, Image.Format.R8, numbers);
			_pixelNumbers[picture].Update(image);
		}
		_numbersDue.Clear();
		if (_groundDue.Count == 0 || _mapView.Surface3D is not { } surface)
		{
			return;
		}
		ulong started = Time.GetTicksMsec();
		foreach (int tile in _groundDue.ToList())
		{
			using var file = new MemoryStream();
			_ground!.Build(tile).Write(file);
			using Image? image = CTextureManager.DecodeBytes(file.ToArray(), $"the ground of tile {tile}");
			if (image is not null)
			{
				surface.SetGround(tile, ImageTexture.CreateFromImage(image));
			}
			_groundDue.Remove(tile);
			if (Time.GetTicksMsec() - started >= GroundMs)
			{
				break;
			}
		}
	}

	/// <summary>The brush under the mouse, the point in its hand and what Mend proposes, marked on the map.</summary>
	private void MarkEdit()
	{
		bool over = _editor is not null && !ImGui.GetIO().WantCaptureMouse;
		(float x, float y) = _mapView.WorldAt(_mouse);
		CMap map = Facts.Map;
		bool held = _hold && _painting && _heldTo > 0 && _tool is EMapTool.Terrain or EMapTool.Climate;
		_layer.ShowPart(_tool == EMapTool.Split ? _part : Array.Empty<int>(), _cutFrom is { } from ? (new Vector2((float)from.X, map.Height - (float)from.Y), new Vector2(x, map.Height - y)) : null);
		MarkRivers(over, x, y);
		_layer.ShowBrush(over && IsRiverTool(_tool) && y >= 0 && y < map.Height ? new[] { ((int)MathF.Floor(x), (int)MathF.Floor(y)) } : over && HasBrush
			? CBrush.Pixels(x, y, _brush).Where(at => at.Y >= 0 && at.Y < map.Height && (!held || Facts.ProvinceAt(at.X, at.Y) == _heldTo)).ToList()
			: Array.Empty<(int, int)>());
		_layer.ShowDragged(_dragged is { } hand ? (hand.Kind, hand.Nth, new Vector2(x, map.Height - y)) : null);
		CMendPlan? plan = _mendInFront ? _plan : null;
		if (!ReferenceEquals(plan, _planShown))
		{
			_planShown = plan;
			_layer.ShowProposed(plan is null ? Array.Empty<(int, int, Color)>() : plan.Pixels.Select(pixel =>
			{
				int category = Facts.Definition.CategoryOfIndex[pixel.Now];
				OpenHOI3.Sim.CColor colour = category >= 0 ? Facts.Definition.Categories[category].Color : OpenHOI3.Sim.CColor.Gray;
				return (pixel.At % map.Width, pixel.At / map.Width, new Color(colour.R, colour.G, colour.B));
			}).ToList());
		}
	}

	private CMendPlan? _planShown;

	// --------------------------------------------------------------------------------------------------------------- keys

	/// <summary>Ctrl and Z, Y and S, where no box is typed in.</summary>
	private bool EditKey(InputEventKey key)
	{
		if (_editor is null || !key.Pressed || ImGui.GetIO().WantTextInput)
		{
			return false;
		}
		if (_draft is not null && key.Keycode is (Key.Enter or Key.KpEnter or Key.Escape))
		{
			if (key.Keycode == Key.Escape)
			{
				(_draft, _leg) = (null, null);
			}
			else if (_draft.MayFinish)
			{
				FinishRiver();
			}
			return true;
		}
		if (!key.CtrlPressed)
		{
			return false;
		}
		switch (key.Keycode)
		{
			case Key.Z when !key.ShiftPressed:
				Undo();
				return true;
			case Key.Y:
			case Key.Z:
				Redo();
				return true;
			case Key.S:
				AskToSave();
				return true;
			default:
				return false;
		}
	}

	private void Undo()
	{
		EndPainting();
		if (_draft is not null)
		{
			// The last thing done is the last point set.
			PointBack();
			return;
		}
		string? what = _editor!.CanUndo?.Title;
		Show(_editor.Undo(), whole: true);
		if (what is not null)
		{
			Note($"Undone: {what}");
		}
	}

	private void Redo()
	{
		EndPainting();
		string? what = _editor!.CanRedo?.Title;
		Show(_editor.Redo(), whole: true);
		if (what is not null)
		{
			Note($"Done again: {what}");
		}
	}

	/// <summary>The changes written into the mod's folder; false, and said why, where they were not.</summary>
	/// <param name="goesOn">Whether the map is worked on after: read again then, where provinces were made or done away with.</param>
	private bool SaveMap(bool goesOn = true)
	{
		EndPainting();
		if (!_editor!.IsUnsaved)
		{
			Note("Nothing to save.");
			return true;
		}
		CSaveResult saved = _editor.Save(BackupFolder);
		_saveProblem = saved.Problem;
		GD.Print(saved.Problem is null ? $"Map editor: saved {string.Join(", ", saved.Files)}" : $"Map editor: {saved.Problem}");
		if (saved.Problem is null)
		{
			Note(saved.Files.Count == 0 ? "Nothing had changed." : $"Saved {string.Join(", ", saved.Files.Select(Path.GetFileName))}");
		}
		// The files the provinces are named in may be others now.
		_mentions = null;
		if (saved.Problem is null && saved.Reads && goesOn)
		{
			ReloadRequested?.Invoke(Keep());
		}
		return saved.Problem is null;
	}
}
