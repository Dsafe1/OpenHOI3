using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OpenHOI3.Content;

/// <summary>
/// Every localisation table read as one text, each followed by a line break where it does not end in one, as the original
/// joins them before reading any (reversing/findings/FINDINGS-localisation.md, section 1); with where each file and each
/// line starts, for the reports, which name a file and a line.
/// </summary>
internal sealed class CTableBuffer
{
	private readonly StringBuilder _text = new();
	private readonly List<(int Start, string File)> _files = new();
	private int[] _lineStarts = Array.Empty<int>();

	public void Append(string absolutePath, Action<string> warn)
	{
		string text;
		try
		{
			text = Encoding.Latin1.GetString(File.ReadAllBytes(absolutePath));
		}
		catch (IOException e)
		{
			warn($"Could not read localisation '{absolutePath}': {e.Message}");
			return;
		}
		_files.Add((_text.Length, absolutePath));
		_text.Append(text);
		if (text.Length == 0 || text[^1] != '\n')
		{
			_text.Append('\n');
		}
	}

	/// <summary>The joined text, once every table is in it.</summary>
	public string Seal()
	{
		string text = _text.ToString();
		var starts = new List<int> { 0 };
		for (int i = 0; i < text.Length; i++)
		{
			if (text[i] == '\n')
			{
				starts.Add(i + 1);
			}
		}
		_lineStarts = starts.ToArray();
		return text;
	}

	/// <summary><c>file:line</c> of a place in the joined text, the line counted from one in its own file.</summary>
	public string Place(int at)
	{
		(string file, int line) = Where(at);
		return $"{file}:{line}";
	}

	/// <summary>A report of a place in the joined text, as a compiler names its file and line.</summary>
	public string Located(int at, string what)
	{
		(string file, int line) = Where(at);
		return CDiagnostics.Located(file, line, what);
	}

	private (string File, int Line) Where(int at)
	{
		int index = _files.Count - 1;
		while (index > 0 && _files[index].Start > at)
		{
			index--;
		}
		if (index < 0)
		{
			return ("", 0);
		}
		return (_files[index].File, LineOf(at) - LineOf(_files[index].Start) + 1);
	}

	private int LineOf(int at)
	{
		int found = Array.BinarySearch(_lineStarts, at);
		return found >= 0 ? found : ~found - 1;
	}
}
