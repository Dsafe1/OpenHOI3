using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Console;
using OpenHOI3.Interface.Remote;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Events;

namespace OpenHOI3.Remote;

/// <summary>
/// The control link (<c>docs/controllink.md</c>): another program on this machine drives a running game, to try a mod or
/// a change of the engine without a hand at the mouse. There only where the run was started with <see cref="Switch"/>,
/// on the loopback address alone, for whoever knows the token the starter gave in <see cref="TokenVariable"/>.
///
/// A request is one line of JSON and so is its answer, one after another. A thread takes the lines in; everything else
/// is done on the main thread, after the session's own part of a frame, and what reads or changes the game waits for
/// a frame on which no hour runs beside it.
/// </summary>
public partial class CControlLink : Node
{
	/// <summary><c>--control=47800</c>: the port listened on.</summary>
	public const string Switch = "--control=";

	/// <summary><c>--control-parent=1234</c>: the process that started the run, with whose end the game quits.</summary>
	public const string ParentSwitch = "--control-parent=";

	/// <summary>The environment variable of the token, which a command line would show to every other program.</summary>
	public const string TokenVariable = "OPENHOI3_CONTROL_TOKEN";

	private const int LongestLine = 1 << 20;

	private static readonly JsonSerializerOptions Written = new()
	{
		Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
		TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
	};

	/// <summary>Switches that end the run or belong to its start, and so are not taken in a game under way.</summary>
	private static readonly string[] NotTaken =
	{
		"--screenshot=", "--export-video", "--perf", "--control", "--country=", "--load=", "--replay=", "--mod", "--install=",
	};

	private readonly int _port;
	private readonly Func<CSession?> _session;
	private readonly Func<bool> _inMenu;
	private readonly byte[] _token;
	private readonly Process? _parent;
	private readonly ConcurrentQueue<(NetworkStream Stream, string Line)> _asked = new();
	private readonly List<TaskCompletionSource> _frames = new();

	private TcpListener? _listener;
	private volatile bool _closing;
	private bool _answering;
	private double _sinceParent;

	public CControlLink(int port, Func<CSession?> session, Func<bool> inMenu)
	{
		_port = port;
		_session = session;
		_inMenu = inMenu;
		_token = Encoding.UTF8.GetBytes(System.Environment.GetEnvironmentVariable(TokenVariable) ?? "");
		string? parent = CSession.UserArguments().LastOrDefault(argument => argument.StartsWith(ParentSwitch));
		if (parent is not null && int.TryParse(parent[ParentSwitch.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out int id))
		{
			try
			{
				_parent = Process.GetProcessById(id);
			}
			catch (ArgumentException)
			{
				GD.PrintErr($"{ParentSwitch}{id}: there is no such process; the game will not quit by itself.");
			}
		}
		Name = "ControlLink";
		ProcessMode = ProcessModeEnum.Always;
		// After the session, which collects the hours run beside the last frame in its own part of this one.
		ProcessPriority = int.MaxValue;
	}

	/// <summary>For Godot, which makes a node of any class of its own when it reads the scripts.</summary>
	public CControlLink()
		: this(0, () => null, () => false)
	{
	}

	/// <summary>The port of <see cref="Switch"/>, or null in a run nobody means to drive.</summary>
	public static int? Asked()
	{
		string? asked = CSession.UserArguments().LastOrDefault(argument => argument.StartsWith(Switch));
		return asked is not null && int.TryParse(asked[Switch.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out int port)
			&& port is > 0 and < 65536 ? port : null;
	}

	public override void _Ready()
	{
		if (_token.Length < 16)
		{
			GD.PushError($"The control link is not opened: {TokenVariable} holds no token of 16 characters or more.");
			return;
		}
		try
		{
			_listener = new TcpListener(IPAddress.Loopback, _port);
			_listener.Start();
		}
		catch (SocketException failed)
		{
			_listener = null;
			GD.PushError($"The control link is not opened on port {_port}: {failed.Message}");
			return;
		}
		GD.Print($"Control link: listening on 127.0.0.1:{_port}.");
		_ = Task.Run(Accept);
	}

	public override void _ExitTree()
	{
		_closing = true;
		_listener?.Stop();
		_parent?.Dispose();
	}

	public override void _Process(double delta)
	{
		if (_frames.Count > 0)
		{
			TaskCompletionSource[] due = _frames.ToArray();
			_frames.Clear();
			foreach (TaskCompletionSource one in due)
			{
				one.SetResult();
			}
		}
		_sinceParent += delta;
		if (_parent is not null && _sinceParent > 1)
		{
			_sinceParent = 0;
			if (_parent.HasExited)
			{
				GD.Print("Control link: the program that started this run has ended; quitting.");
				GetTree().Quit();
				return;
			}
		}
		if (!_answering && _asked.TryDequeue(out (NetworkStream Stream, string Line) next))
		{
			Answer(next.Stream, next.Line);
		}
	}

	// ----- the connection, on threads of its own -----

	private async Task Accept()
	{
		while (!_closing)
		{
			TcpClient client;
			try
			{
				client = await _listener!.AcceptTcpClientAsync().ConfigureAwait(false);
			}
			catch (Exception failed) when (failed is SocketException or ObjectDisposedException or InvalidOperationException)
			{
				return;
			}
			_ = Task.Run(() => Listen(client));
		}
	}

	/// <summary>One program's lines, the first of them the token: anything else first, and it is let go without an answer.</summary>
	private async Task Listen(TcpClient client)
	{
		using (client)
		{
			try
			{
				client.NoDelay = true;
				NetworkStream stream = client.GetStream();
				var lines = new CLineReader(stream, LongestLine);
				Task<string?> first = lines.Next();
				if (await Task.WhenAny(first, Task.Delay(TimeSpan.FromSeconds(10))).ConfigureAwait(false) != first
					|| await first.ConfigureAwait(false) is not { } token
					|| !CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(token)), SHA256.HashData(_token)))
				{
					GD.Print("Control link: a program without the token was turned away.");
					return;
				}
				Send(stream, new JsonObject { ["ok"] = true, ["result"] = "OpenHOI3" }.ToJsonString(Written));
				while (!_closing && await lines.Next().ConfigureAwait(false) is { } line)
				{
					_asked.Enqueue((stream, line));
				}
			}
			catch (Exception failed) when (failed is IOException or SocketException or ObjectDisposedException)
			{
				// The program is gone, and nothing is owed to it.
			}
		}
	}

	private static void Send(NetworkStream stream, string answer)
	{
		stream.Write(Encoding.UTF8.GetBytes(answer + "\n"));
	}

	// ----- the requests, on the main thread -----

	private async void Answer(NetworkStream stream, string line)
	{
		_answering = true;
		var answer = new JsonObject();
		string written;
		try
		{
			using JsonDocument request = JsonDocument.Parse(line);
			if (request.RootElement.TryGetProperty("id", out JsonElement id))
			{
				answer["id"] = JsonNode.Parse(id.GetRawText());
			}
			answer["result"] = await Do(Text(request.RootElement, "op"), request.RootElement);
			answer["ok"] = true;
			// Written out here, so that an answer that cannot be is told as any other failure and not left out.
			written = answer.ToJsonString(Written);
		}
		catch (Exception failed)
		{
			// Whatever went wrong is the asker's to read; the game goes on.
			answer.Remove("result");
			answer["ok"] = false;
			answer["error"] = failed is ArgumentException or JsonException ? failed.Message : failed.ToString();
			written = answer.ToJsonString(Written);
		}
		finally
		{
			_answering = false;
		}
		try
		{
			Send(stream, written);
		}
		catch (Exception failed) when (failed is IOException or SocketException or ObjectDisposedException)
		{
			GD.Print("Control link: the program left before its answer.");
		}
	}

	private async Task<JsonNode?> Do(string op, JsonElement asked)
	{
		switch (op)
		{
			case "status":
				return await Status();
			case "clock":
				return await Clock(asked);
			case "run":
				return await Run(asked);
			case "switches":
				return await Switches(asked);
			case "console":
			{
				CSession session = await Game();
				CConsoleReply reply = session.RunConsole(Text(asked, "line"));
				return new JsonObject { ["accepted"] = reply.Ok, ["text"] = reply.Text };
			}
			case "click":
				await Play(Text(asked, "script"));
				return await Status();
			case "elements":
				return Elements(asked);
			case "press":
				return await Press(asked);
			case "screenshot":
				return await Screenshot(asked);
			case "read":
			{
				CSession session = await Game();
				string path = Text(asked, "path", "");
				object root = session.State;
				if (path.StartsWith("Player", StringComparison.OrdinalIgnoreCase) && (path.Length == 6 || path[6] is '.' or '['))
				{
					root = session.Player ?? throw new ArgumentException("nobody plays a country in this game");
					path = path[6..];
				}
				return CStateReader.Read(root, path, Number(asked, "depth", 1), Number(asked, "most", 50));
			}
			case "localise":
			{
				CSession session = await Game();
				var texts = new JsonObject();
				foreach (JsonElement key in asked.GetProperty("keys").EnumerateArray())
				{
					texts[key.GetString()!] = session.Localise(key.GetString()!);
				}
				return texts;
			}
			case "commands":
			{
				var lines = new JsonArray();
				foreach (string line in CCommandMaker.List(Text(asked, "find", "")))
				{
					lines.Add((JsonNode?)line);
				}
				return lines;
			}
			case "post":
			{
				CSession session = await Game();
				CCommand command = CCommandMaker.Make(Text(asked, "command"),
					asked.TryGetProperty("with", out JsonElement with) ? with : default, session.State);
				return new JsonObject { ["carriedOut"] = session.PostNow(command) };
			}
			case "answer":
				return await AnswerEvent(asked);
			case "quit":
				GetTree().CreateTimer(0.2).Timeout += () => GetTree().Quit();
				return "quitting";
			default:
				throw new ArgumentException($"'{op}' is nothing the control link does");
		}
	}

	private async Task<JsonNode> Status()
	{
		var status = new JsonObject
		{
			["phase"] = _session() is { } playing ? (playing.HasBegun ? "game" : "loading") : _inMenu() ? "menu" : "loading",
			["process"] = System.Environment.ProcessId,
			["memoryMegabytes"] = System.Environment.WorkingSet >> 20,
			["framesPerSecond"] = Engine.GetFramesPerSecond(),
		};
		Vector2 canvas = GetViewport().GetVisibleRect().Size;
		status["canvas"] = new JsonArray((int)canvas.X, (int)canvas.Y);
		if (_session() is not { HasBegun: true })
		{
			return status;
		}
		CSession session = await Game();
		CGameState state = session.State;
		status["date"] = state.Date.ToString();
		status["hour"] = state.Hour;
		status["player"] = session.Player?.Tag.Value;
		status["paused"] = session.Pace.Paused;
		status["speed"] = session.Pace.Speed;
		status["finished"] = state.GameFinished;
		var open = new JsonArray();
		foreach (COpenEvent waiting in state.OpenEvents.Where(waiting => session.Player is { } player && waiting.Country == player.Tag))
		{
			var options = new JsonArray();
			foreach (Sim.Script.CEventOption option in waiting.Event.Options)
			{
				options.Add((JsonNode?)session.Localise(option.Name));
			}
			open.Add(new JsonObject
			{
				["id"] = waiting.Event.Id, ["title"] = session.Localise(waiting.Event.Title), ["options"] = options,
			});
		}
		status["openEvents"] = open;
		return status;
	}

	private async Task<JsonNode> Clock(JsonElement asked)
	{
		CSession session = await Game();
		if (asked.TryGetProperty("speed", out JsonElement speed))
		{
			session.Pace.ChangeSpeed(speed.GetInt32() - session.Pace.Speed);
		}
		if (asked.TryGetProperty("paused", out JsonElement paused) && paused.GetBoolean() != session.Pace.Paused)
		{
			session.Pace.TogglePause();
		}
		return await Status();
	}

	/// <summary>
	/// Lets hours go by with the clock stopped, a few to a frame, for as many seconds as given at the most: whoever asks
	/// for a year asks again for what is left, and can see in between how far it has come.
	/// </summary>
	private async Task<JsonNode> Run(JsonElement asked)
	{
		CSession session = await Game();
		session.Pace.Pause();
		int hours = Number(asked, "hours", 24), done = 0;
		double seconds = Number(asked, "seconds", 20);
		bool untilEvent = asked.TryGetProperty("untilEvent", out JsonElement until) && until.GetBoolean();
		string stopped = "done";
		long from = session.State.TotalHours;
		var clock = Stopwatch.StartNew();
		while (done < hours)
		{
			if (clock.Elapsed.TotalSeconds > seconds)
			{
				stopped = "time";
				break;
			}
			session = await Game();
			var frame = Stopwatch.StartNew();
			do
			{
				if (!session.RunOneHour() || session.State.GameFinished)
				{
					stopped = "the game's end";
					break;
				}
				done++;
				if (untilEvent && session.State.OpenEvents.Any(waiting =>
					session.Player is { } player && waiting.Country == player.Tag && waiting.OpenedHour > from))
				{
					stopped = "event";
					break;
				}
			}
			while (done < hours && frame.ElapsedMilliseconds < 30);
			if (stopped != "done")
			{
				break;
			}
		}
		JsonNode status = await Status();
		status["hoursRun"] = done;
		status["stoppedBy"] = stopped;
		return status;
	}

	private async Task<JsonNode> Switches(JsonElement asked)
	{
		CSession session = await Game();
		string[] switches = asked.GetProperty("switches").EnumerateArray().Select(one => one.GetString() ?? "").ToArray();
		if (switches.FirstOrDefault(one => !one.StartsWith("--") || NotTaken.Any(one.StartsWith)) is { } refused)
		{
			throw new ArgumentException($"'{refused}' is not taken in a game under way");
		}
		await session.RunSwitches(switches);
		return await Status();
	}

	private async Task<JsonNode> AnswerEvent(JsonElement asked)
	{
		CSession session = await Game();
		int id = Number(asked, "event", 0), option = Number(asked, "option", 0);
		COpenEvent waiting = session.State.OpenEvents.FirstOrDefault(open =>
				open.Event.Id == id && session.Player is { } player && open.Country == player.Tag)
			?? throw new ArgumentException($"no event {id} waits for the player's answer");
		if (option < 0 || option >= waiting.Event.Options.Count)
		{
			throw new ArgumentException($"event {id} has {waiting.Event.Options.Count} options, counted from 0");
		}
		return new JsonObject { ["carriedOut"] = session.PostNow(new CSelectEventOptionCommand(waiting.Event, waiting.Scope, option)) };
	}

	// ----- the interface -----

	/// <summary>The clicks of a <c>--click=</c> script, in the game or on the main menu.</summary>
	private async Task Play(string script)
	{
		if (_session() is { HasBegun: true })
		{
			await (await Game()).Click(script);
			return;
		}
		await new Debug.CClickScript(GetParent()).Run(script);
	}

	/// <summary>The elements shown whose name or text holds what is looked for, as the interface files name them.</summary>
	private JsonNode Elements(JsonElement asked)
	{
		string find = Text(asked, "find", "");
		int most = Number(asked, "most", 100);
		List<CGuiObject> found = Shown().Where(element => Matches(element, find)).ToList();
		var list = new JsonArray();
		foreach (CGuiObject element in found.Take(most))
		{
			list.Add(Describe(element));
		}
		return new JsonObject { ["count"] = found.Count, ["elements"] = list };
	}

	/// <summary>
	/// Clicks the middle of an element found by its name - and its text or its place among those found, where several are
	/// called the same - with the mouse's own events, and says what took them: another element lying over it, it may be.
	/// </summary>
	private async Task<JsonNode> Press(JsonElement asked)
	{
		string name = Text(asked, "name"), text = Text(asked, "text", "");
		List<CGuiObject> found = Shown().Where(element => string.Equals(element.GuiType.Name, name, StringComparison.OrdinalIgnoreCase)
			&& (text.Length == 0 || TextOf(element).Contains(text, StringComparison.OrdinalIgnoreCase))).ToList();
		int index = Number(asked, "index", 0);
		if (index < 0 || index >= found.Count)
		{
			throw new ArgumentException(found.Count == 0 ? $"no element shown is called '{name}'" + (text.Length > 0 ? $" and says '{text}'" : "")
				: $"{found.Count} elements are called '{name}', counted from 0");
		}
		// A button may take no click for a moment - an event's options as its window opens - or at all: waited for, then told.
		var locked = Stopwatch.StartNew();
		while (IsOff(found[index]))
		{
			if (locked.Elapsed.TotalSeconds > 3)
			{
				throw new ArgumentException($"'{name}' takes no click: it is " + (found[index].IsGreyed ? "greyed" : "switched off"));
			}
			await Frame();
			if (!IsInstanceValid(found[index]) || !found[index].IsVisibleInTree())
			{
				throw new ArgumentException($"'{name}' was put away before it could be pressed");
			}
		}
		JsonObject pressed = Describe(found[index]);
		Vector2 at = Box(found[index]).GetCenter();
		if (!GetViewport().GetVisibleRect().HasPoint(at))
		{
			throw new ArgumentException($"'{name}' lies off the screen, at {at}");
		}
		string point = string.Create(CultureInfo.InvariantCulture, $"{at.X:0.#},{at.Y:0.#}");
		await Play("m" + point);
		string? took = Hovered();
		bool right = asked.TryGetProperty("right", out JsonElement button) && button.GetBoolean();
		await Play((right ? "r" : "") + point);
		await Frame();
		return new JsonObject { ["pressed"] = pressed, ["underMouse"] = took };
	}

	private async Task<JsonNode> Screenshot(JsonElement asked)
	{
		string path = Text(asked, "path");
		for (int frame = 0; frame < Number(asked, "frames", 8); frame++)
		{
			await Frame();
		}
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		Image image = GetViewport().GetTexture().GetImage();
		Vector2 canvas = GetViewport().GetVisibleRect().Size;
		if (asked.TryGetProperty("region", out JsonElement region) && region.ValueKind == JsonValueKind.Array)
		{
			// In points of the canvas, as the clicks are: x, y, width, height.
			float[] of = region.EnumerateArray().Select(one => one.GetSingle()).ToArray();
			var ratio = new Vector2(image.GetWidth() / canvas.X, image.GetHeight() / canvas.Y);
			var box = new Rect2I((Vector2I)(new Vector2(of[0], of[1]) * ratio), (Vector2I)(new Vector2(of[2], of[3]) * ratio));
			box = box.Intersection(new Rect2I(0, 0, image.GetWidth(), image.GetHeight()));
			if (!box.HasArea())
			{
				throw new ArgumentException("the region lies off the screen");
			}
			image = image.GetRegion(box);
		}
		int width = Number(asked, "width", 0);
		if (width > 0 && width < image.GetWidth())
		{
			image.Resize(width, Math.Max(1, image.GetHeight() * width / image.GetWidth()), Image.Interpolation.Lanczos);
		}
		Error error = path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ? image.SaveJpg(path, 0.9f) : image.SavePng(path);
		if (error != Error.Ok)
		{
			throw new ArgumentException($"could not write {path}: {error}");
		}
		return new JsonObject
		{
			["path"] = path, ["size"] = new JsonArray(image.GetWidth(), image.GetHeight()),
			["canvas"] = new JsonArray((int)canvas.X, (int)canvas.Y),
		};
	}

	private IEnumerable<CGuiObject> Shown()
	{
		var shown = new List<CGuiObject>();
		Walk(GetTree().Root, shown);
		return shown;
	}

	private static void Walk(Node node, List<CGuiObject> into)
	{
		if (node is CanvasItem { Visible: false } or CanvasLayer { Visible: false })
		{
			return;
		}
		if (node is CGuiObject { GuiType: not null } element)
		{
			into.Add(element);
		}
		foreach (Node child in node.GetChildren())
		{
			Walk(child, into);
		}
	}

	private static bool Matches(CGuiObject element, string find) =>
		find.Length == 0 || element.GuiType.Name.Contains(find, StringComparison.OrdinalIgnoreCase)
			|| TextOf(element).Contains(find, StringComparison.OrdinalIgnoreCase);

	private static JsonObject Describe(CGuiObject element)
	{
		Rect2 box = Box(element);
		var described = new JsonObject
		{
			["name"] = element.GuiType.Name,
			["kind"] = element.GuiType.Keyword,
			["within"] = Within(element),
			["box"] = new JsonArray((int)box.Position.X, (int)box.Position.Y, (int)box.Size.X, (int)box.Size.Y),
			["file"] = $"{element.GuiType.File}:{element.GuiType.Line}",
		};
		if (TextOf(element) is { Length: > 0 } text)
		{
			described["text"] = text;
		}
		if (element.IsGreyed)
		{
			described["greyed"] = true;
		}
		if (IsOff(element))
		{
			described["takesNoClick"] = true;
		}
		return described;
	}

	private static bool IsOff(CGuiObject element) => element is CGuiButton button && (button.Disabled || button.IsGreyed);

	private static string TextOf(CGuiObject element) => element switch
	{
		CGuiTextBox box => box.Text ?? "",
		CGuiButton button => button.CaptionText ?? "",
		_ => "",
	};

	/// <summary>The names of the elements it lies in, the outermost first.</summary>
	private static string Within(CGuiObject element)
	{
		var names = new List<string>();
		for (Node? node = element.GetParent(); node is not null; node = node.GetParent())
		{
			if (node is CGuiObject { GuiType: not null } holder)
			{
				names.Insert(0, holder.GuiType.Name);
			}
		}
		return string.Join("/", names);
	}

	/// <summary>Where it lies on the canvas, whose points the clicks are given in.</summary>
	private static Rect2 Box(CGuiObject element) => element.GetGlobalTransformWithCanvas() * new Rect2(Vector2.Zero, element.Size);

	private string? Hovered()
	{
		for (Node? node = GetViewport().GuiGetHoveredControl(); node is not null; node = node.GetParent())
		{
			if (node is CGuiObject { GuiType: not null } element)
			{
				return element.GuiType.Name;
			}
		}
		return null;
	}

	// ----- waiting -----

	/// <summary>The next frame, at this node's part of it: after the session's, on the main thread.</summary>
	private Task Frame()
	{
		var next = new TaskCompletionSource();
		_frames.Add(next);
		return next.Task;
	}

	/// <summary>The game, on a frame where no hour runs beside it and it may be read and changed.</summary>
	private async Task<CSession> Game()
	{
		await Frame();
		while (_session() is { HasBegun: true, GameBusy: true })
		{
			await Frame();
		}
		return _session() is { HasBegun: true } session ? session : throw new ArgumentException("no game is under way yet");
	}

	// ----- what a request holds -----

	private static string Text(JsonElement asked, string name, string? otherwise = null) =>
		asked.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString()!
			: otherwise ?? throw new ArgumentException($"'{name}' is missing");

	private static int Number(JsonElement asked, string name, int otherwise) =>
		asked.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : otherwise;
}
