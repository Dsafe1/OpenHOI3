namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: what the program holds at one moment, in bytes and counts, for the log's memory line and a mod's page
/// (<c>docs/mechanics/logs.md</c>, section 6). The first seven are the process's and the runtime's, which this library
/// reads for itself (<see cref="CProcessMemory"/>); the rest are the engine's, given by the client that has one, and -1
/// where there is none - a tool, a test.
/// </summary>
/// <param name="Private">The memory committed to the process alone: what the system would have to keep for it.</param>
/// <param name="Resident">What of the process is in physical memory now, its mapped files' pages counted in.</param>
/// <param name="PeakResident">The most that ever was, since the start.</param>
/// <param name="Managed">The collector's heap as it stood after its last collection, free space within it counted in.</param>
/// <param name="ManagedCommitted">What the collector holds from the system for that heap.</param>
/// <param name="Collections">Collections since the start, of any generation.</param>
/// <param name="FullCollections">Those of them that went through the whole heap.</param>
/// <param name="Video">The video memory the engine counts as its own.</param>
/// <param name="Textures">The textures' part of it.</param>
/// <param name="Buffers">The meshes' and other buffers' part of it.</param>
/// <param name="Objects">The engine's objects alive, of every class.</param>
/// <param name="Resources">The resources among them the engine keeps by their path.</param>
/// <param name="Nodes">The nodes among them.</param>
public sealed record CMemoryFigures(long Private, long Resident, long PeakResident, long Managed, long ManagedCommitted,
	int Collections, int FullCollections, long Video = -1, long Textures = -1, long Buffers = -1, long Objects = -1,
	long Resources = -1, long Nodes = -1)
{
	/// <summary>Whether the engine's figures are given.</summary>
	public bool HasEngine => Video >= 0;

	/// <summary>
	/// The figures by the keys a mod's page reads them under (<c>docs/mechanics/modwindows.md</c>, section 6.11), memory in
	/// megabytes; the engine's left out where there is none.
	/// </summary>
	public System.Collections.Generic.IReadOnlyList<(string Key, double Value)> Keyed()
	{
		const double Mb = 1024 * 1024;
		var keyed = new System.Collections.Generic.List<(string, double)>
		{
			("private_mb", Private / Mb),
			("resident_mb", Resident / Mb),
			("peak_resident_mb", PeakResident / Mb),
			("managed_mb", Managed / Mb),
			("managed_committed_mb", ManagedCommitted / Mb),
			("collections", Collections),
			("collections_full", FullCollections),
		};
		if (HasEngine)
		{
			keyed.Add(("video_mb", Video / Mb));
			keyed.Add(("textures_mb", Textures / Mb));
			keyed.Add(("buffers_mb", Buffers / Mb));
			keyed.Add(("objects", Objects));
			keyed.Add(("resources", Resources));
			keyed.Add(("nodes", Nodes));
		}
		return keyed;
	}

	/// <summary>
	/// The line for the log: the process's own memory and what of it is resident, the collector's heap and how often it
	/// collected, and where there is an engine its video memory and its objects.
	/// </summary>
	public override string ToString()
	{
		string line = $"Memory: {Mb(Private)} MB the process's own, {Mb(Resident)} MB resident; the collector's heap "
			+ $"{Mb(Managed)} MB of {Mb(ManagedCommitted)} MB committed, {Count(Collections)} collections, "
			+ $"{Count(FullCollections)} of them full";
		if (HasEngine)
		{
			line += $"; video {Mb(Video)} MB, {Mb(Textures)} of it textures and {Mb(Buffers)} buffers; "
				+ $"{Count(Objects)} objects, {Count(Nodes)} of them nodes and {Count(Resources)} resources";
		}
		return line + ".";
	}

	private static string Mb(long bytes) => Count(bytes / (1024 * 1024));

	private static string Count(long count) => count.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
}
