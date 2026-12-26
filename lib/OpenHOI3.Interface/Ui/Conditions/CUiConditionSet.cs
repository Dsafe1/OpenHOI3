using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Conditions;

/// <summary>
/// Conditions answered from what was set on it: a look's axes, a canvas's width, and states, frames, rows, facts and data
/// given by name. What the check runs under for each theme, density and canvas shape (section 20.2), and what the tests
/// set; the client answers from its elements instead.
/// </summary>
public sealed class CUiConditionSet : IUiConditions
{
	public CUiConditionSet(CUiLook? look = null, double canvasWidth = 1920)
	{
		Look = look;
		CanvasWidth = canvasWidth;
	}

	public CUiLook? Look { get; }

	public double CanvasWidth { get; set; }

	public (int Month, int Day) Today { get; set; } = (System.DateTime.Now.Month, System.DateTime.Now.Day);

	/// <summary>Each element's states, by its name; the node's own under the empty name.</summary>
	public Dictionary<string, HashSet<string>> States { get; } = new(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, int> Frames { get; } = new(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, int> RowCounts { get; } = new(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, string> Facts { get; } = new(StringComparer.OrdinalIgnoreCase);

	public HashSet<string> DataPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

	public bool Is(string axis, string name) => Look?.Is(axis, name) ?? false;

	public bool InState(string element, string state) => States.TryGetValue(element, out var states) && states.Contains(state);

	public int Frame(string element) => Frames.GetValueOrDefault(element);

	public int Rows(string element) => RowCounts.GetValueOrDefault(element);

	/// <summary>The elements their screen hides; every other is shown.</summary>
	public HashSet<string> Hidden { get; } = new(StringComparer.OrdinalIgnoreCase);

	public bool Shows(string element) => !Hidden.Contains(element);

	public string? Fact(string name) => Facts.TryGetValue(name, out string? value) ? value : null;

	public bool Data(string path) => DataPaths.Contains(path);

	/// <summary>What is open, each as <c>screen_open:diplomacy</c>.</summary>
	public HashSet<string> Open { get; } = new(StringComparer.OrdinalIgnoreCase);

	public bool IsOpen(string what, string name) => Open.Contains(what + ":" + name);

	/// <summary>Sets an element's state on or off.</summary>
	public CUiConditionSet With(string element, string state, bool on = true)
	{
		if (!States.TryGetValue(element, out var states))
		{
			states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			States[element] = states;
		}
		if (on)
		{
			states.Add(state);
		}
		else
		{
			states.Remove(state);
		}
		return this;
	}
}
