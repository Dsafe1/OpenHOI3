using System;
using System.Buffers;
using System.IO;
using System.Text;

namespace OpenHOI3.Content.Clausewitz;

/// <summary>
/// The text format's tokens, read one at a time from a text or from a stream of its Latin-1 bytes through a buffer of
/// some thousands of characters, so a file is never held whole - neither its bytes, nor its text, nor a list of its
/// tokens (<c>docs/mechanics/clausewitz.md</c>, section 1; <c>docs/performance.md</c>, section 10). A word or a quoted
/// text is read as the reader before it read one, character for character, wherever a buffer's end falls in it.
///
/// <para>
/// <b>What a token's text is made into.</b> A word of up to <see cref="SharedTo"/> characters - every key, and most
/// values, of which a save repeats a few thousand millions of times - is one string for all its repeats in the file,
/// kept in a table that forgets a word when another falls in its place. A bare word longer than <see cref="BytesFrom"/>
/// characters - a save's base64 - is kept as its Latin-1 bytes. Anything else is a string of its own.
/// </para>
/// </summary>
internal sealed class ClausewitzTokenizer : IDisposable
{
	internal enum EKind
	{
		Word,
		Equals,
		OpenBrace,
		CloseBrace,
	}

	/// <summary>A token: its kind, its text - a string, or a long bare word's bytes - whether it was quoted and its line.</summary>
	internal readonly record struct CToken(EKind Kind, object Text, bool Quoted, int Line);

	/// <summary>A bare word longer than this many characters is kept as its bytes (<see cref="ClausewitzNode.TryGetValueBytes"/>).</summary>
	public const int BytesFrom = 1024;

	/// <summary>A word of up to this many characters is shared with its repeats in the file.</summary>
	private const int SharedTo = 32;

	/// <summary>The largest scratch taken from the shared pool and given back to it.</summary>
	private const int PooledTo = 1 << 16;

	/// <summary>The characters read from the source at a time.</summary>
	internal const int ChunkChars = 1 << 16;

	/// <summary>Whether a character below 256 ends a bare word: white space as <see cref="char.IsWhiteSpace(char)"/> has it, or one of <c>= { } #</c>.</summary>
	private static readonly bool[] Stops = MakeStops(space: false);

	/// <summary>Whether a character below 256 is white space, as <see cref="char.IsWhiteSpace(char)"/> has it.</summary>
	private static readonly bool[] Spaces = MakeStops(space: true);

	private readonly string? _text;
	private int _textAt;
	private readonly int _chunk;
	private readonly Stream? _stream;
	private readonly byte[]? _bytes;
	private char[] _buffer;
	private int _pos;
	private int _end;
	private bool _ended;
	private char[] _scratch;
	private int _scratchLength;
	private readonly string?[] _shared;
	private int _line = 1;
	private bool _hasPeek;
	private bool _peekFound;
	private CToken _peek;

	/// <param name="chunk">The characters read at a time: <see cref="ChunkChars"/>, or fewer where a test makes every token cross a buffer's end.</param>
	internal ClausewitzTokenizer(string text, int chunk = ChunkChars)
	{
		_text = text;
		_chunk = Math.Max(1, Math.Min(chunk, text.Length));
		_buffer = ArrayPool<char>.Shared.Rent(_chunk);
		_scratch = ArrayPool<char>.Shared.Rent(256);
		_shared = new string?[SharedSlots(text.Length)];
	}

	/// <param name="length">The stream's length in bytes where it is known, which sizes the table of shared words; -1 where not.</param>
	/// <param name="chunk">As for a text.</param>
	internal ClausewitzTokenizer(Stream stream, long length, int chunk = ChunkChars)
	{
		_stream = stream;
		_chunk = length >= 0 ? (int)Math.Max(1, Math.Min(chunk, length)) : chunk;
		_bytes = ArrayPool<byte>.Shared.Rent(_chunk);
		_buffer = ArrayPool<char>.Shared.Rent(_chunk);
		_scratch = ArrayPool<char>.Shared.Rent(256);
		_shared = new string?[SharedSlots(length >= 0 ? length : 1 << 16)];
	}

	/// <summary>Whether a token follows, and the next taken.</summary>
	public bool Next(out CToken token)
	{
		if (_hasPeek)
		{
			_hasPeek = false;
			token = _peek;
			return _peekFound;
		}
		return Read(out token);
	}

	/// <summary>Whether a token follows, and its kind, leaving it to be taken.</summary>
	public bool Peek(out EKind kind)
	{
		if (!_hasPeek)
		{
			_peekFound = Read(out _peek);
			_hasPeek = true;
		}
		kind = _peek.Kind;
		return _peekFound;
	}

	public void Dispose()
	{
		ArrayPool<char>.Shared.Return(_buffer);
		ReturnScratch();
		if (_bytes is not null)
		{
			ArrayPool<byte>.Shared.Return(_bytes);
		}
		_buffer = _scratch = Array.Empty<char>();
	}

	private bool Read(out CToken token)
	{
		if (!SkipToToken())
		{
			token = default;
			return false;
		}
		char c = _buffer[_pos];
		switch (c)
		{
			case '=':
				_pos++;
				token = new CToken(EKind.Equals, "=", false, _line);
				return true;
			case '{':
				_pos++;
				token = new CToken(EKind.OpenBrace, "{", false, _line);
				return true;
			case '}':
				_pos++;
				token = new CToken(EKind.CloseBrace, "}", false, _line);
				return true;
			case '"':
				token = Quoted();
				return true;
		}
		token = Word();
		return true;
	}

	/// <summary>Passes over white space and comments - a comment to its line's end, not past it - counting the lines; false at the text's end.</summary>
	private bool SkipToToken()
	{
		while (true)
		{
			if (_pos == _end && !Fill())
			{
				return false;
			}
			char c = _buffer[_pos];
			if (c == '#')
			{
				while (true)
				{
					int at = _buffer.AsSpan(_pos, _end - _pos).IndexOf('\n');
					if (at >= 0)
					{
						_pos += at;
						break;
					}
					_pos = _end;
					if (!Fill())
					{
						return false;
					}
				}
				continue;
			}
			if (c < 256 ? Spaces[c] : char.IsWhiteSpace(c))
			{
				if (c == '\n')
				{
					_line++;
				}
				_pos++;
				continue;
			}
			return true;
		}
	}

	/// <summary>
	/// A quoted text, its quotes off. The files escape path separators as <c>"gfx\\interface\\x.dds"</c> - and here and
	/// there forget to, writing <c>"gfx\mapitems\\x.tga"</c>. Both name a file that is there, so a backslash on its own is a
	/// backslash too and only a doubled one, or one before a quote, is an escape. One with no closing quote runs to the
	/// text's end.
	/// </summary>
	private CToken Quoted()
	{
		int line = _line;
		_pos++;
		_scratchLength = 0;
		while (true)
		{
			if (_pos == _end && !Fill())
			{
				break;
			}
			char c = _buffer[_pos];
			if (c == '"')
			{
				_pos++;
				break;
			}
			if (c == '\n')
			{
				_line++;
			}
			_pos++;
			if (c == '\\')
			{
				if (_pos == _end && !Fill())
				{
					Append('\\');
					break;
				}
				char after = _buffer[_pos];
				if (after == '\\' || after == '"')
				{
					Append(after);
					_pos++;
					continue;
				}
			}
			Append(c);
		}
		return new CToken(EKind.Word, Text(_scratch.AsSpan(0, _scratchLength), quoted: true), true, line);
	}

	/// <summary>A bare word: everything up to white space, <c>=</c>, a brace or <c>#</c>.</summary>
	private CToken Word()
	{
		int line = _line;
		int start = _pos;
		int i = _pos;
		bool spilled = false;
		while (true)
		{
			while (i < _end && !StopsWord(_buffer[i]))
			{
				i++;
			}
			if (i < _end)
			{
				break;
			}
			// The buffer's end falls in the word: what is read of it waits in the scratch while more is read.
			if (!spilled)
			{
				_scratchLength = 0;
				spilled = true;
			}
			Append(_buffer.AsSpan(start, i - start));
			bool more = Fill();
			start = i = 0;
			if (!more)
			{
				break;
			}
		}
		_pos = i;
		if (!spilled)
		{
			return new CToken(EKind.Word, Text(_buffer.AsSpan(start, i - start), quoted: false), false, line);
		}
		Append(_buffer.AsSpan(start, i - start));
		return new CToken(EKind.Word, Text(_scratch.AsSpan(0, _scratchLength), quoted: false), false, line);
	}

	private static bool StopsWord(char c)
	{
		return c < 256 ? Stops[c] : char.IsWhiteSpace(c);
	}

	/// <summary>A token's text as it is kept: shared where short, bytes where a long bare word, otherwise a string of its own.</summary>
	private object Text(ReadOnlySpan<char> text, bool quoted)
	{
		if (text.Length <= SharedTo)
		{
			return Shared(text);
		}
		if (!quoted && text.Length > BytesFrom && text.IndexOfAnyExceptInRange('\0', '\u00ff') < 0)
		{
			var bytes = new byte[text.Length];
			Encoding.Latin1.GetBytes(text, bytes);
			return bytes;
		}
		return new string(text);
	}

	/// <summary>The text's one string in this file: the one its table slot holds where that is the same text, otherwise a new one put there.</summary>
	private string Shared(ReadOnlySpan<char> text)
	{
		uint hash = 2166136261;
		foreach (char c in text)
		{
			hash = (hash ^ c) * 16777619;
		}
		ref string? slot = ref _shared[hash & (uint)(_shared.Length - 1)];
		if (slot is not null && text.SequenceEqual(slot))
		{
			return slot;
		}
		return slot = new string(text);
	}

	private void Append(char c)
	{
		if (_scratchLength == _scratch.Length)
		{
			Grow(1);
		}
		_scratch[_scratchLength++] = c;
	}

	private void Append(ReadOnlySpan<char> text)
	{
		if (_scratchLength + text.Length > _scratch.Length)
		{
			Grow(text.Length);
		}
		text.CopyTo(_scratch.AsSpan(_scratchLength));
		_scratchLength += text.Length;
	}

	/// <summary>
	/// A larger scratch: from the shared pool up to <see cref="PooledTo"/> characters, a plain array beyond - a save's longest
	/// base64 words run to millions, and the pool would keep an array of theirs for as long as the program runs.
	/// </summary>
	private void Grow(int more)
	{
		int size = Math.Max(_scratch.Length * 2, _scratchLength + more);
		char[] grown = size <= PooledTo ? ArrayPool<char>.Shared.Rent(size) : new char[size];
		_scratch.AsSpan(0, _scratchLength).CopyTo(grown);
		ReturnScratch();
		_scratch = grown;
	}

	private void ReturnScratch()
	{
		if (_scratch.Length <= PooledTo)
		{
			ArrayPool<char>.Shared.Return(_scratch);
		}
	}

	/// <summary>Reads the next characters into the buffer, from its start; false, and an empty buffer, at the source's end.</summary>
	private bool Fill()
	{
		_pos = 0;
		_end = 0;
		if (_ended)
		{
			return false;
		}
		int read;
		if (_text is not null)
		{
			read = Math.Min(_chunk, _text.Length - _textAt);
			_text.AsSpan(_textAt, read).CopyTo(_buffer);
			_textAt += read;
		}
		else
		{
			int bytes = _stream!.Read(_bytes!, 0, _chunk);
			read = Encoding.Latin1.GetChars(_bytes!, 0, bytes, _buffer, 0);
		}
		if (read == 0)
		{
			_ended = true;
			return false;
		}
		_end = read;
		return true;
	}

	/// <summary>The table of shared words for a text of so many characters: a slot for every 64, from 256 to 262,144, a power of two.</summary>
	private static int SharedSlots(long length)
	{
		long wanted = Math.Clamp(length / 64, 256, 1 << 18);
		int slots = 256;
		while (slots < wanted)
		{
			slots <<= 1;
		}
		return slots;
	}

	private static bool[] MakeStops(bool space)
	{
		var table = new bool[256];
		for (int c = 0; c < 256; c++)
		{
			table[c] = char.IsWhiteSpace((char)c) || (!space && (c == '=' || c == '{' || c == '}' || c == '#'));
		}
		return table;
	}
}
