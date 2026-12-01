using System;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// The texts the history's rows hold - a country's tag, a unit's name, a law's - each kept once and referred to by its
/// number, 0 being none. A text column of a table holds these numbers.
/// </summary>
public sealed class CPlaythroughTexts
{
	private readonly Dictionary<string, int> _numbers = new(StringComparer.Ordinal);
	private readonly List<string> _texts = new();

	/// <summary>The number of a text, made the first time it is met; 0 for none.</summary>
	public int Of(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return 0;
		}
		if (!_numbers.TryGetValue(text, out int number))
		{
			_texts.Add(text);
			number = _texts.Count;
			_numbers[text] = number;
		}
		return number;
	}

	/// <summary>The number of a text if it is kept, else 0 - for a question, which must not add texts.</summary>
	public int Find(string text) => _numbers.TryGetValue(text, out int number) ? number : 0;

	public string Text(int number) => number <= 0 || number > _texts.Count ? "" : _texts[number - 1];

	public int Count => _texts.Count;

	public void Clear()
	{
		_numbers.Clear();
		_texts.Clear();
	}

	/// <summary>Roughly what the texts hold in memory: each string and its two entries.</summary>
	public long MemoryBytes()
	{
		long bytes = 0;
		foreach (string text in _texts)
		{
			bytes += 32 + 2L * text.Length + 24;
		}
		return bytes;
	}
}
