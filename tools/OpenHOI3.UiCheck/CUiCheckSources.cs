using System;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui.Bindings;

namespace OpenHOI3.UiCheck;

/// <summary>
/// What a binding reads where no game runs (<c>docs/uicheck.md</c>, section 4): the mod's words as they are, an element's words as
/// its sample or its declaration has them - and for all else, a fact, a page's data, a row's, a stand-in of two figures,
/// with <see cref="Guessed"/> set: how wide it comes out is then a guess.
/// </summary>
internal sealed class CUiCheckSources : IUiSources
{
	public const string StandIn = "00";

	private readonly Func<string, string?> _find;
	private readonly Func<string, string?> _element;

	/// <param name="find">The language's words for a key; null for none.</param>
	/// <param name="element">What an element says at rest; null where only a running game knows.</param>
	public CUiCheckSources(Func<string, string?> find, Func<string, string?> element)
	{
		_find = find;
		_element = element;
	}

	/// <summary>Whether anything asked for was not known.</summary>
	public bool Guessed { get; private set; }

	public string? Value(string source, string path)
	{
		string? known = source switch
		{
			"loc" => _find(path),
			"element" when path.LastIndexOf('.') is > 0 and var dot => path[(dot + 1)..].ToLowerInvariant() switch
			{
				"plain" => _element(path[..dot]) is { } words ? CColouredText.Strip(words) : null,
				"text" => _element(path[..dot]),
				"frame" or "value" => "1",
				_ => null,
			},
			_ => null,
		};
		Guessed |= known is null;
		return known ?? StandIn;
	}
}
