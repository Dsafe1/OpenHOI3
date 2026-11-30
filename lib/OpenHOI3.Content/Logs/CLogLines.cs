using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Logs;

/// <summary>
/// Ours: the last lines of everything logged, kept in memory for a page that shows them (<c>docs/mechanics/logs.md</c>,
/// section 5) - the run's log and the validation log in one, each line numbered and marked by its kind. The client
/// hands it every line its two logs are given, from the program's start; a reader asks for the lines after the last
/// one it has, so that following the log costs only what is new. When it is full the oldest go. Lines are logged from
/// any thread, so it locks. Nothing of a game is in it.
/// </summary>
public sealed class CLogLines
{
	/// <summary>How many lines are kept unless told otherwise.</summary>
	public const int DefaultCapacity = 100000;

	private readonly object _lock = new();
	private readonly CLogLine?[] _ring;
	private long _last;

	public CLogLines(int capacity = DefaultCapacity)
	{
		_ring = new CLogLine?[Math.Max(1, capacity)];
	}

	/// <summary>The program's own, which its logs write into.</summary>
	public static CLogLines Instance { get; } = new();

	/// <summary>How many lines it keeps at most.</summary>
	public int Capacity => _ring.Length;

	/// <summary>The number of the last line logged; nought before the first.</summary>
	public long Last
	{
		get
		{
			lock (_lock)
			{
				return _last;
			}
		}
	}

	/// <summary>The number of the oldest line still kept; one more than <see cref="Last"/> where none is.</summary>
	public long First
	{
		get
		{
			lock (_lock)
			{
				return FirstKept();
			}
		}
	}

	/// <summary>Keeps a line, stamped now, and answers its number.</summary>
	public long Add(ELogKind kind, string text)
	{
		return Add(kind, text, DateTime.Now);
	}

	/// <summary>Keeps a line stamped at a time, and answers its number.</summary>
	public long Add(ELogKind kind, string text, DateTime time)
	{
		lock (_lock)
		{
			_last++;
			_ring[_last % _ring.Length] = new CLogLine(_last, time, kind, text);
			return _last;
		}
	}

	/// <summary>
	/// The lines after a number, the oldest first - those still kept: a reader that has fallen behind by more than the
	/// capacity is given what is left. At most <paramref name="most"/> of them, the oldest of what is asked for.
	/// </summary>
	public List<CLogLine> After(long number, int most = int.MaxValue)
	{
		return After(number, most, out _, out _);
	}

	/// <summary>As <see cref="After(long, int)"/>, with the oldest line kept and the last logged as they were then.</summary>
	public List<CLogLine> After(long number, int most, out long first, out long last)
	{
		lock (_lock)
		{
			first = FirstKept();
			last = _last;
			var lines = new List<CLogLine>();
			for (long at = Math.Max(number + 1, FirstKept()); at <= _last && lines.Count < most; at++)
			{
				lines.Add(_ring[at % _ring.Length]!);
			}
			return lines;
		}
	}

	private long FirstKept()
	{
		return Math.Max(1, _last - _ring.Length + 1);
	}
}
