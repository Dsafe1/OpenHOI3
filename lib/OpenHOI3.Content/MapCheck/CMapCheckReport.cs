using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Mods;

namespace OpenHOI3.Content.MapCheck;

/// <summary>
/// The map check of an install with its mods (<c>docs/mapinspector.md</c>, section 5): what is found, and of that what is
/// the mods' own - not in the base game's map too, for the same province - and not silenced.
/// </summary>
public sealed class CMapCheckReport
{
	private CMapCheckReport(CMapFacts facts, CMapSources sources, List<CMapFinding> all, HashSet<(EMapCheck, int, string)> baseGame, CMapSilence silence)
	{
		Facts = facts;
		Sources = sources;
		All = all;
		Silence = silence;
		Old = all.Where(one => baseGame.Contains(one.Key)).ToHashSet();
		Silenced = all.Where(one => !Old.Contains(one) && silence.Silences(one)).ToHashSet();
		New = all.Where(one => !Old.Contains(one) && !Silenced.Contains(one)).ToList();
	}

	public CMapFacts Facts { get; }

	public CMapSources Sources { get; }

	/// <summary>Everything found.</summary>
	public IReadOnlyList<CMapFinding> All { get; }

	/// <summary>What the base game's own map has too. Empty where no mod is laid over it, everything being its own.</summary>
	public IReadOnlySet<CMapFinding> Old { get; }

	/// <summary>What the mod says is meant so.</summary>
	public IReadOnlySet<CMapFinding> Silenced { get; }

	/// <summary>The rest: what is worth looking at.</summary>
	public IReadOnlyList<CMapFinding> New { get; }

	public CMapSilence Silence { get; }

	/// <summary>The files read and checked, and with mods the base game's beside them.</summary>
	public static CMapCheckReport Make(CDirectorySettings directories)
	{
		(CMapFacts Facts, CMapSources Sources, List<CMapFinding> Found) own = default;
		var baseGame = new HashSet<(EMapCheck, int, string)>();
		System.Threading.Tasks.Parallel.Invoke(
			() => own = Check(directories),
			() =>
			{
				if (directories.Mods.Count > 0)
				{
					baseGame = Check(directories.WithMods(Array.Empty<CMod>())).Item3.Select(one => one.Key).ToHashSet();
				}
			});
		return new CMapCheckReport(own.Facts, own.Sources, own.Found, baseGame, CMapSilence.Read(directories));
	}

	private static (CMapFacts, CMapSources, List<CMapFinding>) Check(CDirectorySettings directories)
	{
		CMapFacts facts = CMapFacts.Read(directories);
		var sources = new CMapSources(facts);
		return (facts, sources, CMapChecks.Run(facts, sources));
	}
}
