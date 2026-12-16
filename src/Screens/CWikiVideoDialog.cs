using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Godot;
using ImGuiNET;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The Wiki's map video in a game being played (<c>docs/mechanics/video.md</c>, section 8): the dialog the Save menu's
/// one item opens - the region, a preset or the page's own map; the first and last day; the days and the frames a second; the shading
/// and what is drawn over the land; the format, a WebM, an MP4 or PNG pictures; the file - filled for a campaign's or a
/// war's page with its area and its days; then, once
/// asked, the clock paused and held (<see cref="HoldsClock"/>), the video made off-screen by <see cref="CWikiVideoExport"/>
/// frame by frame while no hours run, a window showing the frames done with a Cancel button, and at its end what was
/// written, its length and its size. The game is left paused. Its windows are the Wiki's own, drawn with Dear ImGui;
/// nothing here changes the game or writes into the install.
/// </summary>
public sealed partial class CWikiVideoDialog
{
	/// <summary>The film's size, as the developer's switch makes it by default.</summary>
	private static readonly Vector2I FilmSize = new(1920, 1080);

	private static readonly Vec4 Amber = new(0.886f, 0.635f, 0.149f, 1f);

	/// <summary>The windows put over the whole screen that the dialog's two windows have each put themselves in front of (<see cref="CImGuiWindowFrame.KeepInFront"/>).</summary>
	private int _dialogFront, _progressFront;

	private readonly Node _owner;
	private readonly CWikiWords _w;
	private readonly Func<string, string> _localise;
	private readonly Func<CGameState> _state;
	private readonly Func<CMap?> _map;
	private readonly Func<bool> _gameBusy;
	private readonly Func<CPace> _pace;

	/// <summary>The map's surface the frames are drawn through, where there is one; the player's folder; the install, never written into.</summary>
	public Func<OpenHOI3.Map.CMapSurface?> Surface { get; init; } = () => null;

	/// <summary>The far counter and the sprites the divisions' counters are drawn with (<see cref="CWikiVideoExport.Counters"/>).</summary>
	public Func<(OpenHOI3.Map.CCounterKind Kind, OpenHOI3.Gui.CGuiContext Gui)?> Counters { get; init; } = () => null;

	public Func<string, Texture2D?> Picture { get; init; } = _ => null;

	/// <summary>
	/// What the reader may see of the Wiki under the game's rule on its intelligence (<see cref="CWikiAccess"/>), which cuts a
	/// film at a year before the game's day (<see cref="CWikiVideoPlan.LastHourFor"/>; <c>video.md</c>, section 8). Reads the
	/// game: asked only while no hours run.
	/// </summary>
	public required Func<CWikiAccess> Reader { get; init; }

	/// <summary>Whether a film has days to show the reader, as last read while no hours ran (<see cref="HasDays"/>).</summary>
	private bool _hasDays = true;

	/// <summary>
	/// Whether a film has days to show the reader (<see cref="CWikiVideoPlan.HasDays"/>): false under a restricted rule while
	/// the record is younger than a year, where the menu does not offer one. Read again only while no hours run.
	/// </summary>
	public bool HasDays
	{
		get
		{
			if (!_gameBusy())
			{
				_hasDays = CWikiVideoPlan.HasDays(Reader());
			}
			return _hasDays;
		}
	}

	/// <summary>
	/// The shading, the overlay and the frames a second chosen last, kept for the session: they hang on no page, where the
	/// region, the days and the days a second are filled afresh for each page the dialog is opened on.
	/// </summary>
	private EWikiMapMode _shading = EWikiMapMode.Factions;

	private EWikiVideoOverlay _overlay = EWikiVideoOverlay.Numbers;

	private int _fps = CWikiVideoPlan.DefaultFramesPerSecond;

	/// <summary>The MP4's preset chosen last, kept for the session as the shading is.</summary>
	private EWikiVideoPreset _preset = EWikiVideoPreset.Normal;

	public Func<string> UserFolder { get; init; } = () => "";

	public Func<string> InstallFolder { get; init; } = () => "";

	/// <summary>
	/// The Wiki's savings, whose save dialog asks where a video goes (<see cref="CWikiExport.AskWhere"/>); with none, or where
	/// the system has no such dialog, the dialog's own File box says, as it did before there was one.
	/// </summary>
	public CWikiExport? Ask { get; init; }

	/// <summary>Whether the system's save dialog asks where a video goes: a film, not the pictures, which go to a folder named in the box.</summary>
	private bool AsksWhere(CWikiVideoPlan plan) =>
		Ask is not null && plan.Format != EWikiVideoFormat.Frames && DisplayServer.HasFeature(DisplayServer.Feature.NativeDialogFile);

	private bool _open;
	/// <summary>The dialog asked for while hours ran, and for which page: opened once they are collected.</summary>
	private bool _asked;
	private CWikiPage? _askedPage;
	private CWikiVideoPlan? _plan;
	/// <summary>The page's title, which a film of its region is called by; whether the file's name was typed, and is then kept.</summary>
	private string _pageTitle = "";
	private bool _outputTyped;
	private CWikiVideoEncoders _encoders = new();
	private string _fault = "";

	/// <summary>The making: asked and waiting for the hours in flight to be collected, then running; and what it ended with.</summary>
	private bool _pending;
	private CWikiVideoPlan? _planToRun;
	private CWikiVideoExport? _export;
	private Task<bool>? _running;
	private string _result = "";
	private string _resultPath = "";
	private EWikiVideoFormat _resultFormat;
	private EWikiVideoPreset _resultPreset;
	private CWikiVideoDiscord? _resultDiscord;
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
	public bool HoldsClock => Making || _estimator?.Holds == true;

	/// <summary>Whether a video is asked for or being made - not the estimate's samples, which give way to it.</summary>
	private bool Making => _pending || _running is { IsCompleted: false };

	/// <summary>The MP4's estimate by samples (<see cref="CWikiVideoEstimator"/>), made with the dialog's first opening.</summary>
	private CWikiVideoEstimator? _estimator;

	private CWikiVideoEstimator Estimator => _estimator ??= new CWikiVideoEstimator(_owner, _pace(), (plan, presets, folder) =>
		NewExport(plan, folder, EWikiVideoFormat.Mp4, presets[0], null, presets, folder));

	/// <summary>
	/// Whether the menu may offer a video: a game of one, the Wiki's map known. A game between several machines is not paused
	/// for one player's film.
	/// </summary>
	public bool Offered => _map() is not null && !_pace().Multiplayer;

	/// <summary>Why no video is offered where a film has no days to show the reader (<see cref="HasDays"/>).</summary>
	public static string NoDaysText(CWikiWords w) => w.Text("WIKI_VIDEO_NO_DAYS_INTEL",
		"The game's rule on the Wiki's intelligence shows a video of the war only up to a year before today, and the record is not yet a year old.");

	/// <summary>
	/// What this machine can write a video with: ffmpeg - <paramref name="ffmpeg"/>, or the one on the system's
	/// <c>PATH</c> - and Windows' own encoder, where each is there.
	/// </summary>
	public static CWikiVideoEncoders Encoders(string? ffmpeg) => new()
	{
		Ffmpeg = CWikiVideoPlan.FindProgram(ffmpeg ?? "ffmpeg", System.Environment.GetEnvironmentVariable("PATH"), OperatingSystem.IsWindows()),
		MediaFoundation = CWikiVideoMediaFoundation.Available,
	};

	/// <summary>
	/// The dialog opened for a page - a campaign's or a war's filled with its area and days, any other's with the whole
	/// playthrough over Europe and its map offered - read while no hours run; not while a video is being made.
	/// </summary>
	public void Open(CWikiPage? page)
	{
		if (Making || _map() is not { } map)
		{
			return;
		}
		if (_gameBusy())
		{
			// Hours in flight: opened on the first frame they are collected.
			_asked = true;
			_askedPage = page;
			return;
		}
		_asked = false;
		_askedPage = null;
		// Under a rule that restricts the reader's Wiki, never past a year before the game's day, and not opened where that
		// leaves nothing to show (video.md, section 8).
		CWikiAccess reader = Reader();
		if (!(_hasDays = CWikiVideoPlan.HasDays(reader)))
		{
			return;
		}
		var record = new CWikiRecord(_state(), _w) { Map = map };
		_plan = CWikiVideoPlan.For(record, page, map.Width, map.Height, (double)FilmSize.X / FilmSize.Y, CWikiVideoPlan.LastHourFor(reader));
		_pageTitle = page?.Title ?? "";
		_encoders = Encoders(null);
		_plan.Format = _encoders.Default;
		_plan.Shading = _shading;
		_plan.Overlay = _overlay;
		_plan.FramesPerSecond = _fps;
		_plan.Preset = _preset;
		_outputTyped = false;
		_fault = "";
		Rename();
		_picker = null;
		_open = true;
		_resultShown = false;
	}

	/// <summary>The dialog's window and the making's, as the frame draws them.</summary>
	public void Draw()
	{
		if (_asked && !_gameBusy())
		{
			Open(_askedPage);
		}
		ImGui.PushFont(CImGuiTypeface.Wiki(EWikiFont.Body) ?? ImGui.GetFont());
		if (_open && _plan is not null)
		{
			DrawDialog(_plan);
		}
		// The estimate's samples stopped where the dialog did not ask for them this frame - closed, another format chosen,
		// the days no dates, a film being made: they would hold the clock for nothing, with nothing to take them in.
		_estimator?.EndFrame();
		Advance();
		if (_pending || _export is not null || _resultShown)
		{
			DrawProgress();
		}
		ImGui.PopFont();
	}

	/// <summary>The title and, where it was not typed, the file named again after the region, the days or the format changed.</summary>
	private void Rename()
	{
		if (_plan is null)
		{
			return;
		}
		// A war's or a campaign's film is called by it over an area drawn by hand too.
		bool ofPage = _plan.Region == CWikiVideoPlan.PageRegion || _plan.SubjectSpan is not null && CWikiVideoBox.Parse(_plan.Region) is not null;
		_plan.Title = ofPage && _pageTitle.Length > 0 ? _pageTitle : RegionName(_plan.Region);
		if (!_outputTyped)
		{
			string folder = Path.GetFullPath(Path.Combine(UserFolder(), CWikiExport.Folder));
			_plan.Output = CWikiVideoPlan.OutputIn(folder, CWikiVideoPlan.FileStem(_plan.Title, _plan.From, _plan.To, _w.Text("WIKI_VIDEO_FILE_STEM", "Video")), _plan.Format);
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
		_ when CWikiVideoBox.Parse(region) is not null => _w.Text("WIKI_VIDEO_AREA_CUSTOM", "Custom area"),
		_ => region,
	};

	/// <summary>A format as the Format list names it: the MP4 by what makes it here, or greyed with what it needs.</summary>
	private string FormatName(EWikiVideoFormat format) => format switch
	{
		EWikiVideoFormat.Webm => _w.Text("WIKI_VIDEO_FORMAT_WEBM", "WebM video (built in; plays in browsers, Discord, YouTube, VLC)"),
		EWikiVideoFormat.Mp4 when _encoders.Mp4ByFfmpeg => _w.Text("WIKI_VIDEO_FORMAT_MP4_FFMPEG", "MP4 video, H.264 (ffmpeg; smaller file)"),
		EWikiVideoFormat.Mp4 when _encoders.Mp4 => _w.Text("WIKI_VIDEO_FORMAT_MP4_WINDOWS", "MP4 video, H.264 (Windows' encoder; smaller file)"),
		EWikiVideoFormat.Mp4 => _w.Text("WIKI_VIDEO_FORMAT_MP4_NONE", "MP4 video, H.264 (needs ffmpeg)"),
		_ => _w.Text("WIKI_VIDEO_FORMAT_PNG", "PNG pictures in a folder, one a frame (for editing; not a video)"),
	};

	/// <summary>A shading as the Wiki window's map modes name it (<c>CWikiWindow.DrawMapModes</c>), so that the words match.</summary>
	private string ShadingName(EWikiMapMode mode) => mode switch
	{
		EWikiMapMode.Mixed => _w.Text("WIKI_MAP_MODE_MIXED", "Mixed"),
		EWikiMapMode.Political => _w.Text("WIKI_MAP_MODE_POLITICAL", "Political"),
		_ => _w.Text("WIKI_MAP_MODE_FACTIONS", "Factions"),
	};

	/// <summary>
	/// A shading's tooltip: the window's map mode's, but the mixed one's, whose "page's own in red" a film has none of - its
	/// sides' land faded less than the neutrals' instead.
	/// </summary>
	private string ShadingTip(EWikiMapMode mode) => mode switch
	{
		EWikiMapMode.Mixed => _w.Text("WIKI_VIDEO_SHADING_MIXED_TIP", "The political colours, paler: a country in a faction or at war a little, a neutral more."),
		EWikiMapMode.Political => _w.Text("WIKI_MAP_MODE_POLITICAL_TIP", "Each province in the colour of the country that held it."),
		_ => _w.Text("WIKI_MAP_MODE_FACTIONS_TIP", "Each side in one clear colour, as the war's video draws it: its leading country's alliance's, the Axis grey, the Allies blue, the Comintern red."),
	};

	private string OverlayName(EWikiVideoOverlay overlay) => overlay switch
	{
		EWikiVideoOverlay.Counters => _w.Text("WIKI_VIDEO_OVERLAY_COUNTERS", "Counters"),
		EWikiVideoOverlay.CountersAndNumbers => _w.Text("WIKI_VIDEO_OVERLAY_COUNTERS_AND_NUMBERS", "Counters and numbers"),
		EWikiVideoOverlay.Nothing => _w.Text("WIKI_VIDEO_OVERLAY_NOTHING", "Nothing"),
		_ => _w.Text("WIKI_VIDEO_OVERLAY_NUMBERS", "Numbers"),
	};

	private string OverlayTip(EWikiVideoOverlay overlay) => overlay switch
	{
		EWikiVideoOverlay.Counters => _w.Text("WIKI_VIDEO_OVERLAY_COUNTERS_TIP", "A counter where each side's divisions stand in a province, its size mark by how many there are."),
		EWikiVideoOverlay.CountersAndNumbers => _w.Text("WIKI_VIDEO_OVERLAY_COUNTERS_AND_NUMBERS_TIP",
			"The counters, and under them each army's men lettered large onto the land it holds, as an atlas names a country."),
		EWikiVideoOverlay.Nothing => _w.Text("WIKI_VIDEO_OVERLAY_NOTHING_TIP", "The land, its borders and the front alone, with the date, the caption and the legend."),
		_ => _w.Text("WIKI_VIDEO_OVERLAY_NUMBERS_TIP", "Each army's men written large over its land."),
	};

	private string PresetName(EWikiVideoPreset preset) => preset switch
	{
		EWikiVideoPreset.Quality => _w.Text("WIKI_VIDEO_PRESET_QUALITY", "Quality"),
		EWikiVideoPreset.Low => _w.Text("WIKI_VIDEO_PRESET_LOW", "Low"),
		EWikiVideoPreset.Discord => _w.Text("WIKI_VIDEO_PRESET_DISCORD", "Discord (under 20 MB)"),
		_ => _w.Text("WIKI_VIDEO_PRESET_NORMAL", "Normal"),
	};

	/// <summary>A preset's tooltip: what it gives and what it costs.</summary>
	private string PresetTip(EWikiVideoPreset preset) => preset switch
	{
		EWikiVideoPreset.Quality => _w.Text("WIKI_VIDEO_PRESET_QUALITY_TIP",
			"Drawn at twice the width and height, 3840 by 2160, and packed finer: the map, the counters and the lettering stay sharp when you zoom in or watch full screen on a large display. About two and a third times the normal file, and half as long again to make."),
		EWikiVideoPreset.Low => _w.Text("WIKI_VIDEO_PRESET_LOW_TIP",
			"The same 1920 by 1080, packed harder: under half the normal file. The land's grain and the large lettering are a little softer; the counters, borders and words stay clear."),
		EWikiVideoPreset.Discord => _w.Text("WIKI_VIDEO_PRESET_DISCORD_TIP",
			"Made to come in under Discord's 20 MB whatever the length: the bit rate is worked out from the length, packed in two passes, and the picture made smaller and the frames fewer where the length asks it. A long film comes out soft. The file is checked once made, and packed again smaller if it does not fit."),
		_ => _w.Text("WIKI_VIDEO_PRESET_NORMAL_TIP", "1920 by 1080, packed as every MP4 here has been: a clear picture at a moderate size."),
	};

	/// <summary>The preset list under the format: Discord greyed where Low already fits, and its tooltip saying so.</summary>
	private void DrawPresets(CWikiVideoPlan plan, float field, long? low)
	{
		// Offered until Low's estimate says it already fits.
		bool discord = CWikiVideoPresets.DiscordOffered(low ?? long.MaxValue);
		EWikiVideoPreset made = CWikiVideoPresets.Made(plan.Preset, low ?? long.MaxValue);
		ImGui.SetNextItemWidth(field);
		bool listed = ImGui.BeginCombo(_w.Text("WIKI_VIDEO_PRESET", "Compression") + "##preset", PresetName(made));
		if (!listed && ImGui.IsItemHovered())
		{
			CImGuiText.SetTooltip(PresetTip(made));
		}
		if (!listed)
		{
			return;
		}
		foreach (EWikiVideoPreset preset in CWikiVideoPresets.Offered)
		{
			bool can = preset != EWikiVideoPreset.Discord || discord;
			ImGui.BeginDisabled(!can);
			if (ImGui.Selectable(PresetName(preset) + "##preset" + preset, plan.Preset == preset) && can)
			{
				plan.Preset = _preset = preset;
			}
			ImGui.EndDisabled();
			if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
			{
				CImGuiText.SetTooltip(can ? PresetTip(preset) : _w.Text("WIKI_VIDEO_PRESET_DISCORD_FITS",
					"Low already fits under Discord's 20 MB - about $SIZE$ - and looks better: choose Low.", ("SIZE", CWikiVideoEncoders.SizeText(low ?? 0))));
			}
		}
		ImGui.EndCombo();
	}

	/// <summary>A length of so many seconds as <c>m:ss</c>.</summary>
	private static string Length(int seconds) => CWikiVideoPlan.LengthOf(seconds);

	private void DrawDialog(CWikiVideoPlan plan)
	{
		bool open = true;
		// In front of the Wiki's window where that was put over the whole screen while this one stood open.
		CImGuiWindowFrame.KeepInFront(ref _dialogFront);
		ImGui.SetNextWindowSize(new Vec2(640, 0), ImGuiCond.Appearing);
		if (!ImGui.Begin(_w.Text("WIKI_VIDEO_TITLE", "Map video") + "###ohp_video", ref open, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse))
		{
			ImGui.End();
			_open = open;
			return;
		}
		bool changed = false;
		float field = 22 * ImGui.GetFontSize();

		// What the film is of, on a war's or a campaign's page: the page's subject, or the preset chosen instead. There
		// whatever the region, as a line come or gone would move the map under a pointer drawing on it.
		if (plan.SubjectSpan is not null)
		{
			ImGui.TextUnformatted(_w.Text("WIKI_VIDEO_SUBJECT", "Of: $TITLE$", ("TITLE", plan.Title)));
		}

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
			changed |= CustomChoice(plan);
			ImGui.EndCombo();
		}
		// The zoom about the region's middle: closer past 100, wider under it.
		int zoom = plan.Zoom;
		ImGui.SetNextItemWidth(field);
		if (ImGui.SliderInt(_w.Text("WIKI_VIDEO_ZOOM", "Zoom") + "##zoom", ref zoom, CWikiVideoFit.LeastZoom, CWikiVideoFit.MostZoom, "%d%%"))
		{
			plan.Zoom = Math.Clamp(zoom, CWikiVideoFit.LeastZoom, CWikiVideoFit.MostZoom);
		}
		if (ImGui.IsItemHovered())
		{
			CImGuiText.SetTooltip(_w.Text("WIKI_VIDEO_ZOOM_TIP",
				"Closer or wider about the region's middle: 200% shows half its width, 50% twice. 100% is the region as chosen."));
		}
		// Where that is on the map, and an area of the player's own drawn there.
		changed |= DrawPicker(plan, field * 1.6f);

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
		// The page's own days and speed put back, beside the whole playthrough's.
		if (plan.SubjectSpan is { } subject)
		{
			string days = plan.Subject == EWikiKind.Campaign
				? _w.Text("WIKI_VIDEO_CAMPAIGN_DAYS", "This campaign's days")
				: _w.Text("WIKI_VIDEO_WAR_DAYS", "This war's days");
			if (ImGui.Button(days + "##subjectdays"))
			{
				(plan.From, plan.To, plan.DaysPerSecond) = subject;
				changed = true;
			}
			ImGui.SameLine();
		}
		if (ImGui.Button(_w.Text("WIKI_VIDEO_WHOLE", "Whole playthrough") + "##whole"))
		{
			plan.From = CWikiVideoPlan.DateText(plan.RecordFrom);
			plan.To = CWikiVideoPlan.DateText(plan.RecordTo);
			changed = true;
		}
		Muted(plan.Until is { } until
			? _w.Text("WIKI_VIDEO_RECORD_SPAN_INTEL",
				"The record runs from $FROM$; the game's rule on the Wiki's intelligence shows a video of it only up to $TO$, a year before today.",
				("FROM", _w.Date(plan.RecordFrom)), ("TO", _w.Date(until)))
			: _w.Text("WIKI_VIDEO_RECORD_SPAN", "The record runs from $FROM$ to $TO$.", ("FROM", _w.Date(plan.RecordFrom)), ("TO", _w.Date(plan.RecordTo))));

		// The speed - the war's days a second - the film's frames a second, and how long it runs.
		int speed = plan.DaysPerSecond;
		ImGui.SetNextItemWidth(field);
		if (ImGui.SliderInt(_w.Text("WIKI_VIDEO_SPEED", "Days a second") + "##speed", ref speed, 1, 30))
		{
			plan.DaysPerSecond = Math.Clamp(speed, 1, CWikiVideoPlan.MostDaysPerSecond);
		}
		int fps = plan.FramesPerSecond;
		ImGui.SetNextItemWidth(field);
		if (ImGui.SliderInt(_w.Text("WIKI_VIDEO_FPS", "Frames a second") + "##fps", ref fps, 1, CWikiVideoPlan.SliderFramesPerSecond))
		{
			plan.FramesPerSecond = _fps = Math.Clamp(fps, 1, CWikiVideoPlan.MostFramesPerSecond);
		}
		if (ImGui.IsItemHovered())
		{
			CImGuiText.SetTooltip(_w.Text("WIKI_VIDEO_FPS_TIP",
				"Each frame shows the war some hours after the last: 24 × days a second ÷ frames a second. As many frames as days a second makes a frame a day. Ctrl+click to type up to $MOST$.",
				("MOST", CWikiVideoPlan.MostFramesPerSecond.ToString(CultureInfo.InvariantCulture))));
		}
		int frames = plan.Frames;
		bool pictures = plan.Format == EWikiVideoFormat.Frames;
		if (frames > 0)
		{
			// The size drawn: the Quality preset's twice the film's.
			(int across, int high) = plan.Format == EWikiVideoFormat.Mp4 && _encoders.Mp4ByFfmpeg
				? CWikiVideoPresets.Drawn(plan.Preset, FilmSize.X, FilmSize.Y)
				: (FilmSize.X, FilmSize.Y);
			Muted(plan.LengthText(_w, across, high));
		}

		// How the land is coloured, in the words of the Wiki's own map modes, and what is drawn over it.
		ImGui.SetNextItemWidth(field);
		bool listed = ImGui.BeginCombo(_w.Text("WIKI_VIDEO_SHADING", "Shading") + "##shading", ShadingName(plan.Shading));
		if (!listed && ImGui.IsItemHovered())
		{
			CImGuiText.SetTooltip(ShadingTip(plan.Shading));
		}
		if (listed)
		{
			foreach (EWikiMapMode mode in CWikiMapColouring.Offered)
			{
				if (ImGui.Selectable(ShadingName(mode) + "##shading" + mode, plan.Shading == mode))
				{
					plan.Shading = _shading = mode;
				}
				if (ImGui.IsItemHovered())
				{
					CImGuiText.SetTooltip(ShadingTip(mode));
				}
			}
			ImGui.EndCombo();
		}
		ImGui.SetNextItemWidth(field);
		listed = ImGui.BeginCombo(_w.Text("WIKI_VIDEO_OVERLAY", "Over the land") + "##overlay", OverlayName(plan.Overlay));
		if (!listed && ImGui.IsItemHovered())
		{
			CImGuiText.SetTooltip(OverlayTip(plan.Overlay));
		}
		if (listed)
		{
			foreach (EWikiVideoOverlay overlay in CWikiVideoPlan.Overlays)
			{
				if (ImGui.Selectable(OverlayName(overlay) + "##overlay" + overlay, plan.Overlay == overlay))
				{
					plan.Overlay = _overlay = overlay;
				}
				if (ImGui.IsItemHovered())
				{
					CImGuiText.SetTooltip(OverlayTip(overlay));
				}
			}
			ImGui.EndCombo();
		}

		// The format, and about how large it comes out.
		ImGui.SetNextItemWidth(field * 1.6f);
		if (ImGui.BeginCombo(_w.Text("WIKI_VIDEO_FORMAT", "Format") + "##format", FormatName(plan.Format)))
		{
			foreach (EWikiVideoFormat format in new[] { EWikiVideoFormat.Webm, EWikiVideoFormat.Mp4, EWikiVideoFormat.Frames })
			{
				bool can = _encoders.Can(format);
				ImGui.BeginDisabled(!can);
				if (ImGui.Selectable(FormatName(format) + "##format" + format, plan.Format == format) && can && plan.Format != format)
				{
					plan.Format = format;
					if (_outputTyped)
					{
						plan.Output = CWikiVideoPlan.WithFormat(plan.Output, format);
					}
					changed = true;
				}
				ImGui.EndDisabled();
				if (!can && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
				{
					CImGuiText.SetTooltip(_w.Text("WIKI_VIDEO_NO_MP4", "No MP4 encoder here: choose WebM, or install ffmpeg."));
				}
			}
			ImGui.EndCombo();
		}
		// An MP4 by ffmpeg: its preset, and the film each makes.
		bool presets = plan.Format == EWikiVideoFormat.Mp4 && _encoders.Mp4ByFfmpeg;
		// Measured by the encoder on samples of the film (CWikiVideoEstimator): Low's beside the chosen one's, which says
		// whether Discord is offered. Unknown while the samples are drawn - Discord offered meanwhile.
		long? low = null;
		if (presets && frames > 0 && !Making)
		{
			// Not begun while the area is being drawn, however still the pointer is held.
			low = Estimator.Estimate(plan, EWikiVideoPreset.Low, ImGui.GetIO().DeltaTime, _gameBusy() || _picker is { Held: not EWikiVideoGrip.None });
		}
		if (presets)
		{
			DrawPresets(plan, field, low);
		}
		if (frames > 0)
		{
			EWikiVideoPreset made = CWikiVideoPresets.Made(plan.Preset, low ?? long.MaxValue);
			if (presets && made == EWikiVideoPreset.Discord)
			{
				CWikiVideoDiscord discord = plan.Discord(FilmSize.X, FilmSize.Y);
				Muted(_w.Text("WIKI_VIDEO_DISCORD_FILM", "For Discord: $WIDTH$ by $HEIGHT$, $FPS$ frames a second, $RATE$ kilobits a second.",
					("WIDTH", discord.Width.ToString(CultureInfo.InvariantCulture)), ("HEIGHT", discord.Height.ToString(CultureInfo.InvariantCulture)),
					("FPS", discord.Fps.ToString(CultureInfo.InvariantCulture)),
					("RATE", CWikiWords.Figure(CWikiVideoDiscord.BitRate(plan.ExactSeconds, (int)Math.Ceiling(plan.ExactSeconds * discord.Fps)) / 1000))));
			}
			// A WebM's and the pictures' sizes are not estimated: a frame of either is a whole picture, its bytes as far apart
			// as the land it shows (video.md, section 7) - too wide to choose by.
			if (presets)
			{
				long? bytes = made == EWikiVideoPreset.Discord ? (long)(CWikiVideoDiscord.Limit * CWikiVideoDiscord.Aim)
					: made == EWikiVideoPreset.Low ? low
					: _estimator?.Known(plan, made);
				if (bytes is { } about)
				{
					Muted(_w.Text("WIKI_VIDEO_ESTIMATE", "About $SIZE$.", ("SIZE", CWikiVideoEncoders.SizeText(about))));
				}
				else if (_estimator?.Failure is { } failed && _estimator.Known(plan, EWikiVideoPreset.Low) is null && !_estimator.Holds)
				{
					Muted(_w.Text("WIKI_VIDEO_ESTIMATE_FAILED", "The size could not be estimated: $WHY$", ("WHY", failed)));
				}
				else
				{
					Muted(_w.Text("WIKI_VIDEO_ESTIMATING", "Estimating the size: packing a few moments of the film…"));
				}
			}
			else if (plan.Format == EWikiVideoFormat.Mp4)
			{
				// Windows' encoder, by its bit rate.
				Muted(_w.Text("WIKI_VIDEO_ESTIMATE", "About $SIZE$.",
					("SIZE", CWikiVideoEncoders.SizeText(CWikiVideoEncoders.MediaFoundationEstimate(frames, plan.FramesPerSecond)))));
			}
			// Every frame of a WebM a whole picture: a war's runs to gigabytes. Said, not refused.
			if (_encoders.WarnsLarge(plan.Format, frames))
			{
				Muted(_w.Text("WIKI_VIDEO_WEBM_LARGE", "A WebM keeps every frame whole, so this many frames make a file of hundreds of megabytes or more: an MP4 is many times smaller, or choose fewer frames a second."));
			}
		}

		// The file, or the pictures' folder: a film's asked for by the system's save dialog where there is one.
		string output = plan.Output;
		ImGui.SetNextItemWidth(field * 1.6f);
		string fileLabel = pictures ? _w.Text("WIKI_VIDEO_FOLDER", "Folder") : _w.Text("WIKI_VIDEO_FILE", "File");
		if (!AsksWhere(plan) && ImGui.InputText(fileLabel + "##file", ref output, 1024))
		{
			plan.Output = output;
			_outputTyped = true;
			// A video's extension typed chooses its format.
			if (Path.GetExtension(output.Trim()).ToLowerInvariant() is ".webm" or ".mp4"
				&& CWikiVideoPlan.FormatOf(output.Trim()) is { } typed && typed != plan.Format)
			{
				plan.Format = typed;
				_fault = "";
			}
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
		ImGui.BeginDisabled(Making);
		if (ImGui.Button((AsksWhere(plan) ? _w.Text("WIKI_VIDEO_EXPORT_ASK", "Save…") : _w.Text("WIKI_VIDEO_EXPORT", "Save")) + "##export"))
		{
			Save(plan);
		}
		ImGui.EndDisabled();
		ImGui.SameLine();
		if (ImGui.Button(_w.Text("WIKI_VIDEO_CLOSE", "Cancel") + "##close"))
		{
			open = false;
		}
		ImGui.SameLine();
		Muted(_w.Text("WIKI_VIDEO_PAUSES", "The game is paused while it is made, and left paused."));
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
	/// Save pressed, or a URL command's video asked for: where the system has a save dialog, the plan checked and the dialog
	/// asked where the film goes - WebM, and MP4 where this machine makes one, the format chosen first - and the making begun
	/// with the file chosen, its extension choosing the format; else begun with the File box's. What is wrong is said in the
	/// dialog, and answered. One a mod's command asked for (<paramref name="dialogOnly"/>) is begun only with the file the
	/// save dialog gives, never with the box's: no dialog, no film.
	/// </summary>
	private string? Save(CWikiVideoPlan plan, bool dialogOnly = false)
	{
		if (!AsksWhere(plan))
		{
			if (dialogOnly)
			{
				_fault = CWikiExport.ModRefusedText(_w);
				return _fault;
			}
			Start(plan);
			return _fault.Length > 0 ? _fault : null;
		}
		if (plan.Fault(_w) is { } fault)
		{
			_fault = fault;
			return fault;
		}
		if (!_encoders.Can(plan.Format))
		{
			_fault = _w.Text("WIKI_VIDEO_NO_MP4", "No MP4 encoder here: choose WebM, or install ffmpeg.");
			return _fault;
		}
		_fault = "";
		var types = new System.Collections.Generic.List<CWikiFileType> { plan.Format == EWikiVideoFormat.Mp4 ? CWikiFileType.Mp4 : CWikiFileType.Webm };
		if (_encoders.Mp4 && plan.Format != EWikiVideoFormat.Mp4)
		{
			types.Add(CWikiFileType.Mp4);
		}
		else if (plan.Format == EWikiVideoFormat.Mp4)
		{
			types.Add(CWikiFileType.Webm);
		}
		string stem = Path.GetFileNameWithoutExtension(plan.Output.Trim());
		Ask!.AskWhere(_w.Text("WIKI_ASK_VIDEO", "Save the video"), stem.Length > 0 ? stem : _w.Text("WIKI_VIDEO_FILE_STEM", "Video"), types, path =>
		{
			// One asked twice, its first answer already being made, is not made again.
			if (Making)
			{
				return;
			}
			plan.Output = path;
			_outputTyped = true;
			if (CWikiVideoPlan.FormatOf(path) is { } chosen and not EWikiVideoFormat.Frames)
			{
				plan.Format = chosen;
			}
			_open = true;
			Start(plan, chosen: true);
		}, dialogOnly);
		return null;
	}

	/// <summary>
	/// A URL command's video (<see cref="CWikiCommands"/>): the dialog opened for the page as the menu opens it, its region,
	/// days, speed and format set where the command gives them - the dialog's own where it does not - and saved as Save
	/// saves (<see cref="Save"/>); what is wrong, or null. Called while no hours run. One a mod's page handed over
	/// (<paramref name="byMod"/>) is made only where the system's save dialog asks the player where - a film pauses the game
	/// and is never begun unasked - and the dialog is not opened at all where there is none.
	/// </summary>
	public string? Command(CWikiPage? page, CWikiCommand command, bool byMod = false)
	{
		if (Making)
		{
			return _w.Text("WIKI_VIDEO_BUSY", "A video is being made.");
		}
		if (byMod && (Ask is null || !CWikiExport.HasDialog))
		{
			return CWikiExport.ModRefusedText(_w);
		}
		if (!Offered)
		{
			return _w.Text("WIKI_VIDEO_SHARED", "A video is not made in a game between several machines: it would stop the game for everyone.");
		}
		if (!HasDays)
		{
			return NoDaysText(_w);
		}
		Open(page);
		if (_plan is not { } plan || !_open)
		{
			return _w.Text("WIKI_CMD_VIDEO_NOT_OPENED", "The video's dialog could not be opened.");
		}
		if (command.Value("region") is { } region)
		{
			plan.Region = region;
		}
		plan.From = command.Value("from") ?? plan.From;
		plan.To = command.Value("to") ?? plan.To;
		plan.DaysPerSecond = command.Number("speed") ?? plan.DaysPerSecond;
		plan.FramesPerSecond = command.Number("fps") ?? plan.FramesPerSecond;
		plan.Zoom = command.Number("zoom") ?? plan.Zoom;
		if (command.Value("format") is { } format)
		{
			plan.Format = format == "mp4" ? EWikiVideoFormat.Mp4 : EWikiVideoFormat.Webm;
		}
		if (command.Value("shading") is { } shading && CWikiVideoPlan.ShadingNamed(shading) is { } mode)
		{
			plan.Shading = mode;
		}
		if (command.Value("overlay") is { } over && CWikiVideoPlan.OverlayNamed(over) is { } overlay)
		{
			plan.Overlay = overlay;
		}
		if (command.Value("preset") is { } presetName && CWikiVideoPresets.Named(presetName) is { } preset)
		{
			plan.Preset = preset;
		}
		Rename();
		return Save(plan, byMod);
	}

	/// <summary>
	/// Save: the plan checked, the file made whole - below the Wiki's folder where it was given bare; a video's extension,
	/// or a folder where the pictures are chosen, and an MP4 only where something here makes one (<see cref="CWikiVideoPlan.Target"/>);
	/// never in the install, its links followed, and never over a file or a folder of pictures already there unless the
	/// system's save dialog gave the path (<paramref name="chosen"/>), which asked the player first - and the clock paused;
	/// the making begins once no hours run.
	/// </summary>
	private void Start(CWikiVideoPlan plan, bool chosen = false)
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
		EWikiVideoFormat format;
		string given;
		try
		{
			output = Path.IsPathRooted(output) ? output : Path.Combine(folder, output);
			given = output;
			if (CWikiVideoPlan.Target(output, plan.Format, _encoders, _w, out string? refused) is not { } target)
			{
				_fault = refused ?? "";
				return;
			}
			(output, format) = target;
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
		// The save dialog's own choice is written as it is, as every other saving writes it: the dialog asked before a file
		// there was chosen. Typed into the File box, or offered where no dialog asks, never over what is there: " (2)" and
		// on, as the name offered is chosen.
		try
		{
			output = chosen && output == given ? CWikiVideoPlan.Replacing(output) : CWikiVideoPlan.Free(output);
		}
		catch (Exception bad) when (bad is IOException or UnauthorizedAccessException)
		{
			_fault = bad.Message;
			return;
		}
		plan.Format = format;
		_fault = "";
		_title = plan.Title;
		_resultPath = output;
		_resultFormat = format;
		// The estimate's samples give way; the preset made as the dialog shows it - Discord as Low where Low already fits,
		// and as asked where Low's estimate is not known yet.
		_estimator?.Stop();
		_resultPreset = format == EWikiVideoFormat.Mp4 && _encoders.Mp4ByFfmpeg
			? CWikiVideoPresets.Made(plan.Preset, _estimator?.Known(plan, EWikiVideoPreset.Low) ?? long.MaxValue)
			: EWikiVideoPreset.Normal;
		_resultDiscord = _resultPreset == EWikiVideoPreset.Discord ? plan.Discord(FilmSize.X, FilmSize.Y) : null;
		_result = "";
		_resultShown = false;
		_pace().Pause();
		_pending = true;
		_open = false;
		_planToRun = plan;
	}

	/// <summary>
	/// The making node for a plan: its film, at <paramref name="preset"/> where ffmpeg makes the MP4 - drawn at the preset's
	/// size, and for Discord's at its film's frames a second - or, with <paramref name="samples"/>, the estimate's samples
	/// packed into <paramref name="folder"/>.
	/// </summary>
	private CWikiVideoExport NewExport(CWikiVideoPlan plan, string output, EWikiVideoFormat format, EWikiVideoPreset preset,
		CWikiVideoDiscord? discord, System.Collections.Generic.IReadOnlyList<EWikiVideoPreset>? samples, string folder)
	{
		bool byFfmpeg = format == EWikiVideoFormat.Mp4 && _encoders.Mp4ByFfmpeg;
		preset = byFfmpeg ? preset : EWikiVideoPreset.Normal;
		(int width, int height) = CWikiVideoPresets.Drawn(preset, FilmSize.X, FilmSize.Y);
		return new CWikiVideoExport
		{
			State = _state(),
			Map = _map()!,
			Localise = _localise,
			Surface = Surface(),
			Output = output,
			Area = plan.Region == CWikiVideoPlan.PageRegion ? "europe" : plan.Region,
			View = plan.Region == CWikiVideoPlan.PageRegion ? plan.PageView : null,
			Zoom = plan.Zoom,
			From = plan.From,
			To = plan.To,
			Until = plan.Until,
			Fps = discord?.Fps ?? plan.FramesPerSecond,
			DaysPerSecond = plan.DaysPerSecond,
			Size = new Vector2I(width, height),
			FilmSize = FilmSize,
			Shading = plan.Shading,
			Overlay = plan.Overlay,
			Counters = Counters,
			Picture = Picture,
			Format = format,
			Ffmpeg = _encoders.Ffmpeg,
			Busy = _gameBusy,
			Preset = preset,
			Discord = discord,
			SamplePresets = samples,
			SampleFolder = folder,
			// The credit's checksum for a film; an estimate's samples are not kept.
			Directories = samples is null ? Directories() : null,
		};
	}

	/// <summary>The making begun once the hours in flight are collected, and taken in once it has ended.</summary>
	private void Advance()
	{
		if (_pending && !_gameBusy() && _planToRun is { } plan && _map() is { } map)
		{
			_pending = false;
			_planToRun = null;
			_export = NewExport(plan, _resultPath, _resultFormat, _resultPreset, _resultDiscord, null, "");
			_owner.AddChild(_export);
			_running = _export.Run();
		}
		if (_running is { IsCompleted: true } && _export is { } export)
		{
			bool written = _running.Status == TaskStatus.RanToCompletion && _running.Result;
			string path = _resultPath;
			string size = CWikiVideoEncoders.SizeText(export.Bytes);
			_result = written
				? _resultFormat == EWikiVideoFormat.Frames
					? _w.Text("WIKI_VIDEO_WRITTEN_FRAMES", "Saved $PICTURES$ in $PATH$ ($SIZE$)",
						("PICTURES", _w.Counted(export.Written, "WIKI_VIDEO_PICTURES", "picture", "pictures")), ("PATH", path), ("SIZE", size))
					: _w.Text("WIKI_VIDEO_WRITTEN", "Saved: $PATH$ ($LENGTH$, $SIZE$)",
						("PATH", path), ("LENGTH", Length((int)Math.Ceiling(export.Written / (double)Math.Max(1, export.Fps)))), ("SIZE", size))
				// A Discord film is packed only from every frame: cancelled, nothing is made.
				: export.Cancelled && export.Discord is not null
					? _w.Text("WIKI_VIDEO_CANCELLED_DISCORD", "Cancelled: a film for Discord is packed only once every frame is drawn, so nothing was made.")
				// Cancelled before a frame was written, nothing is there to name.
				: export.Cancelled && !CWikiVideoPlan.Made(path)
					? _w.Text("WIKI_VIDEO_CANCELLED_NOTHING", "Cancelled before its first frame: nothing was made.")
				: export.Cancelled
					? _w.Text("WIKI_VIDEO_CANCELLED", "Cancelled after $FRAMES$. What was made is in $PATH$", ("FRAMES", _w.Counted(export.Done, "WIKI_VIDEO_FRAMES", "frame", "frames")), ("PATH", path))
					: _w.Text("WIKI_VIDEO_FAILED", "Not saved: $REASON$", ("REASON", export.Failure ?? _running.Exception?.GetBaseException().Message ?? "?"));
			GD.Print($"Wiki video: {_result}");
			_resultShown = true;
			export.QueueFree();
			_export = null;
			_running = null;
		}
	}

	/// <summary>The making's window: the frames done of all, the day reached and Cancel; at its end, what was written.</summary>
	private void DrawProgress()
	{
		CImGuiWindowFrame.KeepInFront(ref _progressFront);
		ImGui.SetNextWindowSize(new Vec2(560, 0), ImGuiCond.Appearing);
		Vec2 display = ImGui.GetIO().DisplaySize;
		ImGui.SetNextWindowPos(new Vec2(display.X / 2, display.Y / 3), ImGuiCond.Appearing, new Vec2(0.5f, 0.5f));
		bool keep = true;
		string making = _resultFormat == EWikiVideoFormat.Frames
			? _w.Text("WIKI_VIDEO_MAKING_FRAMES", "Saving the pictures")
			: _w.Text("WIKI_VIDEO_MAKING", "Making the video");
		if (!ImGui.Begin(making + "###ohp_video_progress", ref keep, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse))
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
			// The Discord film packed after its frames: two passes, again smaller where it did not fit.
			if (export.Packing is { Pass: > 0 } packing)
			{
				Muted(packing.Try > 1
					? _w.Text("WIKI_VIDEO_DISCORD_AGAIN", "Packing for Discord again, smaller: pass $PASS$ of 2.", ("PASS", packing.Pass.ToString(CultureInfo.InvariantCulture)))
					: _w.Text("WIKI_VIDEO_DISCORD_PASS", "Packing for Discord: pass $PASS$ of 2.", ("PASS", packing.Pass.ToString(CultureInfo.InvariantCulture))));
			}
		}
		else
		{
			Muted(_w.Text("WIKI_VIDEO_READING", "Reading the record…"));
		}
		Muted(_w.Text("WIKI_VIDEO_PAUSED", "The game is paused while it is made."));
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
	/// shown; <c>region=europe</c>, <c>from=1940-05-10</c>, <c>to=1940-06-25</c>, <c>speed=4</c>, <c>format=webm</c> (or
	/// <c>mp4</c>, <c>png</c>), <c>shading=factions</c> (or <c>mixed</c>, <c>political</c>), <c>overlay=numbers</c> (or
	/// <c>counters</c>, <c>counters-and-numbers</c>, <c>nothing</c>) and <c>file=NAME</c> set its boxes, several apart by ',';
	/// <c>area=2800/1407/745/419</c> a custom area, its figures parted by slashes; <c>days</c> presses the page's own
	/// days, <c>export</c> Save, <c>cancel</c> Cancel, and <c>snap=PATH</c> saves a picture of the screen - the only two the
	/// Wiki's steps play while a video is being made.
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
		if (rest == "estimate" && _plan is { } estimated)
		{
			// The estimate as the dialog holds it now, each preset sampled - "not yet" while its samples are drawn.
			foreach (EWikiVideoPreset preset in CWikiVideoSampling.Sampled(estimated.Preset))
			{
				GD.Print($"Wiki try: video: estimate {CWikiVideoPresets.NameOf(preset)}: {(_estimator?.Known(estimated, preset) is { } bytes ? bytes.ToString("#,0", CultureInfo.InvariantCulture) + " bytes" : "not yet")}");
			}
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
				// A custom area, its figures parted by slashes: area=2600/1300/640/360.
				case "area" when CWikiVideoBox.Parse(value.Replace('/', ',')) is { } box:
					SetCustom(plan, box);
					break;
				case "from":
					plan.From = value;
					break;
				case "to":
					plan.To = value;
					break;
				case "days" when plan.SubjectSpan is { } subject:
					(plan.From, plan.To, plan.DaysPerSecond) = subject;
					break;
				case "speed" when int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int speed):
					plan.DaysPerSecond = speed;
					break;
				case "zoom" when int.TryParse(value.TrimEnd('%'), NumberStyles.Integer, CultureInfo.InvariantCulture, out int zoom):
					plan.Zoom = zoom;
					break;
				case "fps" when int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int fps):
					plan.FramesPerSecond = _fps = fps;
					break;
				case "shading" when CWikiVideoPlan.ShadingNamed(value) is { } mode:
					plan.Shading = _shading = mode;
					break;
				case "overlay" when CWikiVideoPlan.OverlayNamed(value) is { } overlay:
					plan.Overlay = _overlay = overlay;
					break;
				case "preset" when CWikiVideoPresets.Named(value) is { } preset:
					plan.Preset = _preset = preset;
					break;
				case "format":
					plan.Format = value switch { "mp4" => EWikiVideoFormat.Mp4, "png" => EWikiVideoFormat.Frames, _ => EWikiVideoFormat.Webm };
					if (_outputTyped)
					{
						plan.Output = CWikiVideoPlan.WithFormat(plan.Output, plan.Format);
					}
					break;
				case "file":
					plan.Output = value;
					_outputTyped = true;
					if (CWikiVideoPlan.FormatOf(value) is { } typed and not EWikiVideoFormat.Frames)
					{
						plan.Format = typed;
					}
					break;
			}
		}
		Rename();
	}

	/// <summary>The session's folders, for the film's credit (<see cref="CWikiVideoExport.Directories"/>).</summary>
	public Func<OpenHOI3.Content.CDirectorySettings?> Directories { get; init; } = () => null;
}
