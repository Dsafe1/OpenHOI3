using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Shapes;

namespace OpenHOI3.Interface.Ui.Styles;

/// <summary>
/// A node's face for one set of states, every key resolved (<c>docs/mechanics/uilanguage.md</c>, section 9): its shape,
/// its layers in the order drawn, how its words are written, its pad, lift, opacity and scale, its transition, its
/// sounds, how it shows a change, and its snap. What the states make it is where it is going; how it eases there is
/// Motion's (<see cref="CUiMotion"/>). <see cref="From"/> says, for the inspector, which style, state, when or node
/// gave each key.
/// </summary>
public sealed class CUiComputedStyle
{
	public static readonly CUiComputedStyle None = new();

	public string Name { get; init; } = "";

	public CUiShape Shape { get; init; } = CUiShape.Rectangle;

	public IReadOnlyList<CUiComputedLayer> Layers { get; init; } = new List<CUiComputedLayer>();

	public CUiTextStyle Text { get; init; } = CUiTextStyle.Default;

	/// <summary>The style's pad, or the node's; null where neither gives one.</summary>
	public CUiEdges? Pad { get; init; }

	/// <summary>Units the node is raised by: drawn higher, laid out where it was.</summary>
	public double Lift { get; init; }

	/// <summary>How far it stands up off the plane of the <c>lean</c> group it is in, nought to one.</summary>
	public double Raise { get; init; }

	/// <summary>Units it is moved, across and down: as a lift is, drawn and pressed there, laid out where it was.</summary>
	public (double X, double Y) Shift { get; init; }

	public double Opacity { get; init; } = 1;

	public double Scale { get; init; } = 1;

	public CUiMotionSpec Transition { get; init; } = CUiMotionSpec.Instant;

	/// <summary>The sounds by what plays them: <c>hover</c>, <c>press</c>, <c>open</c>, <c>close</c>; <c>once</c> a figure.</summary>
	public IReadOnlyDictionary<string, string> Sounds { get; init; } = new Dictionary<string, string>();

	/// <summary>How a change of its value is shown, as written (section 14.1); null where none.</summary>
	public CUiProps? Change { get; init; }

	public EUiSnap? Snap { get; init; }

	/// <summary><c>moving = snapped</c>: kept on pixels while it moves.</summary>
	public bool MovingSnapped { get; init; }

	/// <summary>Whether another face is drawn as this one is: by what eases between two (<see cref="CUiStyleTween"/>).</summary>
	public bool LooksAs(CUiComputedStyle other)
	{
		if (Lift != other.Lift || Raise != other.Raise || Shift != other.Shift || Opacity != other.Opacity || Scale != other.Scale || Shape != other.Shape || Text.Size != other.Text.Size
			|| Text.Colour != other.Text.Colour || Layers.Count != other.Layers.Count)
		{
			return false;
		}
		for (int i = 0; i < Layers.Count; i++)
		{
			CUiComputedLayer a = Layers[i], b = other.Layers[i];
			if (a.Name != b.Name || a.Kind != b.Kind || a.Colour != b.Colour || a.Tint != b.Tint || a.Side != b.Side || a.Width != b.Width || a.Inset != b.Inset || a.Length != b.Length || a.Gradient != b.Gradient
				|| a.Offset != b.Offset || a.Blur != b.Blur || a.Spread != b.Spread || a.Reach != b.Reach || a.Alpha != b.Alpha)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>Where each key came from: <c>style key</c>, <c>style key, hover</c>, <c>node</c>...</summary>
	public IReadOnlyDictionary<string, string> From { get; init; } = new Dictionary<string, string>();
}
