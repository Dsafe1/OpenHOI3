using System;
using System.Collections.Generic;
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
	private readonly string _window;
	private Dictionary<string, CUiWindowSources>? _within;

	/// <param name="window">The window put in the surface's that reads; empty for the surface's own.</param>
	public CUiWindowSources(CUiSurface surface, string window = "")
	{
		_surface = surface;
		_window = window;
	}

	public IUiSources Within(string window)
	{
		if (window.Equals(_window, StringComparison.OrdinalIgnoreCase))
		{
			return this;
		}
		_within ??= new Dictionary<string, CUiWindowSources>(StringComparer.OrdinalIgnoreCase);
		if (!_within.TryGetValue(window, out CUiWindowSources? made))
		{
			_within[window] = made = new CUiWindowSources(_surface, window);
		}
		return made;
	}

	public string? Value(string source, string path)
	{
		switch (source)
		{
			case "element":
				int dot = path.LastIndexOf('.');
				return dot < 0 ? _surface.ElementValue(path, "text", _window) : _surface.ElementValue(path[..dot], path[(dot + 1)..], _window);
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
