using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Memory;

namespace OpenHOI3.Debug;

/// <summary>
/// What the log says of the machine and of the program's memory, and the memory report
/// (<c>docs/mechanics/logs.md</c>, sections 6 and 7): two lines at the start - the machine, and the graphics card with
/// the driver the engine draws through - then a memory line whenever <see cref="CMemoryWatch"/> owes one, looked at
/// every ten seconds of real time, the game paused or not; and a report in a file of its own when a mod's page asks
/// for one or the memory first reaches a level no game should. All of it is about the program and none about a game:
/// nothing here reads or changes one.
/// </summary>
public partial class CMemoryLog : Node
{
	/// <summary>The one there is, once <see cref="Install"/> has made it.</summary>
	public static CMemoryLog? Instance { get; private set; }

	/// <summary>How often the memory is looked at, in milliseconds of real time.</summary>
	private const ulong SampleMs = 10_000;

	/// <summary>How many of the minutes before a report it lists, a line each.</summary>
	private const int MinutesKept = 180;

	private readonly CMemoryWatch _watch = new();
	private readonly Queue<(DateTime At, CMemoryFigures Figures)> _minutes = new();
	private ulong _sampledAt;
	private ulong _minuteAt;
	private bool _sampled;

	/// <summary>Where a report is written: the player's folder's logs, set as soon as the install is known.</summary>
	public string? Folder { get; set; }

	/// <summary>Says the machine and the graphics in the log, and begins to watch the memory: once, at the start.</summary>
	public static void Install(Node parent)
	{
		if (Instance is not null)
		{
			return;
		}
		GD.Print(MachineLine());
		GD.Print(GraphicsLine());
		Instance = new CMemoryLog { Name = "MemoryLog", ProcessMode = ProcessModeEnum.Always };
		parent.AddChild(Instance);
	}

	public override void _Process(double delta)
	{
		ulong now = Time.GetTicksMsec();
		if (_sampled && now - _sampledAt < SampleMs)
		{
			return;
		}
		_sampled = true;
		_sampledAt = now;
		CMemoryFigures figures = Figures();
		if (_minutes.Count == 0 || now - _minuteAt >= 60_000)
		{
			_minuteAt = now;
			_minutes.Enqueue((DateTime.Now, figures));
			while (_minutes.Count > MinutesKept)
			{
				_minutes.Dequeue();
			}
		}
		if (_watch.LineDue((long)now, figures.Private))
		{
			GD.Print(figures.ToString());
		}
		if (_watch.ReportDue(figures.Private))
		{
			WriteReport(Plain($"Written by itself: the process's own memory reached {figures.Private / (1024 * 1024):#,0} MB."));
		}
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	/// <summary>The process's and the collector's figures with the engine's own beside them.</summary>
	public static CMemoryFigures Figures()
	{
		return CProcessMemory.Read() with
		{
			Video = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed),
			Textures = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed),
			Buffers = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.BufferMemUsed),
			Objects = (long)Performance.GetMonitor(Performance.Monitor.ObjectCount),
			Resources = (long)Performance.GetMonitor(Performance.Monitor.ObjectResourceCount),
			Nodes = (long)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
		};
	}

	/// <summary>
	/// A report written now into the logs folder, and its path; null where there is no folder yet or the file could not
	/// be written. The log says where it went.
	/// </summary>
	public string? WriteReport(string why)
	{
		if (Folder is not { } folder)
		{
			return null;
		}
		var started = System.Diagnostics.Stopwatch.StartNew();
		CMemoryFigures figures = Figures();
		var more = new List<CMemoryReportSection>
		{
			new("The most and the largest", Top()?.Lines() ?? new[] { NoList }),
			new("The machine", new[] { MachineLine(), GraphicsLine() }),
			new("The minutes before", History()),
			new("The engine's objects the program's code holds, by class", Held<GodotObject>()),
			new("The engine's other values it holds, by class", HeldValues()),
			new("The nodes in the tree, by class", TreeNodes()),
			new("The textures", TextureLines()),
			new("The Lua states", LuaLines()),
		};
		DateTime now = DateTime.Now;
		string text = CMemoryReport.Text(now, why, figures, CProcessMemory.CollectorLines(), CMemoryMapReader.Read(), more);
		string? path = CMemoryReport.Write(folder, now, text, CDiagnostics.Warn);
		if (path is not null)
		{
			GD.Print($"Memory report written to {path} in {started.ElapsedMilliseconds} ms.");
		}
		return path;
	}

	/// <summary>
	/// The classes there are most of among the engine's objects the program's code holds, and the largest single objects
	/// whose size can be told - images, textures, meshes (<see cref="CMemoryObjects"/>) and the Lua states - gathered
	/// now; null where the binding's list of the objects cannot be read. It walks every object held, some tens of
	/// milliseconds of a game's, so it is for a press and a report, not for every frame.
	/// </summary>
	public static CMemoryTop? Top()
	{
		if (Holding<GodotObject>() is not { } held)
		{
			return null;
		}
		List<CMemoryObject> sized = CMemoryObjects.Sized(held);
		IReadOnlyList<(long Bytes, int Held)> states = Lua.Native.CLuaStates.Figures();
		for (int index = 0; index < states.Count; index++)
		{
			sized.Add(new CMemoryObject($"Lua state {index + 1} of {states.Count}, in the order they were made", states[index].Bytes, About: false));
		}
		return CMemoryTop.Of(held.Select(one => one.GetType().FullName ?? one.GetType().Name), sized);
	}

	/// <summary>The system, the processor and the machine's memory.</summary>
	private static string MachineLine()
	{
		long physical = OS.GetMemoryInfo().TryGetValue("physical", out Variant bytes) ? bytes.AsInt64() : 0;
		string system = OS.GetName() + " " + OS.GetVersionAlias();
		if (OS.GetDistributionName() is { Length: > 0 } distribution && distribution != OS.GetName())
		{
			system = distribution + " " + OS.GetVersion();
		}
		return $"Machine: {system}; {OS.GetProcessorName().Trim()}, {OS.GetProcessorCount()} threads; "
			+ $"{(physical / (1024.0 * 1024 * 1024)).ToString("0.#", CultureInfo.InvariantCulture)} GB of memory.";
	}

	/// <summary>The graphics card, what kind it is, its driver, and the driver and the way the engine draws through.</summary>
	private static string GraphicsLine()
	{
		if (DisplayServer.GetName() == "headless")
		{
			return "Graphics: none, the engine runs with no screen.";
		}
		string kind = RenderingServer.GetVideoAdapterType() switch
		{
			RenderingDevice.DeviceType.IntegratedGpu => "integrated",
			RenderingDevice.DeviceType.DiscreteGpu => "a card of its own",
			RenderingDevice.DeviceType.VirtualGpu => "virtual",
			RenderingDevice.DeviceType.Cpu => "drawn by the processor",
			_ => "of no known kind",
		};
		string[] driver = OS.GetVideoAdapterDriverInfo();
		string driverText = driver.Length >= 2 && driver[1].Length > 0 ? $"driver {driver[1]}" : "driver not told";
		return $"Graphics: {RenderingServer.GetVideoAdapterName()} ({RenderingServer.GetVideoAdapterVendor()}, {kind}), {driverText}; "
			+ $"drawn through {RenderingServer.GetCurrentRenderingDriverName()} {RenderingServer.GetVideoAdapterApiVersion()}, "
			+ $"{RenderingServer.GetCurrentRenderingMethod()}.";
	}

	/// <summary>A line for each minute kept, the oldest first: when, and the figures that move.</summary>
	private List<string> History()
	{
		const long Mb = 1024 * 1024;
		var lines = new List<string> { "time      own MB  resident  collector's heap  video" };
		foreach ((DateTime at, CMemoryFigures figures) in _minutes)
		{
			lines.Add(Plain($"{at:HH:mm:ss} {figures.Private / Mb,8:#,0} {figures.Resident / Mb,9:#,0} {figures.Managed / Mb,17:#,0} {figures.Video / Mb,6:#,0}"));
		}
		return lines;
	}

	/// <summary>Every node in the tree, the engine's own inner ones too, counted by class.</summary>
	private List<string> TreeNodes()
	{
		var names = new List<string>();
		var open = new Stack<Node>();
		open.Push(GetTree().Root);
		while (open.Count > 0)
		{
			Node node = open.Pop();
			names.Add(node.GetType().FullName ?? node.GetClass());
			foreach (Node child in node.GetChildren(includeInternal: true))
			{
				open.Push(child);
			}
		}
		return CMemoryReport.Counted(names, "nodes").ToList();
	}

	/// <summary>
	/// Each Lua state the program has open - the game's, those the AI runs side by side, the screens' - in the order
	/// they were made: the memory its own collector counts as in use and the objects of the game's its scripts hold.
	/// </summary>
	private static List<string> LuaLines()
	{
		IReadOnlyList<(long Bytes, int Held)> states = Lua.Native.CLuaStates.Figures();
		var lines = new List<string>
		{
			Plain($"{states.Count} states holding {states.Sum(s => s.Bytes) / (1024.0 * 1024):#,0.0} MB"),
		};
		foreach ((long bytes, int held) in states)
		{
			lines.Add(Plain($"  {bytes / (1024.0 * 1024),9:#,0.0} MB, {held:#,0} objects held"));
		}
		return lines;
	}

	/// <summary>
	/// The engine's objects, or its other values, that the program's code holds a wrapper of: every node, resource and
	/// other object made or met from C#, alive until its wrapper is let go of and the runtime has finalised it. Read
	/// from the binding's own list of them, which it keeps to free them at its end - a list it offers nobody, so found
	/// by its shape; null where a later binding keeps it otherwise.
	/// </summary>
	private static List<T>? Holding<T>() where T : class
	{
		if (Tracked<T>() is not { } held)
		{
			return null;
		}
		var alive = new List<T>();
		// Walked as it stands, with no copy of its keys made first: a game that leaks holds tens of millions.
		foreach (KeyValuePair<WeakReference<T>, byte> one in held)
		{
			if (one.Key.TryGetTarget(out T? target))
			{
				alive.Add(target);
			}
		}
		return alive;
	}

	/// <summary>The binding's own list of what it holds of a kind, found by its shape; null where it keeps none such.</summary>
	private static ConcurrentDictionary<WeakReference<T>, byte>? Tracked<T>() where T : class
	{
		try
		{
			Type? tracker = typeof(GodotObject).Assembly.GetType("Godot.DisposablesTracker");
			foreach (FieldInfo field in tracker?.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
				?? Array.Empty<FieldInfo>())
			{
				if (field.GetValue(null) is ConcurrentDictionary<WeakReference<T>, byte> held)
				{
					return held;
				}
			}
		}
		catch (Exception e) when (e is FieldAccessException or MemberAccessException or NotSupportedException or TargetException)
		{
			// Said as missing by the caller.
		}
		return null;
	}

	/// <summary>How many of the names held are read for their texts, and how many of the commonest texts are listed.</summary>
	private const int NamesRead = 200_000, NameTextsListed = 20;

	/// <summary>
	/// The binding's values that are no objects - names, arrays, dictionaries - counted by class as they are walked, none
	/// gathered: a game that leaks them holds tens of millions, and a list of them would be gigabytes of its own. Of the
	/// names (<see cref="StringName"/>), the first <see cref="NamesRead"/> met are read, and the texts most of them have
	/// are listed: a name is made wherever a text is handed to the engine as a name - a signal's, a shader's parameter,
	/// a node's - so what the names say tells which call makes them.
	/// </summary>
	private static IReadOnlyList<string> HeldValues()
	{
		if (Tracked<IDisposable>() is not { } held)
		{
			return new[] { NoList };
		}
		var classes = new Dictionary<Type, int>();
		var texts = new Dictionary<string, int>(StringComparer.Ordinal);
		int read = 0;
		foreach (KeyValuePair<WeakReference<IDisposable>, byte> one in held)
		{
			if (!one.Key.TryGetTarget(out IDisposable? target))
			{
				continue;
			}
			Type type = target.GetType();
			classes[type] = classes.GetValueOrDefault(type) + 1;
			if (target is StringName name && read < NamesRead)
			{
				read++;
				string text = name.ToString();
				text = text.Length > 60 ? text[..60] + "..." : text;
				texts[text] = texts.GetValueOrDefault(text) + 1;
			}
		}
		var lines = new List<string>(CMemoryReport.Counted(
			classes.Select(counted => (counted.Key.FullName ?? counted.Key.Name, counted.Value)), "held"));
		if (read > 0)
		{
			lines.Add("");
			lines.Add(Plain($"What {read:#,0} of the names say, the {NameTextsListed} texts most of them have, of {texts.Count:#,0}:"));
			foreach ((string text, int count) in texts.OrderByDescending(t => t.Value).ThenBy(t => t.Key, StringComparer.Ordinal)
				.Take(NameTextsListed).Select(t => (t.Key, t.Value)))
			{
				lines.Add(Plain($"  {count,9:#,0}  '{text}'"));
			}
		}
		return lines;
	}

	/// <summary>A line with its figures written the same on every machine, whatever its own way with them.</summary>
	private static string Plain(FormattableString line) => FormattableString.Invariant(line);

	private const string NoList = "The binding keeps no list of them that could be read.";

	/// <summary>Those held, counted by class.</summary>
	private static IReadOnlyList<string> Held<T>() where T : class
	{
		return Holding<T>() is { } held
			? CMemoryReport.Counted(held.Select(h => h.GetType().FullName ?? h.GetType().Name), "held")
			: new[] { NoList };
	}

	/// <summary>How many of the sizes of texture are listed.</summary>
	private const int TextureSizesListed = 30;

	/// <summary>
	/// The textures the program's code holds, by class and size, those with the most pixels in all first. The renderer's
	/// own list of what each holds in bytes is not offered to a program, so pixels are counted: a texture of four bytes
	/// a pixel holds four megabytes a million of them, a compressed one a quarter of that or less.
	/// </summary>
	private static IReadOnlyList<string> TextureLines()
	{
		if (Holding<GodotObject>() is not { } held)
		{
			return new[] { NoList };
		}
		var sizes = new Dictionary<string, (int Count, long Pixels)>(StringComparer.Ordinal);
		int count = 0;
		long all = 0;
		foreach (GodotObject one in held)
		{
			if (one is not Texture2D texture || !IsInstanceValid(texture))
			{
				continue;
			}
			int width = texture.GetWidth(), height = texture.GetHeight();
			string size = $"{width} x {height} {texture.GetType().Name}";
			(int Count, long Pixels) before = sizes.GetValueOrDefault(size);
			sizes[size] = (before.Count + 1, before.Pixels + (long)width * height);
			count++;
			all += (long)width * height;
		}
		var lines = new List<string>
		{
			Plain($"{count:#,0} textures of {all / 1e6:#,0.0} million pixels in all"),
		};
		foreach ((string size, (int Count, long Pixels) of) in sizes.OrderByDescending(s => s.Value.Pixels)
			.ThenBy(s => s.Key, StringComparer.Ordinal).Take(TextureSizesListed))
		{
			lines.Add(Plain($"  {of.Pixels / 1e6,9:#,0.0} million pixels  {of.Count,7:#,0} of {size}"));
		}
		if (sizes.Count > TextureSizesListed)
		{
			lines.Add(Plain($"  and {sizes.Count - TextureSizesListed:#,0} more sizes"));
		}
		return lines;
	}
}
