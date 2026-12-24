using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Godot;

namespace OpenHOI3.Debug;

/// <summary>
/// Ours: what the map's camera does from frame to frame, for judging how even it moves: a <c>--click=</c> script's
/// <c>cam:/path.csv</c> starts it and <c>cam:end</c> writes the file - the clock on the wall, the engine's frame time, the
/// camera's place, height, lean and turn, the map's point under the pointer, the interface's plane, the wheel's notches,
/// the collector's runs and the step that moves it, a line a frame. Read after everything of the frame that moves has moved, kept in memory until the
/// end so that the writing is no part of a frame.
/// </summary>
public partial class CCameraLog : Node
{
	private readonly record struct CLine(double At, double Delta, float X, float Y, float Zoom, float Height, float Tilt, float Turn,
		float GroundX, float GroundY, double Pitch, double Yaw, double Push, int Notches, int Collections, double Work,
		string Moving);

	/// <summary>The one recording, if any.</summary>
	private static CCameraLog? _running;

	/// <summary>The notches the wheel turned since the last frame's line: more than nought in, less out.</summary>
	private static int _notches;

	/// <summary>What of a script's steps moves the camera now besides the wheel, for the lines' last column: a word, or none.</summary>
	public static string Moving { get; set; } = "";

	private readonly List<CLine> _lines = new(1 << 15);
	private readonly string _path;
	private Gui.CHudPlane? _plane;
	private double _workFrom;

	private CCameraLog(string path)
	{
		_path = path;
		Name = "CameraLog";
		ProcessMode = ProcessModeEnum.Always;
		// After the animator, the last there is.
		ProcessPriority = Ui.CUiAnimator.AfterTheScreens + 1;
	}

	/// <summary>The step's word: a path to record to, or <c>end</c>.</summary>
	public static void Step(Node host, string word)
	{
		if (_running is { } running && IsInstanceValid(running))
		{
			running.Write();
			running.QueueFree();
		}
		_running = null;
		if (word != "end")
		{
			Moving = "";
			_running = new CCameraLog(word);
			host.GetTree().Root.AddChild(_running);
		}
	}

	/// <summary>A notch a script's <c>wheel:</c> step turned.</summary>
	public static void Notch(bool inwards) => _notches += inwards ? 1 : -1;

	public override void _Ready()
	{
		_plane = GetTree().Root.FindChild("HudPlane", recursive: true, owned: false) as Gui.CHudPlane;
		_workFrom = CThreadClock.Milliseconds();
	}

	public override void _Process(double delta)
	{
		if (Map.CMapView.Shown is not { } map || !IsInstanceValid(map))
		{
			return;
		}
		(Vector2 centre, float zoom) = map.View;
		(float groundX, float groundY) = map.WorldAt(Ui.CUiSurface.DrivenPointer ?? GetViewport().GetMousePosition());
		Interface.Ui.Groups.CUiPlanePose pose = _plane is { } plane && IsInstanceValid(plane) ? plane.Pose : default;
		double work = CThreadClock.Milliseconds();
		_lines.Add(new CLine(Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency, delta * 1000, centre.X, centre.Y, zoom, map.CameraHeight,
			map.ShownTilt, map.ShownTurn, groundX, map.MapSize.Y - groundY, pose.Pitch, pose.Yaw, pose.Push, _notches,
			System.GC.CollectionCount(0), work - _workFrom, Moving));
		_workFrom = work;
		_notches = 0;
	}

	private void Write()
	{
		var text = new StringBuilder("at,delta,x,y,zoom,height,tilt,turn,groundx,groundy,pitch,yaw,push,notches,collections,work,moving\n");
		foreach (CLine l in _lines)
		{
			text.AppendLine(string.Create(CultureInfo.InvariantCulture,
				$"{l.At:0.0000},{l.Delta:0.0000},{l.X:R},{l.Y:R},{l.Zoom:R},{l.Height:R},{l.Tilt:R},{l.Turn:R},{l.GroundX:R},{l.GroundY:R},{l.Pitch:R},{l.Yaw:R},{l.Push:R},{l.Notches},{l.Collections},{l.Work:0.000},{l.Moving}"));
		}
		File.WriteAllText(_path, text.ToString());
		GD.Print($"--click: {_lines.Count} frames of the camera written to {_path}.");
	}
}
