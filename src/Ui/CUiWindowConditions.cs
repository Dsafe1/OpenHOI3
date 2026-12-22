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

	public CUiWindowConditions(CUiSurface surface)
	{
		_surface = surface;
	}

	public double CanvasWidth => _surface.CanvasWidth();

	public bool Is(string axis, string name) => _surface.Look.Is(axis, name);

	public bool InState(string element, string state) => _surface.StatesOf(element).Contains(state);

	public int Frame(string element) => _surface.FrameOf(element);

	public int Rows(string element) => _surface.RowsOf(element);

	public bool Shows(string element) => _surface.Shows(element);

	public string? Fact(string name) => _surface.FactOf(name);

	public bool Data(string path) => _surface.Data?.Holds(path) == true;

	public bool IsOpen(string what, string name) =>
		(what == "screen_open" ? _surface.Client.Context.ScreenOpen : _surface.Client.Context.PageOpen)?.Invoke(name) == true;
}
