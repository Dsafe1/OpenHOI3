using System;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content.Memory;

namespace OpenHOI3.Memory;

/// <summary>
/// Ours: the collector's spare room given back to the system while a game is played, and only while nobody plays it: the
/// window without the focus, the game standing, nothing touched for a while (<see cref="CSpareRoomWatch"/>;
/// <c>docs/performance.md</c>, section 61). The collection runs on a worker and stops the frames for some 0.4 s; what
/// plays the music and the sounds is the engine's own thread, which it does not stop. It reads nothing of the game but
/// whether it stands, and changes nothing in it.
/// </summary>
public sealed partial class CSpareRoom : Node
{
	private Func<bool> _stands = () => false;
	private CSpareRoomWatch _watch = null!;
	private Task<CMemoryReturned>? _giving;

	/// <summary>Whether another program's window has the keyboard: said by the system, so not before the first time it says so.</summary>
	private bool _left;
	private bool _touched;
	private Window? _window;

	/// <param name="stands">Whether the game stands, alone on this machine, with no hour under way.</param>
	public void Setup(Func<bool> stands)
	{
		_stands = stands;
	}

	public override void _EnterTree()
	{
		_watch = new CSpareRoomWatch(Now, Committed());
		_window = GetWindow();
		_window.WindowInput += Touched;
	}

	public override void _ExitTree()
	{
		if (_window is not null)
		{
			_window.WindowInput -= Touched;
			_window = null;
		}
	}

	public override void _Notification(int what)
	{
		if (what == NotificationApplicationFocusOut)
		{
			_left = true;
		}
		else if (what == NotificationApplicationFocusIn)
		{
			_left = false;
		}
	}

	public override void _Process(double delta)
	{
		if (_giving is { } giving)
		{
			if (!giving.IsCompleted)
			{
				return;
			}
			_giving = null;
			CMemoryReturned given = giving.Result;
			_watch.Given(Now, given.CommittedAfter);
			GD.Print($"The game standing and its window left: {given}");
		}
		bool away = _left && !_touched && _stands();
		_touched = false;
		if (_watch.Due(Now, away, Committed))
		{
			_giving = Task.Run(CMemoryReturn.GiveBack);
		}
	}

	/// <summary>The pointer over the window counts too: whoever moves it there looks at it.</summary>
	private void Touched(InputEvent @event)
	{
		_touched = true;
	}

	private static double Now => Time.GetTicksMsec() / 1000.0;

	/// <summary>What the collector holds from the system, by its last collection.</summary>
	private static long Committed() => GC.GetGCMemoryInfo(GCKind.Any).TotalCommittedBytes;
}
