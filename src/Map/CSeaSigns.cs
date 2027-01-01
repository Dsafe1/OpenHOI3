using System.Collections.Generic;
using Godot;

namespace OpenHOI3.Map;

/// <summary>
/// The signs on the seas a country marked for its convoys, all of them drawn at once as <see cref="CConvoyHarbourDiscs"/> draws
/// the harbours' discs: the shader keeps their size on the screen, and a zoom redraws nothing. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed partial class CSeaSigns : MultiMeshInstance2D
{
	private const string ShaderPath = "res://src/Map/SeaSigns.gdshader";

	/// <summary>The map itself and its two copies beside it.</summary>
	private const int Copies = 3;

	public CSeaSigns()
	{
		Name = "Signs";
		Material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
		Multimesh = new MultiMesh
		{
			TransformFormat = MultiMesh.TransformFormatEnum.Transform2D,
			UseCustomData = true,
			Mesh = new QuadMesh { Size = new Vector2(2f, 2f) },
		};
	}

	public void ShowSigns(IReadOnlyList<(Vector2 At, bool Never)> signs, float mapWidth)
	{
		Multimesh.InstanceCount = signs.Count * Copies;
		for (int i = 0; i < signs.Count * Copies; i++)
		{
			(Vector2 at, bool never) = signs[i / Copies];
			Multimesh.SetInstanceTransform2D(i, new Transform2D(0f, at + new Vector2((i % Copies - 1) * mapWidth, 0f)));
			Multimesh.SetInstanceCustomData(i, new Color(never ? 1f : 0f, 0f, 0f, 0f));
		}
	}
}
