using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Ui.Motion;

namespace OpenHOI3.Ui;

/// <summary>
/// The one node that advances what moves in declared windows (<c>docs/mechanics/uilanguage.md</c>, sections 13.1, 14 and
/// 19.1): a state's transition, a value's change, and the surfaces an element told of a change. **By the clock on the
/// wall, never the game's**, and **not held with the interface**: it stands outside the HUD and is processed always, so
/// what eases goes on easing at every speed; nothing it runs reads the game. **Processed after the screens**, by its
/// priority, so that a surface resolves only once the screens of its frame have written its elements - the figure is on
/// screen in the frame its hour is collected in. **At rest it does nothing** but look
/// whether anything is asked - it stays processed, as a node Godot begins to process in the middle of a frame is not
/// processed in it: a surface asks for it when something changed and leaves its list when nothing of it moves.
/// </summary>
public partial class CUiAnimator : Node
{
	/// <summary>After every screen's own processing, which runs at Godot's default priority of nought.</summary>
	public const int AfterTheScreens = 1_000_000;

	private readonly HashSet<IUiMoving> _wanting = new();
	private readonly List<IUiMoving> _step = new();

	/// <summary>The clock on the wall, in seconds since the run began.</summary>
	public static double Wall => Time.GetTicksUsec() / 1_000_000.0;

	/// <summary>The clock every motion runs by: the wall's, going as fast as the player has the interface move (section 14.3).</summary>
	public static double Now => Clock.At(Wall);

	private static readonly CUiMotionClock Clock = new();

	/// <summary>The motions' clock made to go so many times as fast as the wall's, from this moment on; what is under way goes on from where it is.</summary>
	public static void TakeSpeed(double speed) => Clock.Take(speed, Wall);

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		ProcessPriority = AfterTheScreens;
	}

	/// <summary>A surface has something to lay out, paint or move, from this frame on.</summary>
	public void Want(IUiMoving surface)
	{
		_wanting.Add(surface);
	}

	/// <summary>A surface let go: never resolved again.</summary>
	public void Drop(IUiMoving surface) => _wanting.Remove(surface);

	/// <summary>The hidden surfaces a switch of look left to lay out, and how long a frame is given to them, in seconds.</summary>
	private readonly Queue<CUiSurface> _later = new();
	private const double LaterEachFrame = 0.003;

	/// <summary>How much of a frame goes by before a row that may wait is left to the next one, in seconds.</summary>
	private const double RowsEachFrame = 0.010;

	/// <summary>A hidden surface to lay out in a frame that has the time.</summary>
	public void Later(CUiSurface surface) => _later.Enqueue(surface);

	private void CatchUp()
	{
		double until = Wall + LaterEachFrame;
		while (_later.Count > 0 && Wall < until)
		{
			CUiSurface surface = _later.Dequeue();
			if (IsInstanceValid(surface))
			{
				surface.CatchUp();
			}
		}
	}

	/// <summary>How many surfaces it is advancing: nought at rest.</summary>
	public int Moving => _wanting.Count;

	private static readonly int Section = Debug.CFrameSections.Register("interface language");
	private readonly HashSet<IUiMoving> _done = new();

	/// <summary>
	/// The frame's work: every surface that wants it, then those the first ones brought up - a list laid out shows rows that
	/// were never seen, a window lays out one its screen put in it - so that all of it is there in the frame it was asked in.
	/// </summary>
	public override void _Process(double delta)
	{
		if (_wanting.Count == 0 && _later.Count == 0)
		{
			return;
		}
		var started = Debug.CFrameSections.Start();
		CatchUp();
		double now = Now, began = Wall;
		_done.Clear();
		for (int pass = 0; pass < 4; pass++)
		{
			_step.Clear();
			foreach (IUiMoving wanting in _wanting)
			{
				if (!_done.Contains(wanting))
				{
					_step.Add(wanting);
				}
			}
			if (_step.Count == 0)
			{
				break;
			}
			foreach (IUiMoving surface in _step)
			{
				_done.Add(surface);
				if (surface is not Node node || !IsInstanceValid(node) || !node.IsInsideTree())
				{
					_wanting.Remove(surface);
					continue;
				}
				if (surface is CUiSurface { MayWait: true } && Wall - began > RowsEachFrame)
				{
					continue;                               // still wanted: among the first of the next frame
				}
				// Taken off before it is asked, so that what its own work asks of it is not lost.
				_wanting.Remove(surface);
				if (surface.Resolve(now))
				{
					_wanting.Add(surface);
				}
			}
		}
		Debug.CFrameSections.Stop(Section, started);
	}
}
