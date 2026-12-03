using System.Collections.Generic;

namespace OpenHOI3.Sim.Movement;

/// <summary>
/// The waters a country can close as the defines name them, read once: each sea province with the land province whose
/// holder decides who may sail it, in the canals' order, those the defines give both of. Every step of a fleet's way and
/// of a convoy's asks whether its water is closed, and asking the defines by name each time was a tenth of the day's
/// pass. Made again when a define is set (<see cref="CDefines.Version"/>); it holds nothing of a game's own.
/// </summary>
public sealed class CClosedWaters
{
	private readonly CDefines _defines;
	private readonly int _version;
	private readonly long[] _waters;
	private readonly long[] _holders;

	public CClosedWaters(CDefines defines, string section, (string Water, string Blocker)[] canals)
	{
		_defines = defines;
		_version = defines.Version;
		var waters = new List<long>();
		var holders = new List<long>();
		foreach ((string water, string blocker) in canals)
		{
			if (defines.Has(section, water) && defines.Has(section, blocker))
			{
				waters.Add(defines[section, water].Raw / CFixedPoint.Scale);
				holders.Add(defines[section, blocker].Raw / CFixedPoint.Scale);
			}
		}
		_waters = waters.ToArray();
		_holders = holders.ToArray();
	}

	/// <summary>Whether it was read from these defines as they stand.</summary>
	public bool IsOf(CDefines defines)
	{
		return ReferenceEquals(_defines, defines) && _version == defines.Version;
	}

	/// <summary>The land province that closes a sea province: the first canal's that names it. False for any other water.</summary>
	public bool TryHolder(int water, out long holder)
	{
		for (int at = 0; at < _waters.Length; at++)
		{
			if (_waters[at] == water)
			{
				holder = _holders[at];
				return true;
			}
		}
		holder = 0;
		return false;
	}
}
