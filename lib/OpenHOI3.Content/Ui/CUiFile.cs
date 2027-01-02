using System.Collections.Generic;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// One <c>.ui</c> file as read (<c>docs/mechanics/uilanguage.md</c>, section 6): what its top level declares, in the
/// order read, the capabilities it requires, and those this engine lacks - for which its windows, styles and
/// templates are left out of the layering.
/// </summary>
public sealed class CUiFile
{
	public CUiFile(string path, int layer)
	{
		Path = path;
		Layer = layer;
	}

	/// <summary>Where it was read from, for reports.</summary>
	public string Path { get; }

	/// <summary>Its layer, nought the frontmost.</summary>
	public int Layer { get; }

	public List<(string Capability, int Line)> Requires { get; } = new();

	/// <summary>The capabilities it requires that this engine lacks; where any, its windows, styles and templates are left out.</summary>
	public List<string> Lacking { get; } = new();

	public bool LeftOut => Lacking.Count > 0;

	public List<CUiTheme> Themes { get; } = new();
	public List<CUiDensity> Densities { get; } = new();
	public List<CUiStyle> Styles { get; } = new();
	public List<CUiColumns> Columns { get; } = new();
	public List<CUiTemplate> Templates { get; } = new();
	public List<CUiWindow> Windows { get; } = new();
	public List<CUiPatch> Patches { get; } = new();
	public List<CUiMaterial> Materials { get; } = new();
	public List<CUiEffect> Effects { get; } = new();
	public List<CUiAnimation> Animations { get; } = new();
	public List<CUiMarker> Markers { get; } = new();
	public List<CUiCanvas> Canvases { get; } = new();

	/// <summary>The sprites it lists as masks, by the names the <c>.gfx</c> files give them.</summary>
	public List<string> Masks { get; } = new();
}
