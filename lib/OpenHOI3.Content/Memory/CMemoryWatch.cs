namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: when the log is owed a memory line and when a report is owed by itself (<c>docs/mechanics/logs.md</c>, sections
/// 6 and 7). A line every five minutes of real time, and at once when the process's own memory stands a gigabyte or
/// more from the last line's - so a run that holds steady writes twelve lines an hour and one that climbs writes its
/// climb. A report the first time the process's own memory reaches twelve gigabytes, which no game played so far has
/// come near, and again at each eight more: once a level, however often the memory falls back under it and returns.
/// It keeps no clock of its own: the caller says the time.
/// </summary>
public sealed class CMemoryWatch
{
	private const long Gb = 1024L * 1024 * 1024;

	/// <summary>The longest between two lines, in milliseconds of real time.</summary>
	public const long LineEveryMs = 5 * 60 * 1000;

	/// <summary>How far from the last line's figure the process's own memory brings a line at once.</summary>
	public const long LineAtChange = Gb;

	/// <summary>The process's own memory a report is first written at by itself, and how much more brings each next.</summary>
	public const long FirstReportAt = 12 * Gb, ReportStep = 8 * Gb;

	private long? _lineAtMs;
	private long _linePrivate;
	private long _nextReport = FirstReportAt;

	/// <summary>Whether a line is owed now, at this figure; answering yes takes it as written.</summary>
	public bool LineDue(long nowMs, long privateBytes)
	{
		if (_lineAtMs is { } last && nowMs - last < LineEveryMs && System.Math.Abs(privateBytes - _linePrivate) < LineAtChange)
		{
			return false;
		}
		_lineAtMs = nowMs;
		_linePrivate = privateBytes;
		return true;
	}

	/// <summary>Whether a report is owed by itself at this figure; answering yes takes it as written.</summary>
	public bool ReportDue(long privateBytes)
	{
		if (privateBytes < _nextReport)
		{
			return false;
		}
		while (_nextReport <= privateBytes)
		{
			_nextReport += ReportStep;
		}
		return true;
	}
}
