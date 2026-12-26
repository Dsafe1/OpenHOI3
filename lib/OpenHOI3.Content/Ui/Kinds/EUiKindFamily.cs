namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>The three families of node (<c>docs/mechanics/uilanguage.md</c>, section 10), and a template's hole.</summary>
public enum EUiKindFamily
{
	/// <summary>Places its children (section 10.1).</summary>
	Container,

	/// <summary>The mod's own: draws and binds nothing of the original's (section 10.2).</summary>
	Part,

	/// <summary>The engine's: what a screen finds by name and fills; its kind must be its <c>.gui</c> declaration's (section 10.3).</summary>
	Element,

	/// <summary><c>block = { name = ... }</c>: a hole a <c>use</c> fills, holding its default (section 12.1).</summary>
	Hole,
}
