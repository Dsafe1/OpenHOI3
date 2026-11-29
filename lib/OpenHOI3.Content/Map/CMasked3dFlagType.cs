namespace OpenHOI3.Content.Map;

/// <summary>
/// A <c>Masked3dFlag</c> of the interface's <c>.gfx</c> files: a square lying flat on the map in which a country's flag
/// is cut to a mask and framed, drawn through the fixed effect <c>gfx/FX/masked3dflag.fx</c>. The one declared is
/// <c>allied_objective</c>, the marker of an allied objective. Lengths are in map units. See
/// <c>docs/mechanics/provinceview.md</c>, section 6.
/// </summary>
public sealed class CMasked3dFlagType
{
	public required string Name { get; init; }

	/// <summary>The <c>.gfx</c> file that declared it and the line its block begins on.</summary>
	public string File { get; init; } = "";
	public int Line { get; init; }

	/// <summary><c>textureFile1</c>: the frame, a strip of <see cref="Frames"/> pictures side by side.</summary>
	public string FrameFile { get; init; } = "";

	/// <summary><c>textureFile2</c>: the mask, whose green is where the flag shows.</summary>
	public string MaskFile { get; init; } = "";

	/// <summary><c>noOfFrames</c>.</summary>
	public int Frames { get; init; } = 1;

	/// <summary><c>size</c>: the square's width and depth.</summary>
	public float Width { get; init; }
	public float Depth { get; init; }
}
