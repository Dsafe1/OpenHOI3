using System.Collections.Generic;
using Godot;

namespace OpenHOI3.Map;

/// <summary>
/// The discs on the harbours the convoy tool lights, all of them drawn at once: one quad for each, and a map's width to either
/// side again, which the shader keeps at its size on the screen. So a zoom redraws nothing, and a disc pointed at changes
/// that one alone. Drawn as shapes of their own they were two smoothed circles each, three times over, made anew at every
/// step of a zoom. See <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed partial class CConvoyHarbourDiscs : MultiMeshInstance2D
{
	private const string ShaderPath = "res://src/Map/HarbourDiscs.gdshader";

	/// <summary>The map itself and its two copies beside it.</summary>
	private const int Copies = 3;

	private readonly List<int> _harbours = new();
	private int _start;
	private int _pointed;

	public CConvoyHarbourDiscs()
	{
		Name = "Harbours";
		Material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
		Multimesh = new MultiMesh
		{
			TransformFormat = MultiMesh.TransformFormatEnum.Transform2D,
			UseColors = true,
			UseCustomData = true,
			Mesh = new QuadMesh { Size = new Vector2(2f, 2f) },
		};
	}

	/// <summary>The harbours lit, each with its place on the map and its colour, and the start among them, or 0.</summary>
	public void ShowHarbours(IReadOnlyList<(int Harbour, Vector2 At, Color Colour)> harbours, int start, float mapWidth)
	{
		_start = start;
		_harbours.Clear();
		Multimesh.InstanceCount = harbours.Count * Copies;
		for (int i = 0; i < harbours.Count; i++)
		{
			(int harbour, Vector2 at, Color colour) = harbours[i];
			_harbours.Add(harbour);
			for (int copy = 0; copy < Copies; copy++)
			{
				int instance = i * Copies + copy;
				Multimesh.SetInstanceTransform2D(instance, new Transform2D(0f, at + new Vector2((copy - 1) * mapWidth, 0f)));
				Multimesh.SetInstanceColor(instance, colour);
			}
			ShowKind(i);
		}
	}

	/// <summary>The harbour pointed at, or 0: larger than the others, as the start is.</summary>
	public void Point(int harbour)
	{
		if (harbour == _pointed)
		{
			return;
		}
		int before = _pointed;
		_pointed = harbour;
		for (int i = 0; i < _harbours.Count; i++)
		{
			if (_harbours[i] == before || _harbours[i] == harbour)
			{
				ShowKind(i);
			}
		}
	}

	private void ShowKind(int i)
	{
		bool start = _harbours[i] == _start;
		bool large = start || _harbours[i] == _pointed;
		for (int copy = 0; copy < Copies; copy++)
		{
			Multimesh.SetInstanceCustomData(i * Copies + copy, new Color(large ? 1f : 0f, start ? 1f : 0f, 0f, 0f));
		}
	}
}
