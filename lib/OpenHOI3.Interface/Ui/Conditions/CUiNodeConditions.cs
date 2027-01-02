using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Ui.Conditions;

/// <summary>
/// The conditions as one node asks them: its own states answer a <c>state</c> with no <c>of</c>; everything else is the
/// window's its declaration belongs to (<c>docs/mechanics/uilanguage.md</c>, section 13.2).
/// </summary>
public sealed class CUiNodeConditions : IUiConditions
{
	private readonly IUiConditions _window;
	private readonly IReadOnlySet<string> _own;
	private readonly string _name;

	public CUiNodeConditions(IUiConditions conditions, IReadOnlySet<string> own, string name = "", string window = "")
	{
		_window = window.Length > 0 ? conditions.Within(window) : conditions;
		_own = own;
		_name = name;
	}

	public double CanvasWidth => _window.CanvasWidth;

	public (int Month, int Day) Today => _window.Today;

	public bool Is(string axis, string name) => _window.Is(axis, name);

	public bool InState(string element, string state) =>
		element.Length == 0 || element.Equals(_name, StringComparison.OrdinalIgnoreCase) ? _own.Contains(state) : _window.InState(element, state);

	public int Frame(string element) => _window.Frame(element.Length == 0 ? _name : element);

	public int Rows(string element) => _window.Rows(element.Length == 0 ? _name : element);

	public bool Shows(string element) => _window.Shows(element);

	public string? Fact(string name) => _window.Fact(name);

	public bool Data(string path) => _window.Data(path);

	public bool IsOpen(string what, string name) => _window.IsOpen(what, name);
}
