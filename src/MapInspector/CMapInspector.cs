using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Content;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.MapInspect;
using OpenHOI3.Map;
using OpenHOI3.Screens;

namespace OpenHOI3.MapInspector;

/// <summary>
/// The map inspector (<c>docs/mapinspector.md</c>): a mod's map with no game on it, a window telling what its files say of
/// the province clicked and what looks wrong, and the map coloured by any of it. Started by <c>--mapinspector</c>, the
/// launcher's <i>Map editor</i>. It writes into the mod where its Edit tab is used and saved (<c>docs/mapeditor.md</c>), and
/// never into the install.
/// </summary>
public sealed partial class CMapInspector : Control
{
	/// <summary>The zoom a province is looked at from as it is gone to, where the map is further off.</summary>
	private const float NearZoom = 12f;

	private CDirectorySettings _directories = null!;
	private CMapInspectorContent _content = null!;
	private CMapSurfaceKeeper _surfaces = null!;
	private CMapInspectorKept? _kept;
	private CMapView _mapView = null!;
	private CMapInspectorLayer _layer = null!;
	private CInspectorViews _views = null!;
	private EInspectorView _view = EInspectorView.Findings;
	private string _region = "";
	private int _province;

	/// <summary>Where the mouse was last, on the canvas.</summary>
	private Vector2 _mouse;
	private CProvinceSheet? _sheet;
	private CMapFinding? _finding;
	private readonly Dictionary<EInspectorView, ImageTexture> _pixelNumbers = new();
	private readonly Dictionary<(EInspectorView, byte?), ImageTexture> _pixelColours = new();

	private CMapFacts Facts => _content.Report.Facts;

	/// <summary>Raised by the window's Reload: the map's files are to be read again, and an inspector made with what this one keeps.</summary>
	public event Action<CMapInspectorKept>? ReloadRequested;

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <param name="kept">What a reload carries over; null the first time.</param>
	public void Setup(CDirectorySettings directories, CMapInspectorContent content, CMapSurfaceKeeper surfaces, CMapInspectorKept? kept)
	{
		_directories = directories;
		_content = content;
		_surfaces = surfaces;
		_kept = kept;
		_views = new CInspectorViews(content.Report);
		_region = kept?.Region ?? _views.Regions.FirstOrDefault() ?? "";
	}

	public override void _Ready()
	{
		Name = "MapInspector";
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Ignore;
		CImGuiTypeface.Ensure();
		CModWindows.ArmyGreen();
		_mapView = new CMapView { Name = "Map" };
		_mapView.Setup(_content.Map, _content.World);
		_mapView.SetupSurface(_content.Gui, _directories, _content.Cache, _content.Settings.SimpleWater, _content.Settings.Waves,
			_content.Settings.RenderTrees, _surfaces, _content.Tiles);
		_mapView.Mode = CMapView.MapMode.Terrain;
		_mapView.EdgeScrolling = false;
		_mapView.ScrollKeysHeld = () => ImGui.GetIO().WantTextInput ? (true, true) : (false, false);
		_mapView.WheelHeld = () => ImGui.GetIO().WantCaptureMouse;
		AddChild(_mapView);
		_layer = new CMapInspectorLayer();
		_layer.Setup(Facts);
		_mapView.AddChild(_layer);
		_mapView.ProvinceSelected += OnSelected;
		if (_kept is { } kept)
		{
			_showsOld = kept.ShowsOld;
			_showsSilenced = kept.ShowsSilenced;
			_points = kept.Points;
			_mapView.View = (kept.Centre, kept.Zoom);
			if (Facts.OnMap(kept.Province))
			{
				Select(kept.Province);
			}
			_toList = kept.ListInFront;
			_toProvince = !_toList;
			Look(kept.View);
			_folder = kept.Folder;
			if (kept.Editing)
			{
				BeginEditing();
				(_terrainNumber, _climateNumber, _brush, _hold) = (kept.Terrain, kept.Climate, kept.Brush, kept.Hold);
				// The tool alone: the map is looked at as it was.
				_tool = kept.Tool;
				(_toEdit, _toProvince) = (kept.EditInFront, _toProvince && !kept.EditInFront);
			}
		}
		else
		{
			Look(_view);
		}
	}

	/// <summary>A province gone to: its sheet shown and the map over it, as near as its points can be told apart.</summary>
	public void GoTo(int province, CMapFinding? finding = null)
	{
		if (province <= 0 || province >= Facts.Count)
		{
			if (finding?.Place.Pixel is { } pixel)
			{
				_finding = finding;
				_mapView.LookAt(pixel.X + 0.5f, pixel.Y, Math.Max(NearZoom, _mapView.View.Zoom));
				_layer.Show(_points ? _province : 0, pixel);
			}
			return;
		}
		Select(province);
		_finding = finding;
		if (province < Facts.Map.ProvinceCount && !_content.Map.Shapes[province].IsEmpty)
		{
			_mapView.CentreOn(province, _mapView.View.Zoom < NearZoom ? NearZoom : null);
		}
		else
		{
			CProvinceShape shape = Facts.Shape(province);
			_mapView.LookAt(shape.CentreX, shape.CentreY, Math.Max(NearZoom, _mapView.View.Zoom));
		}
		Mark();
	}

	/// <summary>Whether a province is being chosen by its number, and not by a click on the map.</summary>
	private bool _selecting;

	/// <summary>A province chosen by its number: marked on the map where the map as read has it.</summary>
	private void Select(int province)
	{
		_selecting = true;
		if (province < Facts.Map.ProvinceCount)
		{
			_mapView.Select(province);
		}
		_selecting = false;
		if (_province != province)
		{
			Choose(province);
		}
	}

	/// <summary>A click on the map: whose the pixel is now, which the map as read may have another's.</summary>
	private void OnSelected(int province)
	{
		// None: everything let go, with Escape. The mouse may be anywhere then.
		if (_selecting || _editor is null || province <= 0)
		{
			Choose(province);
			return;
		}
		(float x, float y) = _mapView.WorldAt(_mouse);
		Choose(Facts.ProvinceAt((int)MathF.Floor(x), (int)MathF.Floor(y)));
	}

	/// <summary>A province chosen, by a click on the map or by the window.</summary>
	private void Choose(int province)
	{
		_province = province;
		// The other end of a way was chosen for the province before.
		_other = 0;
		_finding = null;
		_sheet = province <= 0 ? null : CProvinceSheet.Of(_content.Report, province, Called(province), _content.World);
		// The shape tools choose provinces as they work: their tab stays in front.
		_toProvince = province > 0 && _tool is not (EMapTool.Borders or EMapTool.Coast or EMapTool.Split or EMapTool.Merge or EMapTool.River or EMapTool.Ways);
		ShowBorders();
		Mark();
	}

	/// <summary>What the game calls a province, beside its file's name where that is another.</summary>
	private string Called(int province)
	{
		string game = province < _content.World.Provinces.Count ? _content.World.Provinces[province].Name : "", file = Facts.Name(province);
		return game.Length == 0 || game.StartsWith("PROV", StringComparison.Ordinal) || game == file ? file : $"{game} ({file})";
	}

	private void Mark() => _layer.Show(_points ? _province : 0, _finding?.Place is { Pixel: { } at } place
		&& place.Path.EndsWith("provinces.bmp", StringComparison.OrdinalIgnoreCase) ? at : null);

	/// <summary>The map coloured by a view.</summary>
	private void Look(EInspectorView view)
	{
		_view = view;
		_legend = _views.Legend(view);
		if (CInspectorViews.ByPixel(view) && _mapView.Surface3D is { } surface && PixelView(view) is { } pixels)
		{
			_mapView.Shading = null;
			_mapView.RefreshColours();
			surface.SetPixelTint(pixels.Numbers, pixels.Colours);
			return;
		}
		_mapView.Shading = view == EInspectorView.Plain ? null
			: id => _views.Over(view, id, _region) is { } over ? new Color(over.Colour.R, over.Colour.G, over.Colour.B, over.Strength) : null;
		_mapView.RefreshColours();
	}

	/// <summary>A painted picture and its palette as textures, each made the first time it is looked at.</summary>
	private (ImageTexture Numbers, ImageTexture Colours)? PixelView(EInspectorView view)
	{
		// The two views of terrain.bmp differ in their colours alone.
		EInspectorView which = view == EInspectorView.TerrainPalette ? EInspectorView.TerrainPixels : view;
		CBitmapFile? bitmap = which switch { EInspectorView.ClimatePixels => Facts.ClimateBitmap, EInspectorView.Rivers => Facts.RiverBitmap, _ => Facts.TerrainBitmap };
		if (which != EInspectorView.Provinces && bitmap is null)
		{
			return null;
		}
		(int width, int height) = (Facts.Map.Width, Facts.Map.Height);
		if (!_pixelNumbers.TryGetValue(which, out ImageTexture? shown))
		{
			// The file's first row is the northernmost, and so is a texture's top.
			var numbers = new byte[width * height];
			for (int row = 0; row < height; row++)
			{
				if (which == EInspectorView.Provinces)
				{
					ReadOnlySpan<ushort> provinces = Facts.Raster.Slice((height - 1 - row) * width, width);
					for (int x = 0; x < width; x++)
					{
						numbers[row * width + x] = _views.Slot(provinces[x]);
					}
				}
				else
				{
					bitmap!.StoredRow(row)[..width].CopyTo(numbers.AsSpan(row * width));
				}
			}
			// Kept, for what the editor paints to be sent again.
			Image picture = Image.CreateFromData(width, height, false, Image.Format.R8, numbers);
			_numbers[which] = (picture, numbers);
			_pixelNumbers[which] = shown = ImageTexture.CreateFromImage(picture);
		}
		byte? only = which == EInspectorView.TerrainPixels ? _onlyNumber : null;
		if (_pixelColours.TryGetValue((view, only), out ImageTexture? made))
		{
			return (shown, made);
		}
		var colours = new byte[256 * 4];
		OpenHOI3.Sim.CColor?[] palette = _views.Palette(view);
		for (int index = 0; index < palette.Length; index++)
		{
			if (palette[index] is { } colour)
			{
				colours[index * 4] = (byte)(colour.R * 255);
				colours[index * 4 + 1] = (byte)(colour.G * 255);
				colours[index * 4 + 2] = (byte)(colour.B * 255);
				colours[index * 4 + 3] = view == EInspectorView.Provinces ? (byte)165 : only is null || only == index ? (byte)225 : (byte)0;
			}
		}
		if (only is { } one)
		{
			// One number alone, in a colour nothing on the map has.
			(colours[one * 4], colours[one * 4 + 1], colours[one * 4 + 2]) = (255, 0, 200);
		}
		using Image row256 = Image.CreateFromData(256, 1, false, Image.Format.Rgba8, colours);
		_pixelColours[(view, only)] = made = ImageTexture.CreateFromImage(row256);
		return (shown, made);
	}

	private CMapInspectorKept Keep()
	{
		(Vector2 centre, float zoom) = _mapView.View;
		return new CMapInspectorKept(centre, zoom, _province, _view, _region, _showsOld, _showsSilenced, _points, _listInFront, _folder, _editor is not null, _tool, _terrainNumber, _climateNumber, _brush, _hold, _editInFront);
	}

	/// <summary>While the library wants the mouse, a mouse event is the library's alone, as the AI debugger's window has it.</summary>
	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouse mouse)
		{
			_mouse = mouse.Position;
		}
		if (@event is InputEventKey key && EditKey(key))
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		if (@event is InputEventMouse && ImGui.GetIO().WantCaptureMouse)
		{
			ImGuiController.WindowInputCallback(@event);
			GetViewport().SetInputAsHandled();
		}
	}

	public override void _Process(double delta)
	{
		Step(delta);
		DrawWindow();
		DrawChanges();
		MarkEdit();
	}
}
