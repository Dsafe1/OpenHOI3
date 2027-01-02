using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;

namespace OpenHOI3.Screens;

/// <summary>
/// The convoy tool's other half, seas marked for convoys to avoid or never to enter: the brushes, the box, the question
/// before a mark that would stop convoys, and the marks' lines on the map. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed partial class CConvoyMapTool
{
	private static readonly (string Button, string Words, ESeaMark Mark)[] Brushes =
	{
		("avoid", "BRUSH_AVOID", ESeaMark.Avoid), ("never", "BRUSH_NEVER", ESeaMark.Never), ("clear", "BRUSH_CLEAR", ESeaMark.None),
	};

	private CGuiWindow? _seas;
	private CGuiWindow? _warning;
	private CSeaOrder? _asked;
	private Vector2? _boxFrom;
	private int[] _inBox = System.Array.Empty<int>();

	/// <summary>Whether the tool's tint is on the map.</summary>
	private bool _tinted;

	/// <summary>The marks whose lines are on the map, and how much of them.</summary>
	private Dictionary<int, ESeaMark> _marksHatched = new();
	private float _hatched;

	private CConvoySignLayer? _signs;
	private int _changesDrawn = -1;
	private bool _signsDrawn;
	private CMapView.MapMode _modeTinted;

	private CSeaMarking Marking => _drawing.Seas;

	/// <summary>Whether seas may be marked in this game, and so the pointer speaks of their marks.</summary>
	private bool HasSeas => _seas is not null && CSeaMarking.IsOffered(_simulation.State);

	/// <summary>Whether the player may mark them: nobody does in a game watched.</summary>
	private bool OffersSeas => HasSeas && _simulation.TakesCommands;

	private void MakeSeas()
	{
		_seas = Window(CSeaMarkText.SeasName, _tools);
		_warning = Window(CSeaMarkText.WarningName, null);
		Bind(_tools, "seas", "SEAS_OPEN", () => Toggle(_drawing.Stage == EConvoyDrawing.Seas, BeginSeas));
		Bind(_seas, "clear_all", "CLEAR_ALL", () => Give(Marking.ClearAll()));
		foreach ((string button, string words, ESeaMark mark) in Brushes)
		{
			ESeaMark chosen = mark;
			Bind(_seas, button, words, () =>
			{
				Marking.Brush = chosen;
				ShowSeasStrip();
			});
		}
		Bind(_warning, "accept", "STOPS_ACCEPT", () =>
		{
			CSeaOrder? order = _asked;
			CloseWarning();
			Post(order);
		});
		Bind(_warning, "cancel", "STOPS_CANCEL", CloseWarning);
	}

	/// <summary>The brushes taken out.</summary>
	public void BeginSeas()
	{
		if (!OffersSeas)
		{
			return;
		}
		TakeTheMap();
		_drawing.BeginSeas();
		Show();
	}

	private void ShowSeasStrip()
	{
		if (_seas is null)
		{
			return;
		}
		if (_seas.TryFindElement("hint") is CGuiTextBox hint)
		{
			hint.Text = CSeaMarkText.Hint(Localise, Marking, _drawing.AnyDanger);
		}
		foreach ((string button, _, ESeaMark mark) in Brushes)
		{
			if (_seas.TryFindIcon(button + "_chosen") is { } frame)
			{
				frame.Visible = mark == Marking.Brush;
			}
		}
		if (_seas.TryFindButton("clear_all") is { } all)
		{
			all.Disabled = Marking.Marks.Count == 0;
		}
	}

	/// <summary>The sea under the pointer, and what is said of it.</summary>
	private void PointAtSea(bool force)
	{
		int sea = _boxFrom is null && GetViewport().GuiGetHoveredControl() is null ? _mapView.HoveredProvince : 0;
		if (sea == _pointed && !force)
		{
			return;
		}
		_pointed = sea;
		_said = CSeaMarkText.AtPointer(Localise, _simulation.State, _player, _drawing.DangerFrom(sea), sea);
	}

	/// <summary>The mouse with a brush: a click marks one sea, a drag every sea whose middle the box holds.</summary>
	private bool SeasInput(InputEvent @event)
	{
		switch (@event)
		{
			case InputEventMouseMotion motion when _boxFrom is { } from:
				DrawBox(from, PointOnMap(motion.Position), motion.Position);
				return false;
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } left:
				if (left.Pressed)
				{
					_press = left.Position;
					_boxFrom = PointOnMap(left.Position);
				}
				else if (_press is { } down)
				{
					bool click = left.Position.DistanceTo(down) <= ClickSlack;
					int[] held = _inBox;
					EndBox();
					Give(click ? Marking.Click(_mapView.HoveredProvince) : Marking.Paint(held));
				}
				return true;
			default:
				return false;
		}
	}

	private void DrawBox(Vector2 from, Vector2 to, Vector2 screen)
	{
		if (_press is not { } down || screen.DistanceTo(down) <= ClickSlack)
		{
			return;
		}
		// The box in the positions file's frame, whose y counts north.
		_inBox = Marking.InBox(from.X - 0.5f, _map.Height - 0.5f - from.Y, to.X - 0.5f, _map.Height - 0.5f - to.Y, _map.Width);
		_said = CSeaMarkText.InBox(Localise, _inBox.Length);
		CColor colour = Marking.Brush switch
		{
			ESeaMark.Avoid => CConvoyMapColours.Avoid,
			ESeaMark.Never => CConvoyMapColours.Never,
			_ => CConvoyMapColours.Way,
		};
		_layer?.ShowBox(new Rect2(from, to - from).Abs(), _inBox.Select(PlaceOf).ToArray(), ToGodot(colour));
	}

	private void EndBox()
	{
		_press = null;
		_boxFrom = null;
		_inBox = System.Array.Empty<int>();
		_layer?.ShowBox(null, System.Array.Empty<Vector2>(), Colors.White);
		PointAtSea(force: true);
	}

	/// <summary>An order given - or first asked about, where it would leave convoys with no way.</summary>
	private void Give(CSeaOrder? order)
	{
		if (order is null)
		{
			return;
		}
		(List<CConvoy> stopped, List<CConvoy> elsewhere) = Marking.Would(order);
		if (stopped.Count == 0 || _warning is null)
		{
			Post(order);
			return;
		}
		_asked = order;
		if (_warning.TryFindElement("text") is CGuiTextBox text)
		{
			text.Text = CSeaMarkText.Warning(Localise, _simulation.State, stopped, elsewhere.Count);
		}
		_warning.Visible = true;
		_warning.MoveToFront();
	}

	private void Post(CSeaOrder? order)
	{
		if (order is null)
		{
			return;
		}
		_context.Sounds?.PlayUnlessPlaying("click");
		_simulation.Post(Marking.Command(order));
	}

	private void CloseWarning()
	{
		_asked = null;
		if (_warning is not null)
		{
			_warning.Visible = false;
		}
	}

	/// <summary>
	/// The marks' lines over the map, by how much of them its mode shows - most modes none - and the tool's tint while it is out.
	/// Put on the map again only as one of those changes.
	/// </summary>
	private void Tint(bool force = false)
	{
		CGameState state = _simulation.State;
		IReadOnlyDictionary<int, ESeaMark> marks = Marking.Marks;
		ShowStanding(marks);
		float hatch = CConvoyMapColours.Hatch(InItsMode, _mapView.Mode == CMapView.MapMode.Naval);
		if (!SameMarks(marks) || marks.Count > 0 && hatch != _hatched)
		{
			_hatched = hatch;
			_marksHatched = new Dictionary<int, ESeaMark>(marks);
			_mapView.HatchSeas(hatch <= 0f ? Array.Empty<(int, Color)>() : marks.Select(mark => (mark.Key, ToGodot(CConvoyMapColours.Of(mark.Value)))).ToArray(), hatch);
		}
		bool tint = IsOut;
		if (!tint && !_tinted || tint == _tinted && !force && _mapView.Mode == _modeTinted)
		{
			return;
		}
		_tinted = tint;
		_modeTinted = _mapView.Mode;
		_mapView.Shading = !tint ? null : id => CConvoyMapColours.Over(_drawing, state.Province(id)) is { } laid ? ToGodot(laid) : null;
		_mapView.RefreshColours();
	}

	/// <summary>
	/// The signs on the marked seas while seas are marked, and in the convoy map mode the country's own ways for the far view;
	/// made again as the marks or the convoys change, as the arrows are.
	/// </summary>
	private void ShowStanding(IReadOnlyDictionary<int, ESeaMark> marks)
	{
		CGameState state = _simulation.State;
		List<CConvoy> own = InItsMode ? _player.Convoys.Where(convoy => COwnConvoys.IsOwn(state, convoy) && convoy.Path.Count >= 2).ToList() : new List<CConvoy>();
		bool signs = _drawing.Stage == EConvoyDrawing.Seas && marks.Count > 0;
		if (!signs && own.Count == 0)
		{
			_signs?.QueueFree();
			_signs = null;
			return;
		}
		if (_signs is not null && _signsDrawn == signs && _changesDrawn == _player.ConvoyChanges && SameMarks(marks))
		{
			return;
		}
		if (_signs is null)
		{
			_signs = new CConvoySignLayer();
			_signs.Setup(_map.Width);
			_mapView.AddChild(_signs);
			if (_layer is not null)
			{
				_mapView.MoveChild(_signs, _layer.GetIndex());
			}
		}
		_changesDrawn = _player.ConvoyChanges;
		_signsDrawn = signs;
		_signs.ShowStanding(signs ? marks.Select(mark => (PlaceOf(mark.Key), mark.Value == ESeaMark.Never)).ToArray() : Array.Empty<(Vector2, bool)>(),
			own.Select(convoy => LineOf(convoy.Path)).ToList());
	}

	private bool SameMarks(IReadOnlyDictionary<int, ESeaMark> marks) => marks.Count == _marksHatched.Count
		&& marks.All(mark => _marksHatched.TryGetValue(mark.Key, out ESeaMark before) && before == mark.Value);
}
