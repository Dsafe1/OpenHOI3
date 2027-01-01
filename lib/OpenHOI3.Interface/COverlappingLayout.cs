using System;
using System.Collections.Generic;
using OpenHOI3.Content.Gui;

namespace OpenHOI3.Interface;

/// <summary>
/// Where an <c>OverlappingElementsBoxType</c> puts its elements, as the original lays its box out
/// (<c>reversing/findings/FINDINGS-guicontainers.md</c>, section 5; <c>docs/mechanics/interface.md</c>, section 2) [exe]. The step from one
/// element to the next is the smaller of the first element's width with the spacing and the box's width less that
/// width, shared by the count - by the count and not one fewer, so a row is drawn together before it would overrun.
/// Centred, the row starts half the box less half of count steps; left, at nought; right, it runs from the last element
/// back, from the box's width less the element's and plus the spacing. Each place is the step times its number, rounded.
/// </summary>
public static class COverlappingLayout
{
	/// <summary>The step from one element to the next, in the original's precision.</summary>
	public static float Step(int boxWidth, int elementWidth, int spacing, int count)
	{
		float natural = (float)((double)(float)spacing + (float)elementWidth);
		float shared = (float)(((double)(float)boxWidth - (float)elementWidth) / (float)count);
		return shared > natural ? natural : shared;
	}

	/// <summary>
	/// Each element's x within the box, in the elements' order. Nothing for none. The element width is the first's.
	/// </summary>
	public static List<int> Places(int boxWidth, int elementWidth, int spacing, int count, EGuiTextFormat format)
	{
		var places = new List<int>(count);
		if (count < 1)
		{
			return places;
		}
		float step = Step(boxWidth, elementWidth, spacing, count);
		if (format == EGuiTextFormat.Right)
		{
			int start = (int)((double)(float)boxWidth - (float)elementWidth + (float)spacing);
			var backwards = new int[count];
			for (int index = 0; index < count; index++)
			{
				backwards[count - 1 - index] = start - Offset(index, step);
			}
			places.AddRange(backwards);
			return places;
		}
		int origin = format == EGuiTextFormat.Centre
			? (int)((float)boxWidth * 0.5 - ((float)count * (double)step + 0.5) * 0.5)
			: 0;
		for (int index = 0; index < count; index++)
		{
			places.Add(origin + Offset(index, step));
		}
		return places;
	}

	/// <summary>How wide a row is with every element whole, <paramref name="spacing"/> apart: a declared window's box that is as wide as what it holds.</summary>
	public static float Whole(float elementWidth, int spacing, int count) => count < 1 ? 0f : count * (elementWidth + spacing) - spacing;

	/// <summary>
	/// Ours, for such a box: the elements whole from its left, and closed up evenly where its row has given it less, the last ending at its right edge.
	/// </summary>
	public static List<int> ClosedUp(float boxWidth, float elementWidth, int spacing, int count)
	{
		float step = count < 2 ? 0f : Math.Max(0f, Math.Min(elementWidth + spacing, (boxWidth - elementWidth) / (count - 1)));
		var places = new List<int>(Math.Max(0, count));
		for (int index = 0; index < count; index++)
		{
			places.Add((int)(index * step + 0.01f));
		}
		return places;
	}

	/// <summary>The step times an element's number, plus a half, cut to a whole number: rounded, as the original places it.</summary>
	private static int Offset(int index, float step)
	{
		return (int)((float)index * (double)step + 0.5);
	}
}
