using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;

namespace OpenHOI3.Interface.Console;

/// <summary>
/// The lines typed into the console, which the up and down arrows go through, kept from game to game in
/// <c>console_history.txt</c> in the player's folder as the original keeps them. See <c>docs/mechanics/console.md</c>,
/// section 1.
/// </summary>
public sealed class CConsoleHistory
{
	public const string FileName = "console_history.txt";

	/// <summary>A line typed once the history holds more than this takes the oldest away [exe].</summary>
	private const int Most = 100;

	private readonly List<string> _lines = new();
	private readonly string? _path;

	/// <summary>How many lines back the arrows stand, nought the last one typed; -1 before the first Up.</summary>
	private int _back = -1;

	private bool _warned;

	/// <param name="path">The file the lines are kept in, or none where nothing is to be written.</param>
	public CConsoleHistory(string? path = null)
	{
		_path = path;
		Read();
	}

	/// <summary>The lines, the oldest first.</summary>
	public IReadOnlyList<string> Lines => _lines;

	/// <summary>A line typed: the last of the history and of the file, the arrows back before the first Up.</summary>
	public void Add(string line)
	{
		_lines.Add(line);
		// One line goes and no more, so a longer file read whole stays as long as it was [exe].
		if (_lines.Count > Most)
		{
			_lines.RemoveAt(0);
		}
		_back = -1;
		Write(line);
	}

	/// <summary>The lines of the session before in the place of what the file held.</summary>
	public void Replace(IEnumerable<string> lines)
	{
		string[] kept = lines.ToArray();
		_lines.Clear();
		_lines.AddRange(kept);
		_back = -1;
	}

	/// <summary>Up: the line before, or none at the oldest, where the box stays as it is.</summary>
	public string? Older()
	{
		if (_back >= _lines.Count - 1)
		{
			return null;
		}
		_back++;
		return _lines[^(_back + 1)];
	}

	/// <summary>Down: the line after, an empty one past the newest, and none where no Up went before.</summary>
	public string? Newer()
	{
		if (_back < 0)
		{
			return null;
		}
		_back--;
		return _back < 0 ? "" : _lines[^(_back + 1)];
	}

	private void Read()
	{
		if (_path is null || !File.Exists(_path))
		{
			return;
		}
		try
		{
			foreach (string line in Encoding.Latin1.GetString(File.ReadAllBytes(_path)).Split('\n'))
			{
				if (line.Trim() is { Length: > 0 } typed)
				{
					_lines.Add(typed);
				}
			}
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			Warn($"Could not read '{_path}': {e.Message}");
		}
	}

	private void Write(string line)
	{
		if (_path is null)
		{
			return;
		}
		try
		{
			if (Path.GetDirectoryName(_path) is { Length: > 0 } folder)
			{
				Directory.CreateDirectory(folder);
			}
			// Shared, as two games may be running from one player's folder.
			using var file = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
			file.Write(Encoding.Latin1.GetBytes(line + "\r\n"));
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			Warn($"Could not write '{_path}': {e.Message}");
		}
	}

	/// <summary>Said once: a folder that cannot be written would be told of at every line.</summary>
	private void Warn(string message)
	{
		if (!_warned)
		{
			_warned = true;
			CDiagnostics.Warn(message);
		}
	}
}
