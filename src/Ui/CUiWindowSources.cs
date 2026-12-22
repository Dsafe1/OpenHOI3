using System.Globalization;
using OpenHOI3.Interface.Ui.Bindings;

namespace OpenHOI3.Ui;

/// <summary>
/// What a declared window's bindings read (<c>docs/mechanics/uilanguage.md</c>, section 13.3), none of it the game's:
/// <c>element</c> - what the engine wrote into a named element of this window, its <c>text</c>, <c>plain</c>, <c>value</c>,
/// <c>frame</c>, <c>rows</c> and <c>country</c>; <c>loc</c> - the mod's words for a key; <c>setting</c> - the theme, the
/// density and the interface's scale. <c>fact</c> - a fact published under it. <c>data</c> - what the window's page gathered. An <c>each</c>'s <c>item</c> is not built:
/// such a path shows as nothing.
/// </summary>
public sealed class CUiWindowSources : IUiSources
{
	private readonly CUiSurface _surface;

	public CUiWindowSources(CUiSurface surface)
	{
		_surface = surface;
	}

	public string? Value(string source, string path)
	{
		switch (source)
		{
			case "element":
				int dot = path.LastIndexOf('.');
				return dot < 0 ? _surface.ElementValue(path, "text") : _surface.ElementValue(path[..dot], path[(dot + 1)..]);
			case "fact":
				return _surface.FactOf(path);
			case "data":
				// Nothing before the page has gathered, which is no fault of the path's.
				return _surface.Data is { } data ? data.Value(path) : "";
			case "loc":
				return _surface.Client.Context.Localisation.Localise(path);
			case "setting":
				return path switch
				{
					"theme" => _surface.Look.Theme,
					"density" => _surface.Look.Density,
					"scale" => (_surface.GetTree()?.Root.ContentScaleFactor ?? 1f).ToString("0.##", CultureInfo.InvariantCulture),
					_ => null,
				};
			default:
				_surface.Client.NotBuilt("source " + source, $"the source '{source}': no row is handed to a declared window yet");
				return null;
		}
	}
}
