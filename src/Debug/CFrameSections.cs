using System.Collections.Generic;
using System.Diagnostics;

namespace OpenHOI3.Debug;

/// <summary>
/// Ours: named parts of a frame's work on the main thread, timed for <c>--perf=</c>'s phases (<see cref="CFrameLog"/>) -
/// the map's layers, the counters, the HUD, the interface's elements - with how often each ran and the memory each
/// allocates. A part is registered once by name; <see cref="Start"/> and <see cref="Stop"/> around its work add its
/// milliseconds, a call and its kilobytes to the frame's. Off, as it is unless <c>--perf=</c> is given, a start costs a
/// test and a stop nothing. The main thread's alone: a worker's time is not a frame's.
/// </summary>
public static class CFrameSections
{
	private static readonly List<string> Names = new();
	private static double[] _milliseconds = new double[16];
	private static double[] _kilobytes = new double[16];
	private static int[] _calls = new int[16];

	/// <summary>Whether the parts are timed: <c>--perf=</c> turns it on.</summary>
	public static bool Enabled { get; set; }

	/// <summary>How many parts are registered.</summary>
	public static int Count => Names.Count;

	/// <summary>The name of a part.</summary>
	public static string Name(int section) => Names[section];

	/// <summary>A part of that name, registered the first time it is asked for.</summary>
	public static int Register(string name)
	{
		int at = Names.IndexOf(name);
		if (at >= 0)
		{
			return at;
		}
		Names.Add(name);
		if (Names.Count > _milliseconds.Length)
		{
			System.Array.Resize(ref _milliseconds, _milliseconds.Length * 2);
			System.Array.Resize(ref _kilobytes, _kilobytes.Length * 2);
			System.Array.Resize(ref _calls, _calls.Length * 2);
		}
		return Names.Count - 1;
	}

	/// <summary>Where a part starts: the time and the thread's allocations, or nothing when nothing is timed.</summary>
	public static (long Time, long Bytes) Start()
	{
		return Enabled ? (Stopwatch.GetTimestamp(), System.GC.GetAllocatedBytesForCurrentThread()) : default;
	}

	/// <summary>Adds the time and the allocations since <paramref name="start"/>, and a call, to the part's.</summary>
	public static void Stop(int section, (long Time, long Bytes) start)
	{
		if (start.Time != 0)
		{
			_milliseconds[section] += Stopwatch.GetElapsedTime(start.Time).TotalMilliseconds;
			_kilobytes[section] += (System.GC.GetAllocatedBytesForCurrentThread() - start.Bytes) / 1024.0;
			_calls[section]++;
		}
	}

	/// <summary>The frame's milliseconds, kilobytes and calls of each part, the count started again.</summary>
	public static (double[] Milliseconds, double[] Kilobytes, int[] Calls) Take()
	{
		double[] time = new double[Names.Count];
		double[] memory = new double[Names.Count];
		int[] calls = new int[Names.Count];
		System.Array.Copy(_milliseconds, time, time.Length);
		System.Array.Copy(_kilobytes, memory, memory.Length);
		System.Array.Copy(_calls, calls, calls.Length);
		System.Array.Clear(_milliseconds);
		System.Array.Clear(_kilobytes);
		System.Array.Clear(_calls);
		return (time, memory, calls);
	}
}
