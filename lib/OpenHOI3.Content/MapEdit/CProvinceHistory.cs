using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// The history file of a province split off another (<c>docs/mapshapes.md</c>, section 6, the user's word): whose it is and what
/// ground it is are copied, at the start and at every later date; what it makes, holds and has built stays with the old one.
/// </summary>
public static class CProvinceHistory
{
	private static readonly HashSet<string> Copied = new(StringComparer.OrdinalIgnoreCase) { "owner", "controller", "add_core", "remove_core", "terrain", "infra" };

	/// <param name="from">The old province's file.</param>
	public static byte[] SplitOff(byte[] from)
	{
		string line = CScriptSpans.LineEnd(from);
		var text = new StringBuilder();
		foreach (CScriptSpan entry in CScriptSpans.Parse(from, 0, from.Length))
		{
			if (entry.Children is null)
			{
				if (Copied.Contains(entry.Key))
				{
					text.Append($"{entry.Key} = {Written(from, entry)}{line}");
				}
				continue;
			}
			List<CScriptSpan> kept = entry.Children.Where(child => child.Children is null && Copied.Contains(child.Key)).ToList();
			if (kept.Count > 0)
			{
				text.Append($"{entry.Key} = {{{line}{string.Concat(kept.Select(child => $"\t{child.Key} = {Written(from, child)}{line}"))}}}{line}");
			}
		}
		return Encoding.Latin1.GetBytes(text.ToString());
	}

	private static string Written(byte[] bytes, CScriptSpan entry) => Encoding.Latin1.GetString(bytes, entry.ValueStart, entry.ValueEnd - entry.ValueStart);

	/// <summary>
	/// The file's name, <c>14201 - Bir el Gubi.txt</c>: the province's without accents and what a file's name may not hold, since the
	/// original reads no file with a letter past plain ones in its name.
	/// </summary>
	public static string FileName(int id, string name)
	{
		var plain = new StringBuilder();
		foreach (char letter in name.Normalize(NormalizationForm.FormD))
		{
			string written = letter switch { 'ß' => "ss", 'ø' => "o", 'Ø' => "O", 'æ' => "ae", 'Æ' => "AE", 'ł' => "l", 'Ł' => "L", 'đ' => "d", _ => letter.ToString() };
			foreach (char one in written)
			{
				if (one is >= ' ' and < (char)0x7F && "\\/:*?\"<>|".IndexOf(one) < 0)
				{
					plain.Append(one);
				}
			}
		}
		string title = plain.ToString().Trim().TrimEnd('.');
		return title.Length > 0 ? $"{id} - {title}.txt" : $"{id}.txt";
	}
}
