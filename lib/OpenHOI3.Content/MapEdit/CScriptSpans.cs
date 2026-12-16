using System;
using System.Collections.Generic;
using System.Text;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// A script file read for where things stand in it, and changed there: the map editor's way of writing terrain.txt and
/// positions.txt, by which a line nobody edited keeps every byte (<c>docs/mapeditor.md</c>, section 3).
/// </summary>
public static class CScriptSpans
{
	/// <summary>The entries between two bytes.</summary>
	public static List<CScriptSpan> Parse(ReadOnlySpan<byte> bytes, int from, int to)
	{
		int at = from;
		var entries = new List<CScriptSpan>();
		while (at < to)
		{
			entries.AddRange(Entries(bytes, ref at, to));
			// A closing brace nothing opened is passed over, as the game's reader passes it over.
			at++;
		}
		return entries;
	}

	private static List<CScriptSpan> Entries(ReadOnlySpan<byte> bytes, ref int at, int to)
	{
		var entries = new List<CScriptSpan>();
		while (Next(bytes, ref at, to, out int start, out int end))
		{
			if (bytes[start] == (byte)'}' && end == start + 1)
			{
				at = start;
				break;
			}
			if (bytes[start] == (byte)'=' && end == start + 1)
			{
				continue;
			}
			string key = Word(bytes, start, end);
			if (bytes[start] == (byte)'{' && end == start + 1)
			{
				entries.Add(Block(bytes, "", start, start, ref at, to));
				continue;
			}
			int after = at;
			if (!Next(bytes, ref after, to, out int sign, out int signEnd) || bytes[sign] != (byte)'=' || signEnd != sign + 1
				|| !Next(bytes, ref after, to, out int value, out int valueEnd) || bytes[value] == (byte)'}')
			{
				entries.Add(new CScriptSpan(key, "", start, end, start, end, null));
				continue;
			}
			at = after;
			entries.Add(bytes[value] == (byte)'{' && valueEnd == value + 1 ? Block(bytes, key, start, value, ref at, to)
				: new CScriptSpan(key, Word(bytes, value, valueEnd), start, valueEnd, value, valueEnd, null));
		}
		return entries;
	}

	/// <summary>A block whose opening brace has just been read; <paramref name="at"/> is left past its closing one.</summary>
	private static CScriptSpan Block(ReadOnlySpan<byte> bytes, string key, int start, int brace, ref int at, int to)
	{
		List<CScriptSpan> children = Entries(bytes, ref at, to);
		int close = Math.Min(at, to);
		at = Math.Min(close + 1, to);
		return new CScriptSpan(key, "", start, at, brace + 1, close, children);
	}

	private static string Word(ReadOnlySpan<byte> bytes, int start, int end) => Encoding.Latin1.GetString(bytes[start..end]).Trim('"');

	/// <summary>The next word: a brace, an equals sign, something in quotes, or a run of anything else. '#' begins a comment.</summary>
	internal static bool Next(ReadOnlySpan<byte> bytes, ref int at, int to, out int start, out int end)
	{
		while (at < to && (bytes[at] <= (byte)' ' || bytes[at] == (byte)'#'))
		{
			if (bytes[at] == (byte)'#')
			{
				while (at < to && bytes[at] != (byte)'\n')
				{
					at++;
				}
			}
			else
			{
				at++;
			}
		}
		start = at;
		if (at >= to)
		{
			end = at;
			return false;
		}
		if (bytes[at] is (byte)'{' or (byte)'}' or (byte)'=')
		{
			at++;
		}
		else if (bytes[at] == (byte)'"')
		{
			at++;
			while (at < to && bytes[at] != (byte)'"' && bytes[at] != (byte)'\n')
			{
				at++;
			}
			at = Math.Min(at + 1, to);
		}
		else
		{
			while (at < to && bytes[at] > (byte)' ' && bytes[at] is not ((byte)'{' or (byte)'}' or (byte)'=' or (byte)'#' or (byte)'"'))
			{
				at++;
			}
		}
		end = at;
		return true;
	}

	/// <summary>The bytes with some stretches of them written anew, every other as it was.</summary>
	/// <param name="edits">Stretches that do not overlap, in any order; an empty one puts its text in.</param>
	public static byte[] With(ReadOnlySpan<byte> bytes, IEnumerable<(int Start, int End, string Text)> edits)
	{
		var sorted = new List<(int Start, int End, string Text)>(edits);
		sorted.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.End.CompareTo(b.End));
		var made = new System.IO.MemoryStream(bytes.Length + 256);
		int at = 0;
		foreach ((int start, int end, string text) in sorted)
		{
			if (start < at || end < start || end > bytes.Length)
			{
				throw new InvalidOperationException($"an edit of bytes {start} to {end} overlaps another or lies outside the file");
			}
			made.Write(bytes[at..start]);
			made.Write(Encoding.Latin1.GetBytes(text));
			at = end;
		}
		made.Write(bytes[at..]);
		return made.ToArray();
	}

	/// <summary>How a file ends its lines.</summary>
	public static string LineEnd(ReadOnlySpan<byte> bytes)
	{
		int first = bytes.IndexOf((byte)'\n');
		return first > 0 && bytes[first - 1] == (byte)'\r' ? "\r\n" : "\n";
	}

	/// <summary>The start of the line a byte is on.</summary>
	public static int LineStart(ReadOnlySpan<byte> bytes, int at) => at == 0 ? 0 : bytes[..at].LastIndexOf((byte)'\n') + 1;
}
