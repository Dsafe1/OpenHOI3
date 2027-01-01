using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Godot;

namespace OpenHOI3.Debug;

/// <summary>
/// Ours: where the unit counters are drawn from frame to frame, for judging how even they move: a <c>--click=</c> script's
/// <c>units:/path.csv</c> starts it and <c>units:end</c> writes the file - for each frame and each counter in view that is
/// not where it comes to stand, or was not the frame before, or was not drawn at all the frame before, the clock on the wall, the unit, its counter's place and the
/// place it goes to in map pixels, the way its pointer looks in degrees, and how much of the pointer and of the counter is
/// there. Kept in memory until the end, so that the writing is no part of a frame.
/// </summary>
public partial class CUnitsLog : Node
{
	private static CUnitsLog? _running;

	private readonly StringBuilder _lines = new("at,hour,unit,x,y,goalx,goaly,looks,pointer,shown,dress,touch\n");
	private readonly System.Collections.Generic.HashSet<int> _moved = new();
	private System.Collections.Generic.HashSet<int> _drawn = new();
	private System.Collections.Generic.HashSet<int> _drawnBefore = new();
	private readonly string _path;
	private int _frames;

	private CUnitsLog(string path)
	{
		_path = path;
		Name = "UnitsLog";
		ProcessMode = ProcessModeEnum.Always;
		ProcessPriority = 1000;
	}

	/// <summary>The step's word: a path to record to, or <c>end</c>.</summary>
	public static void Step(Node host, string word)
	{
		if (_running is { } running && IsInstanceValid(running))
		{
			File.WriteAllText(running._path, running._lines.ToString());
			GD.Print($"--click: {running._frames} frames of the counters written to {running._path}.");
			running.QueueFree();
		}
		_running = null;
		if (word != "end")
		{
			host.GetTree().Root.AddChild(_running = new CUnitsLog(word));
		}
	}

	public override void _Process(double delta)
	{
		if (Map.CMapView.Shown is not { Counters: { } counters } map || !IsInstanceValid(map))
		{
			return;
		}
		_frames++;
		(_drawn, _drawnBefore) = (_drawnBefore, _drawn);
		_drawn.Clear();
		double at = Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency;
		counters.Log((unit, place, glide) =>
		{
			bool moves = glide.Moves;
			_drawn.Add(unit.Id);
			if (!moves && !_moved.Contains(unit.Id) && _drawnBefore.Contains(unit.Id))
			{
				return;
			}
			if (moves)
			{
				_moved.Add(unit.Id);
			}
			else
			{
				_moved.Remove(unit.Id);
			}
			_lines.AppendLine(string.Create(CultureInfo.InvariantCulture,
				$"{at:0.000},{counters.HoursASecond:0.0},{unit.Id},{place.X:0.0000},{place.Y:0.0000},{glide.Goal.X:0.0000},{glide.Goal.Y:0.0000},{Mathf.RadToDeg(glide.Heading + glide.Turned):0.00},{glide.Pointer:0.000},{glide.Shown:0.000},{glide.Dress:0.000},{glide.Touch:0.000}"));
		});
	}
}
