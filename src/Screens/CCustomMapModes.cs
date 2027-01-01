using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Map;
using OpenHOI3.Sim;

namespace OpenHOI3.Screens;

/// <summary>
/// An enhanced game's custom map modes on screen: the list a right click on a map mode's button opens, and the legend
/// that stands while a source is shown. Both are windows of <c>interface/openhoi</c>, laid out with built-in elements.
/// See <c>docs/mechanics/custommapmodes.md</c>, sections 2 and 6.
/// </summary>
public partial class CCustomMapModes : Control
{
	public const string ListWindowName = "openhoi_mapmode_list";
	public const string ListEntryName = "openhoi_mapmode_entry";
	public const string LegendWindowName = "openhoi_mapmode_legend";

	/// <summary>The legend of the factions, in place of the shades'.</summary>
	public const string FactionLegendWindowName = "openhoi_mapmode_faction_legend";

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CMapView _mapView = null!;
	private Func<bool> _busy = () => false;

	private CGuiWindow? _list;
	private CGuiWindow? _legend;
	private string _legendName = "";
	private CCustomMapSource? _shown;
	private CCustomMapScale? _shownScale;
	private string _shownPalette = "";

	/// <summary>The palette in use, one of <see cref="CCustomMapColours.Palettes"/>.</summary>
	public string Palette { get; private set; } = CCustomMapColours.Green;

	/// <summary>Raised when the legend's button changes the palette, with the new one: the player's setting.</summary>
	public event Action<string>? PaletteChanged;

	/// <summary>Raised when the legend's button changes how the weather's figures are drawn, shaded or in full: the player's setting.</summary>
	public event Action<bool>? ShadedChanged;

	/// <summary>Whether the convoy map mode is there, which the Naval button's list has.</summary>
	public Func<bool>? HasConvoys { get; set; }

	/// <param name="shaded">Whether the weather's figures are shaded over the terrain, or drawn in full (custommapmodes.md, section 9).</param>
	public void Setup(CGuiContext context, CSimulation simulation, CMapView mapView, string palette, bool shaded, Func<bool> busy)
	{
		mapView.CustomShaded = shaded;
		_context = context;
		_simulation = simulation;
		_mapView = mapView;
		_busy = busy;
		Palette = CCustomMapColours.Palette(palette);
	}

	public override void _Ready()
	{
		Name = "CustomMapModes";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	/// <summary>Which kind of source a map mode's button lists, or none for a button with no list.</summary>
	public static ECustomMapKind? KindOf(CMapView.MapMode mode) => mode switch
	{
		CMapView.MapMode.Infrastructure => ECustomMapKind.Buildings,
		CMapView.MapMode.Resources => ECustomMapKind.Resources,
		CMapView.MapMode.Supply => ECustomMapKind.Supply,
		CMapView.MapMode.Weather => ECustomMapKind.Weather,
		CMapView.MapMode.Political => ECustomMapKind.Political,
		_ => null,
	};

	/// <summary>Whether a right click on a map mode's button opens a list.</summary>
	public bool HasList(CMapView.MapMode host) => KindOf(host) is not null || host == CMapView.MapMode.Naval && HasConvoys?.Invoke() == true;

	/// <summary>
	/// The list of a map mode's sources, its foot at the button pressed: the game's own mode first, then a row a
	/// source - and on the Naval button the convoy map mode. A second right click on the same button shuts it.
	/// </summary>
	public void ToggleList(CMapView.MapMode host, Rect2 button)
	{
		// A second right click on the same button shuts the list - which that click's press has shut already, as a
		// click anywhere outside it does.
		bool same = _list is not null && _listHost == host
			|| _shutHost == host && Time.GetTicksMsec() - _shutAt < 500;
		CloseList();
		if (same || !HasList(host) || CGuiWindow.Create(_context, ListWindowName) is not { } window)
		{
			return;
		}
		_list = window;
		_listHost = host;
		Func<string, string> localise = _context.Localisation.Localise;
		// For a mod's declaration: where the button stands, how many rows there are, and whether they shade the map by something or are map modes.
		window.Publish("button_right", Whole(button.End.X));
		window.Publish("button_top", Whole(button.Position.Y));
		window.Publish("of", KindOf(host) is null ? "modes" : "shades");
		window.Publish("rows", ((KindOf(host) is { } listed ? CCustomMapSources.Of(_simulation.State, listed).Count : 1) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
		AddChild(window);
		if (window.TryFindButton("close") is { } shut)
		{
			shut.Pressed += CloseList;
		}
		window.PutAwayBy(CloseList);
		if (window.FindListBox("list") is { } list)
		{
			AddRow(list, localise(CCustomMapLegend.GameOwn), () => ShowPlain(host));
			if (KindOf(host) is { } kind)
			{
				foreach (CCustomMapSource source in CCustomMapSources.Of(_simulation.State, kind))
				{
					AddRow(list, localise(source.Label), () => _mapView.SetCustom(source, host, Palette));
				}
			}
			else
			{
				AddRow(list, localise(CCustomMapLegend.Convoys), () => ShowPlain(CMapView.MapMode.Convoy));
			}
		}
		if (window.IsDeclared)
		{
			return;
		}
		// Above the button, its right edge on the button's, and kept on the screen.
		Rect2 screen = GetViewport().GetVisibleRect();
		Vector2 size = window.Size;
		Vector2 corner = new(button.End.X - size.X, button.Position.Y - size.Y);
		window.GlobalPosition = new Vector2(
			Mathf.Clamp(corner.X, screen.Position.X, Mathf.Max(screen.Position.X, screen.End.X - size.X)),
			Mathf.Clamp(corner.Y, screen.Position.Y, Mathf.Max(screen.Position.Y, screen.End.Y - size.Y)));
	}

	private static string Whole(float units) => Mathf.RoundToInt(units).ToString(System.Globalization.CultureInfo.InvariantCulture);

	private CMapView.MapMode _listHost;

	/// <summary>Whether a button's list is up, which its tooltip would lie over.</summary>
	public bool ShowsList(CMapView.MapMode host) => _list is not null && _listHost == host;

	/// <summary>A mode with no source over it.</summary>
	private void ShowPlain(CMapView.MapMode mode)
	{
		_mapView.ClearCustom();
		_mapView.Mode = mode;
	}

	private void AddRow(CGuiListBox list, string text, Action choose)
	{
		if (CGuiWindow.CreateEntry(_context, ListEntryName) is not { } entry || entry.TryFindButton("pick") is not { } pick)
		{
			return;
		}
		pick.SetText(text);
		pick.Pressed += () =>
		{
			CloseList();
			choose();
		};
		list.Add(entry);
	}

	private CMapView.MapMode? _shutHost;
	private ulong _shutAt;

	/// <summary>Whether one of the main screens is up: the list goes when one opens.</summary>
	public Func<bool>? ScreenOpen { get; set; }

	/// <summary>
	/// A press of the left or right button anywhere but on the list shuts it, and is left to whatever it was meant for.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (_list is null || @event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } press
			|| _list.GetGlobalRect().HasPoint(press.Position))
		{
			return;
		}
		_shutHost = _listHost;
		_shutAt = Time.GetTicksMsec();
		CloseList();
	}

	public void CloseList()
	{
		_list?.Leave();
		_list = null;
	}

	/// <summary>The legend as the map stands: made when a source comes on, written again when its scale or the palette changes, and gone with the source.</summary>
	public override void _Process(double delta)
	{
		if (_list is not null && ScreenOpen?.Invoke() == true)
		{
			CloseList();
		}
		// What the map shows is read between the game's hours only.
		if (_busy())
		{
			return;
		}
		CCustomMapSource? source = _mapView.CustomSource is { } custom && _mapView.Mode == _mapView.CustomHost ? custom : null;
		string wanted = source?.Factions is null ? LegendWindowName : FactionLegendWindowName;
		if (_legend is not null && (source is null || _legendName != wanted))
		{
			_legend.Leave();
			_legend = null;
			_shown = null;
			_shownScale = null;
		}
		if (source is null)
		{
			return;
		}
		if (_legend is null)
		{
			if (CGuiWindow.Create(_context, wanted) is not { } window)
			{
				return;
			}
			_legend = window;
			_legendName = wanted;
			AddChild(window);
			if (window.TryFindButton("palette") is { } palette)
			{
				palette.Pressed += TogglePalette;
			}
			if (window.TryFindButton("display") is { } display)
			{
				display.Pressed += ToggleDisplay;
			}
			if (window.TryFindButton("close") is { } close)
			{
				close.Pressed += () => _mapView.ClearCustom();
			}
			_shown = null;
		}
		CCustomMapScale? scale = _mapView.CustomScale;
		if (scale is null || (ReferenceEquals(_shown, source) && ReferenceEquals(_shownScale, scale) && _shownPalette == Palette))
		{
			return;
		}
		_shown = source;
		_shownScale = scale;
		_shownPalette = Palette;
		Write(_legend, source, scale);
	}

	private void Write(CGuiWindow window, CCustomMapSource source, CCustomMapScale scale)
	{
		Func<string, string> localise = _context.Localisation.Localise;
		if (window.FindTextBox("title") is { } title)
		{
			title.Text = localise(source.Label);
		}
		if (source.Factions is { } factions)
		{
			WriteFactions(window, factions(_simulation.State).Legend, localise);
		}
		for (int shade = 1; source.Factions is null && shade <= CCustomMapScale.Shades; shade++)
		{
			// A swatch is a white built-in picture, given its shade's colour here.
			if (window.TryFindIcon("swatch_" + shade) is { } swatch)
			{
				CColor colour = CCustomMapColours.Shade(source, Palette, shade);
				swatch.Modulate = new Color(colour.R, colour.G, colour.B);
			}
			if (window.FindTextBox("under_" + shade) is { } under)
			{
				under.Text = CCustomMapLegend.Under(localise, source, scale, shade);
			}
		}
		// For a mod's declaration: whether any province has any of it, and whether that is the supply pass's, made at midnight -
		// a game just loaded has none of its figures yet.
		if (window.IsDeclared)
		{
			window.Publish("shows", source.Ramp is not null || source.Factions is not null || AnyHasAny(source) ? "some" : source.Kind == ECustomMapKind.Supply ? "no_supply" : "none");
		}
		if (window.TryFindButton("palette") is { } palette)
		{
			palette.SetText(localise(CCustomMapLegend.PaletteKey(Palette)));
			palette.Visible = source.Ramp is null;
		}
		// A source with colours of its own has no palette to choose, and may be shaded over the terrain instead.
		if (window.TryFindButton("display") is { } display)
		{
			display.SetText(localise(CCustomMapLegend.DisplayKey(_mapView.CustomShaded)));
			display.Visible = source.Ramp is not null;
		}
		string notes = CCustomMapLegend.Notes(localise, source, scale);
		foreach (string name in new[] { "background", "help" })
		{
			if (window.TryFindIcon(name) is { } icon)
			{
				icon.Tooltip = () => new CTooltip { Text = notes };
			}
		}
	}

	/// <summary>
	/// The factions' swatches, as many as the window declares, those past the last put away. The last is always the land of
	/// no faction: where there are more factions than swatches, factions are left out and not it.
	/// </summary>
	private static void WriteFactions(CGuiWindow window, IReadOnlyList<(CColor Colour, string Label)> legend, Func<string, string> localise)
	{
		int declared = 0;
		while (window.TryFindIcon("swatch_" + (declared + 1)) is not null)
		{
			declared++;
		}
		int shown = Math.Min(declared, legend.Count);
		for (int place = 1; place <= declared; place++)
		{
			(CColor colour, string label) = place < shown ? legend[place - 1] : legend[^1];
			if (window.TryFindIcon("swatch_" + place) is { } swatch)
			{
				swatch.Visible = place <= shown;
				swatch.Modulate = new Color(colour.R, colour.G, colour.B);
			}
			if (window.FindTextBox("under_" + place) is { } under)
			{
				under.Text = place <= shown ? localise(label) : "";
			}
		}
	}

	private bool AnyHasAny(CCustomMapSource source)
	{
		foreach (Sim.Provinces.CProvince province in _simulation.State.Provinces)
		{
			if (province.Id > 0 && source.Value(_simulation.State, province) is not null)
			{
				return true;
			}
		}
		return false;
	}

	private void ToggleDisplay()
	{
		_mapView.CustomShaded = !_mapView.CustomShaded;
		// The legend says the other from the next frame.
		_shown = null;
		ShadedChanged?.Invoke(_mapView.CustomShaded);
	}

	private void TogglePalette()
	{
		Palette = Palette == CCustomMapColours.Green ? CCustomMapColours.Heat : CCustomMapColours.Green;
		if (_mapView.CustomSource is { } source)
		{
			_mapView.SetCustom(source, _mapView.CustomHost, Palette);
		}
		PaletteChanged?.Invoke(Palette);
	}
}
