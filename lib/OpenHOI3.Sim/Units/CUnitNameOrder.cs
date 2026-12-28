using System;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// Units' names in the order a person looks for them in: the numbers in them by their value, so that JG 26 comes before
/// JG 132, and capitals no different. It asks nothing of the machine's language, so every machine sorts alike.
/// </summary>
public sealed class CUnitNameOrder : IComparer<string>
{
	public static readonly CUnitNameOrder Instance = new();

	public int Compare(string? x, string? y)
	{
		x ??= "";
		y ??= "";
		int i = 0;
		int j = 0;
		while (i < x.Length && j < y.Length)
		{
			if (!char.IsAsciiDigit(x[i]) || !char.IsAsciiDigit(y[j]))
			{
				int letters = char.ToUpperInvariant(x[i++]).CompareTo(char.ToUpperInvariant(y[j++]));
				if (letters != 0)
				{
					return letters;
				}
				continue;
			}
			ReadOnlySpan<char> left = Number(x, ref i);
			ReadOnlySpan<char> right = Number(y, ref j);
			int numbers = left.Length != right.Length ? left.Length.CompareTo(right.Length) : left.SequenceCompareTo(right);
			if (numbers != 0)
			{
				return numbers;
			}
		}
		return (x.Length - i).CompareTo(y.Length - j);
	}

	/// <summary>The digits from a place on, without the noughts in front, the place moved past them.</summary>
	private static ReadOnlySpan<char> Number(string text, ref int at)
	{
		int from = at;
		while (at < text.Length && char.IsAsciiDigit(text[at]))
		{
			at++;
		}
		return text.AsSpan(from, at - from).TrimStart('0');
	}
}
