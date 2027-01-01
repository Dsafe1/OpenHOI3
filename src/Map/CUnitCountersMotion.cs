using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, where a mod's map look asks (<c>docs/mechanics/mapunits.md</c>, section 13): the counters travelling to where they
/// come to stand (<see cref="CCounterMotion"/>). The counters are drawn at their places as ever, and one on its way has its
/// items moved, turned and faded over that, a frame at a time - so a motion draws nothing again and asks nothing of the
/// game, and goes on while the game's hours run beside the frame and the drawing waits.
/// </summary>
public partial class CUnitCounters
{
	/// <summary>How much larger a counter answers being selected, and how much brighter.</summary>
	private const float TouchGrows = 0.07f;
	private const float TouchLights = 0.3f;

	/// <summary>How small a counter is as it begins to appear, and how small and how near its counter a pointer is.</summary>
	private const float AppearsFrom = 0.86f;
	private const float PointerFrom = 0.45f;
	private const float PointerNear = 0.7f;

	/// <summary>An arrow's start nearer than this to where its counter comes to stand runs from it straight on.</summary>
	private const float Arrived = 0.35f;

	/// <summary>So many arrows are laid again a frame for counters on their way, some 25 microseconds each; the others wait at the place.</summary>
	private const int MostLaid = 64;

	private readonly record struct CMoved(CCounterGlide Glide, int Plate, int Pointer, int Dress, Vector2 Here, Vector2 Middle);

	/// <summary>A selected unit's way as it was read from the game, to be laid again from without asking it.</summary>
	private sealed class CWay
	{
		public CWay(int unit, List<System.Numerics.Vector2> points, Texture2D texture, float walked)
		{
			(Unit, Points, Texture, Walked) = (unit, points, texture, walked);
			(Least, Greatest) = (points[0], points[0]);
			foreach (System.Numerics.Vector2 point in points)
			{
				Least = System.Numerics.Vector2.Min(Least, point);
				Greatest = System.Numerics.Vector2.Max(Greatest, point);
			}
		}

		/// <summary>How much of it is walked, flowing between the hours (<see cref="CUnitCounters.StepWays"/>); null where it does not.</summary>
		public CWayFill? Fill;

		/// <summary>The point of the province the unit is in that the way before led to; the map units its arrow is long and the legs it has; how far it is filled now.</summary>
		public System.Numerics.Vector2 Through;
		public float Length;
		public int Legs = 1;
		public float Filled;

		public readonly int Unit;
		public readonly List<System.Numerics.Vector2> Points;
		public readonly Texture2D Texture;
		public readonly float Walked;
		public readonly System.Numerics.Vector2 Least;
		public readonly System.Numerics.Vector2 Greatest;

		/// <summary>Its number among the arrows; below nought where it has none.</summary>
		public int Arrow = -1;

		/// <summary>The leant view it was laid for; whether it was taken away as it was out of the view; whether it was laid from a counter on its way.</summary>
		public CLeanView? LaidFor;
		public bool Away;
		public bool Followed;
	}

	private CCounterMotion? _motion;
	private readonly List<CMoved> _moved = new();
	private readonly HashSet<int> _movingStacks = new();
	private readonly List<CWay> _ways = new();
	private readonly List<System.Numerics.Vector2> _bent = new();
	private static readonly List<CArrowSample> NoBand = new();
	private CLeanView? _waysLean;

	/// <summary>Which of the counters' items were tinted, and are to be plain when they are next filled.</summary>
	private readonly List<bool> _tinted = new();

	/// <summary>Where each unit's counter was before the counters were last worked out again: as they were last drawn.</summary>
	private Dictionary<CUnit, CListPlace> _listPlacesBefore = new();

	/// <summary>
	/// Whether the counters have been drawn since they were last worked out. Worked out twice between two drawings - an order and
	/// an hour in one frame - what the first found new is new still, and is not to be taken for a counter that was there.
	/// </summary>
	private bool _placesDrawn = true;

	/// <summary>The stacks out of the view a counter still in it is on its way to, and where that is.</summary>
	private readonly Dictionary<int, Vector2> _following = new();

	private Rect2 _motionView;
	private Func<System.Numerics.Vector2, bool>? _inView;
	private Func<CCounterGlide, System.Numerics.Vector2?>? _wentTo;

	/// <summary>How the mod's map look has the counters move; null, everything at once as the original's.</summary>
	public CCounterMotionLook? MotionLook
	{
		set
		{
			_motion = value is { Any: true } look ? new CCounterMotion(look, _map.Width) : null;
			TakeMotion();
		}
	}

	private bool _moves;

	/// <summary>The counters' motion, or null where there is none: no mod's, or the player's option off.</summary>
	private CCounterMotion? Motion => _moves ? _motion : null;

	/// <summary>The player's option as it is now: switched off, everything is where it is at once.</summary>
	private void TakeMotion()
	{
		_moves = _motion is not null && Gui.CInterfaceMotion.Units;
		_hierarchy.Motion = Motion;
		_markers.Motion = Motion;
		if (!_moves)
		{
			_motion?.Clear();
		}
	}

	/// <summary>Before the counters' places are made again: the ones there were kept, and the option asked.</summary>
	private void KeepPlacesBefore()
	{
		if (_motion is null)
		{
			return;
		}
		if (_moves != Gui.CInterfaceMotion.Units)
		{
			TakeMotion();
		}
		if (_placesDrawn)
		{
			_placesDrawn = false;
			(_listPlaces, _listPlacesBefore) = (_listPlacesBefore, _listPlaces);
		}
	}

	/// <summary>The counters worked out, told to their motion: after a jump of the game's, or at the first, all count as drawn and none as new.</summary>
	private void TellLooked()
	{
		if (_motion?.Looked(Time.GetTicksMsec() / 1000.0, _state.TotalHours) == false)
		{
			_placesDrawn = true;
		}
	}

	private static System.Numerics.Vector2 Told(Vector2 point) => new(point.X, point.Y);

	private static Vector2 Drawn(System.Numerics.Vector2 point) => new(point.X, point.Y);

	/// <summary>Whether a point of the map, on any copy of it, is in the view the counters are drawn for.</summary>
	private bool InMotionView(System.Numerics.Vector2 point)
	{
		for (int copy = -1; copy <= 1; copy++)
		{
			if (_motionView.HasPoint(new Vector2(point.X + copy * _map.Width, point.Y)))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>A drawing of the counters begins: which stacks out of the view have a counter on its way to them still in it.</summary>
	private void BeginMotion(Rect2 view)
	{
		_following.Clear();
		if (Motion is not { } motion)
		{
			return;
		}
		motion.Begin();
		_motionView = view;
		if (!motion.HasLooked && !motion.Runs)
		{
			return;
		}
		foreach (CCounterGlide glide in motion.Drawn)
		{
			if (!_listPlaces.TryGetValue(glide.Counter.Unit, out CListPlace stands) || InMotionView(Told(_places[stands.Stack])))
			{
				continue;
			}
			System.Numerics.Vector2 at = glide.Goal + glide.Offset;
			if (InMotionView(at))
			{
				Vector2 place = _places[stands.Stack];
				_following[stands.Stack] = new Vector2(at.X - Mathf.Round((at.X - place.X) / _map.Width) * _map.Width, at.Y);
			}
		}
	}

	/// <summary>Whether a stack out of the view has a counter on its way to it that is still in it.</summary>
	private bool StillIn(Rect2 view, int stack, Vector2 place, int copy) =>
		_following.Count > 0 && _following.TryGetValue(stack, out Vector2 at) && view.HasPoint(new Vector2(at.X + copy * _map.Width, at.Y));

	/// <summary>A counter being drawn told to its motion, and for one not drawn before where its unit was.</summary>
	private CCounterGlide Take(CMapStack stack, CMapCounter counter, Vector2 goal, int? frame, float heading, bool top)
	{
		CCounterMotion motion = Motion!;
		CUnit unit = counter.Unit;
		System.Numerics.Vector2? from = null;
		bool appears = false;
		if (motion.HasLooked && motion.Find(unit.Id) is null)
		{
			if (!_listPlacesBefore.TryGetValue(unit, out CListPlace before))
			{
				appears = true;
				from = counter.Intel >= CUnitIntel.Full ? HarbourOf(unit, unit.Kind == EUnitKind.Air ? unit.Base : unit.Previous) : null;
			}
			else if (before.Province != stack.Province || before.Kind != stack.Kind)
			{
				from = Told(PlaceOf(before.Province, before.Kind));
			}
		}
		return motion.Take(counter, stack.Province, Told(goal), frame, heading, top, from, appears);
	}

	/// <summary>Where a fleet lies in a port of a province or an air unit stands at its base, or null where it does not.</summary>
	private System.Numerics.Vector2? HarbourOf(CUnit unit, int province)
	{
		if (province <= 0 || province >= _state.Provinces.Count || _state.Province(province).IsSea
			|| unit.Kind is not (EUnitKind.Navy or EUnitKind.Air))
		{
			return null;
		}
		(float x, float y) = CMapBuildings.PlaceOfRole(_state, _map.BuildingPositions, _map.LabelPositions, province,
			unit.Kind == EUnitKind.Navy ? CMovementRules.NavalBase : CMovementRules.AirBase);
		return new System.Numerics.Vector2(x + 0.5f, _map.Height - 1 - y + 0.5f);
	}

	/// <summary>Where a unit whose counter is no longer drawn has gone: under its stack's others, into port, to its base; or null.</summary>
	private System.Numerics.Vector2? WentTo(CCounterGlide glide)
	{
		CUnit unit = glide.Counter.Unit;
		if (_listPlaces.TryGetValue(unit, out CListPlace stands))
		{
			return Told(_places[stands.Stack]);
		}
		return unit.IsRemoved || unit.CarriedBy is not null || glide.Counter.Intel < CUnitIntel.Full ? null : HarbourOf(unit, unit.Location);
	}

	/// <summary>The drawing's end: the counters gone since the last drawn once more, to fade, and every one that moves put where it is.</summary>
	private void EndMotion(CCounterKind kind, Rect2 view)
	{
		if (Motion is not { } motion)
		{
			return;
		}
		motion.End(_inView ??= InMotionView, _wentTo ??= WentTo);
		foreach (CCounterGlide glide in motion.Leaving)
		{
			System.Numerics.Vector2 at = glide.Goal + glide.Offset;
			for (int copy = -1; copy <= 1; copy++)
			{
				if (!view.HasPoint(new Vector2(at.X + copy * _map.Width, at.Y)))
				{
					continue;
				}
				var here = new Vector2(glide.Goal.X + copy * _map.Width, glide.Goal.Y);
				int first = _itemsUsed;
				(int plate, int pointer, int dress) = DrawCounter(kind, glide.Counter, RectAbout(kind, glide.Counter, here),
					ECounterMark.None, ECounterRing.None, glide.Frame, glide.Heading, glide.Dress > 0f);
				_moved.Add(new CMoved(glide, plate, pointer, dress, here, here));
				float half = CCounterLayout.HalfHeight(kind.Type, glide.Counter.Size, CounterScale);
				AddRun(first, _itemsUsed, glide.Depth ?? new CCounterDepth(glide.Goal.Y + half, glide.Province, EMapStack.Standing), -1, glide, half, kind.Aspect);
			}
		}
		PlaceMoved();
		OrderRuns();
	}

	private static readonly int MotionSection = Debug.CFrameSections.Register("counters moved");

	/// <summary>A frame of the counters' motion: nothing at all while none moves.</summary>
	private void StepMotion(double delta)
	{
		if (Motion is not { Runs: true } motion)
		{
			return;
		}
		var started = Debug.CFrameSections.Start();
		motion.Step((float)delta);
		PlaceMoved();
		OrderRuns();
		FollowWays(motion);
		Debug.CFrameSections.Stop(MotionSection, started);
	}

	/// <summary>
	/// Each counter on its way put where it is now: its items, drawn at the place it comes to stand at, moved - where the
	/// camera leans to where that spot shows, as large as its distance has it - its pointer turned about it, and all of it as
	/// clear as it is there.
	/// </summary>
	private void PlaceMoved()
	{
		foreach (CMoved moved in _moved)
		{
			CCounterGlide glide = moved.Glide;
			Vector2 at = moved.Here + Drawn(glide.Offset);
			float scale = 1f;
			if (Lean is { } lean)
			{
				if (lean.Place(Told(at)) is not ({ } flat, float leant))
				{
					continue;
				}
				(at, scale) = (Drawn(flat), leant);
			}
			float shown = Mathf.Clamp(glide.Shown, 0f, 1f), touch = glide.Touch;
			float grown = (1f + TouchGrows * touch) * Mathf.Lerp(AppearsFrom, 1f, shown);
			var tint = new Color(1f + TouchLights * touch, 1f + TouchLights * touch, 1f + TouchLights * touch, shown);
			var whole = new Transform2D(0f, new Vector2(scale * grown, scale * grown), 0f,
				at + (moved.Middle * (1f - grown) - moved.Here) * scale);
			Put(moved.Plate, whole, tint);
			Put(moved.Dress, whole, tint with { A = shown * Mathf.Clamp(glide.Dress, 0f, 1f) });
			if (moved.Pointer >= 0 && _pointer is not null)
			{
				// About the counter's middle: turned, and as it comes out grown and moved off from beside the counter.
				float share = Mathf.Clamp(glide.Pointer, 0f, 1f), size = Mathf.Lerp(PointerFrom, 1f, share);
				System.Numerics.Vector2 way = CCounterLayout.PointerPlace(_pointer, glide.Heading);
				Vector2 apart = new Vector2(way.X, -way.Y) * (Mathf.Lerp(PointerNear, 1f, share) - size);
				var turned = new Transform2D(-glide.Turned, Vector2.Zero);
				Vector2 middle = at + (moved.Middle - moved.Here) * scale;
				var pointer = new Transform2D(-glide.Turned, new Vector2(scale * size, scale * size), 0f, middle)
					* new Transform2D(0f, -moved.Middle);
				pointer.Origin += turned * apart * scale;
				Put(moved.Pointer, pointer, tint with { A = shown * share });
			}
		}
	}

	private void Put(int item, Transform2D where, Color tint)
	{
		if (item >= _items.Count)
		{
			return;
		}
		RenderingServer.CanvasItemSetTransform(_items[item], where);
		bool plain = tint == Colors.White;
		if (!plain || _tinted[item])
		{
			_tinted[item] = !plain;
			RenderingServer.CanvasItemSetModulate(_items[item], tint);
		}
	}

	/// <summary>How far the counter on top of a stack still is from its place.</summary>
	private Vector2 TopOffset(CMapStack stack)
	{
		List<CMapCounter> drawn = Drawn(stack);
		return drawn.Count > 0 && Motion?.Find(drawn[^1].Unit.Id) is { } glide ? Drawn(glide.Offset) : Vector2.Zero;
	}

	/// <summary>How far a unit's counter still is from its place, east and north: what a box drawn over it goes by.</summary>
	public (float East, float North) ShiftOf(CUnit unit) =>
		Motion is { Runs: true } motion && motion.Find(unit.Id) is { } glide ? (glide.Offset.X, -glide.Offset.Y) : (0f, 0f);

	/// <summary>
	/// The unit on top of the stack drawn at a point of the map, from what is drawn and nothing of the game: what a click is
	/// told that waits for the hours beside the frame.
	/// </summary>
	public CUnit? TopAt(Vector2 point) => UnitAt(point);

	/// <summary>The counters of the units newly selected answer it.</summary>
	private void AnswerSelected()
	{
		if (Motion is not { } motion)
		{
			return;
		}
		foreach (CUnit unit in _selection.Units)
		{
			if (!_selectedSet.Contains(unit))
			{
				motion.Answer(unit.Id);
			}
		}
	}

	/// <summary>
	/// The cuts of a way's arrow, and the share of them filled. From a counter still on its way out of another province the
	/// arrow runs from where it is through where it comes to stand, that leg already walked.
	/// </summary>
	private List<CArrowSample> BandOf(CWay way, out float filled)
	{
		if (way.Fill is not null)
		{
			return FlowingBandOf(way, out filled);
		}
		filled = way.Walked;
		way.Followed = false;
		if (Motion?.Find(way.Unit) is not { Travels: true } glide)
		{
			return CArrowBand.Build(way.Points);
		}
		way.Followed = true;
		_bent.Clear();
		_bent.Add(way.Points[0] + glide.Offset);
		int legs = way.Points.Count - 1;
		if (glide.Crosses && glide.Offset.Length() > Arrived)
		{
			_bent.Add(way.Points[0]);
			filled = (1f + filled * legs) / (legs + 1);
		}
		for (int index = 1; index < way.Points.Count; index++)
		{
			_bent.Add(way.Points[index]);
		}
		return CArrowBand.Build(_bent);
	}

	private void LayWay(CWay way)
	{
		List<CArrowSample> band = BandOf(way, out float filled);
		if (way.Fill is null)
		{
			_paths.Redraw(way.Arrow, band, way.Texture, filled, _map.Width);
		}
		else
		{
			_paths.Put(way.Arrow, band, way.Texture, filled, way.Length / SoftEnd, _map.Width);
		}
		way.LaidFor = Lean;
		way.Away = false;
	}

	/// <summary>The ways of the selected units whose counters move, laid from where those are.</summary>
	private void FollowWays(CCounterMotion motion)
	{
		int laid = 0;
		foreach (CWay way in _ways)
		{
			if (laid < MostLaid && !way.Away && (way.Followed || motion.Find(way.Unit) is { Travels: true }))
			{
				LayWay(way);
				laid++;
			}
		}
	}

	/// <summary>
	/// The ways laid again for the camera's lean as it is now, those in the view: they lie on the leant ground by where each
	/// of their points shows, which moves with the camera. Read from nothing of the game, so hours beside the frame do not
	/// keep it waiting.
	/// </summary>
	private void LayWaysLeant()
	{
		if (ReferenceEquals(_waysLean, Lean))
		{
			return;
		}
		_waysLean = Lean;
		foreach (CWay way in _ways)
		{
			if (way.Arrow < 0 || (ReferenceEquals(way.LaidFor, Lean) && !way.Away))
			{
				continue;
			}
			if (Lean is null || InView(way))
			{
				LayWay(way);
			}
			else if (!way.Away)
			{
				way.Away = true;
				_paths.Redraw(way.Arrow, NoBand, way.Texture, 0f, _map.Width);
			}
		}
	}

	private bool InView(CWay way)
	{
		Rect2 view = _view.Grow(CArrowBand.HalfWidth * 4f);
		for (int copy = -1; copy <= 1; copy++)
		{
			float shift = copy * _map.Width;
			if (way.Least.X + shift <= view.End.X && way.Greatest.X + shift >= view.Position.X
				&& way.Least.Y <= view.End.Y && way.Greatest.Y >= view.Position.Y)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The hours a second the counters take the game to run at.</summary>
	public float HoursASecond => Motion?.Pace.HoursASecond ?? 0f;

	/// <summary>Told each frame of the counters in view and how each is drawn, for a script that writes a motion down (<c>units:</c>).</summary>
	public void Log(Action<CUnit, Vector2, CCounterGlide> line)
	{
		if (Motion is { } motion)
		{
			foreach (CCounterGlide glide in motion.Drawn)
			{
				line(glide.Counter.Unit, Drawn(glide.Goal + glide.Offset), glide);
			}
		}
	}
}
