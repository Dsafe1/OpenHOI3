namespace OpenHOI3.Content.Shaders;

/// <summary>What an effect asks for under one of a translation's uniforms: a parameter's name, or a texture's (<see cref="CGodotShader.AskedFor"/>).</summary>
public readonly record struct CShaderAsked(string FxName, bool Texture);
