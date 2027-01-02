using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Ui.Conditions;

namespace OpenHOI3.Ui;

/// <summary>
/// What a declared window's <c>when</c>s ask, answered from the client (<c>docs/mechanics/uilanguage.md</c>, section 13.2):
/// the look's theme and density and the canvas's width as the tree is built; the states, frames and rows of the
/// window's elements as they stand; the facts published under it, its page's data, and which screens and pages are open.
/// </summary>
public sealed class CUiWindowConditions : IUiConditions
{
	private readonly CUiSurface _surface;
	private readonly string _window;
	private Dictionary<string, CUiWindowConditions>? _within;

	/// <param name="window">The window put in the surface's that asks; empty for the surface's own.</param>
	public CUiWindowConditions(CUiSurface surface, string window = "")
	{
		_surface = surface;
		_window = window;
	}

	public IUiConditions Within(string window)
	{
		if (window.Equals(_window, StringComparison.OrdinalIgnoreCase))
		{
			return this;
		}
		_within ??= new Dictionary<string, CUiWindowConditions>(StringComparer.OrdinalIgnoreCase);
		if (!_within.TryGetValue(window, out CUiWindowConditions? made))
		{
			_within[window] = made = new CUiWindowConditions(_surface, window);
		}
		return made;
	}

	public double CanvasWidth => _surface.CanvasWidth();

	public bool Is(string axis, string name) => _surface.Look.Is(axis, name);

	public bool InState(string element, string state) => _surface.StatesOf(element, _window).Contains(state);

	public int Frame(string element) => _surface.FrameOf(element, _window);

	public int Rows(string element) => _surface.RowsOf(element, _window);

	public bool Shows(string element) => _surface.Shows(element, _window);

	public string? Fact(string name) => _surface.FactOf(name);

	/// <summary>A path may hold bindings of its own, written out as they stand: <c>"puppets.[fact.chosen_country]"</c>.</summary>
	public bool Data(string path) => _surface.Data?.Holds(path.Contains('[')
		? Interface.Ui.Bindings.CUiBindingEval.Text(path, new CUiWindowSources(_surface, _window), _surface.Look) : path) == true;

	public bool IsOpen(string what, string name) =>
		(what == "screen_open" ? _surface.Client.Context.ScreenOpen : _surface.Client.Context.PageOpen)?.Invoke(name) == true;
}
