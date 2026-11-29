namespace OpenHOI3.Interface.Input;

/// <summary>
/// The keys a button's shortcut may name, each answering to the key going down: the original's list, less <c>SPACE</c>
/// and <c>ENTER</c>, which it takes as characters (<see cref="CShortcut"/>).
/// </summary>
public enum EShortcutKey
{
	None,
	Right,
	Left,
	Up,
	Down,
	Escape,
	PageUp,
	PageDown,
	F1,
	F2,
	F3,
	F4,
	F5,
	F6,
	F7,
	F8,
	Delete,
}
