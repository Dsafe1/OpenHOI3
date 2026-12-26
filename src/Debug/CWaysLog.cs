using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Godot;

namespace OpenHOI3.Debug;

/// <summary>
/// Ours: how far the arrows of the selected units' ways are filled from frame to frame, for judging how even they flow: a
/// <c>--click=</c> script's <c>ways:/path.csv</c> starts it and <c>ways:end</c> writes the file - for each frame and each
/// arrow the clock on the wall, the unit, where on the map the filling ends, how much of the arrow that is, how much of its leg
/// the unit has walked by the game and how much is shown, and where its counter is drawn. Kept in memory until the end.
/// </summary>
public partial class CWaysLog : Node
{
	private static CWaysLog? _running;

	private readonly StringBuilder _lines = new("at,unit,x,y,filled,walked,shown,counterx,countery\n");
	private readonly string _path;
	private int _frames;

	private CWaysLog(string path)
	{
		_path = path;
		Name = "WaysLog";
		ProcessMode = ProcessModeEnum.Always;
		ProcessPriority = 1000;
	}

	/// <summary>The step's word: a path to record to, or <c>end</c>.</summary>
	public static void Step(Node host, string word)
	{
		if (_running is { } running && IsInstanceValid(running))
		{
			File.WriteAllText(running._path, running._lines.ToString());
			GD.Print($"--click: {running._frames} frames of the ways written to {running._path}.");
			running.QueueFree();
		}
		_running = null;
		if (word != "end")
		{
			host.GetTree().Root.AddChild(_running = new CWaysLog(word));
		}
	}

	public override void _Process(double delta)
	{
		if (Map.CMapView.Shown is not { Counters: { } counters } map || !IsInstanceValid(map))
		{
			return;
		}
		_frames++;
		double at = Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency;
		counters.LogWays((unit, end, filled, walked, shown) =>
		{
			Vector2 counter = counters.CounterOf(unit);
			_lines.AppendLine(string.Create(CultureInfo.InvariantCulture,
				$"{at:0.000},{unit},{end.X:0.0000},{end.Y:0.0000},{filled:0.000000},{walked:0.000000},{shown:0.000000},{counter.X:0.000},{counter.Y:0.000}"));
		});
	}
}
