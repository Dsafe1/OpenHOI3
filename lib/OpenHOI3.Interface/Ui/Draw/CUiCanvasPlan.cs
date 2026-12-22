using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// How a display list is drawn by a renderer's canvas items (<c>docs/mechanics/uilanguage.md</c>, section 19.1), with no
/// engine: a canvas item has one material and one way of blending, so the list is cut, in its order, into
/// <list type="bullet">
/// <item>runs of plain commands - fills, lines, words, pictures laid on by mixing - one item a run, a seam ending one;</item>
/// <item>an item of its own for each layer drawn through a material, each shadow or glow, each mask, and each effect;</item>
/// <item>a run of one other way of blending, a fill's or a picture's <c>blend</c>;</item>
/// <item>a group item for each clip, transform and <c>group</c>, holding what is drawn under it.</item>
/// </list>
/// The order drawn is the list's: an item is drawn after the items before it, and a group's items in turn. <see cref="Changed"/>
/// compares two plans of one surface: where the shape of the items is the same, only the items whose commands are not
/// the very same commands are drawn again - a hover patches one node's commands, and only the runs that hold them change.
/// </summary>
public static class CUiCanvasPlan
{
	/// <summary>The items a list is drawn by, under one group item that holds them all.</summary>
	public static CUiCanvasItem Build(IReadOnlyList<CUiDrawCommand> commands)
	{
		var root = new CUiCanvasItem(EUiCanvasItem.Group);
		var open = new Stack<(CUiCanvasItem Item, int Node, Type Closes)>();
		CUiCanvasItem at = root;
		bool seam = false;
		foreach (CUiDrawCommand command in commands)
		{
			switch (command)
			{
				case CUiDrawClip { Push: true } clip:
					at = Open(new CUiCanvasItem(EUiCanvasItem.Group) { Clip = clip.Rect, ClipShape = clip.Shape }, clip.Node, typeof(CUiDrawClip));
					break;
				case CUiDrawTransform { Push: true } transform:
					at = Open(new CUiCanvasItem(EUiCanvasItem.Group) { Transform = transform }, transform.Node, typeof(CUiDrawTransform));
					break;
				case CUiDrawGroup { Push: true } group:
					at = Open(new CUiCanvasItem(EUiCanvasItem.Group) { Effect = group }, group.Node, typeof(CUiDrawGroup));
					break;
				case CUiDrawClip or CUiDrawTransform or CUiDrawGroup:
					Close(command);
					break;
				case CUiDrawSeam:
					seam = true;
					break;
				case CUiDrawMaterial:
					Own(EUiCanvasItem.Material, command);
					break;
				case CUiDrawEffect:
					Own(EUiCanvasItem.Effect, command);
					break;
				case CUiDrawShadow:
					Own(EUiCanvasItem.Shadow, command);
					break;
				case CUiDrawPicture { Mask: true }:
					Own(EUiCanvasItem.Mask, command);
					break;
				case CUiDrawPicture { Blend: not "mix" } picture:
					Run(EUiCanvasItem.Blend, picture.Blend, command);
					break;
				case CUiDrawPolygon { Blend: not "mix" } polygon:
					Run(EUiCanvasItem.Blend, polygon.Blend, command);
					break;
				default:
					Run(EUiCanvasItem.Plain, "mix", command);
					break;
			}
		}
		return root;

		CUiCanvasItem Open(CUiCanvasItem group, int node, Type closes)
		{
			at.Children.Add(group);
			open.Push((at, node, closes));
			return group;
		}

		// A close that opens nothing is passed over; one that closes an outer group closes the inner ones with it.
		void Close(CUiDrawCommand command)
		{
			foreach ((CUiCanvasItem _, int node, Type closes) in open)
			{
				if (node == command.Node && closes == command.GetType())
				{
					while (open.Count > 0)
					{
						(CUiCanvasItem parent, int opened, Type type) = open.Pop();
						at = parent;
						if (opened == node && type == closes)
						{
							return;
						}
					}
				}
			}
		}

		void Own(EUiCanvasItem kind, CUiDrawCommand command)
		{
			var item = new CUiCanvasItem(kind);
			item.Commands.Add(command);
			at.Children.Add(item);
		}

		void Run(EUiCanvasItem kind, string blend, CUiDrawCommand command)
		{
			if (!seam && at.Children.Count > 0 && at.Children[^1] is { } last && last.Kind == kind && last.Blend == blend)
			{
				last.Commands.Add(command);
				return;
			}
			seam = false;
			var item = new CUiCanvasItem(kind) { Blend = blend };
			item.Commands.Add(command);
			at.Children.Add(item);
		}
	}

	/// <summary>
	/// The items of the new plan to draw again, paired with the old item each stands in the place of; null where the two
	/// plans are not of one shape - another count of items, another kind or way of blending, a clip, transform or group
	/// where there was none - and the whole is made again. A drawing item is drawn again where any of its commands is not
	/// the very command it had; a group is listed where its clip, transform or opacity moved, to be set again.
	/// </summary>
	public static List<(CUiCanvasItem Old, CUiCanvasItem New)>? Changed(CUiCanvasItem old, CUiCanvasItem fresh)
	{
		var changed = new List<(CUiCanvasItem, CUiCanvasItem)>();
		return Compare(old, fresh, changed) ? changed : null;
	}

	private static bool Compare(CUiCanvasItem old, CUiCanvasItem fresh, List<(CUiCanvasItem, CUiCanvasItem)> changed)
	{
		if (old.Kind != fresh.Kind || old.Blend != fresh.Blend || old.Children.Count != fresh.Children.Count
			|| old.Clip.HasValue != fresh.Clip.HasValue || (old.Transform is null) != (fresh.Transform is null)
			|| (old.Effect is null) != (fresh.Effect is null))
		{
			return false;
		}
		// A group whose clip, transform or opacity moved - a lift easing, a rule drawn out - is set again, not made again.
		if (old.Kind == EUiCanvasItem.Group
			? old.Clip != fresh.Clip || !Equals(old.Transform, fresh.Transform) || !Equals(old.Effect, fresh.Effect)
			: !SameCommands(old.Commands, fresh.Commands))
		{
			changed.Add((old, fresh));
		}
		for (int i = 0; i < old.Children.Count; i++)
		{
			if (!Compare(old.Children[i], fresh.Children[i], changed))
			{
				return false;
			}
		}
		return true;
	}

	private static bool SameCommands(List<CUiDrawCommand> a, List<CUiDrawCommand> b)
	{
		if (a.Count != b.Count)
		{
			return false;
		}
		for (int i = 0; i < a.Count; i++)
		{
			if (!ReferenceEquals(a[i], b[i]))
			{
				return false;
			}
		}
		return true;
	}
}
