using System.Collections.Generic;

namespace OpenHOI3.Content.Shaders;

/// <summary>
/// A pass of an effect's technique written as a Godot shader: its code, the parameters and textures the engine is to set
/// on it, what its vertex shader reads of a vertex, the pass's render states as written, and what could not be
/// translated. See <c>docs/mechanics/shaders.md</c>, section 3.
/// </summary>
public sealed record CGodotShader(string Technique, string Pass, string Code, IReadOnlyList<CShaderUniform> Uniforms,
	IReadOnlyList<CShaderTexture> Textures, IReadOnlyList<CShaderVertexInput> Inputs, IReadOnlyList<CFxPassState> States,
	IReadOnlyList<string> Problems)
{
	/// <summary>
	/// What the effect asks for under each of the shader's uniforms: a parameter by the effect's name for it, a texture by
	/// the name of the one its sampler reads. The two are told apart, as an effect may have a figure and a texture of one name.
	/// </summary>
	public IReadOnlyDictionary<string, CShaderAsked> AskedFor()
	{
		var asked = new Dictionary<string, CShaderAsked>(System.StringComparer.Ordinal);
		foreach (CShaderUniform uniform in Uniforms)
		{
			asked.TryAdd(uniform.Name, new CShaderAsked(uniform.FxName, Texture: false));
		}
		foreach (CShaderTexture texture in Textures)
		{
			if (texture.Texture is { } named)
			{
				asked.TryAdd(texture.Name, new CShaderAsked(named, Texture: true));
			}
		}
		return asked;
	}
}
