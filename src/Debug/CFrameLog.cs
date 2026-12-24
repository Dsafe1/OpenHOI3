using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;

namespace OpenHOI3.Debug;

/// <summary>
/// Ours: for <c>--perf=SECONDS</c>, where a frame's time goes - the game's hours, the session's own work each frame and
/// the engine's drawing - written once a second and summed at the end, with the game's days a real minute. The drawing's
/// figures are of an earlier frame, as the engine measures them. A <c>--click=</c> script's <c>perf:name</c> step starts a
/// phase of that name, and at its end the phase's frames are written as a distribution - the median, the 95th and 99th
/// hundredths and the worst - of the frame, the engine's process step, the drawing, the session's sections
/// (<see cref="CFrameSections"/>), the memory allocated and the collections made (docs/performance.md, section 14).
/// </summary>
public sealed class CFrameLog
{
	private readonly double _seconds;
	private readonly Rid _viewport;
	private readonly SceneTree _tree;
	private readonly Stopwatch _wall = Stopwatch.StartNew();
	private readonly Part _second = new();
	private readonly Part _whole = new();
	private double _lastWritten;
	private double _lastFrameAt = -1;
	private string? _phase;
	private readonly List<Sample> _samples = new();
	private long _allocatedBefore = System.GC.GetTotalAllocatedBytes(false);
	private readonly int[] _collectionsBefore = { System.GC.CollectionCount(0), System.GC.CollectionCount(1), System.GC.CollectionCount(2) };

	private double _workFrom = -1;
	private double _work;

	// Prototype for the unpaused measuring: what turned since the last frame, the collector's pauses, every run of hours.
	private bool _dayTurned;
	private bool _monthTurned;
	private System.TimeSpan _pauseBefore = System.GC.GetTotalPauseDuration();
	private readonly List<(double Ms, int Hours, bool Day)> _runs = new();
	private readonly List<double> _lengths = new();
	private readonly List<double> _works = new();
	private readonly List<double> _gcPauses = new();
	private int _hitches;
	private double[] _sectionTotals = System.Array.Empty<double>();
	private double[] _sectionWorst = System.Array.Empty<double>();
	private int[] _sectionCalls = System.Array.Empty<int>();
	private readonly List<double> _drainsBeside = new();
	private double _secondPause;
	private int _secondFull;

	private readonly CGcEventLog _gcEvents;

	public void MarkDay() => _dayTurned = true;
	public void MarkMonth() => _monthTurned = true;

	public CFrameLog(double seconds, Rid viewport, SceneTree tree)
	{
		_seconds = seconds;
		_viewport = viewport;
		_tree = tree;
		GD.Print($"--perf runtime {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}, server GC "
			+ $"{System.Runtime.GCSettings.IsServerGC}, latency {System.Runtime.GCSettings.LatencyMode}, concurrent "
			+ $"{System.AppContext.GetData("System.GC.Concurrent") ?? "(unset)"}, conserve {System.AppContext.GetData("System.GC.ConserveMemory") ?? "(unset)"}, "
			+ $"heap {System.GC.GetGCMemoryInfo().HeapSizeBytes / 1048576} MB, committed {System.GC.GetGCMemoryInfo().TotalCommittedBytes / 1048576} MB, "
			+ $"processors {System.Environment.ProcessorCount}, process {System.Environment.ProcessId}, LOH threshold "
			+ (Content.Memory.CGcSettings.TakesWantedThreshold() ? "the game's, 2 MB" : "not the game's"));
		_gcEvents = new CGcEventLog();
		RenderingServer.ViewportSetMeasureRenderTime(viewport, true);
		CFrameSections.Enabled = true;
		// The frame's length is its work's, not the screen's: a frame shorter than the screen's refresh is measured too.
		DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
		// The main thread's own time on a processor from one process step's start to the next: the frame's work - the
		// input, the nodes' processing, the drawing's submission - without its waits. The engine's own monitor of the
		// process step is the worst of the last second.
		// Its three stretches: the process step, every node's and the engine's own (to the drawing's start); the drawing; and
		// the rest - the input, the messages deferred, the screen's swap.
		tree.ProcessFrame += () =>
		{
			double now = CThreadClock.Milliseconds();
			if (_workFrom >= 0)
			{
				_work = now - _workFrom;
				_stretches = (_drawFrom - _workFrom, _drawTo - _drawFrom, now - _drawTo);
			}
			_workFrom = now;
		};
		RenderingServer.FramePreDraw += () => _drawFrom = CThreadClock.Milliseconds();
		RenderingServer.FramePostDraw += () => _drawTo = CThreadClock.Milliseconds();
	}

	private double _drawFrom;
	private double _drawTo;
	private (double Process, double Draw, double Others) _stretches;

	/// <summary>Whether the time asked for has gone by.</summary>
	public bool IsDone => _wall.Elapsed.TotalSeconds >= _seconds;

	/// <summary>
	/// One frame: its length, the game's share and the session's other work in milliseconds, and the hours run - with what
	/// was read of the game on the hours' own thread after them (<c>CSimulation.AfterHoursBeside</c>).
	/// </summary>
	public void Frame(double delta, double simulation, double session, int hours, double readBeside = 0)
	{
		double renderCpu = RenderingServer.ViewportGetMeasuredRenderTimeCpu(_viewport)
			+ RenderingServer.GetFrameSetupTimeCpu();
		double renderGpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(_viewport);
		double process = _work;
		// The frame's length by the wall clock since the last, not the engine's delta, which it smooths: a frame held a third
		// of a second showed as a tenth.
		double at = _wall.Elapsed.TotalMilliseconds;
		double length = _lastFrameAt < 0 ? delta * 1000 : at - _lastFrameAt;
		_lastFrameAt = at;
		long allocated = System.GC.GetTotalAllocatedBytes(false);
		var sample = new Sample
		{
			Length = length, Process = process, Session = session, RenderCpu = renderCpu, RenderGpu = renderGpu,
			Stretches = _stretches,
			Allocated = allocated - _allocatedBefore,
		};
		(sample.Sections, sample.SectionKilobytes, sample.SectionCalls) = CFrameSections.Take();
		AddToSectionTotals(sample);
		_allocatedBefore = allocated;
		for (int generation = 0; generation < 3; generation++)
		{
			int count = System.GC.CollectionCount(generation);
			sample.Collections[generation] = count - _collectionsBefore[generation];
			_collectionsBefore[generation] = count;
		}
		System.TimeSpan pause = System.GC.GetTotalPauseDuration();
		double pauseMs = (pause - _pauseBefore).TotalMilliseconds;
		_pauseBefore = pause;
		_secondPause += pauseMs;
		_secondFull += sample.Collections[2];
		if (hours > 0)
		{
			_runs.Add((simulation, hours, _dayTurned));
			if (_censusAtStart is null)
			{
				TakeCensus();
			}
		}
		_lengths.Add(length);
		_works.Add(process);
		_gcPauses.Add(pauseMs);
		if (sample.Collections[2] > 0)
		{
			GD.Print("--perf gc2 " + Collection(System.GCKind.FullBlocking) + " | " + Collection(System.GCKind.Background)
				+ $" | latency {System.Runtime.GCSettings.LatencyMode}");
		}
		// One over 25 ms is written too: the budget of opening a window (uilanguage.md, section 19.2).
		if (length > 25 || hours > 0)
		{
			if (length > 50)
			{
				_hitches++;
			}
			var parts = new System.Text.StringBuilder();
			for (int section = 0; section < sample.Sections.Length; section++)
			{
				if (sample.Sections[section] >= 1)
				{
					parts.Append($" [{CFrameSections.Name(section)}] {sample.Sections[section]:0.0}ms/{sample.SectionKilobytes[section]:0}KB");
				}
			}
			GD.Print($"--perf {(length > 50 ? "hitch" : length > 25 ? "slow frame" : "hourframe")} at {at / 1000:0.00}s: {length:0.0} ms, work {process:0.0} (process {_stretches.Process:0.0}, "
				+ $"draw {_stretches.Draw:0.0}, rest {_stretches.Others:0.0}), gc pause {pauseMs:0.0} ms, collections "
				+ $"{sample.Collections[0]}/{sample.Collections[1]}/{sample.Collections[2]}, hours {hours}"
				+ (hours > 0 ? $", read beside {readBeside:0.0} ms" : "")
				+ (_dayTurned ? ", a day turned" : "") + (_monthTurned ? ", a month turned" : "")
				+ $", allocated {sample.Allocated / 1024} KB," + parts);
		}
		_dayTurned = _monthTurned = false;
		if (_phase is not null)
		{
			_samples.Add(sample);
		}
		foreach (Part part in new[] { _second, _whole })
		{
			part.Add(length, simulation, session, renderCpu, renderGpu, hours);
		}
		double now = _wall.Elapsed.TotalSeconds;
		if (_phase is null && now - _lastWritten >= 1)
		{
			// What the engine drew in the last frame, by its own count: what the drawing's CPU time is spent on.
			GD.Print("--perf " + _second.Line(now - _lastWritten) + $"; gc pause {_secondPause:0} ms, full {_secondFull}; " + Drawn() + "; " + Memory());
			_secondPause = 0;
			_secondFull = 0;
			_second.Clear();
			_lastWritten = now;
		}
	}

	/// <summary>
	/// Ends the phase being measured, writing its distribution, and starts one of that name; <c>end</c> starts none. The
	/// next frame is measured from after the writing: its sorting and its walk of every node took a frame some 35 to 75 ms,
	/// with the collection its garbage brought on, which was then counted as the worst frame of the phase begun.
	/// </summary>
	public void Phase(string name)
	{
		if (_phase is not null)
		{
			WritePhase(_phase);
			StartAfterWriting();
		}
		_samples.Clear();
		_phase = name == "end" ? null : name;
	}

	/// <summary>The clocks and the collector's counts taken again, so that what the measuring did - or a script, looking for what to press - is no frame's.</summary>
	public void StartAfterWriting()
	{
		_lastFrameAt = _wall.Elapsed.TotalMilliseconds;
		_workFrom = CThreadClock.Milliseconds();
		_allocatedBefore = System.GC.GetTotalAllocatedBytes(false);
		for (int generation = 0; generation < 3; generation++)
		{
			_collectionsBefore[generation] = System.GC.CollectionCount(generation);
		}
		_pauseBefore = System.GC.GetTotalPauseDuration();
	}

	private void WritePhase(string name)
	{
		if (_samples.Count == 0)
		{
			GD.Print($"--perf phase {name}: no frames");
			return;
		}
		static string Spread(IEnumerable<double> values)
		{
			double[] sorted = values.OrderBy(value => value).ToArray();
			double At(double share) => sorted[System.Math.Min(sorted.Length - 1, (int)(share * sorted.Length))];
			return $"{At(0.5):0.00}/{At(0.95):0.00}/{At(0.99):0.00}/{sorted[^1]:0.00}";
		}
		var line = new System.Text.StringBuilder();
		line.Append($"--perf phase {name}: {_samples.Count} frames; median/p95/p99/worst ms: frame {Spread(_samples.Select(s => s.Length))}")
			.Append($", work {Spread(_samples.Select(s => s.Process))} (process step {Spread(_samples.Select(s => s.Stretches.Process))}")
			.Append($", drawing {Spread(_samples.Select(s => s.Stretches.Draw))}, rest {Spread(_samples.Select(s => s.Stretches.Others))})")
			.Append($", session {Spread(_samples.Select(s => s.Session))}")
			.Append($", draw cpu {Spread(_samples.Select(s => s.RenderCpu))}, gpu {Spread(_samples.Select(s => s.RenderGpu))}");
		for (int section = 0; section < CFrameSections.Count; section++)
		{
			int index = section;
			if (_samples.Any(s => s.Sections.Length > index && s.Sections[index] > 0))
			{
				double kilobytes = _samples.Average(s => s.SectionKilobytes.Length > index ? s.SectionKilobytes[index] : 0);
				double calls = _samples.Average(s => s.SectionCalls.Length > index ? s.SectionCalls[index] : 0);
				line.Append($", [{CFrameSections.Name(section)}] {Spread(_samples.Select(s => s.Sections.Length > index ? s.Sections[index] : 0))} {kilobytes:0.0} KB {calls:0.#} calls");
			}
		}
		line.Append($"; allocated KB a frame {Spread(_samples.Select(s => s.Allocated / 1024.0))}")
			.Append($" ({_samples.Sum(s => s.Allocated) / 1048576.0:0.0} MB in all)")
			.Append($"; collections {_samples.Sum(s => s.Collections[0])}/{_samples.Sum(s => s.Collections[1])}/{_samples.Sum(s => s.Collections[2])}")
			.Append("; " + Drawn())
			.Append("; " + Processing());
		GD.Print(line.ToString());
	}

	/// <summary>
	/// How many nodes the engine calls each frame, by their kind, the most first: every one is a call into the scripts
	/// whether it does anything or not.
	/// </summary>
	private Dictionary<string, int>? _censusAtStart;

	/// <summary>Every node by its parent's name and its own kind: what grows over a run.</summary>
	private Dictionary<string, int> Census()
	{
		var kinds = new Dictionary<string, int>();
		var waiting = new Stack<Node>();
		waiting.Push(_tree.Root);
		while (waiting.Count > 0)
		{
			Node node = waiting.Pop();
			string kind = (node.GetParent()?.Name ?? "") + "/" + node.GetType().Name;
			kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
			foreach (Node child in node.GetChildren(includeInternal: true))
			{
				waiting.Push(child);
			}
		}
		return kinds;
	}

	public void TakeCensus()
	{
		Dictionary<string, int> now = Census();
		if (_censusAtStart is null)
		{
			_censusAtStart = now;
			return;
		}
		Dictionary<string, int> before = _censusAtStart;
		GD.Print("--perf nodes grown: " + string.Join(", ", now.Keys.Union(before.Keys)
			.Select(key => (key, grown: now.GetValueOrDefault(key) - before.GetValueOrDefault(key)))
			.Where(pair => pair.grown != 0).OrderByDescending(pair => System.Math.Abs(pair.grown)).Take(15)
			.Select(pair => $"{pair.key} {pair.grown:+0;-0} (now {now.GetValueOrDefault(pair.key)})")));
	}

	private string Processing()
	{
		var kinds = new Dictionary<string, int>();
		var waiting = new Stack<Node>();
		waiting.Push(_tree.Root);
		int all = 0;
		while (waiting.Count > 0)
		{
			Node node = waiting.Pop();
			if (node.IsProcessing())
			{
				all++;
				string kind = node.GetType().Name;
				kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
			}
			foreach (Node child in node.GetChildren(includeInternal: true))
			{
				waiting.Push(child);
			}
		}
		return $"{all} nodes processed: " + string.Join(", ", kinds.OrderByDescending(pair => pair.Value).Take(6)
			.Select(pair => $"{pair.Key} {pair.Value}"));
	}

	private static string Drawn()
	{
		ulong calls = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
		ulong objects = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame);
		ulong primitives = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
		double nodes = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
		return $"last frame {calls} draw calls, {objects} objects, {primitives} primitives, {nodes:0} nodes";
	}

	/// <summary>
	/// Memory as it stands: the managed heap, the engine's own, its video memory and textures, and its objects and nodes -
	/// what a window's pictures hold.
	/// </summary>
	private static string Memory()
	{
		const double Mb = 1024 * 1024;
		double managed = System.GC.GetTotalMemory(false) / Mb;
		double engine = Performance.GetMonitor(Performance.Monitor.MemoryStatic) / Mb;
		double video = Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / Mb;
		double textures = Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / Mb;
		double objects = Performance.GetMonitor(Performance.Monitor.ObjectCount);
		double nodes = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
		return $"memory: managed {managed:0} MB ({System.GC.CollectionCount(2)} full collections), engine {engine:0} MB, video {video:0} MB (textures {textures:0}), {objects:0} objects, {nodes:0} nodes";
	}

	/// <summary>A frame's named parts added to the run's: each part's milliseconds, its calls and its worst frame.</summary>
	private void AddToSectionTotals(Sample sample)
	{
		int count = sample.Sections.Length;
		if (_sectionTotals.Length < count)
		{
			System.Array.Resize(ref _sectionTotals, count);
			System.Array.Resize(ref _sectionWorst, count);
			System.Array.Resize(ref _sectionCalls, count);
		}
		for (int section = 0; section < count; section++)
		{
			_sectionTotals[section] += sample.Sections[section];
			_sectionWorst[section] = System.Math.Max(_sectionWorst[section], sample.Sections[section]);
			_sectionCalls[section] += sample.SectionCalls[section];
		}
	}

	/// <summary>A drain of the queue run beside the frame and collected (<c>CSimulation.BeginAdvance</c>): its time on the worker.</summary>
	public void DrainCollected(double milliseconds)
	{
		_drainsBeside.Add(milliseconds);
		if (milliseconds >= 50)
		{
			GD.Print($"--perf drain beside at {_wall.Elapsed.TotalSeconds:0.00}s: {milliseconds:0.0} ms on the worker");
		}
	}

	/// <summary>The whole run's sums.</summary>
	public void WriteSummary()
	{
		if (_phase is not null)
		{
			Phase("end");
		}
		GD.Print("--perf in all: " + _whole.Line(_wall.Elapsed.TotalSeconds));
		TakeCensus();
		static string Spread(IEnumerable<double> values)
		{
			double[] sorted = values.OrderBy(value => value).ToArray();
			if (sorted.Length == 0)
			{
				return "-";
			}
			double At(double share) => sorted[System.Math.Min(sorted.Length - 1, (int)(share * sorted.Length))];
			return $"{At(0.5):0.0}/{At(0.95):0.0}/{At(0.99):0.0}/{sorted[^1]:0.0} (n {sorted.Length})";
		}
		GD.Print($"--perf frames median/p95/p99/worst ms: length {Spread(_lengths)}, work {Spread(_works)}, gc pause "
			+ $"{Spread(_gcPauses)}; over 50 ms {_hitches}, over 33 ms {_lengths.Count(l => l > 33)}, over 100 ms {_lengths.Count(l => l > 100)}");
		GD.Print($"--perf runs of hours: plain {Spread(_runs.Where(r => !r.Day).Select(r => r.Ms))}, ms an hour plain "
			+ $"{Spread(_runs.Where(r => !r.Day).Select(r => r.Ms / r.Hours))}, turning a day {Spread(_runs.Where(r => r.Day).Select(r => r.Ms))}, "
			+ $"hours {_runs.Sum(r => r.Hours)}, collector's total pause {System.GC.GetTotalPauseDuration().TotalMilliseconds:0} ms, "
			+ $"allocated {System.GC.GetTotalAllocatedBytes() / 1048576} MB in all, full collections {System.GC.CollectionCount(2)}");
		var sections = new System.Text.StringBuilder();
		for (int section = 0; section < _sectionTotals.Length; section++)
		{
			if (_sectionTotals[section] >= 1)
			{
				sections.Append($" [{CFrameSections.Name(section)}] {_sectionTotals[section]:0} ms, {_sectionCalls[section]} calls, worst frame {_sectionWorst[section]:0.0};");
			}
		}
		GD.Print("--perf the main thread's parts in all:" + sections);
		GD.Print($"--perf drains beside the frame: {Spread(_drainsBeside)}, {_drainsBeside.Sum():0} ms in all on the worker");
	}

	private static string Collection(System.GCKind kind)
	{
		System.GCMemoryInfo info = System.GC.GetGCMemoryInfo(kind);
		if (info.Index == 0)
		{
			return $"{kind}: none";
		}
		string pauses = string.Join("+", info.PauseDurations.ToArray().Select(p => p.TotalMilliseconds.ToString("0.0")));
		return $"{kind} #{info.Index} gen{info.Generation}: pauses {pauses} ms, compacted {info.Compacted}, concurrent {info.Concurrent}, "
			+ $"heap {info.HeapSizeBytes / 1048576} MB, promoted {info.PromotedBytes / 1048576} MB, fragmented {info.FragmentedBytes / 1048576} MB, "
			+ $"committed {info.TotalCommittedBytes / 1048576} MB, pause share {info.PauseTimePercentage:0.0}%";
	}

	private sealed class Sample
	{
		public double Length;
		public double Process;
		public (double Process, double Draw, double Others) Stretches;
		public double Session;
		public double RenderCpu;
		public double RenderGpu;
		public long Allocated;
		public readonly int[] Collections = new int[3];
		public double[] Sections = System.Array.Empty<double>();
		public double[] SectionKilobytes = System.Array.Empty<double>();
		public int[] SectionCalls = System.Array.Empty<int>();
	}

	private sealed class Part
	{
		private int _frames;
		private int _hours;
		private double _frame;
		private double _longest;
		private double _simulation;
		private double _session;
		private double _renderCpu;
		private double _renderGpu;

		public void Add(double frame, double simulation, double session, double renderCpu, double renderGpu, int hours)
		{
			_frames++;
			_hours += hours;
			_frame += frame;
			_longest = System.Math.Max(_longest, frame);
			_simulation += simulation;
			_session += session;
			_renderCpu += renderCpu;
			_renderGpu += renderGpu;
		}

		public void Clear()
		{
			_frames = _hours = 0;
			_frame = _longest = _simulation = _session = _renderCpu = _renderGpu = 0;
		}

		public string Line(double seconds)
		{
			int frames = System.Math.Max(_frames, 1);
			double daysAMinute = seconds > 0 ? _hours / 24.0 / seconds * 60 : 0;
			return $"{_frames / System.Math.Max(seconds, 1e-9):0.0} frames/s, {_hours} hours ({daysAMinute:0.0} days/min), "
				+ $"a frame {_frame / frames:0.0} ms (longest {_longest:0.0}): game {_simulation / frames:0.0}, "
				+ $"session {_session / frames:0.0}, draw cpu {_renderCpu / frames:0.0} gpu {_renderGpu / frames:0.0}";
		}
	}
}
