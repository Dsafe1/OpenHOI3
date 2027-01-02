using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// Packs a node's own values into per-instance uniforms (<c>docs/mechanics/uilanguage.md</c>, section 15.4): Godot allows
/// at most <see cref="Limit"/> a shader, scalars and vectors only, so every value is laid in four-component slots, the
/// widest first and each into the first slot with room for it - so the states go four to a slot, and a <c>vec2</c>
/// shares one with two floats. Only what a file uses is packed, but for what the engine's tail always needs: the size,
/// the pixel and the shape, by which the shape's edge is drawn.
/// </summary>
public static class CShadeInstancePacking
{
	/// <summary>The most per-instance uniforms a shader may have: Godot's limit.</summary>
	public const int Limit = 16;

	private static readonly double[] One = { 1.0 };
	private static readonly double[] Nought = { 0.0 };
	private static readonly double[] White = { 1.0, 1.0, 1.0, 1.0 };

	/// <summary>The engine's values a file needs, by the built-ins it uses, in the order they are packed.</summary>
	public static List<CShadeInstanceValue> EngineValues(IReadOnlySet<string> used)
	{
		var values = new List<CShadeInstanceValue>
		{
			new("size", null, 2, new[] { 100.0, 100.0 }, false),
			new("pixel", null, 1, One, false),
			new("shape", null, 4, new[] { 0.0, 0.0, 0.0, 0.0 }, false),
		};
		if (used.Contains("seed"))
		{
			values.Add(new("seed", null, 1, Nought, false));
		}
		foreach (string state in CShadeBuiltIns.StateNames)
		{
			if (used.Contains(state))
			{
				values.Add(new(state, null, 1, Nought, false));
			}
		}
		if (used.Contains("changed"))
		{
			values.Add(new("changed", null, 1, Nought, false));
		}
		if (used.Contains("base"))
		{
			values.Add(new("fill", null, 4, White, true));
		}
		if (ReadsPicture(used))
		{
			values.Add(new("frame", null, 4, new[] { 0.0, 0.0, 1.0, 1.0 }, false));
		}
		if (used.Contains("tint"))
		{
			values.Add(new("tint", null, 4, White, true));
		}
		return values;
	}

	/// <summary>Whether the layer's own picture is read: by <c>base</c>, or by a picture built-in.</summary>
	public static bool ReadsPicture(IReadOnlySet<string> used) =>
		used.Contains("base") || used.Contains("picture") || used.Contains("picture_blurred") || used.Contains("picture_pixel");

	/// <summary>The values with their slots and offsets: the widest first, each in the first slot with room.</summary>
	public static List<CShadeInstanceValue> Pack(IReadOnlyList<CShadeInstanceValue> values)
	{
		var room = new List<int>();
		var placed = new CShadeInstanceValue[values.Count];
		IEnumerable<int> order = Enumerable.Range(0, values.Count).OrderByDescending(i => values[i].Components);
		foreach (int i in order)
		{
			CShadeInstanceValue value = values[i];
			int slot = room.FindIndex(free => free >= value.Components);
			if (slot < 0)
			{
				room.Add(4);
				slot = room.Count - 1;
			}
			placed[i] = value with { Slot = slot, Offset = 4 - room[slot] };
			room[slot] -= value.Components;
		}
		return placed.OrderBy(v => v.Slot).ThenBy(v => v.Offset).ToList();
	}

	/// <summary>How many slots packed values take.</summary>
	public static int Slots(IReadOnlyList<CShadeInstanceValue> packed) => packed.Count == 0 ? 0 : packed.Max(v => v.Slot) + 1;

	/// <summary>The default of a number, a vector or a colour, as numbers; noughts where it has none here (a token's).</summary>
	public static double[] Defaults(EShadeType type, IReadOnlyList<double>? value)
	{
		int components = CShadeTypes.Components(type);
		var defaults = new double[components];
		if (value is not null)
		{
			for (int i = 0; i < Math.Min(components, value.Count); i++)
			{
				defaults[i] = value[i];
			}
		}
		return defaults;
	}
}
