using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: Linux's map of a process, <c>/proc/&lt;pid&gt;/smaps</c>, read into allocations
/// (<c>docs/mechanics/logs.md</c>, section 7). Each mapping is a line of its addresses, its rights and the file it is of,
/// then lines of a key and kilobytes; <c>Size</c> is the addresses it takes and <c>Rss</c> what of it is resident. A
/// mapping with no file, or one named in brackets - the heap, a stack - is the process's own; a file mapped to be run is
/// an image; any other file is mapped.
/// </summary>
public static class CSmaps
{
	public static IReadOnlyList<CMemoryRegion> Parse(IEnumerable<string> lines)
	{
		var regions = new List<CMemoryRegion>();
		bool open = false;
		long size = 0, resident = 0;
		EMemoryKind kind = EMemoryKind.Private;
		string name = "";
		void Close()
		{
			if (open)
			{
				regions.Add(new CMemoryRegion(size, resident, kind, name));
			}
			open = false;
		}
		foreach (string line in lines)
		{
			string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
			if (parts.Length >= 5 && parts[0].Contains('-') && !parts[0].EndsWith(':'))
			{
				// A mapping's own line: addresses, rights, offset, device, inode and, where it is of a file, the path.
				Close();
				open = true;
				size = 0;
				resident = 0;
				string path = parts.Length > 5 ? string.Join(' ', parts, 5, parts.Length - 5) : "";
				if (path.Length == 0 || path.StartsWith('['))
				{
					kind = EMemoryKind.Private;
					name = "";
				}
				else
				{
					kind = parts[1].Contains('x') ? EMemoryKind.Image : EMemoryKind.Mapped;
					// The name alone: its folders may hold the player's own.
					name = Path.GetFileName(path);
				}
			}
			else if (open && parts.Length >= 2 && long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long kb))
			{
				if (parts[0] == "Size:")
				{
					size = kb * 1024;
				}
				else if (parts[0] == "Rss:")
				{
					resident = kb * 1024;
				}
			}
		}
		Close();
		return regions;
	}
}
