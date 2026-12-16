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
		Silence = silence;
		_baseGame = baseGame;
		Sort(all);
	}

	private readonly HashSet<(EMapCheck, int, string)> _baseGame;

	private void Sort(List<CMapFinding> all)
	{
		All = all;
		Old = all.Where(one => _baseGame.Contains(one.Key)).ToHashSet();
		Silenced = all.Where(one => !Old.Contains(one) && Silence.Silences(one)).ToHashSet();
		New = all.Where(one => !Old.Contains(one) && !Silenced.Contains(one)).ToList();
	}

	public CMapFacts Facts { get; }

	public CMapSources Sources { get; }

	/// <summary>Everything found.</summary>
	public IReadOnlyList<CMapFinding> All { get; private set; } = Array.Empty<CMapFinding>();

	/// <summary>What the base game's own map has too. Empty where no mod is laid over it, everything being its own.</summary>
	public IReadOnlySet<CMapFinding> Old { get; private set; } = new HashSet<CMapFinding>();

	/// <summary>What the mod says is meant so.</summary>
	public IReadOnlySet<CMapFinding> Silenced { get; private set; } = new HashSet<CMapFinding>();

	/// <summary>The rest: what is worth looking at.</summary>
	public IReadOnlyList<CMapFinding> New { get; private set; } = Array.Empty<CMapFinding>();

	public CMapSilence Silence { get; }

	/// <summary>Some provinces checked again, the map editor having changed what they go by.</summary>
	internal void CheckAgain(IReadOnlySet<int> provinces)
	{
		List<CMapFinding> all = All.Where(one => one.Province == 0 || !provinces.Contains(one.Province)).ToList();
		all.AddRange(CMapChecks.Of(Facts, Sources, provinces));
		Sort(CMapChecks.InOrder(all));
	}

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
