using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Ui;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;
using OpenHOI3.Ui;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, where a mod declares the marker (<c>docs/mechanics/combatview.md</c>, section 8): the land battles of the player's friends
/// he sees, each a small marker of its own kind under his own battles' ones. A great war has dozens, so one is made only as it is
/// first in view, the largest have the room there is, none lies on another or on one of the player's own, and as the camera rises
/// they are gone before those. Nothing of it takes a press: a click goes to what lies under it, as a battle he has no part in has
/// no window for him.
/// </summary>
public partial class CAlliedBattleMarkers : Node2D
{
	/// <summary>One battle's marker: made as it is first shown, and how clear it is now.</summary>
	private sealed class CSeat
	{
		public CAlliedBattle Battle = null!;
		public CUiMarkerSeat? Seat;
		public float Clear;
		public bool There = true;
	}

	/// <summary>The seconds a marker takes to give way or come back.</summary>
	private const float FadeSeconds = 0.18f;

	/// <summary>How many are made in one frame at the most: a view full of them comes over some frames.</summary>
	private const int MadeAFrame = 2;

	private readonly List<CAlliedBattle> _battles = new();
	private readonly List<CSeat> _order = new();
	private readonly Dictionary<(int Province, int Nth), CSeat> _seats = new();
	private readonly List<CUiMarkerSeat> _going = new();
	private readonly CPointGlides<(int Province, int Nth)> _glides = new();
	private readonly List<(System.Numerics.Vector2 At, System.Numerics.Vector2 Size)> _taken = new();
	private CGuiContext _gui = null!;
	private CGameState _state = null!;
	private CMap _map = null!;
	private int _most;
	private float _from, _to;

	/// <summary>Whether the mod declares the marker; without it there are none, as in the original.</summary>
	public bool Declared { get; private set; }

	public void Setup(CMap map, CGameState state, CGuiContext gui)
	{
		(_map, _state, _gui) = (map, state, gui);
		if (gui.UiLanguage is not { } client || client.Set.FindMarker(CAlliedBattles.MarkerName) is not { } declared)
		{
			return;
		}
		Declared = true;
		_most = declared.Props.Get("most") is { } most ? (int)client.Look.NumberOf(most) : 24;
		(_from, _to) = declared.Props.Get("fades") is { Items.Count: 2 } fades
			? ((float)client.Look.NumberOf(fades.Items[0]), (float)client.Look.NumberOf(fades.Items[1])) : (float.MaxValue, float.MaxValue);
		// It keeps to the map whatever hours run beside the frame.
		ProcessMode = ProcessModeEnum.Always;
		ShowBehindParent = true;
	}

	/// <summary>The battles there are now, read where the player's own markers are.</summary>
	public void Refresh(CCountryTag? player, Func<CUnit, Vector2> placeOf, CCounterMotion? motion)
	{
		if (!Declared)
		{
			return;
		}
		CAlliedBattles.Read(_state, player, unit => Told(placeOf(unit)), _map.Width, _battles);
		foreach (CSeat seat in _order)
		{
			seat.There = false;
		}
		_order.Clear();
		foreach (CAlliedBattle battle in _battles)
		{
			if (!_seats.TryGetValue(battle.Key, out CSeat? seat))
			{
				_seats[battle.Key] = seat = new CSeat();
			}
			seat.Battle = battle;
			seat.There = true;
			if (seat.Seat is { } made)
			{
				Tell(made, battle);
			}
			_order.Add(seat);
		}
		if (_seats.Count > _order.Count)
		{
			foreach (((int, int) key, CSeat seat) in _seats.Where(each => !each.Value.There).ToList())
			{
				_seats.Remove(key);
				if (seat.Seat is { } over)
				{
					_going.Add(over);
					over.Leave();
				}
			}
		}
		if (motion is null)
		{
			_glides.Clear();
			return;
		}
		_glides.Begin();
		foreach (CAlliedBattle battle in _battles)
		{
			_glides.Tell(battle.Key, battle.Place, motion.WaySeconds, motion.LongestWay, _map.Width);
		}
		_glides.End();
	}

	/// <summary>What a marker's declaration reads as its <c>data</c>; where the player cannot tell who is winning, no figure of it.</summary>
	private void Tell(CUiMarkerSeat seat, CAlliedBattle battle)
	{
		seat.Place = new Vector2(battle.Place.X, battle.Place.Y);
		// How it goes is told where the share is, and of that alone.
		int mood = battle.Share is { } share ? CCombatViewText.MarkerFrame(share * 10L, battle.Defends) : -1;
		seat.Take(new Dictionary<string, object>
		{
			["attacker"] = battle.Attacker.ToString(),
			["defender"] = battle.Defender.ToString(),
			["attacker_flag"] = battle.AttackerFlag,
			["defender_flag"] = battle.DefenderFlag,
			["known"] = battle.Share is not null,
			["share"] = (battle.Share ?? 50) / 100.0,
			["ours"] = (battle.Friend ?? 50) / 100.0,
			["good"] = mood == CCombatViewText.MarkerGood,
			["even"] = battle.Share is not null && mood is not (CCombatViewText.MarkerGood or CCombatViewText.MarkerBad),
			["bad"] = mood == CCombatViewText.MarkerBad,
			["percent"] = battle.Share?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
		});
	}

	/// <summary>Each frame, after the camera has moved: which there is room for, and those where their battles are.</summary>
	/// <param name="height">The camera's height.</param>
	/// <param name="pointed">Where the pointer is on the map, or null where it is on none of it, or on a marker of the player's own.</param>
	/// <param name="own">The player's own markers in view, as they stand: their places and sizes in units of the screen's.</param>
	public void Step(float seconds, float zoom, float height, Rect2 view, CLeanView? lean, List<(System.Numerics.Vector2, System.Numerics.Vector2)> own,
		Vector2? pointed)
	{
		_glides.Step(seconds);
		float clear = CInterfaceMotion.Allies ? CAlliedBattles.ClearAt(height, _from, _to) : 0f;
		Visible = clear > 0f;
		if (!Visible)
		{
			return;
		}
		_taken.Clear();
		_taken.AddRange(own);
		zoom = Mathf.Max(zoom, 0.0001f);
		double now = CUiAnimator.Now;
		if (Views() is { } views)
		{
			_nearView = views.IsNear(height, _nearView);
			_pointer.Take(!_nearView && pointed is { } point ? SeatAt(point, lean)?.Seat : null, now, views.Wait);
		}
		int shown = 0, made = 0;
		foreach (CSeat seat in _order)
		{
			Vector2 place = new(seat.Battle.Place.X, seat.Battle.Place.Y);
			if (_glides.Runs)
			{
				System.Numerics.Vector2 shift = _glides.ShiftOf(seat.Battle.Key);
				place += new Vector2(shift.X, shift.Y);
			}
			if (Standing(place, seat.Seat?.Span ?? 60f, zoom, view, lean) is not ({ } at, float scale))
			{
				if (seat.Seat is { Visible: true } out_)
				{
					out_.Visible = false;
				}
				seat.Clear = 0f;
				continue;
			}
			if (seat.Seat is null && shown < _most && made < MadeAFrame && CUiMarkerSeat.Make(_gui, CAlliedBattles.MarkerName) is { } fresh)
			{
				made++;
				seat.Seat = fresh;
				Tell(fresh, seat.Battle);
				AddChild(fresh);
			}
			if (seat.Seat is not { } drawn)
			{
				continue;
			}
			// It has the room its view takes at this height: one opened under the pointer lies over its neighbours, which stay.
			bool under = ReferenceEquals(drawn, _pointer.Opened);
			drawn.Look(_nearView || under, now);
			drawn.ZIndex = under || (drawn.ZIndex > 0 && !_nearView && drawn.IsOpen) ? 1 : 0;
			float lift = drawn.LiftAt(height);
			var on = new System.Numerics.Vector2(at.X * zoom, at.Y * zoom - lift * scale);
			Vector2 box = drawn.SizeIn(_nearView);
			System.Numerics.Vector2 size = new(box.X * scale, box.Y * scale);
			bool room = shown < _most && CAlliedBattles.HasRoom(on, size, _taken);
			if (room)
			{
				shown++;
				_taken.Add((on, size));
			}
			seat.Clear = Mathf.MoveToward(seat.Clear, room ? 1f : 0f, CInterfaceMotion.Animations ? (float)CInterfaceMotion.Step(seconds) / FadeSeconds : 1f);
			if (seat.Clear <= 0f)
			{
				drawn.Visible = false;
				continue;
			}
			drawn.FadeTo(seat.Clear * clear);
			drawn.Stand(at, scale / zoom, lift);
		}
		_going.RemoveAll(seat => !IsInstanceValid(seat) || seat.IsQueuedForDeletion());
		foreach (CUiMarkerSeat seat in _going)
		{
			if (Standing(seat.Place, seat.Span, zoom, view, lean) is ({ } at, float scale))
			{
				seat.Stand(at, scale / zoom, seat.LiftAt(height));
			}
		}
	}

	private readonly CMarkerPointer<CUiMarkerSeat> _pointer = new();
	private bool _nearView;

	/// <summary>The two views the markers have, as the first one made has it; null where the mod gives them one.</summary>
	private CMarkerViews? Views()
	{
		foreach (CSeat seat in _order)
		{
			if (seat.Seat is { } made)
			{
				return made.Views;
			}
		}
		return null;
	}

	/// <summary>The marker drawn at a point of the map: the one opened under the pointer, else the first that is.</summary>
	private CSeat? SeatAt(Vector2 point, CLeanView? lean)
	{
		if (CLeanDraw.Place(lean, point) is not ({ } drawn, _))
		{
			return null;
		}
		CSeat? found = null;
		foreach (CSeat seat in _order)
		{
			if (seat.Seat is not { } made || seat.Clear < 0.5f)
			{
				continue;
			}
			if (ReferenceEquals(made, _pointer.Opened))
			{
				if (StaysOpen(made, point, drawn))
				{
					return seat;
				}
			}
			else if (made.Holds(drawn, far: !_nearView))
			{
				found ??= seat;
			}
		}
		return found;
	}

	/// <summary>As for the player's own: what is still the marker's of one opened under the pointer (<see cref="CBattleMarkers.StaysOpen"/>).</summary>
	public Func<CUiMarkerSeat, Vector2, Vector2, bool> StaysOpen { get; set; } = (seat, _, drawn) => seat.Holds(drawn);

	/// <summary>Where a place shows, on the copy of the map in view, and the lean's scale there; null out of the view.</summary>
	private (Vector2 At, float Scale)? Standing(Vector2 place, float span, float zoom, Rect2 view, CLeanView? lean)
	{
		Rect2 near = view.Grow(span / zoom);
		for (int copy = -1; copy <= 1; copy++)
		{
			var here = new Vector2(place.X + copy * _map.Width, place.Y);
			if (near.HasPoint(here) && CLeanDraw.Place(lean, here) is { } stands)
			{
				return stands;
			}
		}
		return null;
	}

	/// <summary>The battle whose marker is seen at a point of the map, or null.</summary>
	public CAlliedBattle? At(Vector2 point, float zoom, float height, CLeanView? lean)
	{
		if (!Declared || !IsVisibleInTree())
		{
			return null;
		}
		if (Views() is not null)
		{
			return SeatAt(point, lean)?.Battle;
		}
		float x = Mathf.PosMod(point.X, _map.Width);
		foreach (CSeat seat in _order)
		{
			if (seat.Seat is not { Visible: true } drawn || seat.Clear < 0.5f)
			{
				continue;
			}
			float reach = drawn.Reach / Mathf.Max(zoom, 0.0001f), across = Mathf.Abs(Mathf.PosMod(seat.Battle.Place.X, _map.Width) - x);
			across = Mathf.Min(across, _map.Width - across);
			float down = seat.Battle.Place.Y - drawn.LiftAt(height) / Mathf.Max(zoom, 0.0001f) - point.Y;
			if (across * across + down * down <= reach * reach)
			{
				return seat.Battle;
			}
		}
		return null;
	}

	private static System.Numerics.Vector2 Told(Vector2 point) => new(point.X, point.Y);
}
