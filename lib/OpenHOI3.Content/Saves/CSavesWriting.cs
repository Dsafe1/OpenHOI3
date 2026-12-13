using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The client's saves written to their files on a thread of their own once their text is made
/// (<see cref="CSaveWriter.Make"/>) and the game let go on, one after another in the order they were handed over - an
/// autosave's files shifted along before the next autosave's are (<c>docs/mechanics/savegame.md</c>, section 11). A
/// writing reads nothing of the game. What one could not do is kept for the frame's thread to say, as the original logs
/// it; nothing is said from the writing's own thread.
/// </summary>
public sealed class CSavesWriting
{
	private readonly object _lock = new();

	/// <summary>The last writing handed over; each waits for the one before.</summary>
	private Task _last = Task.CompletedTask;

	private readonly ConcurrentQueue<string> _failures = new();

	/// <summary>A writing handed over, to run once those before it are done; <paramref name="where"/> names it in a failure.</summary>
	public void Add(string where, Action write)
	{
		lock (_lock)
		{
			_last = _last.ContinueWith(_ => Run(where, write), TaskScheduler.Default);
		}
	}

	/// <summary>A save that could not be made, kept to be said as a writing's failure is.</summary>
	public void Failed(string where, Exception failed)
	{
		_failures.Enqueue(Line(where, failed));
	}

	/// <summary>Whether a writing handed over is not yet done.</summary>
	public bool Busy
	{
		get
		{
			lock (_lock)
			{
				return !_last.IsCompleted;
			}
		}
	}

	/// <summary>Waits for every writing handed over: before the program or the game is let go.</summary>
	public void Wait()
	{
		Task last;
		lock (_lock)
		{
			last = _last;
		}
		last.Wait();
	}

	/// <summary>The next failure to say, the oldest first, or none.</summary>
	public bool TryTakeFailure(out string line)
	{
		return _failures.TryDequeue(out line!);
	}

	private void Run(string where, Action write)
	{
		try
		{
			write();
		}
		catch (Exception failed)
		{
			_failures.Enqueue(Line(where, failed));
		}
	}

	/// <summary>The original's line for a file it could not write; what is no failure of the file system says what it was.</summary>
	private static string Line(string where, Exception failed)
	{
		return failed is System.IO.IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
			? $"Failed to write save file {where}: {failed.Message}"
			: $"Failed to write save file {where}: {failed}";
	}
}
