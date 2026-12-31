using System.Collections.Generic;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// One canvas item of a surface's plan (<see cref="CUiCanvasPlan"/>): what it draws, in the order the display list has it,
/// or - for a <see cref="EUiCanvasItem.Group"/> - the items it holds under its clip, its transform or its group's
/// opacity. The renderer makes one item of its own for each, and draws again only the items whose commands changed.
/// </summary>
public sealed class CUiCanvasItem
{
	public CUiCanvasItem(EUiCanvasItem kind)
	{
		Kind = kind;
	}

	public EUiCanvasItem Kind { get; }

	/// <summary>A group's clip: what it holds is cut at this rectangle, in its own coordinates.</summary>
	public CUiRect? Clip { get; internal set; }

	/// <summary>
	/// The shape a <c>clip = shape</c> asked for, which is not built: the group is cut at <see cref="Clip"/>, its bounding
	/// rectangle (<c>docs/mechanics/uilanguagenotes.md</c>, *Found while building src/Ui*).
	/// </summary>
	public IReadOnlyList<System.Numerics.Vector2>? ClipShape { get; internal set; }

	/// <summary>A group's transform: what it holds is drawn moved, scaled and turned so.</summary>
	public CUiDrawTransform? Transform { get; internal set; }

	/// <summary>A group of a <c>group</c> node: its effect, and the opacity it applies once to all it holds.</summary>
	public CUiDrawGroup? Effect { get; internal set; }

	/// <summary>A blend item's way of blending: <c>add</c>, <c>multiply</c>, <c>overlay</c> or <c>mask</c>.</summary>
	public string Blend { get; init; } = "mix";

	/// <summary>What a drawing item draws, in order; empty for a group.</summary>
	public List<CUiDrawCommand> Commands { get; } = new();

	/// <summary>What a group holds, in the order drawn; empty for any other.</summary>
	public List<CUiCanvasItem> Children { get; } = new();

	/// <summary>The nodes whose commands it draws, for the inspector's count.</summary>
	public IEnumerable<int> Nodes()
	{
		foreach (CUiDrawCommand command in Commands)
		{
			yield return command.Node;
		}
	}

	/// <summary>Every item, this first, depth first in the order drawn.</summary>
	public IEnumerable<CUiCanvasItem> Walk()
	{
		yield return this;
		foreach (CUiCanvasItem child in Children)
		{
			foreach (CUiCanvasItem under in child.Walk())
			{
				yield return under;
			}
		}
	}

	public override string ToString() => Kind == EUiCanvasItem.Group ? $"Group ({Children.Count})" : $"{Kind} ({Commands.Count})";
}
