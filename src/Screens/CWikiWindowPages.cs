using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Windows;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Settings;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// Pages made beside the frame in the Wiki's window (<c>docs/mechanics/wiki.md</c>, section 5) - asked for, made in the
/// hours' place with the game held, the record warmed ahead of them - and the window's frame: its keys, its input and
/// what it draws each frame.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- Pages made beside the frame (docs/mechanics/wiki.md, section 5) -----------------------------------------------

	/// <summary>The pages that could not be made, by address, each with the day it was tried on and why: not tried again that day but on Refresh.</summary>
	private readonly Dictionary<CWikiAddress, (int Day, string Why)> _failures = new();

	/// <summary>Which page is made beside the frame next, and whether one made is still wanted.</summary>
	private readonly CWikiMakingQueue _queue = new();

	/// <summary>The page being made beside the frame, and the day it is of; null with none.</summary>
	private CWikiMaking? _making;
	private int _makingDay;

	/// <summary>The link whose preview waits for its page this frame: a page wanted after the tab's.</summary>
	private CWikiAddress? _previewWanted;

	/// <summary>Whether a search typed while the game was held waits to be run once it is not.</summary>
	private bool _searchOwed;

	/// <summary>Whether the address box was clicked into while the game was held, its search's index still to be made afresh.</summary>
	private bool _warmOwed;

	/// <summary>Whether a step of the record's warming runs beside the frame (<see cref="TakeWarming"/>), and what it threw.</summary>
	private bool _warming;
	private string? _warmingFailure;

	/// <summary>
	/// With no page to make: a step of making the record's indexes ahead of the pages (<see cref="CWiki.Warm"/>), as the
	/// reader the session runs beside the frames in the hours' place, the game held for it as for a page - only while the
	/// window is shown and the clock stopped, so that the first page after the hours played costs what one made warm does.
	/// Shown and stopped only: a hidden window's warming would hold the game, the interface with it, just as the player
	/// stops the clock to give orders; and with the clock running the record grows each hour, and the next page grows what
	/// was made with it. Null with none to make.
	/// </summary>
	private Action? TakeWarming()
	{
		if (!_shown || HoldsClock || !_simulation.Pace.Paused || !_wiki.WarmWanted(_simulation.State))
		{
			return null;
		}
		_warming = true;
		CWiki wiki = _wiki;
		CGameState state = _simulation.State;
		return () =>
		{
			try
			{
				wiki.Warm(state);
			}
			catch (Exception failed)
			{
				_warmingFailure = failed.ToString();
			}
		};
	}

	/// <summary>A step of warming collected, once the game is no longer held for it: what it threw said here, on the frame's thread.</summary>
	private void TakeWarmed()
	{
		if (!_warming || _gameBusy())
		{
			return;
		}
		_warming = false;
		if (_warmingFailure is { } failure)
		{
			_warmingFailure = null;
			GD.PushError($"Wiki: the record's indexes could not be made ahead of the pages: {failure}");
		}
	}

	// ---- What the window holds while it is shut (docs/mechanics/wiki.md, section 5) ------------------------------------

	/// <summary>Whether the window was shown at the last frame: its shutting seen as it happens, however it was shut.</summary>
	private bool _wasShown;

	/// <summary>
	/// Each frame, before anything is taken or made: as the window is shut - or, shut while its reader worked, once that
	/// is collected - what is cheap to make again let go (<see cref="LetGoAsShut"/>). The record's indexes are kept, shut or not, for as long as the game lasts: the next page
	/// grows them with the rows the hours added meanwhile (<c>CWikiRecord.GrowFrom</c>), where letting them go - as was
	/// done after two minutes shut, or as soon as the record grew, until the indexes grew - would make
	/// it read them whole again, five or six seconds on a long BlackICE game (<c>docs/mechanics/wiki.md</c>, section 5,
	/// <i>What the window holds while it is shut</i>).
	/// </summary>
	private void KeepWhileShut()
	{
		if (_shown)
		{
			_wasShown = true;
			return;
		}
		if (_wasShown)
		{
			// Not while a page is being made or the record warmed beside the frames: the reader asks the Wiki meanwhile -
			// a past day's page takes that day's record from the list let go here - and nothing else may ask it then
			// (CWiki.Make). Let go at the first frame the reader has been collected (TakeMade, TakeWarmed, just before).
			if (_making is not null || _warming)
			{
				return;
			}
			_wasShown = false;
			LetGoAsShut();
		}
	}

	/// <summary>
	/// As the window is shut: the pages kept let go but each tab's own - those it shows again at once as it is opened -
	/// the links' previews and the pages gone back from among them; the past days' records; the search's list.
	/// </summary>
	private void LetGoAsShut()
	{
		_built.RemoveAll(b => !_tabs.Any(tab => tab.Current.Equals(b.Address) && ReferenceEquals(tab.Page, b.Page)));
		_previewOnly.RemoveWhere(address => !_built.Any(b => b.Address.Equals(address)));
		_found.Clear();
		_wiki.LetGoPast();
	}

	/// <summary>
	/// The page the window wants made beside the frame now, or null: its tab's, where that is still to be made, else a
	/// link's preview held under the mouse - neither where it is kept or failed today, or is one of the mods' own.
	/// </summary>
	private CWikiAddress? Wanted()
	{
		if (!_shown)
		{
			return null;
		}
		if (Tab.Stale && Beside(Tab.Current))
		{
			return Tab.Current;
		}
		return _previewWanted is { } preview && Beside(preview) && !KeptForPreview(preview, out _) ? preview : null;
	}

	/// <summary>Whether a page is to be made beside the frame: one of the Wiki's own, not kept or failed today.</summary>
	private bool Beside(CWikiAddress address) => CWiki.MadeBeside(address) && !Has(address) && Failure(address) is null;

	/// <summary>
	/// After a frame is drawn, with no hour running and none started yet (<c>CSession.StartHours</c>): the page the window
	/// wants made, as the reader the session runs beside the frames that follow in the hours' place
	/// (<see cref="CSimulation.BeginReading"/>) - or null with none to make, and the hours go on. The mods' pages and
	/// articles are gathered here, on the frame's thread; the reader runs no Lua and catches what it throws, for the
	/// window to say.
	/// </summary>
	public Action? TakeMaking()
	{
		if (_making is not null || _warming)
		{
			return null;
		}
		// A page of notes' preview first: the reader waits on it, having asked (section 8.1).
		if (TakePreviewMaking() is { } preview)
		{
			return preview;
		}
		if (_queue.Start() is not { } address)
		{
			return TakeWarming();
		}
		CWikiMaking making;
		try
		{
			making = _wiki.Prepare(_simulation.State, address, _player);
			// Made for a preview alone unless it is the tab's page wanted: no stories sifted for it.
			making.Preview = !(_tabs.Count > 0 && Tab.Stale && Tab.Current.Equals(address));
		}
		catch (Exception failed)
		{
			_queue.Done(address);
			Failed(address, _today, failed);
			return null;
		}
		_making = making;
		_makingDay = _today;
		CWiki wiki = _wiki;
		return () =>
		{
			try
			{
				wiki.Make(making);
			}
			catch (Exception failed)
			{
				making.Failure = failed.ToString();
			}
		};
	}

	/// <summary>
	/// The page made beside the frame taken, once the session has collected its reader (the game no longer held): finished
	/// here - what the mods' articles add, whose Lua is this thread's - and kept. One that could not be made is kept as
	/// failed for the day whether still wanted or not - a preview the pointer has since left - so that hovering its link
	/// again does not hold the game to fail again; its tab says so, and Refresh clears it.
	/// </summary>
	private void TakeMade()
	{
		if (_making is not { } making || _gameBusy())
		{
			return;
		}
		_making = null;
		if (making.Draft is not null)
		{
			TakePreviewMade(making);
			return;
		}
		_queue.Done(making.Address);
		if (making.Failure is null)
		{
			try
			{
				Keep(making.Address, _makingDay, _wiki.Finish(making));
				if (making.Preview)
				{
					_previewOnly.Add(making.Address);
				}
				return;
			}
			catch (Exception failed)
			{
				making.Failure = failed.ToString();
			}
		}
		GD.PushError($"Wiki: the page at {making.Address} could not be made: {making.Failure}");
		_failures[making.Address] = (_makingDay, FailureText(making.Failure!));
	}

	/// <summary>A page that could not be made on the frame's thread, said and kept as failed for the day.</summary>
	private void Failed(CWikiAddress address, int day, Exception failed)
	{
		GD.PushError($"Wiki: the page at {address} could not be made: {failed}");
		_failures[address] = (day, FailureText(failed.ToString()));
	}

	/// <summary>What a tab says of a page that could not be made: the first line of what was thrown.</summary>
	private string FailureText(string thrown) =>
		_wiki.Words.Text("WIKI_PAGE_FAILED", "The page could not be made: $WHY$", ("WHY", thrown.Split('\n')[0].Trim()));

	/// <summary>
	/// A tab's page still to be made: the one kept, else why it could not be made, else - one of the mods' own - made at
	/// once while no hours run; else it waits to be made beside the frame (<see cref="Wanted"/>).
	/// </summary>
	private void Arrive(CWikiTab tab)
	{
		if (Kept(tab.Current, out CWikiPage? page))
		{
			SetPage(tab, page);
		}
		else if (Failure(tab.Current) is { } why)
		{
			SetPage(tab, null);
			tab.Message = why;
		}
		else if (!CWiki.MadeBeside(tab.Current) && !_gameBusy())
		{
			try
			{
				SetPage(tab, Build(tab.Current));
			}
			catch (Exception failed)
			{
				Failed(tab.Current, _today, failed);
			}
		}
	}

	/// <summary>
	/// The page area's sign that its page is being made, over the page before, which is drawn faded beneath: a turning
	/// arc and "Loading…", at the top of the area wherever it is scrolled.
	/// </summary>
	private void DrawSpinner()
	{
		string word = _wiki.Words.Text("WIKI_LOADING", "Loading…");
		float radius = 7f * Em, pad = 8f * Em;
		Vec2 text = ImGui.CalcTextSize(word);
		Vec2 size = new(radius * 2 + pad * 3 + text.X, Math.Max(radius * 2, text.Y) + pad * 2);
		Vec2 corner = ImGui.GetWindowPos() + new Vec2(Math.Max(0, (ImGui.GetWindowWidth() - size.X) / 2), 24f * Em);
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		draw.AddRectFilled(corner, corner + size, ImGui.GetColorU32(ImGuiCol.PopupBg), 6f);
		draw.AddRect(corner, corner + size, ImGui.GetColorU32(ImGuiCol.Border), 6f);
		Vec2 centre = corner + new Vec2(pad + radius, size.Y / 2);
		float turn = (float)(Time.GetTicksMsec() % 1000 / 1000.0 * Math.PI * 2);
		draw.PathArcTo(centre, radius, turn, turn + (float)(Math.PI * 1.5), 24);
		draw.PathStroke(ImGui.GetColorU32(MarkInk), ImDrawFlags.None, 2.5f * Em);
		draw.AddText(corner + new Vec2(pad * 2 + radius * 2, (size.Y - text.Y) / 2), ImGui.GetColorU32(ImGuiCol.Text), word);
	}

	/// <summary>
	/// The mouse over the window is the window's alone, as the mod window has it (<see cref="CModWindows._Input"/>), as
	/// tried by hand. A scripted click (<c>--click=</c>) does not reach the library's window
	/// (<c>modwindows.md</c>, section 8): what is clicked inside it is tried by hand. While the window has the keyboard -
	/// it was clicked last, and nothing outside it since - Ctrl+F, Ctrl+W, and Home and End where nothing is typed, are
	/// its own and reach neither the library nor the game: the game is not to scroll its map on Home while the page does -
	/// unless the console or the chat is open (<see cref="KeysElsewhere"/>), whose they are then.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		// An arrow's release always reaches the library, the window shown or not, and is not taken: an arrow it saw pressed
		// is never left held in it - held in the search list as the window was shut, it ran on in the next box.
		if (@event is InputEventKey { Pressed: false, Keycode: Key.Left or Key.Right or Key.Up or Key.Down })
		{
			ImGuiController.WindowInputCallback(@event);
			return;
		}
		if (!_shown)
		{
			return;
		}
		if (@event is InputEventMouseButton { Pressed: true })
		{
			_clickedOutside = !ImGui.GetIO().WantCaptureMouse;
		}
		if (@event is InputEventMouse && ImGui.GetIO().WantCaptureMouse)
		{
			// The mouse's own back and forward buttons, as a browser takes them.
			if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Xbutton1 or MouseButton.Xbutton2 } side)
			{
				Step(side.ButtonIndex == MouseButton.Xbutton2);
				GetViewport().SetInputAsHandled();
				return;
			}
			ImGuiController.WindowInputCallback(@event);
			GetViewport().SetInputAsHandled();
			return;
		}
		// The arrows are given to the library here, as the mod window gives them (CModWindows._Input): Main stops every
		// arrow before the library's own layer could have it. Three things of the window's ask for them - a box typed into
		// (the address and its search list, the find box), Alt with an arrow (back and forward), and a mod's page shown in
		// it, whose lists walk by them as in the mod window - so a press is taken only for those, while the window takes
		// keys (TakesKeys); any other arrow is the game's, the console's or the chat's. Its release went to the library
		// above.
		if (@event is InputEventKey { Keycode: Key.Left or Key.Right or Key.Up or Key.Down } arrow)
		{
			if (TakesKeys && (ImGui.GetIO().WantTextInput || arrow.AltPressed || Tab.Page?.ModPage is not null))
			{
				ImGuiController.WindowInputCallback(@event);
				GetViewport().SetInputAsHandled();
			}
			return;
		}
		// Ctrl+F, W and T, Home, End and Escape likewise, only while the window takes keys - Ctrl+W typed in the chat had
		// closed a tab, Home moved the page and not the console's caret.
		if (@event is InputEventKey { Pressed: true } key && TakesKeys)
		{
			bool typing = ImGui.GetIO().WantTextInput;
			bool ctrl = key.CtrlPressed || key.MetaPressed;
			if (ctrl && key.Keycode == Key.F)
			{
				_keyFind |= !key.Echo;
			}
			else if (ctrl && key.Keycode == Key.W)
			{
				_keyClose |= !key.Echo;
			}
			else if (ctrl && key.Keycode == Key.T)
			{
				_keyNewTab |= !key.Echo;
			}
			else if (ctrl && key.Keycode == Key.S && typing && _noteTyping)
			{
				_keySaveNote |= !key.Echo;
			}
			else if (ctrl && typing && _noteTyping && (key.Keycode == Key.Y || (key.Keycode == Key.Z && key.ShiftPressed)))
			{
				// The editor's own undo, not the library's, which is lost each time its box is left (section 8.1).
				_keyRedo = true;
			}
			else if (ctrl && typing && _noteTyping && key.Keycode == Key.Z)
			{
				_keyUndo = true;
			}
			else if (typing && _noteTyping && key.Keycode == Key.Escape)
			{
				// Taken from the library, whose box would put back the text it was entered with: the box left, the text kept.
				_keyNoteDone |= !key.Echo;
			}
			else if (!typing && !ctrl && key.Keycode == Key.Home)
			{
				_keyHome = true;
			}
			else if (!typing && !ctrl && key.Keycode == Key.End)
			{
				_keyEnd = true;
			}
			else if (!typing && _finding && key.Keycode == Key.Escape)
			{
				_keyEscape = true;
			}
			else if (!typing && !ctrl && key.Keycode == Key.Escape
				&& !ImGui.IsPopupOpen("", ImGuiPopupFlags.AnyPopupId | ImGuiPopupFlags.AnyPopupLevel))
			{
				// Escape over nothing of the window's that uses it - no box typed into, no find bar, no popup, which the
				// library shuts on it - shuts the window, before the map's selection or the in-game menu can have it (the
				// user's word).
				_keyShut |= !key.Echo;
			}
			else
			{
				return;
			}
			GetViewport().SetInputAsHandled();
		}
	}

	/// <summary>
	/// Whether the window's keys are its own: it has the focus, nothing outside it was clicked since, and the console or
	/// the chat is not open - or one is, and a box of the window's is typed into: its letters are the window's then (the
	/// game's boxes stand aside, <c>TypingElsewhere</c>), and so are its arrows and its keys.
	/// </summary>
	private bool TakesKeys => _hasKeys && !_clickedOutside && (!KeysElsewhere() || ImGui.GetIO().WantTextInput);

	/// <summary>
	/// Whether the window takes the arrows from the map now: a mod's page shown in it, whose lists walk by them, while it
	/// takes keys - as the mod window holds the map's arrows while it has the keyboard (<c>CSession</c>'s scroll keys).
	/// </summary>
	public bool HoldsArrows => _shown && Tab.Page?.ModPage is not null && TakesKeys;

	/// <summary>Back through the pages read, or forward again, each where it was left.</summary>
	private void Step(bool forward)
	{
		CWikiTab tab = Tab;
		Stack<(CWikiAddress Address, float Scroll)> from = forward ? tab.Forward : tab.Back, to = forward ? tab.Back : tab.Forward;
		if (from.Count > 0)
		{
			to.Push((tab.Current, tab.Scroll));
			(CWikiAddress address, float scroll) = from.Pop();
			Navigate(address, remember: false);
			tab.ScrollWanted = scroll;
		}
	}

	public override void _Process(double delta)
	{
		// A page made beside the frames before, its reader collected: taken first, shown or not.
		TakeMade();
		TakeWarmed();
		KeepWhileShut();
		TryShut();
		_previewWanted = null;
		// Set again as a note's box is drawn and typed into: one no longer drawn takes no keys.
		_noteTyping = false;
		// The save dialogs answered since the last frame: what they saved written, on this thread.
		_export?.TakeAnswers();
		_delta = delta;
		Frame();
		AdvanceCommand();
		MakeCard();
		MakeSharedPicture();
		_video?.Draw();
		// The maps of the page shown kept, those of the other tabs' pages within a bound, any other page's let go.
		_mapRenderer?.Keep(_shown ? Tab.Page : null, _tabs.Select(tab => tab.Page));
		// The page wanted now, the tab's or a preview's as this frame asked: begun after the frame is drawn (TakeMaking).
		_queue.Want(Wanted());
	}

	/// <summary>What <see cref="_builtAccessKey"/> was last made from (<see cref="CWikiAccess.KeyOf"/>): the rule, the day, the console's debug spy, the end of the game.</summary>
	private (EWikiIntelRule Rule, int Day, bool Exact, bool EndGame)? _accessKeyInputs;

	/// <summary>The window's frame: what it reads of the game while it may, its page set where one has come, and the window drawn.</summary>
	private void Frame()
	{
		// A look chosen in the menu last frame, taken before anything is pushed for one.
		TakeLook();
		if (!_gameBusy())
		{
			// The day the pages kept are of, read while the game runs no hours: a page made on another is made again when shown.
			_today = _simulation.State.Date.DayNumber;
			// What may be seen under the Wiki's rule: its key made again only when what it hangs on moves - the rule, the day,
			// the console's debug spy, the end of the game - and nothing of the record or the world read for it (wiki.md,
			// section 10). With fog of war off the key never changes.
			CGameState state = _simulation.State;
			var inputs = (state.GamePlay.WikiIntel, _today, Interface.Map.CShownIntel.Exact(state), _endGame);
			if ((_shown || _built.Count > 0) && inputs != _accessKeyInputs)
			{
				_accessKeyInputs = inputs;
				CWikiAccessKey key = CWikiAccess.KeyOf(state, _player, _endGame);
				if (_builtAccessKey is not { } keptKey || keptKey != key)
				{
					_builtAccessKey = key;
					InvalidateAccessCache();
				}
			}
			// A mod's page, here or in its own window, asks for a page of the Wiki's: the Wiki opens at it. Only a Lua state
			// already made is asked - a page that asked was drawn, and drawing it made the state - and only while no hours
			// run, Show going on to make the page; the ask waits in the state until then.
			if (_madeModPages() is { } asked && asked.TakeWikiOpen() is { } wanted && CWikiAddress.Parse(wanted) is { } address)
			{
				// A command a mod hands over is the mod's, not the player's: it saves only where the save dialog asks.
				Show(address, byMod: true);
			}
		}
		// A mod's motion for the window (CImGuiWindowMotion): hidden, it is still drawn while its way out plays.
		bool drawn = _motion.Step(_shown, _delta);
		if (!_shown)
		{
			// Hidden, it has no keys: Home, End and Ctrl+W go to the game. An Escape owed from before it was hidden by
			// other means is not to shut it again as it is next shown.
			_hasKeys = false;
			_keyShut = false;
			if (!drawn)
			{
				return;
			}
		}
		// The last child is the first asked for input; the mod window keeps that place while it is shown.
		if (GetParent() is { } parent && GetIndex() != parent.GetChildCount() - 1 && parent.GetChild(parent.GetChildCount() - 1) is not CModWindows)
		{
			parent.MoveChild(this, -1);
		}
		// The page is made beside the frame, the game held for it, or at once for a mod's own; meanwhile the last one is
		// drawn, faded under a spinner once it has been waited for a moment.
		if (Tab.Stale)
		{
			Arrive(Tab);
		}
		// A search typed while the game was held, run now that it is not.
		if (_searchOwed && !_gameBusy())
		{
			_searchOwed = false;
			if (_searching)
			{
				AddressEdited();
			}
		}
		Try();

		bool open = true;
		// Where the player last left it, kept with the player's settings, or a 16:9 window centred (CWikiWindowPlacing); set once, the library's
		// own memory of windows not kept for it (wiki.md, section 5).
		if (!_placed)
		{
			_placed = true;
			(Vec2 at, Vec2 size) = CWikiWindowPlacing.First(_place, ImGui.GetIO().DisplaySize);
			ImGui.SetNextWindowPos(at, ImGuiCond.Always);
			ImGui.SetNextWindowSize(size, ImGuiCond.Always);
			_motionHome = at;
			_keeper.Placed();
			// Its title bar alone or over the whole screen, that is the place it goes back to.
			if (_frame.State != EWindowFrameState.Normal)
			{
				_frame.Remember(at, size);
			}
		}
		// The frame's and the title's look, pushed for the window's begin alone (CWikiWindowTheme).
		// On its way in or out it stands off its place, where the player left it, and is faded - over the whole screen or as a
		// bar it is only faded; going, it takes nothing of the pointer. Its alpha pushed under the frame's look, which pops
		// what it pushed as soon as the window is begun; popped as the window is ended.
		bool placing = _motion.Placing && _frame.State == EWindowFrameState.Normal;
		if (placing)
		{
			ImGui.SetNextWindowPos(_motionHome + _motion.Offset, ImGuiCond.Always);
		}
		ImGui.PushStyleVar(ImGuiStyleVar.Alpha, _motion.Alpha);
		(int, int) frameLook = PushFrameLook();
		// The title bar a desktop window's: the bar alone, the whole screen, shut (modwindows.md, section 7, The title
		// bar). Nothing of the window is drawn while its bar stands alone.
		bool began = _frame.Begin("Wiki###openhoiwiki", ref open,
			ImGuiWindowFlags.NoSavedSettings | (_motion.Going ? ImGuiWindowFlags.NoInputs : ImGuiWindowFlags.None));
		Pop(frameLook);
		if (!placing && _frame.DrawnAs == EWindowFrameState.Normal)
		{
			// Where it rests, for the next way in or out to start from.
			_motionHome = ImGui.GetWindowPos();
		}
		// Back as the player left it from its bar or the whole screen: the place it is given is the code's, not a drag of
		// the player's - but for a bar that was dragged alone, which moved the window as a drag of it does.
		if (_frame.DrawnAs == EWindowFrameState.Normal && _stood != EWindowFrameState.Normal)
		{
			_keeper.Placed();
			if (_frame.TakeMoved())
			{
				_keeper.Moved();
			}
		}
		_stood = _frame.DrawnAs;
		// A press over the window is a click on it, whether or not its event came here: with the mod window shown, that
		// window is asked first and hands the library every press over any of the library's windows, so the Wiki's _Input
		// never saw a click on itself and the keys, once lost to a click on the map, never came back. Asked of the
		// pointer, not the focus, which the library gives later in the frame: the focus would answer for the window
		// focused before the click, wherever it landed - a right click on the map kept the keys. Its title bar alone too,
		// the bar clicked.
		if ((ImGui.IsMouseClicked(ImGuiMouseButton.Left) || ImGui.IsMouseClicked(ImGuiMouseButton.Right)
			|| ImGui.IsMouseClicked(ImGuiMouseButton.Middle))
			&& ImGui.IsWindowHovered(ImGuiHoveredFlags.RootAndChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem
				| ImGuiHoveredFlags.AllowWhenBlockedByPopup))
		{
			_clickedOutside = false;
		}
		// The window ended, and its font popped, whatever a drawing throws: a Begin the library is left inside at the
		// frame's end stops a build with its asserts, and every other window of the library is drawn inside it meanwhile.
		try
		{
			if (began)
			{
				PushFont(EWikiFont.Body);
				try
				{
					DrawInside();
				}
				finally
				{
					ImGui.PopFont();
				}
			}
			else
			{
				// Its title bar alone, it has no keys either, focused or not: nothing of it takes them.
				_hasKeys = false;
			}
		}
		finally
		{
			ImGui.End();
			ImGui.PopStyleVar();
		}
		// Escape is read here and not with the window's other keys (TakeKeys), which are read and let go as it is drawn.
		if (!open || _keyShut)
		{
			_shown = false;
			_hasKeys = false;
		}
		_keyShut = false;
		ServeModPage(_shown ? Tab.Page?.ModPage : null);
		if (_go is { } go)
		{
			bool byMod = _goByMod;
			_go = null;
			_goByMod = false;
			Navigate(go, remember: true, byMod);
		}
		if (_goNew is { } goNew)
		{
			bool byMod = _goNewByMod;
			_goNew = null;
			_goNewByMod = false;
			OpenTab(goNew.Address, goNew.Text, goNew.Front, byMod);
		}
		if (_mapWanted > 0)
		{
			int province = _mapWanted;
			_mapWanted = 0;
			_shown = false;
			ShowOnMap?.Invoke(province);
		}
	}

	/// <summary>What the window holds, drawn inside its Begin with the text's font pushed: its place kept, the keys, the bar, the page.</summary>
	private void DrawInside()
	{
		// Kept on the screen: the library remembers where the window stood and how large it was, which on a smaller
		// screen than the last put it partly off it. Moved or sized by the player - a change of what the library gave,
		// with the button held - kept once the button is let go and only where it differs from the place kept; on a
		// screen too small for the least window, or the game's window minimised, neither (CWikiWindowKeeper).
		// Over the whole screen its place is the screen's, neither held to it nor kept from.
		if (_frame.DrawnAs == EWindowFrameState.Normal)
		{
			bool minimised = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Minimized;
			(Vec2? setAt, Vec2? setSize, Content.Settings.CWindowPlace? keep) = _keeper.Drawn(ImGui.GetWindowPos(),
				ImGui.GetWindowSize(), ImGui.GetIO().DisplaySize, minimised, ImGui.IsMouseDown(ImGuiMouseButton.Left));
			if (setSize is { } fitted)
			{
				ImGui.SetWindowSize(fitted);
			}
			if (setAt is { } placed)
			{
				ImGui.SetWindowPos(placed);
			}
			if (keep is not null)
			{
				KeepPlace(keep);
			}
		}
		_id = 0;
		_hasKeys = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
		if (_hasKeys)
		{
			FocusedFrame = Engine.GetProcessFrames();
		}
		// Alt and an arrow, back and forward, while the window has the keys and nothing is typed.
		if (_hasKeys && !ImGui.GetIO().WantTextInput && ImGui.GetIO().KeyAlt)
		{
			if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow, false))
			{
				Step(forward: false);
			}
			else if (ImGui.IsKeyPressed(ImGuiKey.RightArrow, false))
			{
				Step(forward: true);
			}
		}
		TakeKeys();
		// The bar, the tabs and the find bar in the window's look; popped before the page, which is drawn the same in both.
		// Each look pushed is popped in a finally: a drawing that throws - a page's model the drawing does not expect -
		// must not leave the page's colours on the style for every other window of the library (the mod windows), nor
		// the stacks unbalanced at the frame's end.
		(int, int) chrome = PushChrome();
		try
		{
			DrawChromeBackdrop();
			DrawBar();
			DrawTabs();
			if (_finding)
			{
				DrawFindBar();
			}
			ChromeEnds();
			ImGui.Separator();
		}
		finally
		{
			Pop(chrome);
		}
		CWikiTab tab = Tab;
		(int, int) pageFrame = PushPageFrame();
		bool pageBegun = ImGui.BeginChild("ohp_page" + tab.Id, Vec2.Zero, ImGuiChildFlags.None);
		Pop(pageFrame);
		// The child ended whatever the page's drawing throws, as the window is.
		try
		{
			if (pageBegun)
			{
				// The page in the look's own colours, in the Light and Dark looks; the style's in the Classic.
				(int, int) pageLook = PushPage();
				try
				{
					_pageScreenTop = ImGui.GetWindowPos().Y - ImGui.GetScrollY();
					// Where the page is to stand - its top for a new page, where it was left for one stepped back to - once it
					// has been drawn once, for its height to be known; its top at once.
					if (tab.ScrollWanted is { } down && !tab.Stale && (tab.DrawnFrames >= 1 || down <= 0))
					{
						ImGui.SetScrollY(Math.Max(0, Math.Min(down, ImGui.GetScrollMaxY())));
						tab.ScrollWanted = null;
					}
					if (_finding && !ReferenceEquals(_matchedPage, tab.Page))
					{
						Refind(go: false);
					}
					_matchY = null;
					_hoverNow = null;
					long started = Stopwatch.GetTimestamp();
					bool spinning = tab.Spinning;
					if (spinning)
					{
						ImGui.PushStyleVar(ImGuiStyleVar.Alpha, 0.35f);
					}
					try
					{
						if (tab.Page is not null)
						{
							_drawing = tab.Page;
							DrawPage(tab.Page);
						}
						else if (!spinning)
						{
							Disabled(tab.Message.Length > 0 && !tab.Stale ? tab.Message : "…");
						}
					}
					finally
					{
						_drawing = null;
						if (spinning)
						{
							ImGui.PopStyleVar();
						}
					}
					if (spinning)
					{
						DrawSpinner();
					}
					Measure(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
					tab.Scroll = ImGui.GetScrollY();
					tab.DrawnFrames++;
					ScrollToMatch();
				}
				finally
				{
					Pop(pageLook);
				}
			}
		}
		finally
		{
			ImGui.EndChild();
		}
		// Over the page, so drawn after it; the names found in the bar's look, a page's preview in the page's.
		// The list's look pushed only while it is shown (DrawFound asks the same).
		chrome = _found.Count > 0 && (_searching || _overFound) ? PushChrome() : (0, 0);
		try
		{
			DrawFound();
		}
		finally
		{
			Pop(chrome);
		}
		(int, int) previewLook = PushPage();
		try
		{
			DrawHoverPreview();
		}
		finally
		{
			Pop(previewLook);
		}
		DrawCardMenu();
		DrawTableMenu();
		DrawPictureMenu();
	}

	// ---- The window's place and its settings (wiki.md, section 5) -----------------------------------------------------

	/// <summary>Where the player left the window and how large, kept with the player's settings; null until moved or sized.</summary>
	private Content.Settings.CWindowPlace? _place;

	/// <summary>Whether the window has been given its first place.</summary>
	private bool _placed;

	/// <summary>What of the library's place for the window was the player's, and when it is kept.</summary>
	private readonly CWikiWindowKeeper _keeper = new();

	/// <summary>The window's title bar and which of its three ways it stands (<c>modwindows.md</c>, section 7, <i>The title bar</i>).</summary>
	private readonly CImGuiWindowFrame _frame = new();

	/// <summary>How the window stood in the frame before.</summary>
	private EWindowFrameState _stood = EWindowFrameState.Normal;

	/// <summary>
	/// Where the window stands and how large it is, as the player last left it: given by the session before it is first
	/// shown, and told by <see cref="SettingsChanged"/> once the player has moved or sized it and let the button go.
	/// </summary>
	public Content.Settings.CWindowPlace? Place
	{
		get => _place;
		set
		{
			_place = value;
			_keeper.Kept = value;
			_placed = false;
		}
	}

	/// <summary>The text's size, an index of <see cref="CImGuiTypeface.WikiSizes"/>: every Wiki's, kept with the player's settings.</summary>
	public int FontSize
	{
		get => CImGuiTypeface.WikiSize;
		set => CImGuiTypeface.SetWikiSize(value);
	}

	/// <summary>"Show explanations": kept with the player's settings.</summary>
	public bool ExplanationsShown
	{
		get => _hintsShown;
		set => _hintsShown = value;
	}

	/// <summary>
	/// Raised as the text's size or "Show explanations" is chosen in the menu, and as the window is let go of after it was
	/// moved or sized: for the session to write <see cref="FontSize"/>, <see cref="ExplanationsShown"/> and <see cref="Place"/> down.
	/// </summary>
	public event Action? SettingsChanged;

	/// <summary>The place the window was moved or sized to, kept and told.</summary>
	private void KeepPlace(Content.Settings.CWindowPlace place)
	{
		_place = place;
		SettingsChanged?.Invoke();
	}

	/// <summary>A setting chosen in the menu, told.</summary>
	private void SettingChosen() => SettingsChanged?.Invoke();

	/// <summary>A font of the Wiki's pushed, or the one drawn in again where the typeface did not load, so that a pop always matches.</summary>
	private static void PushFont(EWikiFont font) => ImGui.PushFont(CImGuiTypeface.Wiki(font) ?? ImGui.GetFont());

	/// <summary>The keys <see cref="_Input"/> took for the window, acted on inside its frame.</summary>
	private void TakeKeys()
	{
		if (_keyFind)
		{
			_finding = true;
			_findFocus = _findSelectAll = true;
			Refind(go: false);
		}
		if (_keyClose)
		{
			CloseTab(Tab);
		}
		if (_keyNewTab)
		{
			NewTab();
		}
		if (_keyEscape)
		{
			CloseFind();
		}
		if (_keyHome)
		{
			Tab.ScrollWanted = 0;
		}
		if (_keyEnd)
		{
			Tab.ScrollWanted = float.MaxValue;
		}
		_keyFind = _keyClose = _keyNewTab = _keyEscape = _keyHome = _keyEnd = false;
	}
}
