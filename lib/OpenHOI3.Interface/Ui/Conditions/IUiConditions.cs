namespace OpenHOI3.Interface.Ui.Conditions;

/// <summary>
/// What a <c>when</c> asks (<c>docs/mechanics/uilanguage.md</c>, section 13.2), answered by whoever runs the interface:
/// the client from its elements, facts and pages; the check and the tests from what they set. The look's axes and the
/// canvas are resolved as the tree is built; the rest are watched.
/// </summary>
public interface IUiConditions
{
	/// <summary>
	/// The same asked from inside a window put in this one: a name is its own element's before one of a window round it
	/// (section 11.2). Whoever knows one window alone answers as it stands.
	/// </summary>
	IUiConditions Within(string window) => this;

	/// <summary>Whether a context is chosen on an axis - <c>theme</c>, <c>density</c> - a theme's children counting as it.</summary>
	bool Is(string axis, string name);

	/// <summary>The canvas's width, in units, after the player's interface scale.</summary>
	double CanvasWidth { get; }

	/// <summary>Today's month and day by the player's own clock, for a <c>season</c>.</summary>
	(int Month, int Day) Today => (System.DateTime.Now.Month, System.DateTime.Now.Day);

	/// <summary>Whether a named element, or the node itself where the name is empty, is in a state.</summary>
	bool InState(string element, string state);

	/// <summary>The frame a named element shows, from one; nought where it is not known.</summary>
	int Frame(string element);

	/// <summary>How many rows a named list has.</summary>
	int Rows(string element);

	/// <summary>Whether the window has a named element and its screen shows it, whatever variant places it.</summary>
	bool Shows(string element);

	/// <summary>A fact's value as text, or null where it is not published.</summary>
	string? Fact(string name);

	/// <summary>Whether a page's data has something at a path that is not false, empty or nought.</summary>
	bool Data(string path);

	/// <summary>Whether a country screen (<c>screen_open</c>) or a native page's window (<c>page_open</c>) is up, by its name.</summary>
	bool IsOpen(string what, string name);
}
