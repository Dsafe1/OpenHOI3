namespace OpenHOI3.Interface.Ui.Styles;

/// <summary>What a text does where its words are wider than their room (<c>docs/mechanics/uilanguage.md</c>, section 9.4, <c>fit</c>).</summary>
public enum EUiTextFit
{
	/// <summary>Broken into lines, up to <c>lines</c>, then cut: where nothing is said, so that a text in a column wraps (10.1).</summary>
	Wrap,

	/// <summary>Drawn smaller, down to <c>least</c>, by whole <c>step</c>s; then cut with an ellipsis.</summary>
	Shrink,

	/// <summary>Cut with an ellipsis.</summary>
	Ellipsis,

	/// <summary>Cut at the edge.</summary>
	Clip,

	/// <summary>Drawn past it; the check reports it.</summary>
	Overflow,
}
