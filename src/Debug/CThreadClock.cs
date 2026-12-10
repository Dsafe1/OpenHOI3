using System.Runtime.InteropServices;

namespace OpenHOI3.Debug;

/// <summary>
/// Ours, for <c>--perf=</c>: the calling thread's own time on a processor, in milliseconds - what it worked, its waits
/// left out. Linux's thread clock; elsewhere the wall clock stands in.
/// </summary>
public static class CThreadClock
{
	private const int ThreadCpuTime = 3;                       // CLOCK_THREAD_CPUTIME_ID

	[StructLayout(LayoutKind.Sequential)]
	private struct TimeSpec
	{
		public long Seconds;
		public long Nanoseconds;
	}

	[DllImport("libc", EntryPoint = "clock_gettime")]
	private static extern int ClockGetTime(int clock, out TimeSpec time);

	/// <summary>The thread's time so far.</summary>
	public static double Milliseconds()
	{
		if (System.OperatingSystem.IsLinux() && ClockGetTime(ThreadCpuTime, out TimeSpec time) == 0)
		{
			return time.Seconds * 1000.0 + time.Nanoseconds / 1_000_000.0;
		}
		return System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
	}
}
