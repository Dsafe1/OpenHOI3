namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// A param written as a plain uniform, the same for every node of a material: its name in the file, the uniform's in the
/// written text, and for a picture the uniform holding its sprite's frame in its texture (origin and extent, nought to
/// one), which the engine sets beside the texture.
/// </summary>
public sealed record CShadeGodotUniform(CShadeParam Param, string Uniform, string? Frame);
