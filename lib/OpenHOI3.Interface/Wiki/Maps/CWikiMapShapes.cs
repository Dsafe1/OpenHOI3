using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// The shapes the renderers draw a scene's overlays as (<c>docs/mechanics/wiki.md</c>, section 5a), in a picture's pixels
/// with y counting down, so that the window's picture and a saved page's draw them alike.
/// </summary>
public static class CWikiMapShapes
{
	/// <summary>How far each counter of a stack stands from the one under it, west and north, in counter heights.</summary>
	public const float FanStep = 0.2f;

	/// <summary>How many counters of a stack are drawn, the top ones: fewer than the map's six, for a small picture.</summary>
	public const int MostFanned = 4;

	/// <summary>
	/// An arrow from a place to another as filled outlines, each a polygon: an attack a shaft narrow at its tail and full at
	/// its neck, then a head - one outline from the tail to the tip and back; an advance the same, broader; a retreat
	/// narrower, its shaft in dashes, each its own quad, and its head a triangle. It is kept clear of the stacks at its ends:
	/// half a counter from its tail's, three quarters from its tip's, never more than three tenths of its length each.
	/// <paramref name="counter"/> is a counter's height, which its width is a share of; none for an arrow under a pixel long.
	/// </summary>
	public static List<Vector2[]> Arrow(Vector2 from, Vector2 to, EWikiMapArrowStyle style, float counter)
	{
		var shapes = new List<Vector2[]>();
		Vector2 along = to - from;
		float length = along.Length();
		if (length < 1f)
		{
			return shapes;
		}
		Vector2 unit = along / length, across = new(-unit.Y, unit.X);
		float tail = Math.Min(counter * 0.5f, length * 0.3f), clear = Math.Min(counter * 0.75f, length * 0.3f);
		from += unit * tail;
		to -= unit * clear;
		length = (to - from).Length();
		float half = style switch
		{
			EWikiMapArrowStyle.Advance => 0.24f,
			EWikiMapArrowStyle.Retreat => 0.14f,
			_ => 0.2f,
		} * counter;
		float head = Math.Min(half * 3.2f, length * 0.6f), wing = half * 2.3f;
		Vector2 neck = to - unit * head;
		if (style == EWikiMapArrowStyle.Retreat)
		{
			float dash = half * 2.5f;
			for (float s = 0; s < length - head; s += dash * 1.8f)
			{
				Vector2 a = from + unit * s, b = from + unit * Math.Min(s + dash, length - head);
				shapes.Add(new[] { a + across * half, b + across * half, b - across * half, a - across * half });
			}
			shapes.Add(new[] { neck + across * wing, to, neck - across * wing });
			return shapes;
		}
		float narrow = half * 0.55f;
		shapes.Add(new[]
		{
			from + across * narrow, neck + across * half, neck + across * wing, to,
			neck - across * wing, neck - across * half, from - across * narrow,
		});
		return shapes;
	}

	/// <summary>
	/// A counter's height in a picture: nine map pixels at its scale, but no more than half the way from one stack to the
	/// nearest other, so that two stacks side by side stand clear - and never under <paramref name="least"/> nor over
	/// <paramref name="most"/>, legible and not swamping the land.
	/// </summary>
	public static float CounterHeight(IReadOnlyList<Vector2> stacks, float perMap, float least, float most)
	{
		float height = perMap * 9f;
		for (int i = 0; i < stacks.Count; i++)
		{
			for (int j = i + 1; j < stacks.Count; j++)
			{
				float apart = Vector2.Distance(stacks[i], stacks[j]);
				if (apart > 0.5f)
				{
					height = Math.Min(height, apart * 0.5f);
				}
			}
		}
		return Math.Clamp(height, least, Math.Max(least, most));
	}

	/// <summary>
	/// The middles of a stack's counters drawn, the first the bottom one's, about its place: the fan stands about it as its
	/// middle counter, each above and west of the one under it by <see cref="FanStep"/> of a counter's height.
	/// </summary>
	public static Vector2[] Fan(Vector2 place, int drawn, float counter)
	{
		var middles = new Vector2[drawn];
		Vector2 step = new Vector2(-FanStep, -FanStep) * counter;
		Vector2 first = place - step * (drawn - 1) / 2f;
		for (int i = 0; i < drawn; i++)
		{
			middles[i] = first + step * i;
		}
		return middles;
	}
}
