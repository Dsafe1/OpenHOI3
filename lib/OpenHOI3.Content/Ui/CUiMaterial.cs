using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A mod's own material (<c>docs/mechanics/uilanguage.md</c>, section 15.2): a <c>.shade</c> file, its parameters' values
/// and the colour drawn where the shader cannot be used. Its parameters are checked against what the shader declares by
/// the shading language's check, not here.
/// </summary>
public sealed class CUiMaterial : CUiDeclaration
{
	public CUiMaterial(string name, CUiProps props, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
	}

	public override string Keyword => "material";

	/// <summary>The shader's path, as written.</summary>
	public string Shader => Props.Text("shader");

	public CUiProps Parameters => Props.Get("params")?.Block ?? CUiProps.Empty;

	/// <summary>The colour the layer is filled with where the shader cannot be used; magenta where not given.</summary>
	public CUiValue? Fallback => Props.Get("fallback");
}
