namespace OpenHOI3.Interface.Ui.Bindings;

/// <summary>
/// What a binding reads (<c>docs/mechanics/uilanguage.md</c>, section 13.3), answered by whoever runs the interface: what
/// the engine wrote into an element (<c>element</c>, its path <c>name.field</c>), a page's data (<c>data</c>), an
/// <c>each</c>'s row (<c>item</c>), a fact (<c>fact</c>), the mod's words (<c>loc</c>), the player's interface settings
/// (<c>setting</c>). None reads the game.
/// </summary>
public interface IUiSources
{
	/// <summary>The same read from inside a window put in this one: a name is its own element's first (section 11.2).</summary>
	IUiSources Within(string window) => this;

	/// <summary>The value at a source's path as text, or null where the path leads nowhere.</summary>
	string? Value(string source, string path);
}
