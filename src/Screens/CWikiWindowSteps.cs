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
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The developer's steps the Wiki's window takes from the command line (<c>CSession</c>): pages opened and timed with no
/// hand on it.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- The developer's steps ----------------------------------------------------------------------------------------

	/// <summary>
	/// <c>--wikitry=</c>: steps apart by ';', one each few frames once the page is drawn - <c>tab:ADDRESS</c> opens a tab
	/// behind, <c>front:ADDRESS</c> one in front, <c>go:ADDRESS</c> follows a link, <c>back</c>, <c>forward</c>,
	/// <c>close</c> closes the tab shown, <c>find:TEXT</c>, <c>next</c>, <c>previous</c>, <c>hint:N</c> and the rest the
	/// hints' "[?]" (<see cref="TryHint"/>), <c>preview:ADDRESS</c> holds a
	/// link's card open, <c>size:0</c> to <c>2</c>, <c>contents:N</c> clicks the contents' Nth line, <c>home</c>,
	/// <c>end</c>, <c>scroll:Y</c>, <c>open:N</c> flips the Nth part that opens, <c>perf</c> writes how long the page took
	/// to draw over the next 60 frames, <c>save:html</c> and <c>save:png</c> save the page as the menu's "Share" does,
	/// <c>menu</c> (or <c>savemenu</c>) opens the bar's menu,
	/// <c>mapmode:factions</c> shows the maps in that mode, <c>note:edit</c> and the rest the player's notes (<c>TryNote</c>),
	/// <c>video</c> opens the video export's dialog for the page and <c>video:region=east,from=1941-06-22</c>,
	/// <c>video:export</c> and the rest set its boxes and press its buttons (<see cref="CWikiVideoDialog.Try"/>), and
	/// <c>shot:PATH</c> saves a picture of the screen as it stands, <c>wait:10</c> holds the next step ten seconds of real
	/// time - a map scrolled out of sight for a while, for <c>--perf=</c> - and <c>mapstep:2</c> sets the page's first map
	/// stepped through, a slider's or a switch's, to its second moment, <c>mapstep:play</c> playing it from the first;
	/// <c>frame:full</c>, <c>frame:min</c> and <c>frame:normal</c> leave the window as its title bar's buttons would,
	/// <c>mem</c> writes the memory held - <c>mem:full</c> after a full collection, what is alive - and <c>shut:30</c> shuts
	/// the window as its close button does and opens it again thirty seconds of real time later as the top bar's button
	/// does, the memory written as it is shut, after a full collection just before it is opened, and once its page is shown
	/// and once the record is warmed again, each with how long it took (<c>docs/mechanics/wiki.md</c>, section 5).
	/// </summary>
	private void Try()
	{
		if (_try.Count == 0 || Tab.Stale || PreviewPending || _gameBusy() || ++_tryWait < 12 || Time.GetTicksMsec() < _tryUntil)
		{
			return;
		}
		// While a video is made the next step waits for it, but those that look at or stop the making.
		if (HoldsClock && !(_try.Peek().StartsWith("video:snap=", StringComparison.Ordinal) || _try.Peek() is "video:cancel" or "video:leave"))
		{
			return;
		}
		_tryWait = 0;
		string step = _try.Dequeue();
		int colon = step.IndexOf(':');
		string verb = colon < 0 ? step : step[..colon], rest = colon < 0 ? "" : step[(colon + 1)..];
		GD.Print($"Wiki try: {step} (at {Time.GetTicksMsec()} ms)");
		switch (verb)
		{
			case "frame" when rest is "full" or "min" or "normal":
				_frame.Set(rest == "full" ? EWindowFrameState.Full : rest == "min" ? EWindowFrameState.Minimised : EWindowFrameState.Normal);
				break;
			case "tab" or "front" when CWikiAddress.Parse(rest) is { } address:
				OpenTab(address, "", verb == "front");
				break;
			case "go" when CWikiAddress.Parse(rest) is { } address:
				Navigate(address, remember: true);
				break;
			case "back":
				Step(forward: false);
				break;
			case "forward":
				Step(forward: true);
				break;
			case "close":
				_keyClose = true;
				break;
			case "find":
				_finding = true;
				_findText = rest;
				Refind(go: true);
				break;
			case "next":
				FindStep(1);
				break;
			case "previous":
				FindStep(-1);
				break;
			case "preview":
				_forcedPreview = CWikiAddress.Parse(rest);
				break;
			case "address":
				// What is typed into the address box, and Enter: --click's keys reach the box only once a hand has clicked it.
				_address = rest;
				AddressEdited();
				GoToAddress();
				break;
			case "tabtip":
				_forcedTabTip = true;
				break;
			case "size" when int.TryParse(rest, out int size):
				CImGuiTypeface.SetWikiSize(size);
				break;
			case "hint":
				TryHint(rest);
				break;
			case "contents" when int.TryParse(rest, out int heading) && heading >= 0 && heading < Tab.HeadingY.Count:
				Tab.ScrollWanted = Math.Max(0, Tab.HeadingY[heading] - 4);
				break;
			case "home":
				_keyHome = true;
				break;
			case "end":
				_keyEnd = true;
				break;
			case "scroll" when float.TryParse(rest, System.Globalization.CultureInfo.InvariantCulture, out float down):
				Tab.ScrollWanted = down;
				break;
			case "open" when int.TryParse(rest, out int part) && Tab.Page is { } page:
				_drawing = page;
				Flip("p" + part);
				_drawing = null;
				break;
			case "mem":
				GD.Print($"Wiki try: memory {Memory(rest == "full")}");
				break;
			case "shut" when double.TryParse(rest, System.Globalization.CultureInfo.InvariantCulture, out double shut):
				GD.Print($"Wiki try: shut, memory {Memory(full: false)}");
				_shown = false;
				_openAgainAt = Time.GetTicksMsec() + (ulong)Math.Max(0, shut * 1000);
				break;
			case "perf":
				_perfFrames = 60;
				_perfMost = _perfSum = 0;
				break;
			case "save" when rest == "html" && Tab.Page is { } saved:
				Export.SavePage(saved, MadeOn(Tab));
				break;
			case "save" when rest == "png" && Tab.Page is { } pictured:
				Export.AskPicture(pictured, MadeOn(Tab));
				break;
			case "menu" or "savemenu":
				// The bar's menu, where "Share" holds what the Save menu did.
				_menuWanted = true;
				break;
			case "mapmode" when CWikiMapColouring.Named(rest) is { } mode:
				_mapMode = mode;
				break;
			case "note":
				TryNote(rest);
				break;
			case "card" when Tab.Page is { } carded && CWikiCard.Has(carded):
				// A card as the menus make it; "card:bare" without pictures.
				_cardsBare = rest == "bare";
				_cardWanted = (carded, MadeOn(Tab), _cardsBare, false, true);
				break;
			case "cardmenu":
				_cardMenuWanted = true;
				break;
			case "squares" when Tab.Page?.Squares is { } squares:
				DisplayServer.ClipboardSet(squares);
				GD.Print($"Wiki squares copied:\n{squares}");
				break;
			case "video":
				Video.Try(rest, Tab.Page);
				break;
			case "shot":
				TryShot(rest);
				break;
			case "wait" when double.TryParse(rest, System.Globalization.CultureInfo.InvariantCulture, out double seconds):
				_tryUntil = Time.GetTicksMsec() + (ulong)Math.Max(0, seconds * 1000);
				break;
			case "mapstep" when Tab.Page is { } stepped && SteppedMap(stepped) is { } scene:
				// The page's first map stepped through - a slider's or a switch's - set to a moment, from 1, or played.
				StrongBox<(int Index, bool Playing, double Due)> state = _sliders.GetValue(scene, _ => new((0, false, 0)));
				state.Value = rest == "play" ? (0, true, 0) : (int.TryParse(rest, out int to) ? to - 1 : 0, false, 0);
				break;
		}
	}

	/// <summary>The scene of a page's first map stepped through: a slider's, or a strip laid out as a slider or a switch.</summary>
	private static CWikiMapScene? SteppedMap(CWikiPage page)
	{
		foreach (CWikiBlock block in page.Sections.SelectMany(section => section.Blocks))
		{
			if (block.MapSlider is { } slider)
			{
				return slider;
			}
			if (block.MapStrip is { Scene: { } scene, Layout: EWikiMapLayout.Slider or EWikiMapLayout.Switch })
			{
				return scene;
			}
		}
		return null;
	}

	/// <summary>How long the page took to draw, written once over the frames <c>perf</c> asked for.</summary>
	private void Measure(double ms)
	{
		if (_perfFrames <= 0)
		{
			return;
		}
		_perfMost = Math.Max(_perfMost, ms);
		_perfSum += ms;
		if (--_perfFrames == 0)
		{
			GD.Print($"Wiki try: the page drew in {_perfSum / 60:0.00} ms a frame, at most {_perfMost:0.00} ms.");
		}
	}

	/// <summary>When <c>shut:</c> opens the window again, in the engine's milliseconds; 0 with none due.</summary>
	private ulong _openAgainAt;

	/// <summary>When <c>shut:</c> opened the window again, and whether its page and its warming have been seen done since.</summary>
	private ulong _openedAgainAt;
	private bool _openedPageSeen, _openedWarmSeen;

	/// <summary>
	/// Each frame, for <c>shut:</c>: shut, the window opened again once its time is up, the memory written first; shown,
	/// how long its page and then the record's warming took since, each written once.
	/// </summary>
	private void TryShut()
	{
		if (!_shown && _openAgainAt != 0 && Time.GetTicksMsec() >= _openAgainAt && !_gameBusy())
		{
			_openAgainAt = 0;
			GD.Print($"Wiki try: about to open again, memory {Memory(full: true)}");
			_openedAgainAt = Time.GetTicksMsec();
			_openedPageSeen = _openedWarmSeen = false;
			Toggle();
			return;
		}
		if (!_shown || _openedAgainAt == 0)
		{
			return;
		}
		ulong took = Time.GetTicksMsec() - _openedAgainAt;
		// The page shown is the window's own: seen whether or not a step of warming holds the game meanwhile.
		if (!_openedPageSeen && !Tab.Stale)
		{
			_openedPageSeen = true;
			GD.Print($"Wiki try: opened again, its page shown after {took} ms, memory {Memory(full: false)}");
		}
		if (_openedPageSeen && !_openedWarmSeen && !_gameBusy() && !_warming && _making is null && !_wiki.WarmWanted(_simulation.State))
		{
			_openedWarmSeen = true;
			_openedAgainAt = 0;
			GD.Print($"Wiki try: opened again, the record warmed after {took} ms, memory {Memory(full: false)}");
		}
	}

	/// <summary>The memory held, for <c>mem</c> and <c>shut:</c>: the managed heap, what the collector has taken from the system, and the process's resident set - with <paramref name="full"/>, after a full collection.</summary>
	private static string Memory(bool full)
	{
		const double Mb = 1024 * 1024;
		long rss = System.Environment.WorkingSet;
		string before = "";
		if (full)
		{
			var clock = Stopwatch.StartNew();
			GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
			before = $"resident before the collection {rss / Mb:0} MB, the collection {clock.ElapsedMilliseconds} ms; ";
			rss = System.Environment.WorkingSet;
		}
		GCMemoryInfo info = GC.GetGCMemoryInfo();
		return $"{before}managed {GC.GetTotalMemory(false) / Mb:0} MB, committed {info.TotalCommittedBytes / Mb:0} MB, resident {rss / Mb:0} MB";
	}
}
