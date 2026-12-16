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
	private readonly Dictionary<EMapPicture, (Image Picture, byte[] Numbers)> _numbers = new();
	private readonly HashSet<EMapPicture> _numbersDue = new();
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

	private void Use(EMapTool tool)
	{
		EndPainting();
		_tool = tool;
		ShowAll();
		if (tool == EMapTool.Terrain && _view is not (EInspectorView.TerrainPixels or EInspectorView.TerrainPalette or EInspectorView.Plain))
		{
			Look(EInspectorView.TerrainPixels);
		}
		else if (tool == EMapTool.Climate && _view != EInspectorView.ClimatePixels)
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
			case InputEventMouseButton { Pressed: true, CtrlPressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel when _tool != EMapTool.Points:
				_brush = Math.Clamp(_brush + (wheel.ButtonIndex == MouseButton.WheelUp ? 1 : -1), 1, CBrush.Largest);
				return true;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press when _tool == EMapTool.Points:
				return TakePoint(press.Position);
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press:
				(float x, float y) = _mapView.WorldAt(press.Position);
				_painting = true;
				_heldTo = Facts.Map.ProvinceAt((int)MathF.Floor(x), (int)MathF.Floor(y));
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

	private EMapPicture Painted => _tool == EMapTool.Climate ? EMapPicture.Climate : EMapPicture.Terrain;

	private byte PaintNumber => _tool == EMapTool.Climate ? _climateNumber : _terrainNumber;

	/// <summary>The brush set down at a place of the map.</summary>
	private void PaintAt(double x, double y)
	{
		CMap map = Facts.Map;
		IEnumerable<int> places = CBrush.Pixels(x, y, _brush).Where(at => at.Y >= 0 && at.Y < map.Height)
			.Select(at => (X: (at.X % map.Width + map.Width) % map.Width, at.Y))
			.Where(at => !_hold || _heldTo <= 0 || map.ProvinceAt(at.X, at.Y) == _heldTo).Select(at => at.Y * map.Width + at.X);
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
		if (!Facts.Map.IsSea(_province))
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
		if (touched.Picture is { } picture && _numbers.TryGetValue(picture, out (Image Picture, byte[] Numbers) numbers))
		{
			CMap map = Facts.Map;
			foreach (int at in touched.Pixels)
			{
				numbers.Numbers[(map.Height - 1 - at / map.Width) * map.Width + at % map.Width] = _editor!.NumberAt(picture, at % map.Width, at / map.Width);
			}
			_numbersDue.Add(picture);
		}
		if (_province > 0 && touched.Provinces.Contains(_province))
		{
			_sheet = CProvinceSheet.Of(_content.Report, _province, Called(_province), _content.World);
			Mark();
		}
		if (!whole)
		{
			return;
		}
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
		foreach (EMapPicture picture in _numbersDue)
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
			if (CTextureManager.DecodeBytes(file.ToArray(), $"the ground of tile {tile}") is { } image)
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
		_layer.ShowBrush(over && _tool is EMapTool.Terrain or EMapTool.Climate && over
			? CBrush.Pixels(x, y, _brush).Where(at => at.Y >= 0 && at.Y < map.Height && (!_hold || !_painting || _heldTo <= 0 || map.ProvinceAt(at.X, at.Y) == _heldTo)).ToList()
			: Array.Empty<(int, int)>());
		_layer.ShowDragged(_dragged is { } held ? (held.Kind, held.Nth, new Vector2(x, map.Height - y)) : null);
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
		if (_editor is null || !key.Pressed || !key.CtrlPressed || ImGui.GetIO().WantTextInput)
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
				SaveMap();
				return true;
			default:
				return false;
		}
	}

	private void Undo()
	{
		EndPainting();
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
	private bool SaveMap()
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
		return saved.Problem is null;
	}
}
