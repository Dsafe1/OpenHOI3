using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Replays;

/// <summary>
/// What is found of the recordings that lead to a save, before anything is played (<c>docs/replay.md</c>, section 11):
/// how many there are, and what the first of them that does not fit was made with - null where every one was made with
/// what would play it back. And the play checksum each was recorded with, first to last - empty for one that kept none
/// - and the list of files one of them was made with, where an imported replay brought it (section 17).
/// </summary>
public sealed record CReplayProbe(int Recordings, string? OtherMade, IReadOnlyList<string>? Checksums = null,
	string? FilesPath = null)
{
	public bool Fits => OtherMade is null;

	/// <summary>
	/// The first play checksum the recordings were made with that is not <paramref name="now"/>, in hexadecimal: null
	/// where each that kept one was made with these files, or where this machine's is not worked out yet.
	/// </summary>
	public string? OtherFiles(string? now)
	{
		if (now is null || Checksums is null)
		{
			return null;
		}
		return Checksums.FirstOrDefault(made => made.Length > 0 && !made.Equals(now, StringComparison.OrdinalIgnoreCase));
	}
}
