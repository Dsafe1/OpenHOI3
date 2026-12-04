using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Godot;
using ImGuiNET;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The Wiki's video export in a game being played (<c>docs/mechanics/video.md</c>, section 8): the dialog the Save menu
/// opens - the region, a preset or the page's own map; the first and last day; the days a second; the file - filled for a
/// campaign's or a war's page with its area and its days; then, once asked, the clock paused and held (<see cref="HoldsClock"/>),
/// the video made off-screen by <see cref="CWikiVideoExport"/> frame by frame while no hours run, a window showing the
/// frames done with a Cancel button, and at its end where it went. The game is left paused. Its windows are the Wiki's
/// own, drawn with Dear ImGui; nothing here changes the game or writes into the install.
/// </summary>
public sealed class CWikiVideoDialog
{
	/// <summary>The film's size, as the developer's switch makes it by default.</summary>
	private static readonly Vector2I FilmSize = new(1920, 1080);

	private static readonly Vec4 Amber = new(0.886f, 0.635f, 0.149f, 1f);

	private readonly Node _owner;
	private readonly CWikiWords _w;
	private readonly Func<string, string> _localise;
	private readonly Func<CGameState> _state;
	private readonly Func<CMap?> _map;
	private readonly Func<bool> _gameBusy;
	private readonly Func<CPace> _pace;

	/// <summary>The map's surface the frames are drawn through, where there is one; the player's folder; the install, never written into.</summary>
	public Func<OpenHOI3.Map.CMapSurface?> Surface { get; init; } = () => null;

	public Func<string> UserFolder { get; init; } = () => "";

	public Func<string> InstallFolder { get; init; } = () => "";

	private bool _open;
	/// <summary>The dialog asked for while hours ran: opened once they are collected.</summary>
	private (CWikiPage? Page, bool General)? _asked;
	private CWikiVideoPlan? _plan;
	/// <summary>The page's title, which a film of its region is called by; whether the file's name was typed, and is then kept.</summary>
	private string _pageTitle = "";
	private bool _outputTyped;
	private string? _ffmpeg;
	private string _fault = "";

	/// <summary>The making: asked and waiting for the hours in flight to be collected, then running; and what it ended with.</summary>
	private bool _pending;
	private CWikiVideoPlan? _planToRun;
	private CWikiVideoExport? _export;
	private Task<bool>? _running;
	private string _result = "";
	private string _resultPath = "";
	private bool _resultShown;
	private string _title = "";

	public CWikiVideoDialog(Node owner, CWikiWords words, Func<string, string> localise, Func<CGameState> state, Func<CMap?> map,
		Func<bool> gameBusy, Func<CPace> pace)
	{
		_owner = owner;
		_w = words;
		_localise = localise;
		_state = state;
		_map = map;
		_gameBusy = gameBusy;
		_pace = pace;
	}

	/// <summary>Whether a video is asked for or being made: the session runs no hour meanwhile, the clock paused.</summary>
	public bool HoldsClock => _pending || _running is { IsCompleted: false };

	/// <summary>
	/// Whether the menu may offer an export: a game of one, the Wiki's map known. A game between several machines is not paused
	/// for one player's film.
	/// </summary>
	public bool Offered => _map() is not null && !_pace().Multiplayer;

	/// <summary>
	/// The dialog opened for a page - a campaign's or a war's filled with its area and days, any other's with the whole
	/// playthrough over Europe and its map offered - read while no hours run; not while a video is being made.
	/// </summary>
	public void Open(CWikiPage? page, bool general = false)
	{
		if (HoldsClock || _map() is not { } map)
		{
			return;
		}
		if (_gameBusy())
		{
			// Hours in flight: opened on the first frame they are collected.
			_asked = (page, general);
			return;
		}
		_asked = null;
		var record = new CWikiRecord(_state(), _w) { Map = map };
		_plan = CWikiVideoPlan.For(record, page, map.Width, map.Height, (double)FilmSize.X / FilmSize.Y);
		if (general)
		{
			// The region and the days of the whole playthrough, the page's map still offered.
			_plan.Region = CWikiVideoPlan.Presets[0];
			_plan.From = CWikiVideoPlan.DateText(_plan.RecordFrom);
			_plan.To = CWikiVideoPlan.DateText(_plan.RecordTo);
			_plan.DaysPerSecond = CWikiVideoPlan.DefaultDaysPerSecond;
		}
		_pageTitle = page?.Title ?? "";
		_ffmpeg = CWikiVideoPlan.FindProgram("ffmpeg", System.Environment.GetEnvironmentVariable("PATH"), OperatingSystem.IsWindows());
		_outputTyped = false;
		_fault = "";
		Rename();
		_open = true;
		_resultShown = false;
	}

	/// <summary>The dialog's window and the making's, as the frame draws them.</summary>
	public void Draw()
	{
		if (_asked is { } asked && !_gameBusy())
		{
			Open(asked.Page, asked.General);
		}
		ImGui.PushFont(CImGuiTypeface.Wiki(EWikiFont.Body) ?? ImGui.GetFont());
		if (_open && _plan is not null)
		{
			DrawDialog(_plan);
		}
		Advance();
		if (_pending || _export is not null || _resultShown)
		{
			DrawProgress();
		}
		ImGui.PopFont();
	}

	/// <summary>The title and, where it was not typed, the file named again after the region or the days changed.</summary>
	private void Rename()
	{
		if (_plan is null)
		{
			return;
		}
		_plan.Title = _plan.Region == CWikiVideoPlan.PageRegion && _pageTitle.Length > 0 ? _pageTitle : RegionName(_plan.Region);
		if (!_outputTyped)
		{
			string folder = Path.GetFullPath(Path.Combine(UserFolder(), CWikiExport.Folder));
			_plan.Output = CWikiVideoPlan.OutputIn(folder, CWikiVideoPlan.FileStem(_plan.Title, _plan.From, _plan.To), _ffmpeg is not null);
		}
	}

	private string RegionName(string region) => region switch
	{
		CWikiVideoPlan.PageRegion => _plan?.Subject switch
		{
			EWikiKind.Campaign => _w.Text("WIKI_VIDEO_AREA_CAMPAIGN", "This campaign's area"),
			EWikiKind.War => _w.Text("WIKI_VIDEO_AREA_WAR", "This war's area"),
			_ => _w.Text("WIKI_VIDEO_AREA_PAGE", "Around this page's map"),
		},
		"europe" => _w.Text("WIKI_VIDEO_AREA_EUROPE", "Europe"),
		"east" => _w.Text("WIKI_VIDEO_AREA_EAST", "Eastern Europe"),
		"mediterranean" => _w.Text("WIKI_VIDEO_AREA_MEDITERRANEAN", "The Mediterranean"),
		"asia" => _w.Text("WIKI_VIDEO_AREA_ASIA", "Asia"),
		"pacific" => _w.Text("WIKI_VIDEO_AREA_PACIFIC", "The Pacific"),
		"world" => _w.Text("WIKI_VIDEO_AREA_WORLD", "The world"),
		_ => region,
	};

	private void DrawDialog(CWikiVideoPlan plan)
	{
		bool open = true;
		ImGui.SetNextWindowSize(new Vec2(640, 0), ImGuiCond.Appearing);
		if (!ImGui.Begin(_w.Text("WIKI_VIDEO_TITLE", "Export a video") + "###ohp_video", ref open, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse))
		{
			ImGui.End();
			_open = open;
			return;
		}
		bool changed = false;
		float field = 22 * ImGui.GetFontSize();

		// The region: the page's own map first, where it has one, then the presets.
		ImGui.SetNextItemWidth(field);
		if (ImGui.BeginCombo(_w.Text("WIKI_VIDEO_REGION", "Region") + "##region", RegionName(plan.Region)))
		{
			if (plan.PageView is not null && Choice(CWikiVideoPlan.PageRegion, plan))
			{
				changed = true;
			}
			foreach (string preset in CWikiVideoPlan.Presets)
			{
				changed |= Choice(preset, plan);
			}
			ImGui.EndCombo();
		}

		// The days.
		string from = plan.From, to = plan.To;
		ImGui.SetNextItemWidth(8 * ImGui.GetFontSize());
		if (ImGui.InputText(_w.Text("WIKI_VIDEO_FROM", "First day") + "##from", ref from, 16))
		{
			plan.From = from;
			changed = true;
		}
		ImGui.SameLine();
		ImGui.SetNextItemWidth(8 * ImGui.GetFontSize());
		if (ImGui.InputText(_w.Text("WIKI_VIDEO_TO", "Last day") + "##to", ref to, 16))
		{
			plan.To = to;
			changed = true;
		}
		ImGui.SameLine();
		if (ImGui.Button(_w.Text("WIKI_VIDEO_WHOLE", "Whole playthrough") + "##whole"))
		{
			plan.From = CWikiVideoPlan.DateText(plan.RecordFrom);
			plan.To = CWikiVideoPlan.DateText(plan.RecordTo);
			changed = true;
		}
		Muted(_w.Text("WIKI_VIDEO_RECORD_SPAN", "The record runs from $FROM$ to $TO$.", ("FROM", _w.Date(plan.RecordFrom)), ("TO", _w.Date(plan.RecordTo))));

		// The speed, and how long the film runs.
		int speed = plan.DaysPerSecond;
		ImGui.SetNextItemWidth(field);
		if (ImGui.SliderInt(_w.Text("WIKI_VIDEO_SPEED", "Days a second") + "##speed", ref speed, 1, 30))
		{
			plan.DaysPerSecond = Math.Clamp(speed, 1, CWikiVideoPlan.MostDaysPerSecond);
		}
		int frames = plan.Frames;
		if (frames > 0)
		{
			int seconds = (int)Math.Ceiling(frames / (double)Math.Max(1, plan.DaysPerSecond));
			Muted(_w.Text("WIKI_VIDEO_LENGTH", "A frame a day, $FRAMES$ in all: $MINUTES$:$SECONDS$ of film at $WIDTH$ by $HEIGHT$, without sound.",
				("FRAMES", CWikiWords.Figure(frames)),
				("MINUTES", (seconds / 60).ToString(CultureInfo.InvariantCulture)), ("SECONDS", (seconds % 60).ToString("00", CultureInfo.InvariantCulture)),
				("WIDTH", FilmSize.X.ToString(CultureInfo.InvariantCulture)), ("HEIGHT", FilmSize.Y.ToString(CultureInfo.InvariantCulture))));
		}

		// The file.
		string output = plan.Output;
		ImGui.SetNextItemWidth(field * 1.6f);
		if (ImGui.InputText(_w.Text("WIKI_VIDEO_FILE", "File") + "##file", ref output, 1024))
		{
			plan.Output = output;
			_outputTyped = true;
		}
		if (_ffmpeg is null)
		{
			Muted(_w.Text("WIKI_VIDEO_NO_FFMPEG", "ffmpeg was not found, so the frames will be written as PNG pictures into a folder, one a day."));
		}
		if (changed)
		{
			_fault = "";
			Rename();
		}
		if (_fault.Length > 0)
		{
			ImGui.PushStyleColor(ImGuiCol.Text, Amber);
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + field * 1.8f);
			ImGui.TextUnformatted(_fault);
			ImGui.PopTextWrapPos();
			ImGui.PopStyleColor();
		}

		ImGui.Separator();
		ImGui.BeginDisabled(HoldsClock);
		if (ImGui.Button(_w.Text("WIKI_VIDEO_EXPORT", "Export") + "##export"))
		{
			Start(plan);
		}
		ImGui.EndDisabled();
		ImGui.SameLine();
		if (ImGui.Button(_w.Text("WIKI_VIDEO_CLOSE", "Cancel") + "##close"))
		{
			open = false;
		}
		ImGui.SameLine();
		Muted(_w.Text("WIKI_VIDEO_PAUSES", "The game is paused while the video is made, and left paused."));
		ImGui.End();
		_open = open && _open;
	}

	/// <summary>A region in the combo's list; true where it was chosen.</summary>
	private bool Choice(string region, CWikiVideoPlan plan)
	{
		if (!ImGui.Selectable(RegionName(region) + "##" + region, plan.Region == region) || plan.Region == region)
		{
			return false;
		}
		plan.Region = region;
		return true;
	}

	private static void Muted(string text)
	{
		ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled]);
		ImGui.TextUnformatted(text);
		ImGui.PopStyleColor();
	}

	/// <summary>
	/// Export: the plan checked, the file made whole - below the Wiki's folder where it was given bare, a folder of PNGs where
	/// there is no ffmpeg for a film, never in the install, its links followed, and never over a file or a folder of frames
	/// already there - and the clock paused; the making begins once no hours run.
	/// </summary>
	private void Start(CWikiVideoPlan plan)
	{
		if (plan.Fault(_w) is { } fault)
		{
			_fault = fault;
			return;
		}
		if (_pace().Multiplayer)
		{
			_fault = _w.Text("WIKI_VIDEO_SHARED", "A video is not made in a game between several machines: it would stop the game for everyone.");
			return;
		}
		string folder = Path.GetFullPath(Path.Combine(UserFolder(), CWikiExport.Folder));
		string output = plan.Output.Trim();
		try
		{
			output = Path.IsPathRooted(output) ? output : Path.Combine(folder, output);
			if (CWikiVideoPlan.Inside(output, InstallFolder(), OperatingSystem.IsWindows()))
			{
				_fault = _w.Text("WIKI_VIDEO_INSTALL", "The game's install is never written to: choose another folder.");
				return;
			}
		}
		catch (Exception bad) when (bad is ArgumentException or NotSupportedException or PathTooLongException)
		{
			_fault = bad.Message;
			return;
		}
		if (CWikiVideoPlan.IsFilm(output) && _ffmpeg is null)
		{
			output = Path.Combine(Path.GetDirectoryName(output) ?? folder, Path.GetFileNameWithoutExtension(output)) + Path.DirectorySeparatorChar;
		}
		// Typed or offered, never over what is there: " (2)" and on, as the name offered is chosen.
		try
		{
			output = CWikiVideoPlan.Free(output);
		}
		catch (Exception bad) when (bad is IOException or UnauthorizedAccessException)
		{
			_fault = bad.Message;
			return;
		}
		_fault = "";
		_title = plan.Title;
		_resultPath = output;
		_result = "";
		_resultShown = false;
		_pace().Pause();
		_pending = true;
		_open = false;
		_planToRun = plan;
	}

	/// <summary>The making begun once the hours in flight are collected, and taken in once it has ended.</summary>
	private void Advance()
	{
		if (_pending && !_gameBusy() && _planToRun is { } plan && _map() is { } map)
		{
			_pending = false;
			_planToRun = null;
			_export = new CWikiVideoExport
			{
				State = _state(),
				Map = map,
				Localise = _localise,
				Surface = Surface(),
				Output = _resultPath,
				Area = plan.Region == CWikiVideoPlan.PageRegion ? "europe" : plan.Region,
				View = plan.Region == CWikiVideoPlan.PageRegion ? plan.PageView : null,
				From = plan.From,
				To = plan.To,
				Fps = plan.DaysPerSecond,
				Size = FilmSize,
				Ffmpeg = _ffmpeg ?? "ffmpeg",
				Busy = _gameBusy,
				Directories = Directories(),
			};
			_owner.AddChild(_export);
			_running = _export.Run();
		}
		if (_running is { IsCompleted: true } && _export is { } export)
		{
			bool written = _running.Status == TaskStatus.RanToCompletion && _running.Result;
			string path = _resultPath;
			_result = written
				? _w.Text("WIKI_VIDEO_WRITTEN", "The video is written: $PATH$", ("PATH", path))
				: export.Cancelled
					? _w.Text("WIKI_VIDEO_CANCELLED", "Cancelled after $FRAMES$. What was made is in $PATH$", ("FRAMES", _w.Counted(export.Done, "WIKI_VIDEO_FRAMES", "frame", "frames")), ("PATH", path))
					: _w.Text("WIKI_VIDEO_FAILED", "The video was not written: $REASON$", ("REASON", export.Failure ?? _running.Exception?.GetBaseException().Message ?? "?"));
			GD.Print($"Wiki video: {_result}");
			_resultShown = true;
			export.QueueFree();
			_export = null;
			_running = null;
		}
	}

	/// <summary>The making's window: the frames done of all, the day reached and Cancel; at its end, where the video went.</summary>
	private void DrawProgress()
	{
		ImGui.SetNextWindowSize(new Vec2(560, 0), ImGuiCond.Appearing);
		Vec2 display = ImGui.GetIO().DisplaySize;
		ImGui.SetNextWindowPos(new Vec2(display.X / 2, display.Y / 3), ImGuiCond.Appearing, new Vec2(0.5f, 0.5f));
		bool keep = true;
		if (!ImGui.Begin(_w.Text("WIKI_VIDEO_MAKING", "Making a video") + "###ohp_video_progress", ref keep, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse))
		{
			ImGui.End();
			return;
		}
		float width = 28 * ImGui.GetFontSize();
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
		if (_resultShown)
		{
			ImGui.TextUnformatted(_result);
			ImGui.PopTextWrapPos();
			ImGui.Separator();
			string folder = _resultPath.EndsWith(Path.DirectorySeparatorChar) ? _resultPath : Path.GetDirectoryName(_resultPath) ?? "";
			if (Directory.Exists(folder) && ImGui.Button(_w.Text("WIKI_VIDEO_OPEN_FOLDER", "Open folder") + "##openfolder"))
			{
				OS.ShellOpen(folder);
			}
			ImGui.SameLine();
			if (ImGui.Button(_w.Text("WIKI_VIDEO_COPY_PATH", "Copy path") + "##copypath"))
			{
				ImGui.SetClipboardText(_resultPath);
			}
			ImGui.SameLine();
			if (ImGui.Button(_w.Text("WIKI_VIDEO_DONE", "Close") + "##donevideo") || !keep)
			{
				_resultShown = false;
			}
			ImGui.End();
			return;
		}
		ImGui.TextUnformatted(_w.Text("WIKI_VIDEO_OF", "$TITLE$, into $PATH$", ("TITLE", _title), ("PATH", _resultPath)));
		ImGui.PopTextWrapPos();
		if (_export is { Frames: > 0 } export)
		{
			ImGui.ProgressBar(export.Done / (float)export.Frames, new Vec2(width, 0),
				_w.Text("WIKI_VIDEO_DONE_OF", "$DONE$ of $FRAMES$ frames", ("DONE", CWikiWords.Figure(export.Done)), ("FRAMES", CWikiWords.Figure(export.Frames))));
			if (export.Day.Length > 0)
			{
				Muted(export.Day);
			}
		}
		else
		{
			Muted(_w.Text("WIKI_VIDEO_READING", "Reading the record…"));
		}
		Muted(_w.Text("WIKI_VIDEO_PAUSED", "The game is paused while the video is made."));
		if (ImGui.Button(_w.Text("WIKI_VIDEO_CANCEL", "Cancel") + "##cancelvideo") || !keep)
		{
			Cancel();
		}
		ImGui.End();
	}

	/// <summary>Stops a video asked for or being made; what was written of it stays.</summary>
	private void Cancel()
	{
		if (_pending)
		{
			_pending = false;
			_planToRun = null;
			return;
		}
		_export?.Cancel();
	}

	/// <summary>
	/// A step of <c>--wikitry=</c>'s <c>video</c> (<see cref="CWikiWindow"/>): with nothing, the dialog opened for the page
	/// shown; <c>region=europe</c>, <c>from=1940-05-10</c>, <c>to=1940-06-25</c>, <c>speed=4</c> and <c>file=NAME</c> set its
	/// boxes, several apart by ','; <c>export</c> presses Export, <c>cancel</c> Cancel, and <c>snap=PATH</c> saves a picture
	/// of the screen - the only two the Wiki's steps play while a video is being made.
	/// </summary>
	public void Try(string rest, CWikiPage? page)
	{
		if (rest.Length == 0)
		{
			Open(page);
			return;
		}
		if (rest == "export" && _plan is not null)
		{
			Start(_plan);
			if (_fault.Length > 0)
			{
				GD.PrintErr($"Wiki try: video: {_fault}");
			}
			return;
		}
		if (rest == "cancel")
		{
			Cancel();
			return;
		}
		if (rest == "leave")
		{
			// The making's node freed mid-way, as leaving the game frees it: what it leaves behind - vsync, ffmpeg, the film -
			// is to be looked at after. The dialog forgets it, as it would be gone with the game.
			if (_export is { } export)
			{
				OpenHOI3.Map.CMapSurface? surface = export.Surface;
				GD.Print($"Wiki try: video: left after {export.Done} frames, the making's node freed; the map's surface holds " +
					$"{surface?.MirrorCount.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "no"} off-screen views");
				export.QueueFree();
				_export = null;
				_running = null;
				// Its view of the surface let go with it (_ExitTree): told once the node is gone.
				if (surface is not null)
				{
					_owner.GetTree().CreateTimer(0.25).Timeout += () =>
					{
						if (GodotObject.IsInstanceValid(surface))
						{
							GD.Print($"Wiki try: video: the making's node gone, the map's surface holds {surface.MirrorCount} off-screen views");
						}
					};
				}
			}
			return;
		}
		if (rest.StartsWith("snap=", StringComparison.Ordinal))
		{
			// A picture of the screen now, the making's window on it.
			using Image? screen = _owner.GetViewport()?.GetTexture()?.GetImage();
			string path = rest["snap=".Length..];
			Error error = screen is null ? Error.Unavailable : screen.SavePng(path);
			GD.Print(error == Error.Ok ? $"Wiki try: saved {path}" : $"Wiki try: could not save {path}: {error}");
			return;
		}
		if (_plan is null)
		{
			Open(page);
		}
		if (_plan is not { } plan)
		{
			return;
		}
		foreach (string part in rest.Split(',', StringSplitOptions.RemoveEmptyEntries))
		{
			int equals = part.IndexOf('=');
			string key = equals < 0 ? part : part[..equals], value = equals < 0 ? "" : part[(equals + 1)..];
			switch (key)
			{
				case "region":
					plan.Region = value;
					break;
				case "from":
					plan.From = value;
					break;
				case "to":
					plan.To = value;
					break;
				case "speed" when int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int speed):
					plan.DaysPerSecond = speed;
					break;
				case "file":
					plan.Output = value;
					_outputTyped = true;
					break;
			}
		}
		Rename();
	}

	/// <summary>The session's folders, for the film's credit (<see cref="CWikiVideoExport.Directories"/>).</summary>
	public Func<OpenHOI3.Content.CDirectorySettings?> Directories { get; init; } = () => null;
}
