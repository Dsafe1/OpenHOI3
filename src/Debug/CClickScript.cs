using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace OpenHOI3.Debug;

/// <summary>
/// The clicks, keys and waits of <c>--click=</c>, played into a node's viewport as a hand would make them: the session's and
/// the front end's. What an <c>h48</c> lets go by is the host's to run, an hour at a time.
/// </summary>
public sealed class CClickScript
{
	private readonly Node _host;
	private readonly System.Func<bool> _runHour;
	private readonly System.Action<string>? _save;
	private readonly System.Action<string>? _perf;
	private readonly System.Action<string>? _look;
	private readonly System.Action<string>? _event;

	/// <param name="runHour">Runs one hour, answering whether the game may go on; null where there is no game.</param>
	/// <param name="save">Saves the game under a name; null where there is no game.</param>
	/// <param name="perf">Starts a phase of <c>--perf=</c>'s measuring under a name; null where nothing is measured.</param>
	/// <param name="look">Puts a declared interface's theme or density in force, <c>theme=name</c> or a density's name; null where there is none.</param>
	/// <param name="fire">Fires an event as <c>--event=</c> does; null where there is no game.</param>
	public CClickScript(Node host, System.Func<bool>? runHour = null, System.Action<string>? save = null,
		System.Action<string>? perf = null, System.Action<string>? look = null, System.Action<string>? fire = null)
	{
		_event = fire;
		_host = host;
		_runHour = runHour ?? (() => false);
		_save = save;
		_perf = perf;
		_look = look;
	}

	/// <summary>
	/// Told once a name has been looked for, for what measures the frames to leave the looking out: it goes through every node there
	/// is, some 20 ms and 10 MB, which was counted with the press as the worst frame of what the press brought up.
	/// </summary>
	public System.Action? Aimed { get; init; }

	/// <summary>
	/// Whether the game the steps act on is being loaded in another's place - a playback gone back to a save, or on into its
	/// next recording: the next step, or the hours left of an <c>h48</c>, wait until it is there.
	/// </summary>
	public System.Func<bool>? Waits { get; init; }

	/// <summary>
	/// Clicks the left mouse button at each of some points of the 1920 x 1080 canvas, in
	/// turn, as a hand would: the pointer moves there, the button goes down and comes up.
	/// The clicks go in at the same door as real ones, so what would stop a real click
	/// stops these.
	/// </summary>
	public async System.Threading.Tasks.Task Run(string points)
	{
		foreach (string written in points.Split(';', System.StringSplitOptions.RemoveEmptyEntries))
		{
			string entry = written;
			await Loaded();
			if (!_host.IsInsideTree())
			{
				return;
			}
			// press:window/button presses the button of that name as a click of it would, wherever it stands; click: and rclick:
			// click the middle of whatever has the name, dclick: clicks it twice as fast as a player's double click, and over: only
			// moves the pointer there (CClickAims).
			if (Aim(entry) is var (how, name) && how.Length > 0)
			{
				await Frames(2);
				(Control Control, Vector2 Middle)? found = CClickAims.Find(_host, name);
				Aimed?.Invoke();
				if (found is not var (aim, middle))
				{
					continue;
				}
				if (how == "press" && aim is Gui.CGuiButton button)
				{
					if (!button.PressFrom())
					{
						GD.Print($"--click: '{name}' is off.");
					}
					await Frames(2);
					continue;
				}
				if (how == "dclick")
				{
					await DoubleClick(middle);
					continue;
				}
				entry = (how switch { "rclick" => "r", "over" => "m", _ => "" })
					+ string.Create(CultureInfo.InvariantCulture, $"{middle.X:0.#},{middle.Y:0.#}");
			}
			// size:1024x768 makes the window of the screen that large, as a player would by its edge.
			if (entry.StartsWith("size:", System.StringComparison.Ordinal))
			{
				string[] sides = entry["size:".Length..].Split('x');
				var size = new Vector2I(int.Parse(sides[0], CultureInfo.InvariantCulture), int.Parse(sides[1], CultureInfo.InvariantCulture));
				_host.GetTree().Root.Size = size;                 // the engine's own window, which tells what follows its size
				var sizing = System.Diagnostics.Stopwatch.StartNew();
				while (sizing.Elapsed.TotalSeconds < 2 && _host.GetTree().Root.Size != size)
				{
					await Frames(1);
				}
				if (_host.GetTree().Root.Size != size)
				{
					GD.Print($"--click: the window is {_host.GetTree().Root.Size}, not the {size} asked for.");
				}
				await Frames(3);
				continue;
			}
			// shot:/folder/name.png saves what is on screen there.
			if (entry.StartsWith("shot:", System.StringComparison.Ordinal))
			{
				await _host.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
				string file = entry["shot:".Length..];
				System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
				_host.GetTree().Root.GetTexture().GetImage().SavePng(file);
				continue;
			}
			// film:/folder/name,1.2,0.03 takes a picture of the screen every so many seconds for so many, while the steps go on (CFilm).
			if (entry.StartsWith("film:", System.StringComparison.Ordinal))
			{
				CFilm.Begin(_host, entry["film:".Length..]);
				continue;
			}
			// save:name is not a click either: it saves the game under that name, as --save= does, at this place in
			// the script - after what the clicks before it did.
			if (entry.StartsWith("save:", System.StringComparison.Ordinal))
			{
				_save?.Invoke(entry["save:".Length..]);
				await Frames(2);
				continue;
			}
			// memory writes a memory report at this place in the script, as --memory-report does at the start
			// (docs/mechanics/logs.md, section 7): after a wait, what a game left standing has come to hold.
			if (entry == "memory")
			{
				CMemoryLog.Instance?.WriteReport("Asked for by a --click script.");
				continue;
			}
			// perf:name starts a phase of --perf='s measuring under that name, the last one written; perf:end ends the
			// last and quits (CFrameLog).
			if (entry.StartsWith("perf:", System.StringComparison.Ordinal))
			{
				_perf?.Invoke(entry["perf:".Length..]);
				continue;
			}
			// drawn:path writes what every element shows, where and by what picture: two of a run, before and after a change of theme, are compared.
			if (entry.StartsWith("drawn:", System.StringComparison.Ordinal))
			{
				CDrawnLog.Write(_host.GetTree().Root, entry["drawn:".Length..]);
				continue;
			}
			// look:compact puts a density of the declared interface's in force, look:theme=name a theme.
			if (entry.StartsWith("look:", System.StringComparison.Ordinal))
			{
				_look?.Invoke(entry["look:".Length..]);
				continue;
			}
			// event:2602 fires an event for the player as --event= does: a window coming up in the middle of a script.
			if (entry.StartsWith("event:", System.StringComparison.Ordinal))
			{
				_event?.Invoke(entry["event:".Length..]);
				continue;
			}
			// offer:GER has that country offer the player a non-aggression pact: an icon waiting under the top bar; offer:GER:trade metal
			// for money, and any other kind by its name in EOfferKind.
			// battle:land brings up the first battle of that kind; select:name selects the player's unit of that name.
			if (entry.StartsWith("offer:", System.StringComparison.Ordinal) || entry.StartsWith("battle:", System.StringComparison.Ordinal)
				|| entry.StartsWith("select:", System.StringComparison.Ordinal))
			{
				_event?.Invoke(entry);
				continue;
			}
			// counter:Name clicks a unit's counter where it is drawn in that frame, on its way or not, scounter:Name with Shift held.
			if (entry.StartsWith("counter:", System.StringComparison.Ordinal) || entry.StartsWith("scounter:", System.StringComparison.Ordinal))
			{
				if (Map.CMapView.Shown?.CounterOnScreen(entry[(entry.IndexOf(':') + 1)..]) is not { } drawn)
				{
					GD.Print($"--click: no counter in view for {entry}");
					continue;
				}
				foreach (bool down in new[] { true, false })
				{
					_host.GetViewport().PushInput(new InputEventMouseButton
					{
						ButtonIndex = MouseButton.Left, Pressed = down, Position = drawn, GlobalPosition = drawn, ShiftPressed = entry[0] == 's',
					}, true);
				}
				GD.Print($"--click: {entry} at {drawn}");
				await Frames(1);
				continue;
			}
			// who says in the log what the pointer stands on - the control that would take a press there, and all it stands in.
			if (entry == "who")
			{
				await Frames(2);
				Control? under = Ui.CUiLeanPane.Under(_host.GetViewport());
				GD.Print($"--click who: {(under is null ? "nothing" : $"{under.GetType().Name} {under.GetPath()} at {under.GetGlobalRect()}")}");
				continue;
			}
			// orders says in the log where each unit selected is on its way to, and where the map looks: that a drag gave none.
			if (entry == "orders")
			{
				await Frames(3);
				for (int busy = 0; busy < 600 && Map.CMapView.Shown is { GameBusy: true }; busy++)
				{
					await Frames(1);
				}
				if (Map.CMapView.Shown is { GameBusy: false } map)
				{
					foreach (Sim.Units.CUnit unit in map.Units.Units)
					{
						GD.Print($"--click orders: {unit.Name} in {unit.Location} goes {(unit.Path.Count == 0 ? "nowhere" : $"to {unit.Path[^1]} by {unit.Path.Count} provinces")}");
					}
					GD.Print(string.Create(CultureInfo.InvariantCulture, $"--click orders: {map.Units.Count} selected, the map at {map.View.Centre.X:0.0},{map.View.Centre.Y:0.0} zoom {map.View.Zoom:0.000}"));
				}
				continue;
			}
			// say:words writes the words in the log, to tell what follows them there.
			if (entry.StartsWith("say:", System.StringComparison.Ordinal))
			{
				GD.Print("--click say: " + entry["say:".Length..]);
				continue;
			}
			// tip says in the log what the tooltip shows; tips every key and icon on screen that says nothing under the pointer; cuts
			// every text drawn cut and where, and cut:2 moves the pointer to the second of them (CTipCheck).
			if (entry is "tip" or "tips" or "cuts" || entry.StartsWith("cut:", System.StringComparison.Ordinal))
			{
				await Frames(2);
				Gui.CTooltips? tooltips = _host.GetTree().Root.FindChildren("Tooltips", "CanvasLayer", true, false).OfType<Gui.CTooltips>().LastOrDefault();
				if (entry == "tip")
				{
					GD.Print($"--click tip: '{tooltips?.Shown.Replace("\n", "\\n")}'");
				}
				else if (entry == "tips" && tooltips is not null)
				{
					foreach (string silent in CTipCheck.Silent(_host, tooltips))
					{
						GD.Print("--click tips: " + silent);
					}
				}
				List<(string Whole, Vector2 At)> cut = entry.StartsWith("cut", System.StringComparison.Ordinal) ? CTipCheck.Cut(_host) : new();
				if (entry == "cuts")
				{
					foreach ((string whole, Vector2 stands) in cut)
					{
						GD.Print(string.Create(CultureInfo.InvariantCulture, $"--click cuts: {stands.X:0},{stands.Y:0} '{whole.Replace("\n", "\\n")}'"));
					}
				}
				if (!entry.StartsWith("cut:", System.StringComparison.Ordinal))
				{
					continue;
				}
				int nth = int.Parse(entry["cut:".Length..], CultureInfo.InvariantCulture);
				if (nth < 1 || nth > cut.Count)
				{
					GD.Print($"--click: {cut.Count} texts are cut, no {nth}.");
					continue;
				}
				entry = string.Create(CultureInfo.InvariantCulture, $"m{cut[nth - 1].At.X:0.#},{cut[nth - 1].At.Y:0.#}");
			}
			// small says in the log every text drawn smaller than its style asks, at what size, and where.
			if (entry == "small")
			{
				await Frames(2);
				foreach ((string words, double drawn, double asked, Vector2 stands) in CTipCheck.Small(_host))
				{
					GD.Print(string.Create(CultureInfo.InvariantCulture, $"--click small: {stands.X:0},{stands.Y:0} {drawn:0.#} of {asked:0.#} '{words.Replace("\n", "\\n")}'"));
				}
				continue;
			}
			// h48 is not a click: it lets that many hours go by, so that what a click set
			// going can be seen further on.
			if (entry.StartsWith('h') && int.TryParse(entry[1..], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hours))
			{
				// An hour to a frame, as the game runs them, and nothing told to redraw: what
				// the screen shows afterwards is what a player would see.
				for (int hour = 0; hour < hours; hour++)
				{
					await Frames(1);
					await Loaded();
					if (_runHour())
					{
						continue;
					}
					if (Waits?.Invoke() != true)
					{
						break;
					}
					hour--;                                    // not run: the playback stood at the end of its recording, and the next goes on with it
				}
				await Frames(2);
				continue;
			}
			// type:Text types each character of the text, as a key with its character, into what has the keyboard; bs,
			// del, left, right, home, end and enter press those keys - and with c, s or cs before the name with Ctrl, Shift
			// or both held: csleft, cbs, send.
			bool editCtrl = false;
			bool editShift = false;
			foreach (string held in new[] { "cs", "c", "s" })
			{
				if (entry.StartsWith(held, System.StringComparison.Ordinal) && entry[held.Length..] is "bs" or "del" or "left"
					or "right" or "home" or "end")
				{
					editCtrl = held.Contains('c');
					editShift = held.Contains('s');
					entry = entry[held.Length..];
					break;
				}
			}
			if (entry.StartsWith("type:", System.StringComparison.Ordinal) || entry is "bs" or "del" or "left" or "right" or "home"
				or "end" or "enter")
			{
				var pressed = new List<(Key Key, long Unicode)>();
				if (entry.StartsWith("type:", System.StringComparison.Ordinal))
				{
					pressed.AddRange(entry["type:".Length..].Select(typed => (Key.None, (long)typed)));
				}
				else
				{
					pressed.Add((entry switch
					{
						"bs" => Key.Backspace,
						"del" => Key.Delete,
						"left" => Key.Left,
						"right" => Key.Right,
						"home" => Key.Home,
						"end" => Key.End,
						_ => Key.Enter,
					}, 0));
				}
				await Frames(2);
				foreach ((Key key, long unicode) in pressed)
				{
					_host.GetViewport().PushInput(new InputEventKey
					{
						Keycode = key, Unicode = unicode, CtrlPressed = editCtrl, ShiftPressed = editShift, Pressed = true,
					}, true);
					await Frames(1);
					_host.GetViewport().PushInput(new InputEventKey
					{
						Keycode = key, Unicode = unicode, CtrlPressed = editCtrl, ShiftPressed = editShift, Pressed = false,
					}, true);
					await Frames(1);
				}
				await Frames(2);
				continue;
			}
			// arrow:up:1.5 holds an arrow key that many seconds, edge:right:1.5 the pointer at the screen's edge - left, up and the
			// rest, or two of them as edge:left+up:1 - and middle:900,500>1200,500@400 drags the map by the middle button for that
			// many milliseconds, right: by the right one, with @rest after them the pointer resting
			// before it is let go; also: before one of them lets the steps after it go on meanwhile.
			bool meanwhile = entry.StartsWith("also:", System.StringComparison.Ordinal);
			if (Moving(meanwhile ? entry[5..] : entry) is { } moving)
			{
				if (!meanwhile)
				{
					await moving;
				}
				continue;
			}
			// centre:1234 takes the map to that province, as every Go To does.
			if (entry.StartsWith("centre:", System.StringComparison.Ordinal) && int.TryParse(entry[7..], out int province))
			{
				await Frames(1);
				Map.CMapView.Shown?.CentreOn(province);
				CCameraLog.Moving = "goes";
				continue;
			}
			// key:Tab presses and lets go of any other key by the engine's name of it: key:Tab opens the chat between
			// machines, key:Quoteleft the console. key:Enter+5 holds it for as long as a keyboard sends five repeats.
			string[] heldKey = entry.StartsWith("key:", System.StringComparison.Ordinal) ? entry[4..].Split('+') : System.Array.Empty<string>();
			if (heldKey.Length > 0 && System.Enum.TryParse(heldKey[0], out Key named))
			{
				int repeats = heldKey.Length > 1 && int.TryParse(heldKey[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int asked) ? asked : 0;
				for (int press = 0; press <= repeats + 1; press++)
				{
					await Frames(2);
					_host.GetViewport().PushInput(new InputEventKey
					{
						Keycode = named, PhysicalKeycode = named, Pressed = press <= repeats, Echo = press > 0 && press <= repeats,
					}, true);
				}
				await Frames(2);
				continue;
			}
			// kH is not a click either: it presses and lets go of the key of that letter or digit, and K4 the same with
			// Shift held - K4 opens the debug menu. The press types its character as a keyboard's does - kn an n, Kn an N,
			// a digit only unshifted, nothing with Ctrl - which a button's shortcut of one character answers to.
			// ck1 the same with Ctrl held: Ctrl and a digit keeps a selection group.
			// esc the same with Escape, which opens the in-game menu, and space with the space bar, which stops and starts the clock.
			bool withCtrl = entry.Length == 3 && entry[0] == 'c';
			string keyEntry = withCtrl ? entry[1..] : entry;
			// f11 and f12 the same with those keys, the two pictures' - and F12 with Shift held, the players' map.
			bool pictureKey = entry is "f11" or "f12" or "F12";
			if (entry is "esc" or "space" || pictureKey || keyEntry.Length == 2 && keyEntry[0] is 'k' or 'K' && char.IsLetterOrDigit(keyEntry[1]))
			{
				Key key = entry == "esc" ? Key.Escape : entry == "space" ? Key.Space : entry == "f11" ? Key.F11 : pictureKey ? Key.F12
					: (Key)char.ToUpperInvariant(keyEntry[1]);
				bool shifted = keyEntry[0] == 'K' || entry == "F12";
				char typed = entry is "esc" or "space" || pictureKey || withCtrl ? '\0' : keyEntry[1];
				long unicode = char.IsLetter(typed) ? (shifted ? char.ToUpperInvariant(typed) : char.ToLowerInvariant(typed))
					: char.IsDigit(typed) && !shifted ? typed : 0;
				await Frames(2);
				_host.GetViewport().PushInput(new InputEventKey
				{
					Keycode = key, PhysicalKeycode = key, ShiftPressed = shifted, CtrlPressed = withCtrl, Pressed = true,
					Unicode = unicode,
				}, true);
				await Frames(1);
				_host.GetViewport().PushInput(new InputEventKey
				{
					Keycode = key, PhysicalKeycode = key, ShiftPressed = shifted, CtrlPressed = withCtrl, Pressed = false,
				}, true);
				await Frames(2);
				continue;
			}
			// w2 waits two seconds of real time, which a tooltip's second half waits on.
			if (entry.StartsWith('w') && double.TryParse(entry[1..], NumberStyles.Float, CultureInfo.InvariantCulture, out double wait))
			{
				await _host.ToSignal(_host.GetTree().CreateTimer(wait), SceneTreeTimer.SignalName.Timeout);
				await Frames(2);
				continue;
			}
			// cam:/path.csv records the camera's every frame until cam:end, which writes the file (CCameraLog).
			if (entry.StartsWith("cam:", System.StringComparison.Ordinal))
			{
				await Frames(1);
				CCameraLog.Step(_host, entry[4..]);
				await Frames(1);
				continue;
			}
			// units:/path.csv records where each unit's counter is drawn every frame until units:end, which writes the file (CUnitsLog).
			if (entry.StartsWith("units:", System.StringComparison.Ordinal))
			{
				CUnitsLog.Step(_host, entry[6..]);
				await Frames(1);
				continue;
			}
			// ways:/path.csv records how far each selected unit's arrow is filled every frame until ways:end, which writes the file (CWaysLog).
			if (entry.StartsWith("ways:", System.StringComparison.Ordinal))
			{
				CWaysLog.Step(_host, entry[5..]);
				await Frames(1);
				continue;
			}
			// wheel:900,500:+8@60,-8@60 turns the wheel over that point by the clock, as a hand does: eight notches in, one every
			// 60 ms, then at once eight out.
			if (entry.StartsWith("wheel:", System.StringComparison.Ordinal))
			{
				await Wheel(entry[6..]);
				continue;
			}
			// zin:900,500 turns the wheel a notch towards the map over that point, zout:900,500 a notch away.
			if (entry.StartsWith("zin:", System.StringComparison.Ordinal) || entry.StartsWith("zout:", System.StringComparison.Ordinal))
			{
				bool inwards = entry.StartsWith("zin:", System.StringComparison.Ordinal);
				string[] over = entry[(inwards ? 4 : 5)..].Split(',');
				var pointer = new Vector2(float.Parse(over[0], CultureInfo.InvariantCulture), float.Parse(over[1], CultureInfo.InvariantCulture));
				MouseButton notch = inwards ? MouseButton.WheelUp : MouseButton.WheelDown;
				await Frames(2);
				_host.GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = notch, Pressed = true, Position = pointer, GlobalPosition = pointer }, true);
				_host.GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = notch, Pressed = false, Position = pointer, GlobalPosition = pointer }, true);
				await Frames(1);
				continue;
			}
			// d700,310>900,500 holds the left button down at the first point, moves to the second
			// in ten steps and lets go there: a drag. sd lets go with Shift held, and D does not let go,
			// for a screenshot of the drag box.
			bool shiftDrag = entry.StartsWith("sd");
			string dragEntry = shiftDrag ? entry[1..] : entry;
			if (dragEntry.StartsWith('d') || dragEntry.StartsWith('D'))
			{
				bool letGo = dragEntry[0] == 'd';
				string[] ends = dragEntry[1..].Split('>');
				string[] a = ends[0].Split(',');
				string[] b = ends.Length == 2 ? ends[1].Split(',') : System.Array.Empty<string>();
				if (a.Length == 2 && b.Length == 2
					&& float.TryParse(a[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float ax)
					&& float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float ay)
					&& float.TryParse(b[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float bx)
					&& float.TryParse(b[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float by))
				{
					var from = new Vector2(ax, ay);
					var to = new Vector2(bx, by);
					await Frames(3);
					Ui.CUiSurface.DrivenPointer = from;
					_host.GetViewport().PushInput(new InputEventMouseMotion { Position = from, GlobalPosition = from }, true);
					await Frames(1);
					_host.GetViewport().PushInput(new InputEventMouseButton
					{
						Position = from, GlobalPosition = from, ButtonIndex = MouseButton.Left, Pressed = true, ButtonMask = MouseButtonMask.Left,
					}, true);
					for (int step = 1; step <= 10; step++)
					{
						await Frames(1);
						Vector2 there = from.Lerp(to, step / 10f);
						Ui.CUiSurface.DrivenPointer = there;
						_host.GetViewport().PushInput(new InputEventMouseMotion { Position = there, GlobalPosition = there, ButtonMask = MouseButtonMask.Left }, true);
					}
					await Frames(1);
					if (letGo)
					{
						_host.GetViewport().PushInput(new InputEventMouseButton
						{
							Position = to, GlobalPosition = to, ButtonIndex = MouseButton.Left, Pressed = false, ShiftPressed = shiftDrag,
						}, true);
					}
					await Frames(2);
				}
				else
				{
					GD.Print($"--click: '{entry}' is not a drag.");
				}
				continue;
			}
			// z+ before a point turns the wheel up there, which zooms the map in, and z- down; z+5 turns it five notches.
			if (entry.StartsWith("z+") || entry.StartsWith("z-"))
			{
				bool upward = entry[1] == '+';
				string rest = entry[2..];
				int notches = 1;
				int countEnd = rest.IndexOf(':');
				if (countEnd > 0 && int.TryParse(rest[..countEnd], NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
				{
					notches = count;
					rest = rest[(countEnd + 1)..];
				}
				string[] to = rest.Split(',');
				if (to.Length == 2
					&& float.TryParse(to[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float zx)
					&& float.TryParse(to[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float zy))
				{
					var where = new Vector2(zx, zy);
					await Frames(3);
					Ui.CUiSurface.DrivenPointer = where;
					_host.GetViewport().PushInput(new InputEventMouseMotion { Position = where, GlobalPosition = where }, true);
					for (int notch = 0; notch < notches; notch++)
					{
						await Frames(1);
						MouseButton wheel = upward ? MouseButton.WheelUp : MouseButton.WheelDown;
						_host.GetViewport().PushInput(new InputEventMouseButton { Position = where, GlobalPosition = where, ButtonIndex = wheel, Pressed = true, AltPressed = Input.IsKeyPressed(Key.Alt) }, true);
						_host.GetViewport().PushInput(new InputEventMouseButton { Position = where, GlobalPosition = where, ButtonIndex = wheel, Pressed = false }, true);
					}
					await Frames(2);
				}
				else
				{
					GD.Print($"--click: '{entry}' is not a point to turn the wheel at.");
				}
				continue;
			}
			// alt+ holds Alt down until alt- lets it go, for what is shown while it is held - a tooltip's working, an
			// event's whole effects - as a hover asks for it in between.
			if (entry is "alt+" or "alt-")
			{
				await Frames(1);
				Input.ParseInputEvent(new InputEventKey { Keycode = Key.Alt, PhysicalKeycode = Key.Alt, Pressed = entry == "alt+" });
				await Frames(2);
				continue;
			}
			// m before a point only moves the pointer there, which is how a tooltip is asked for.
			if (entry.StartsWith('m'))
			{
				string[] to = entry[1..].Split(',');
				if (to.Length == 2
					&& float.TryParse(to[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float mx)
					&& float.TryParse(to[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float my))
				{
					await Frames(3);
					Ui.CUiSurface.DrivenPointer = new Vector2(mx, my);
					_host.GetViewport().PushInput(new InputEventMouseMotion { Position = new Vector2(mx, my), GlobalPosition = new Vector2(mx, my) }, true);
					await Frames(2);
				}
				else
				{
					GD.Print($"--click: '{entry}' is not a point to move to.");
				}
				continue;
			}
			// r before a point clicks the right button there, s holds shift down, c Ctrl and a Alt,
			// and t1.5: before the point holds the button down that many seconds.
			string point = entry.TrimStart('r', 's', 'c', 'a');
			string keys = entry[..(entry.Length - point.Length)];
			MouseButton which = keys.Contains('r') ? MouseButton.Right : MouseButton.Left;
			bool shift = keys.Contains('s');
			bool ctrl = keys.Contains('c');
			bool alt = keys.Contains('a');
			double holdFor = 0;
			int colon = point.IndexOf(':');
			if (point.StartsWith('t') && colon > 0)
			{
				double.TryParse(point[1..colon], NumberStyles.Float, CultureInfo.InvariantCulture, out holdFor);
				point = point[(colon + 1)..];
			}
			string[] parts = point.Split(',');
			if (parts.Length != 2
				|| !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
				|| !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
			{
				GD.Print($"--click: '{point}' is not a point.");
				continue;
			}
			var at = new Vector2(x, y);
			await Frames(3);
			// A key held is told to the input singleton, which is what is asked whether it is down.
			if (ctrl)
			{
				Input.ParseInputEvent(new InputEventKey { Keycode = Key.Ctrl, PhysicalKeycode = Key.Ctrl, Pressed = true });
			}
			if (shift)
			{
				Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = true });
			}
			if (alt)
			{
				Input.ParseInputEvent(new InputEventKey { Keycode = Key.Alt, PhysicalKeycode = Key.Alt, Pressed = true });
			}
			Ui.CUiSurface.DrivenPointer = at;
			_host.GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
			await Frames(1);
			CCameraLog.Moving = "goes";                          // the minimap's press, say; a recording begun later knows nothing of it
			_host.GetViewport().PushInput(new InputEventMouseButton
			{
				Position = at, GlobalPosition = at, ButtonIndex = which, Pressed = true, ShiftPressed = shift,
				CtrlPressed = ctrl, AltPressed = alt, ButtonMask = which == MouseButton.Right ? MouseButtonMask.Right : MouseButtonMask.Left,
			}, true);
			if (holdFor > 0)
			{
				await _host.ToSignal(_host.GetTree().CreateTimer(holdFor), SceneTreeTimer.SignalName.Timeout);
			}
			else
			{
				await Frames(2);
			}
			_host.GetViewport().PushInput(new InputEventMouseButton
			{
				Position = at, GlobalPosition = at, ButtonIndex = which, Pressed = false, ShiftPressed = shift,
				CtrlPressed = ctrl, AltPressed = alt,
			}, true);
			if (ctrl)
			{
				Input.ParseInputEvent(new InputEventKey { Keycode = Key.Ctrl, PhysicalKeycode = Key.Ctrl, Pressed = false });
			}
			if (shift)
			{
				Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = false });
			}
			if (alt)
			{
				Input.ParseInputEvent(new InputEventKey { Keycode = Key.Alt, PhysicalKeycode = Key.Alt, Pressed = false });
			}
			await Frames(2);
		}
		await CFilm.Written();
	}

	/// <summary>One of the steps that move the map as a hand does, for a time; null for any other step.</summary>
	private System.Threading.Tasks.Task? Moving(string entry)
	{
		string[] parts = entry.Split(':');
		return parts[0] switch
		{
			"arrow" when parts.Length == 3 => Arrow(parts[1], double.Parse(parts[2], CultureInfo.InvariantCulture)),
			"edge" when parts.Length == 3 => Edge(parts[1], double.Parse(parts[2], CultureInfo.InvariantCulture)),
			"middle" when parts.Length == 2 => Drag(parts[1], MouseButton.Middle, MouseButtonMask.Middle, "middle"),
			"right" when parts.Length == 2 => Drag(parts[1], MouseButton.Right, MouseButtonMask.Right, "right"),
			_ => null,
		};
	}

	/// <summary>
	/// An arrow key held, through Input, which the map's scrolling asks each frame - repeating as a keyboard's held key does,
	/// after half a second and then thirty times a second, which is what once made a held arrow lag (Main._Input).
	/// </summary>
	private async System.Threading.Tasks.Task Arrow(string way, double seconds)
	{
		Key held = way switch { "up" => Key.Up, "down" => Key.Down, "left" => Key.Left, _ => Key.Right };
		await Frames(2);
		Input.ParseInputEvent(new InputEventKey { Keycode = held, PhysicalKeycode = held, Pressed = true });
		CCameraLog.Moving = "arrow";
		var heldFor = System.Diagnostics.Stopwatch.StartNew();
		double nextRepeat = 0.5;
		while (heldFor.Elapsed.TotalSeconds < seconds && _host.IsInsideTree())
		{
			if (heldFor.Elapsed.TotalSeconds >= nextRepeat)
			{
				Input.ParseInputEvent(new InputEventKey { Keycode = held, PhysicalKeycode = held, Pressed = true, Echo = true });
				nextRepeat += 1.0 / 30.0;
			}
			await Frames(1);
		}
		Input.ParseInputEvent(new InputEventKey { Keycode = held, PhysicalKeycode = held, Pressed = false });
		CCameraLog.Moving = "";
		await Frames(2);
	}

	/// <summary>The pointer at the screen's edge for a time, as the map's scrolling asks for it: the real one lies where it was left.</summary>
	private async System.Threading.Tasks.Task Edge(string ways, double seconds)
	{
		if (Map.CMapView.Shown is not { } map)
		{
			return;
		}
		Vector2 pointer = map.GetViewportRect().Size / 2f;
		foreach (string way in ways.Split('+'))
		{
			pointer = way switch
			{
				"left" => pointer with { X = 0 }, "up" => pointer with { Y = 0 }, "down" => pointer with { Y = pointer.Y * 2 },
				_ => pointer with { X = pointer.X * 2 },
			};
		}
		map.DrivenEdge = pointer;
		CCameraLog.Moving = "edge";
		await _host.ToSignal(_host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
		CCameraLog.Moving = "";
		if (GodotObject.IsInstanceValid(map))
		{
			map.DrivenEdge = null;
		}
	}

	/// <summary>The button a drag of the script's holds down now, which every movement of the pointer says.</summary>
	private MouseButtonMask _dragsBy;

	/// <summary>
	/// The map dragged by a button from a point to another in so many milliseconds, a movement a frame; with <c>@rest</c> after them
	/// the button is let go a third of a second after the pointer has come to rest.
	/// </summary>
	private async System.Threading.Tasks.Task Drag(string written, MouseButton button, MouseButtonMask mask, string moving)
	{
		string[] times = written.Split('@');
		Vector2[] ends = times[0].Split('>').Select(end => end.Split(',')).Select(end => new Vector2(
			float.Parse(end[0], CultureInfo.InvariantCulture), float.Parse(end[1], CultureInfo.InvariantCulture))).ToArray();
		double lasts = double.Parse(times[1], CultureInfo.InvariantCulture);
		Vector2 at = ends[0];
		_host.GetViewport().PushInput(new InputEventMouseButton
		{
			Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = true, ButtonMask = mask,
		}, true);
		CCameraLog.Moving = moving;
		_dragsBy = mask;
		var began = System.Diagnostics.Stopwatch.StartNew();
		while (at != ends[1] && _host.IsInsideTree())
		{
			await Frames(1);
			Vector2 to = ends[0].Lerp(ends[1], (float)System.Math.Min(1, began.Elapsed.TotalMilliseconds / lasts));
			Ui.CUiSurface.DrivenPointer = to;
			_host.GetViewport().PushInput(new InputEventMouseMotion
			{
				Position = to, GlobalPosition = to, Relative = to - at, ButtonMask = mask,
			}, true);
			at = to;
		}
		if (times.Length > 2)
		{
			await _host.ToSignal(_host.GetTree().CreateTimer(0.33), SceneTreeTimer.SignalName.Timeout);
		}
		CCameraLog.Moving = "";
		_dragsBy = 0;
		_host.GetViewport().PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = false }, true);
		await Frames(1);
	}

	/// <summary>The step <c>wheel:</c>'s notches, each in the first frame its time has come in.</summary>
	private async System.Threading.Tasks.Task Wheel(string written)
	{
		string[] parts = written.Split(':');
		string[] over = parts[0].Split(',');
		var at = new Vector2(float.Parse(over[0], CultureInfo.InvariantCulture), float.Parse(over[1], CultureInfo.InvariantCulture));
		var notches = new Queue<(double At, bool Inwards)>();
		double time = 0;
		foreach (string run in parts[1].Split(','))
		{
			string[] figures = run[1..].Split('@');
			double apart = double.Parse(figures[1], CultureInfo.InvariantCulture);
			for (int notch = int.Parse(figures[0], CultureInfo.InvariantCulture); notch > 0; notch--)
			{
				notches.Enqueue((time, run[0] == '+'));
				time += apart;
			}
		}
		Ui.CUiSurface.DrivenPointer = at;
		_host.GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at, ButtonMask = _dragsBy }, true);
		await Frames(2);
		ulong began = Time.GetTicksMsec();
		while (notches.Count > 0 && _host.IsInsideTree())
		{
			while (notches.Count > 0 && notches.Peek().At <= Time.GetTicksMsec() - began)
			{
				bool inwards = notches.Dequeue().Inwards;
				MouseButton button = inwards ? MouseButton.WheelUp : MouseButton.WheelDown;
				CCameraLog.Notch(inwards);
				_host.GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = button, Pressed = true, AltPressed = Input.IsKeyPressed(Key.Alt), Position = at, GlobalPosition = at }, true);
				_host.GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = button, Pressed = false, Position = at, GlobalPosition = at }, true);
			}
			await Frames(1);
		}
	}

	/// <summary>Waits while the game the steps act on is being loaded.</summary>
	private async System.Threading.Tasks.Task Loaded()
	{
		while (Waits?.Invoke() == true && _host.IsInsideTree())
		{
			await Frames(1);
		}
	}

	private async System.Threading.Tasks.Task Frames(int count)
	{
		// A click may take its host out of the tree - Play puts the front end away - and nothing is left to wait on.
		for (int frame = 0; frame < count && _host.IsInsideTree(); frame++)
		{
			await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
		}
	}

	/// <summary>The left button down and up at a point twice, the second time told as a double click's.</summary>
	private async System.Threading.Tasks.Task DoubleClick(Vector2 at)
	{
		Ui.CUiSurface.DrivenPointer = at;
		_host.GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
		foreach (bool second in new[] { false, true })
		{
			await Frames(second ? 6 : 1);
			_host.GetViewport().PushInput(new InputEventMouseButton
			{
				Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = true, DoubleClick = second, ButtonMask = MouseButtonMask.Left,
			}, true);
			await Frames(2);
			_host.GetViewport().PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = false }, true);
		}
		await Frames(2);
	}

	/// <summary>The step that names what it is for, and the name; both empty for any other.</summary>
	private static (string How, string Name) Aim(string entry)
	{
		foreach (string how in new[] { "press", "click", "dclick", "rclick", "over" })
		{
			if (entry.StartsWith(how + ":", System.StringComparison.Ordinal))
			{
				return (how, entry[(how.Length + 1)..]);
			}
		}
		return ("", "");
	}
}
