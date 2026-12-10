using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using Godot;

namespace OpenHOI3.Debug;

/// <summary>
/// Prototype for measuring the clock running: the runtime's own collection events, heard in the process - every full
/// collection's start and end, and every wait of a thread that allocates a large object while a background collection
/// runs (the runtime's BGC allocation wait), with its thread and how long it waited.
/// </summary>
public sealed class CGcEventLog : EventListener
{
	private readonly Stopwatch _clock = Stopwatch.StartNew();
	private readonly Dictionary<int, double> _waitFrom = new();
	private double _gen2From = -1;
	private readonly object _lock = new();
	public static int MainThread;

	protected override void OnEventSourceCreated(EventSource source)
	{
		if (source.Name == "Microsoft-Windows-DotNETRuntime")
		{
			// The GC keyword, at the informational level.
			EnableEvents(source, EventLevel.Informational, (EventKeywords)0x1);
		}
	}

	protected override void OnEventWritten(EventWrittenEventArgs e)
	{
		string name = e.EventName ?? "";
		double now = _clock.Elapsed.TotalMilliseconds;
		int thread = System.Environment.CurrentManagedThreadId;
		lock (_lock)
		{
			if (name.StartsWith("GCStart") && Field(e, "Depth") == "2")
			{
				_gen2From = now;
				GD.Print($"--gc gen2 start at {now / 1000:0.00}s, type {Field(e, "Type")}, reason {Field(e, "Reason")}");
			}
			else if (name.StartsWith("GCEnd") && Field(e, "Depth") == "2" && _gen2From >= 0)
			{
				GD.Print($"--gc gen2 end at {now / 1000:0.00}s after {now - _gen2From:0} ms");
				_gen2From = -1;
			}
			else if (name.Contains("AllocWaitBegin"))
			{
				_waitFrom[e.OSThreadId == 0 ? thread : (int)e.OSThreadId] = now;
			}
			else if (name.Contains("AllocWaitEnd"))
			{
				int key = e.OSThreadId == 0 ? thread : (int)e.OSThreadId;
				if (_waitFrom.Remove(key, out double from))
				{
					GD.Print($"--gc alloc wait at {from / 1000:0.00}s: {now - from:0.0} ms, os thread {key}, reason {Field(e, "Reason")}");
				}
			}
		}
	}

	private static string Field(EventWrittenEventArgs e, string name)
	{
		if (e.PayloadNames is null || e.Payload is null)
		{
			return "?";
		}
		int at = e.PayloadNames.IndexOf(name);
		return at >= 0 ? e.Payload[at]?.ToString() ?? "" : "?";
	}
}
