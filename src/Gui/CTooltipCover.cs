using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace OpenHOI3.Gui;

/// <summary>
/// Whether something has come over what the pointer rests on. Godot says what is hovered only as the mouse moves, so a window
/// opened over it - by a key, by the game - leaves it hovered until then, and its tooltip would stand over the window. What
/// would take the pointer now is looked for as Godot looks for it, among what is drawn after the hovered one. See
/// <c>docs/mechanics/tooltips.md</c>, section 3.
/// </summary>
public static class CTooltipCover
{
	/// <summary>The classes that say themselves where they take the pointer; every other takes it on all of its rectangle.</summary>
	private static readonly Dictionary<Type, bool> OwnShape = new();

	/// <summary>Whether anything drawn over what is hovered takes a point of the canvas; with nothing hovered - the map - anything at all.</summary>
	/// <param name="asker">What asks, beside which the layers of the interface stand.</param>
	public static bool Covers(Node asker, Control? hovered, Vector2 point)
	{
		if (hovered is null)
		{
			return asker.GetParent() is { } session && session.GetChildren().OfType<CanvasLayer>().Any(layer => layer != asker && layer.Visible && Later(layer, -1, point));
		}
		// The rows of one list lie over nothing: one scrolled under a pointer at rest has not opened over another.
		Node at = hovered;
		for (Node? node = hovered; node is not null; node = node.GetParent())
		{
			if (node is CGuiListBox)
			{
				at = node;
			}
		}
		while (at is not CanvasLayer && at.GetParent() is { } parent && parent is not Viewport)
		{
			if (Later(parent, at.GetIndex(), point))
			{
				return true;
			}
			at = parent;
		}
		return false;
	}

	/// <summary>Whether one of a node's children after an index takes the point.</summary>
	private static bool Later(Node parent, int after, Vector2 point)
	{
		for (int index = parent.GetChildCount() - 1; index > after; index--)
		{
			if (parent.GetChild(index) is CanvasItem { Visible: true, TopLevel: false } child && Takes(child, point))
			{
				return true;
			}
		}
		return false;
	}

	private static bool Takes(CanvasItem item, Vector2 point)
	{
		if (item is not Control control)
		{
			return Later(item, -1, point);
		}
		bool? has = null;
		bool Has() => has ??= HasPoint(control, control.GetGlobalTransformWithCanvas().AffineInverse() * point);
		return (!control.ClipContents || Has()) && Later(control, -1, point)
			|| control.GetMouseFilterWithOverride() != Control.MouseFilterEnum.Ignore && Has();
	}

	private static bool HasPoint(Control control, Vector2 local)
	{
		Type type = control.GetType();
		if (!OwnShape.TryGetValue(type, out bool own))
		{
			own = type.GetMethod(nameof(Control._HasPoint), new[] { typeof(Vector2) })?.DeclaringType != typeof(Control);
			OwnShape[type] = own;
		}
		return own ? control._HasPoint(local) : new Rect2(Vector2.Zero, control.Size).HasPoint(local);
	}
}
