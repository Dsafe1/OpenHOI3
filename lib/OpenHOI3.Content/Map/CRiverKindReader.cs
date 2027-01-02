using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.Map;

/// <summary>
/// Reads <c>map/openhoi_rivers.txt</c>, an enhanced game's kinds of river, a block for each under a name of the mod's:
///
///     stream      = { widths = { 2 3 4 5 6 } crossing_penalty = -0.3 }
///     river       = { widths = { 7 8 9 }     crossing_penalty = -0.8 }
///     major_river = { widths = { 10 11 }     crossing_penalty = -1.1 movement = -0.4 }
///
/// <c>widths</c>, the numbers of <c>rivers.bmp</c> that make a border this kind, 2 the narrowest to 11; <c>crossing_penalty</c>,
/// what attacking across one costs; <c>movement</c>, added to a unit's own figure for rivers, nought where left out. The file is
/// the whole of the rule: with a kind declared nothing reads the define RIVER_CROSSING_PENALTY, so a kind without a penalty
/// and a width no kind lists are reported. A kind with no widths is given by rows of <c>adjacencies.csv</c> alone. Anything
/// else is reported and passed over. The original never opens the file (<c>docs/mechanics/movement.md</c>, section 2a).
/// </summary>
public static class CRiverKindReader
{
	public const string FileName = "map/openhoi_rivers.txt";

	private const string WidthsKey = "widths", PenaltyKey = "crossing_penalty", MovementKey = "movement";

	/// <summary>Types of a row in adjacencies.csv with a meaning of their own, which no kind may take for its name.</summary>
	private static readonly string[] Taken = { "sea", "impassable", "canal", CRiverKinds.Land };

	/// <summary>The kinds the folders declare; <see cref="CRiverKinds.None"/> where they have no file.</summary>
	public static CRiverKinds Read(CDirectorySettings directories, Action<string> warn)
	{
		string path = directories.Resolve(FileName);
		if (!File.Exists(path))
		{
			return CRiverKinds.None;
		}
		try
		{
			return Read(ClausewitzParser.ParseFile(path), warn, path);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or InvalidDataException)
		{
			warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			return CRiverKinds.None;
		}
	}

	/// <summary>The kinds of a file already parsed.</summary>
	public static CRiverKinds Read(ClausewitzNode root, Action<string> warn, string file = FileName)
	{
		var kinds = new List<(CRiverKind Kind, IReadOnlyList<int> Widths)>();
		var owner = new Dictionary<int, string>();
		foreach (ClausewitzNode entry in root.Children)
		{
			void Say(ClausewitzNode at, string what) => warn(CDiagnostics.Located(file, at.Line, what));
			if (!entry.IsBlock || string.IsNullOrEmpty(entry.Key))
			{
				Say(entry, $"'{entry.Key ?? entry.Value}' is not a kind of river: one is a block, name = {{ {WidthsKey} = {{ .. }} {PenaltyKey} = .. {MovementKey} = .. }}");
				continue;
			}
			string name = entry.Key;
			if (Taken.Contains(name, StringComparer.OrdinalIgnoreCase) || name.Contains(';'))
			{
				Say(entry, $"'{name}' cannot be the name of a kind of river: a row of adjacencies.csv means something else by it");
				continue;
			}
			if (kinds.Any(kind => kind.Kind.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
			{
				Say(entry, $"{name} is declared already; the first is kept");
				continue;
			}
			var widths = new List<int>();
			CFixedPoint? penalty = null;
			CFixedPoint movement = CFixedPoint.Zero;
			foreach (ClausewitzNode figure in entry.Children)
			{
				switch (figure.Key?.ToLowerInvariant())
				{
					case WidthsKey when figure.IsBlock:
						foreach (ClausewitzNode one in figure.Children)
						{
							if (!int.TryParse(one.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int width)
								|| width < CRiverKinds.Narrowest || width > CRiverKinds.Widest)
							{
								Say(one, $"{name}: '{one.Value ?? one.Key}' is no width: rivers.bmp has {CRiverKinds.Narrowest} to {CRiverKinds.Widest}");
							}
							else if (!owner.TryAdd(width, name))
							{
								Say(one, $"{name}: width {width} is {owner[width]}'s already; the first is kept");
							}
							else
							{
								widths.Add(width);
							}
						}
						break;
					case PenaltyKey:
						if (!CFixedPoint.TryParse(figure.Value, out CFixedPoint against) || against > CFixedPoint.Zero)
						{
							Say(figure, $"{name}: {PenaltyKey} '{figure.Value}' is not a number of nought or below");
						}
						else
						{
							penalty = against;
						}
						break;
					case MovementKey:
						if (!CFixedPoint.TryParse(figure.Value, out CFixedPoint slower) || slower <= new CFixedPoint(-CFixedPoint.Scale))
						{
							Say(figure, $"{name}: {MovementKey} '{figure.Value}' is not a number above -1; it is left out");
						}
						else
						{
							movement = slower;
						}
						break;
					default:
						Say(figure, $"{name}: '{figure.Key ?? figure.Value}' is not read; a kind of river has {WidthsKey} = {{ .. }}, {PenaltyKey} and {MovementKey}");
						break;
				}
			}
			if (penalty is null)
			{
				Say(entry, $"{name} has no {PenaltyKey}: attacking across it costs nothing. RIVER_CROSSING_PENALTY of defines.lua is not read where this file declares kinds");
			}
			kinds.Add((new CRiverKind(name, penalty ?? CFixedPoint.Zero, movement), widths));
		}
		var read = new CRiverKinds(kinds);
		foreach (int width in read.Unlisted)
		{
			warn(CDiagnostics.Located(file, 0, $"no kind of river lists width {width}; it counts as {read.OfWidth(width)!.Name}"));
		}
		return read;
	}
}
