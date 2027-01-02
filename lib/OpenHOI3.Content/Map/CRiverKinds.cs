using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.Map;

/// <summary>
/// The kinds of river of an enhanced game (<see cref="CRiverKindReader"/>; <c>docs/mechanics/movement.md</c>, section 2a): none
/// where the mod declares none, and then only a row of type <see cref="Land"/> does anything.
/// </summary>
public sealed class CRiverKinds
{
	/// <summary>The type of a row of adjacencies.csv that makes a border plain land, whatever rivers.bmp says.</summary>
	public const string Land = "land";

	/// <summary>The type of a row that makes a border a river, of the kind rivers.bmp says.</summary>
	public const string River = "river";

	/// <summary>The narrowest and the widest number rivers.bmp paints a river in.</summary>
	public const int Narrowest = 2, Widest = 11;

	/// <summary>A number 12 to 21 is a width too, 2 to 11, with the picture of a mouth.</summary>
	private const int Mouths = 10;

	public static readonly CRiverKinds None = new(Array.Empty<(CRiverKind, IReadOnlyList<int>)>());

	private readonly CRiverKind?[] _byWidth = new CRiverKind?[Widest + 1];

	public CRiverKinds(IReadOnlyList<(CRiverKind Kind, IReadOnlyList<int> Widths)> kinds)
	{
		All = kinds.Select(one => one.Kind).ToArray();
		foreach ((CRiverKind kind, IReadOnlyList<int> widths) in kinds)
		{
			foreach (int width in widths)
			{
				_byWidth[width] ??= kind;
			}
		}
	}

	/// <summary>In the file's order.</summary>
	public IReadOnlyList<CRiverKind> All { get; }

	public CRiverKind? Find(string name) => All.FirstOrDefault(kind => kind.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

	/// <summary>The kind a width is, or null where no kind lists it: the original's rule.</summary>
	public CRiverKind? OfWidth(int width) => _byWidth[width];

	/// <summary>
	/// The width of a river's pixel. A source, a junction and a number the game draws nothing for have none of their own and
	/// count as the narrowest, so that a wider pixel the walk meets decides.
	/// </summary>
	public static int WidthOf(byte number) => number switch
	{
		>= Narrowest and <= Widest => number,
		> Widest and <= Widest + Mouths => number - Mouths,
		_ => Narrowest,
	};

	/// <summary>
	/// What the border of two land provinces is, the same both ways, where no row makes it a strait or a wall: what a row says
	/// of it, and else a river of the widest width either walk meets.
	/// </summary>
	/// <param name="row">The type of the row for the two, or null for none.</param>
	/// <param name="widest">The widest width the walks there and back meet, nought for no river.</param>
	public (bool IsRiver, CRiverKind? Kind) Judge(string? row, int widest)
	{
		if (row is not null && Find(row) is { } named && row != River)
		{
			return (true, named);
		}
		if (row == Land)
		{
			return (false, null);
		}
		if (widest > 0)
		{
			return (true, OfWidth(widest));
		}
		// A river by hand where none is painted: the kind of that name, should the mod have one.
		return row == River ? (true, Find(River)) : (false, null);
	}
}
