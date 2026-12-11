using System;

namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: whether the runtime's collector took the large-object threshold the game asks for - from the runtime's
/// configuration beside the game's assembly, which an export's host reads, or from the variable
/// <c>DOTNET_GCLOHThreshold</c>, the only way the editor's binary takes it (<c>docs/performance.md</c>, section 18).
/// </summary>
public static class CGcSettings
{
	/// <summary>The threshold the game asks for, 2 MB: what <c>OpenHOI3.csproj</c> writes into the configuration.</summary>
	public const long WantedLargeObjectThreshold = 0x200000;

	/// <summary>
	/// Whether an array a little under the wanted threshold is a young object, as it is under that threshold, where under the
	/// runtime's own of 85,000 bytes it is a large one, which the collector counts in its oldest generation. The runtime
	/// gives its threshold out by no other means. One such array is made and dropped.
	/// </summary>
	public static bool TakesWantedThreshold()
	{
		return GC.GetGeneration(new byte[WantedLargeObjectThreshold - 4096]) == 0;
	}

	/// <summary>The line for the log at the start: whether it took the threshold, and where not, how to give it.</summary>
	public static string Line()
	{
		return TakesWantedThreshold()
			? $"The collector's large-object threshold is the game's, {WantedLargeObjectThreshold} bytes."
			: $"The collector's large-object threshold is not the game's {WantedLargeObjectThreshold} bytes: "
				+ $"DOTNET_GCLOHThreshold=0x{WantedLargeObjectThreshold:X} in the environment gives it where the game's "
				+ "configuration is not read, as under the editor's binary (docs/performance.md, section 18).";
	}
}
