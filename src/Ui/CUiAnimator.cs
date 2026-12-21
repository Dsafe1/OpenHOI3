using System.Collections.Generic;
using Godot;

namespace OpenHOI3.Ui;

/// <summary>
/// The one node that advances what moves in declared windows (<c>docs/mechanics/uilanguage.md</c>, sections 13.1, 14 and
/// 19.1): a state's transition, a value's change, and the surfaces an element told of a change. **By the clock on the
/// wall, never the game's**, and **not held with the interface**: it stands outside the HUD and is processed always, so
/// what eases goes on easing at every speed; nothing it runs reads the game. **Processed after the screens**, by its
/// priority, so that a surface resolves only once the screens of its frame have written its elements - the figure is on
/// screen in the frame its hour is collected in. **At rest it is not processed at all**: a surface asks for it when
/// something changed and leaves its list when nothing of it moves.
/// </summary>
public partial class CUiAnimator : Node
{
	/// <summary>After every screen's own processing, which runs at Godot's default priority of nought.</summary>
	public const int AfterTheScreens = 1_000_000;

	private readonly HashSet<CUiSurface> _wanting = new();
	private readonly List<CUiSurface> _step = new();

	/// <summary>The clock on the wall, in seconds since the run began: what every motion runs by.</summary>
	public static double Now => Time.GetTicksUsec() / 1_000_000.0;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		ProcessPriority = AfterTheScreens;
		SetProcess(_wanting.Count > 0);
	}

	/// <summary>A surface has something to lay out, paint or move, from this frame on.</summary>
	public void Want(CUiSurface surface)
	{
		if (_wanting.Add(surface) && IsInsideTree())
		{
			SetProcess(true);
		}
	}

	/// <summary>A surface let go: never resolved again.</summary>
	public void Drop(CUiSurface surface) => _wanting.Remove(surface);

	/// <summary>How many surfaces it is advancing: nought at rest.</summary>
	public int Moving => _wanting.Count;

	public override void _Process(double delta)
	{
		double now = Now;
		_step.Clear();
		_step.AddRange(_wanting);
		foreach (CUiSurface surface in _step)
		{
			if (!IsInstanceValid(surface) || !surface.IsInsideTree() || !surface.Resolve(now))
			{
				_wanting.Remove(surface);
			}
		}
		if (_wanting.Count == 0)
		{
			SetProcess(false);
		}
	}
}
