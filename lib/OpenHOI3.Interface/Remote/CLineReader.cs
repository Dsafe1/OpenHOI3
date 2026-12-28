using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace OpenHOI3.Interface.Remote;

/// <summary>
/// The lines another program sends, each ended by a line feed, and none longer than is allowed: what a
/// <see cref="StreamReader"/> gives without that bound, so that nobody fills the memory with a line that never ends.
/// </summary>
public sealed class CLineReader
{
	private readonly Stream _from;
	private readonly int _longest;
	private readonly byte[] _read = new byte[4096];
	private int _at;
	private int _held;

	public CLineReader(Stream from, int longest)
	{
		_from = from;
		_longest = longest;
	}

	/// <summary>The next line without its end, or null where there is none: the stream ended, whatever it left unended.</summary>
	public async Task<string?> Next()
	{
		using var line = new MemoryStream();
		while (true)
		{
			if (_at == _held)
			{
				_at = 0;
				_held = await _from.ReadAsync(_read).ConfigureAwait(false);
				if (_held == 0)
				{
					return null;
				}
			}
			int end = Array.IndexOf(_read, (byte)'\n', _at, _held - _at);
			int until = end < 0 ? _held : end;
			line.Write(_read, _at, until - _at);
			_at = end < 0 ? _held : end + 1;
			if (line.Length > _longest)
			{
				throw new IOException($"a line of more than {_longest} bytes");
			}
			if (end >= 0)
			{
				return Encoding.UTF8.GetString(line.GetBuffer(), 0, (int)line.Length).TrimEnd('\r');
			}
		}
	}
}
