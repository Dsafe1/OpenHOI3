using System.Diagnostics;
using Godot;

namespace OpenHOI3.Debug;

/// <summary>
/// Ours: <c>--perf=</c>'s measuring where no game runs - the main menu and the lobby (<see cref="CFrameLog"/>): each frame told
/// to the log with no hours in it, a <c>--click=</c> script's <c>perf:name</c> its phases, <c>perf:end</c> its sums and the end of
/// the program.
/// </summary>
public partial class CFrameWatch : Node
{
	private readonly double _seconds;
	private CFrameLog? _log;

	public CFrameWatch(double seconds)
	{
		_seconds = seconds;
		Name = "FrameWatch";
		ProcessMode = ProcessModeEnum.Always;
	}

	public override void _Ready() => _log = new CFrameLog(_seconds, GetViewport().GetViewportRid(), GetTree());

	public override void _Process(double delta) => _log?.Frame(delta, 0, 0, 0);

	public void Phase(string name)
	{
		if (_log is null)
		{
			return;
		}
		if (name != "end")
		{
			_log.Phase(name);
			return;
		}
		_log.Phase("end");
		_log.WriteSummary();
		_log = null;
		GetTree().Quit();
	}
}
