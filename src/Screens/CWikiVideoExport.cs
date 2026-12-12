using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Map;
using OpenHOI3.Sim;

namespace OpenHOI3.Screens;

/// <summary>
/// A video of the war written from a loaded game's record (<c>docs/mechanics/video.md</c>): <c>--export-video=</c>'s, and
/// the Wiki's export dialog's in a game being played (section 8). A day a frame, each drawn off-screen at the video's size
/// through the map's own surface - or flat, where the map has none - as the Wiki's maps are drawn: the land in the mode
/// chosen, the factions' by default, the front and the countries' borders over it, the armies' men - or the divisions'
/// counters, or nothing - the date, the caption and the legend; each frame
/// read back and handed to the writer. It reads the record and the map, and only while no hours run
/// (<see cref="Busy"/>): its caller holds the clock for it.
/// </summary>
public sealed partial class CWikiVideoExport : Node
{
	private const string ShaderPath = "res://src/Screens/WikiMap.gdshader";

	public required CGameState State { get; init; }
	public required CMap Map { get; init; }
	public required Func<string, string> Localise { get; init; }
	public CMapSurface? Surface { get; init; }

	/// <summary>The film or folder written.</summary>
	public required string Output { get; init; }

	public string Area { get; init; } = "europe";

	/// <summary>A view of the map's own, in the area's stead: a campaign's or a war's, fitted to its fighting (<see cref="CWikiVideoFit"/>), or a page's map framed (<see cref="CWikiVideoPlan.Frame"/>).</summary>
	public CWikiMapView? View { get; init; }

	/// <summary>The zoom about the area's middle, in hundredths (<see cref="CWikiVideoFit.Zoomed"/>): 100 the area as it is.</summary>
	public int Zoom { get; init; } = CWikiVideoFit.DefaultZoom;

	public string From { get; init; } = "";
	public string To { get; init; } = "";

	/// <summary>
	/// The last hour the film may show under the game's rule on the Wiki's intelligence (<see cref="CWikiVideoPlan.LastHourFor"/>),
	/// which its last day is cut to; null where the whole record may be shown. Asked of every making, so none forgets it.
	/// </summary>
	public required long? Until { get; init; }

	/// <summary>The film's frames a second, and the war's days a second: a frame is <c>24 × days / frames</c> hours of it (<see cref="CWikiVideoTiming"/>).</summary>
	public int Fps { get; init; } = CWikiVideoPlan.DefaultFramesPerSecond;

	public int DaysPerSecond { get; init; } = CWikiVideoPlan.DefaultDaysPerSecond;

	public Vector2I Size { get; init; } = new(1920, 1080);
	public double CaptionSeconds { get; init; } = 2.6;

	/// <summary>How the land is coloured - the factions' by default - and what is drawn over it, the armies' men by default (<see cref="CWikiVideoPlan"/>).</summary>
	public EWikiMapMode Shading { get; init; } = EWikiMapMode.Factions;

	public EWikiVideoOverlay Overlay { get; init; } = EWikiVideoOverlay.Numbers;

	/// <summary>
	/// The far counter and the interface its pictures are found in, for the divisions' counters as the Wiki's maps draw them
	/// (<see cref="CWikiMapOverlay.Counters"/>); a sprite by name for one drawn plainly. With neither, a counter is a dot.
	/// </summary>
	public Func<(CCounterKind Kind, Gui.CGuiContext Gui)?> Counters { get; init; } = () => null;

	public Func<string, Texture2D?> Picture { get; init; } = _ => null;

	/// <summary>What the video is written as; for an MP4, ffmpeg's path, or null for Windows' own encoder.</summary>
	public EWikiVideoFormat Format { get; init; } = EWikiVideoFormat.Webm;

	public string? Ffmpeg { get; init; }

	/// <summary>
	/// The MP4's preset by ffmpeg (<see cref="EWikiVideoPreset"/>), and for Discord's its film - its size and frames a second,
	/// <see cref="Size"/> and <see cref="Fps"/> being what is drawn. Normal by default.
	/// </summary>
	public EWikiVideoPreset Preset { get; init; } = EWikiVideoPreset.Normal;

	public CWikiVideoDiscord? Discord { get; init; }

	/// <summary>While the Discord film is packed after its frames: the pass running, 1 or 2, and the try; (0, 0) otherwise.</summary>
	public (int Pass, int Try) Packing => _writer is { } writer ? (writer.Pass, writer.Tries) : (0, 0);

	/// <summary>The bytes written, once done: the film's, or the pictures' together.</summary>
	public long Bytes { get; private set; }

	/// <summary>Whether the game is held by hours or a page being made beside the frames: no frame is made until it is not.</summary>
	public Func<bool> Busy { get; init; } = () => false;

	/// <summary>The frames to make, known once the record is read; and those handed to the writer so far.</summary>
	public int Frames { get; private set; }

	public int Done { get; private set; }

	/// <summary>The day of the frame made last, as the corner writes it.</summary>
	public string Day { get; private set; } = "";

	/// <summary>Why it stopped short, or null: a game with no record, an area that is none, the writer's or ffmpeg's failure.</summary>
	public string? Failure { get; private set; }

	/// <summary>Whether the making was cancelled (<see cref="Cancel"/>): what was written so far is kept.</summary>
	public bool Cancelled { get; private set; }

	/// <summary>How long it took, once done.</summary>
	public double Seconds { get; private set; }

	private CWikiVideoWriter? _writer;

	/// <summary>
	/// Stops the making after the frame in hand; what was written stays, a film closed as far as it got - but a Discord
	/// film's, which is packed only from every frame: its packing is stopped where it runs, and nothing is made.
	/// </summary>
	public void Cancel()
	{
		Cancelled = true;
		_writer?.CancelPacking();
	}

	/// <summary>
	/// The longest the making waits for the game to be free (<see cref="Busy"/>) before a frame, in seconds: the hours in
	/// flight and a page made beside the frames take some seconds at most, so a game busy longer is taken as stuck, and the
	/// making stops rather than waiting for ever.
	/// </summary>
	public const double MostBusySeconds = 120;

	/// <summary>The most frames the picture is given to draw a frame - the surface's copies of the borders' corners made - before the making stops.</summary>
	public const int MostTries = 600;

	/// <summary>The Wiki's words, for the reasons a making stops (<see cref="Failure"/>).</summary>
	private CWikiWords Words => _words ??= new CWikiWords(Localise);

	private CWikiWords? _words;

	/// <summary>
	/// Waits while the game is busy (<see cref="Busy"/>), at most <see cref="MostBusySeconds"/>: true where it is free,
	/// false where the making is to stop - cancelled, the game left, or the game busy too long, which is its
	/// <see cref="Failure"/>.
	/// </summary>
	private async Task<bool> Free(SceneTree tree, Func<bool> stop)
	{
		var waited = Stopwatch.StartNew();
		while (Busy() && !Cancelled)
		{
			if (waited.Elapsed.TotalSeconds > MostBusySeconds)
			{
				Failure ??= Words.Text("WIKI_VIDEO_FAILED_BUSY", "the game stayed busy for $SECONDS$ seconds, and no frame could be made",
					("SECONDS", MostBusySeconds.ToString(CultureInfo.InvariantCulture)));
				return false;
			}
			await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
			if (stop())
			{
				return false;
			}
		}
		return !stop();
	}

	/// <summary>Writes the video; true where every frame was written.</summary>
	public async Task<bool> Run()
	{
		Name = "WikiVideo";
		// Nothing of the game is read while hours run or a page is made beside the frames: the clock held or stopped starts
		// no more, but those already in flight are the game's until they are collected (tick.md, section 2).
		if (!await Free(GetTree(), () => Cancelled || _left || !IsInstanceValid(this) || !IsInsideTree()))
		{
			if (Failure is not null)
			{
				GD.PrintErr($"--export-video: {Failure}");
			}
			return false;
		}
		CWikiWords words = Words;
		if (!CWiki.Available(State))
		{
			return Fail(words.Text("WIKI_VIDEO_FAILED_NO_RECORD",
				"the game keeps no record - only an enhanced game's does, with the rule to collect statistics on"));
		}
		var clock = Stopwatch.StartNew();
		// The credit's play checksum worked out beside the record's reading: some seconds' hashing of the game's files. The
		// engine's version asked here, the engine's calls being the main thread's.
		string engineVersion = Directories is null ? "" : Content.Launch.CEngineFile.VersionBeside(OS.GetExecutablePath());
		Task<string?> play = Directories is { } directories
			? Task.Run(() => PlayLabel(directories, engineVersion))
			: Task.FromResult<string?>(null);
		var record = new CWikiRecord(State, words) { Map = Map };
		double aspect = (double)Size.X / Size.Y;
		if ((View ?? (CWikiVideoFit.IsSubject(Area) ? CWikiVideoFit.Subject(record, Area, aspect) : CWikiVideoArea.View(Area, State, Map, aspect))) is not { } area)
		{
			return Fail(words.Text("WIKI_VIDEO_FAILED_AREA",
				"no such area as $AREA$ - one of $NAMES$, campaign:N or war:N fought on land, or x,y,width,height in map pixels",
				("AREA", Area), ("NAMES", string.Join(", ", CWikiVideoArea.Names))));
		}
		// Zoomed about its middle (video.md, section 1): the world's and a box typed may run past the world's rows, as they do unzoomed.
		bool unkept = View is null && (Area.Equals("world", StringComparison.OrdinalIgnoreCase) || Area.Contains(','));
		CWikiMapView view = CWikiVideoFit.Zoomed(area, Zoom, aspect, Map.Width, Map.Height, keptToRows: !unkept);
		// Under a rule that restricts the reader's Wiki, never past a year before the game's day (video.md, section 8).
		long last = Math.Min(State.TotalHours, Until ?? long.MaxValue);
		if (Until is { } until && until < record.Began - record.Began % CGameState.HoursPerDay)
		{
			return Fail(words.Text("WIKI_VIDEO_FAILED_INTEL",
				"the game's rule on the Wiki's intelligence shows a video only up to $DATE$, a year before the game's day, and the record begins after it",
				("DATE", words.Date(until))));
		}
		(long from, long to) = CWikiVideoPlan.SwitchSpan(From, To, record.Began, last);
		if (Until is { } cut)
		{
			GD.Print($"--export-video: the game's rule on the Wiki's intelligence ends the film by {words.Date(cut)}, a year before the game's day");
		}
		if (to < from)
		{
			return Fail(words.Text("WIKI_VIDEO_FAILED_NOTHING", "nothing between $FROM$ and $TO$", ("FROM", words.Date(from)), ("TO", words.Date(to))));
		}
		if (SamplePresets is { } presets)
		{
			return await Sample(record, view, from, to, presets, clock);
		}
		CWikiWarVideo video = NewVideo(record, view, from, to);
		Frames = video.Frames;
		// What made the film, in its bottom right corner: the engine as the main menu names it and the mod played.
		video.Credit = CWikiVideoCredit.Text(words, engineVersion, await play,
			Directories is { Mods.Count: > 0 } laid ? Localise(laid.Mods[0].Name) : null);
		GD.Print($"--export-video: credit \"{video.Credit}\"");
		// Cancelled, or the game left, while the files were hashed: nothing made.
		if (Cancelled || _left || !IsInstanceValid(this) || !IsInsideTree())
		{
			return false;
		}
		CWikiMapRaster raster = CWikiMapRaster.Of(Map.ProvinceAt, view);
		video.Raster = raster;
		CWikiVideoEdges edges = CWikiVideoEdges.Of(raster);
		var chains = new CWikiVideoChains(edges);
		// Through the surface, every change of hands swept by its taker's colour (video.md, section 4, Borders that move):
		// planned once, on a worker - the game runs no hour meanwhile.
		string sweeping = "";
		if (Surface is not null)
		{
			// Held for the worker, which the game's leaving does not wait for: its record let go only as it ends (playthrough.md, section 4.3).
			CWikiVideoSweeps sweeps;
			using (State.Playthrough.Lease())
			{
				sweeps = await Task.Run(() => video.Sweep(raster, edges, chains));
			}
			sweeping = $", {sweeps.All.Count} sweeps planned in {sweeps.PlannedIn} ms, at most {sweeps.Slots} under way at once";
			if (Cancelled || _left || !IsInstanceValid(this) || !IsInsideTree())
			{
				return false;
			}
			// The picture numbers the sweeps under way in two bytes a texel: more at once than that would alias, so none is made.
			if (sweeps.Slots > CWikiVideoSweeps.MostSlots)
			{
				return Fail(words.Text("WIKI_VIDEO_FAILED_SLOTS", "$COUNT$ sweeps under way at once, more than the $MOST$ a picture can draw",
					("COUNT", sweeps.Slots.ToString(CultureInfo.InvariantCulture)), ("MOST", CWikiVideoSweeps.MostSlots.ToString(CultureInfo.InvariantCulture))));
			}
		}
		GD.Print($"--export-video: {video.Frames} frames, {words.Date(video.From)} to {words.Date(video.To)}, view {view}, " +
			$"{(Surface is null ? "flat" : "through the map's surface")}, shading {CWikiVideoPlan.NameOf(video.Mode)}, overlay {CWikiVideoPlan.NameOf(video.Overlay)}, " +
			$"made in {clock.ElapsedMilliseconds} ms{sweeping}");

		// Through the surface in its near look at any height, as the game's map is seen close: the land's terrain under the
		// shading's colours, the near sea, the coast's beaches and the land borders (video.md, section 4) - twice where land
		// is being swept, the taker's laid over the holder's as far as each sweep has come.
		IWikiMapPicture picture = _picture = Surface is not null
			? new CWikiVideoSweepPicture(this, Surface, Map, view)
			: new CWikiMapCanvas(this, GD.Load<Shader>(ShaderPath), raster);
		// The picture let go however the making ends - written, failed, the game left or an exception thrown - since a view
		// of the map's surface stays in the surface's list, with its lookups, fog and materials, until it is.
		try
		{
			return await Make(picture, video, edges, chains, clock);
		}
		finally
		{
			// Thrown out of mid-way: the film closed as far as it got, as where the game is left.
			if (_writer is { } writer)
			{
				_writer = null;
				writer.Abandon();
			}
			FreePicture();
		}
	}

	/// <summary>The film's walk over the record from the hour <paramref name="from"/> to <paramref name="to"/>, its counters shaped and the world's bands set.</summary>
	private CWikiWarVideo NewVideo(CWikiRecord record, CWikiMapView view, long from, long to)
	{
		var video = new CWikiWarVideo(record, Map, view, from, to, Fps, CaptionSeconds, Shading, Overlay, daysPerSecond: DaysPerSecond);
		if (Counters() is { } counterKind)
		{
			video.CounterAspect = counterKind.Kind.Aspect;
		}
		// The world's whole width, letterboxed: its bands kept clear of the armies' figures and drawn by the titles.
		if (View is null)
		{
			video.Bands = CWikiVideoArea.Bands(Area, view, Map.Height);
		}
		return video;
	}

	/// <summary>
	/// An estimate's samples rather than a film (<see cref="CWikiVideoSampling"/>): the presets each window is packed with
	/// at once, into <see cref="SampleFolder"/>; null for a film. <see cref="Size"/> is what is drawn, <see cref="FilmSize"/>
	/// the film's own.
	/// </summary>
	public IReadOnlyList<EWikiVideoPreset>? SamplePresets { get; init; }

	public string SampleFolder { get; init; } = "";

	public Vector2I FilmSize { get; init; } = new(1920, 1080);

	/// <summary>What the samples gave, once made: each preset's windows' frames; and the film's frames they stand for (<see cref="Frames"/>).</summary>
	public Dictionary<EWikiVideoPreset, List<CMp4Frames>> Sampled { get; } = new();

	/// <summary>
	/// The estimate's samples: the record's raster read once, then each window (<see cref="CWikiVideoSampling.Windows"/>)
	/// walked, its sweeps planned and its frames drawn as the film's are, packed by ffmpeg with every preset at once, and
	/// each film's frames read back and let go. True where every window was made.
	/// </summary>
	private async Task<bool> Sample(CWikiRecord record, CWikiMapView view, long from, long to, IReadOnlyList<EWikiVideoPreset> presets, Stopwatch clock)
	{
		CWikiWords words = Words;
		var whole = Stopwatch.StartNew();
		long walked = 0;
		Frames = CWikiVideoTiming.Frames(from - from % CGameState.HoursPerDay, to, DaysPerSecond, Fps);
		IReadOnlyList<(long From, long To)> windows = CWikiVideoSampling.Windows(from, to, DaysPerSecond, Fps);
		string credit = CWikiVideoCredit.Text(words, "", null, null);
		CWikiMapRaster raster = CWikiMapRaster.Of(Map.ProvinceAt, view);
		CWikiVideoEdges edges = CWikiVideoEdges.Of(raster);
		var chains = new CWikiVideoChains(edges);
		Directory.CreateDirectory(SampleFolder);
		foreach (EWikiVideoPreset preset in presets)
		{
			Sampled[preset] = new List<CMp4Frames>();
		}
		for (int i = 0; i < windows.Count; i++)
		{
			if (Cancelled || _left || !IsInstanceValid(this) || !IsInsideTree() || !await Free(GetTree(), () => Cancelled || _left || !IsInstanceValid(this) || !IsInsideTree()))
			{
				return false;
			}
			long before = whole.ElapsedMilliseconds;
			CWikiWarVideo video = NewVideo(record, view, windows[i].From, windows[i].To);
			walked += whole.ElapsedMilliseconds - before;
			video.Credit = credit;
			video.Raster = raster;
			if (Surface is not null)
			{
				CWikiVideoSweeps sweeps;
				using (State.Playthrough.Lease())
				{
					sweeps = await Task.Run(() => video.Sweep(raster, edges, chains));
				}
				if (Cancelled || _left || !IsInstanceValid(this) || !IsInsideTree())
				{
					return false;
				}
				if (sweeps.Slots > CWikiVideoSweeps.MostSlots)
				{
					return Fail(words.Text("WIKI_VIDEO_FAILED_SLOTS", "$COUNT$ sweeps under way at once, more than the $MOST$ a picture can draw",
						("COUNT", sweeps.Slots.ToString(CultureInfo.InvariantCulture)), ("MOST", CWikiVideoSweeps.MostSlots.ToString(CultureInfo.InvariantCulture))));
				}
			}
			IWikiMapPicture picture = _picture = Surface is not null
				? new CWikiVideoSweepPicture(this, Surface, Map, view)
				: new CWikiMapCanvas(this, GD.Load<Shader>(ShaderPath), raster);
			int window = i;
			bool made;
			try
			{
				made = await Make(picture, video, edges, chains, clock, () => new CWikiVideoWriter(SampleFolder, Fps, EWikiVideoFormat.Mp4, Ffmpeg,
					arguments: CWikiVideoSampling.Arguments(SampleFolder, window, Size.X, Size.Y, Fps, FilmSize.X, FilmSize.Y, presets)));
			}
			finally
			{
				if (_writer is { } writer)
				{
					_writer = null;
					writer.Abandon();
				}
				FreePicture();
			}
			if (!made)
			{
				return false;
			}
			foreach (EWikiVideoPreset preset in presets)
			{
				string path = CWikiVideoSampling.SamplePath(SampleFolder, window, preset);
				if (CMp4Frames.Read(File.ReadAllBytes(path)) is not { } frames)
				{
					return Fail(WriteFailed($"{path} holds no frames"));
				}
				Sampled[preset].Add(frames);
				File.Delete(path);
			}
		}
		Seconds = whole.ElapsedMilliseconds / 1000.0;
		string estimates = string.Join(", ", presets.Select(p =>
			string.Create(CultureInfo.InvariantCulture, $"{CWikiVideoPresets.NameOf(p)} about {CWikiVideoSampling.Estimate(Sampled[p], Frames):#,0} bytes")));
		GD.Print(string.Create(CultureInfo.InvariantCulture,
			$"--export-video: sampled {windows.Count} windows of {Frames} frames, drawn {Size.X}x{Size.Y}, in {Seconds:0.0} s (the record walked to each window {walked / 1000.0:0.0} s): {estimates}"));
		return true;
	}

	/// <summary>The frames drawn through the picture and written, from the writer's start to the film's close.</summary>
	private async Task<bool> Make(IWikiMapPicture picture, CWikiWarVideo video, CWikiVideoEdges edges, CWikiVideoChains chains, Stopwatch clock,
		Func<CWikiVideoWriter>? newWriter = null)
	{
		// The land's colours are the surface's own, tinted over its terrain as the game's political map tints them; the
		// countries' borders the surface's too, but where the map is drawn flat.
		var fronts = new CWikiVideoFronts(edges, chains) { CountryBorders = Surface is null };
		var overlay = new CWikiMapOverlay { Counters = Counters, Picture = Picture, Bold = true };
		var titles = new CWikiVideoTitles { Credit = video.Credit, Bands = video.Bands };
		// The armies' men lettered onto the land, under the lines and the counters (video.md, section 4, Lettered).
		var letters = new CWikiVideoLetterInk();
		picture.Canvas.AddChild(letters);
		picture.Canvas.AddChild(fronts);
		picture.Canvas.AddChild(overlay);
		picture.Canvas.AddChild(titles);
		CWikiVideoWriter writer;
		try
		{
			writer = _writer = newWriter?.Invoke() ?? new CWikiVideoWriter(Output, Fps, Format, Ffmpeg, Preset, Discord);
		}
		catch (Exception failed) when (failed is System.IO.IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
		{
			return Fail(Words.Text("WIKI_VIDEO_FAILED_OPEN", "the film could not be begun: $WHY$", ("WHY", failed.Message)));
		}
		SceneTree tree = GetTree();
		var size = new Vector2(Size.X, Size.Y);
		// As fast as the frames can be drawn; the player's own choice given back after, or as the game is left.
		_vsync = DisplayServer.WindowGetVsyncMode();
		_vsyncHeld = true;
		DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);

		clock.Restart();
		long walking = 0, reading = 0;
		// The land's colours and borders put into the surface's views, and of that what the sweeps took, over the frames they were under way in.
		double showing = 0, sweepMs = 0;
		int sweepFrames = 0;
		int number = 0;
		// The frames' copying back without stalling the GPU, asked for once the picture is first drawn (CWikiVideoReadback).
		CWikiVideoReadback? readback = null;
		bool readbackAsked = false;
		// After every wait, whether to stop: cancelled, the game left - this node out of the tree or freed with it, its
		// pictures with it - or the map's surface given back.
		bool Stop()
		{
			if (Cancelled || _left || !IsInstanceValid(this) || !IsInsideTree())
			{
				return true;
			}
			if (!picture.Alive)
			{
				Failure ??= Words.Text("WIKI_VIDEO_FAILED_SURFACE", "the map's surface was given back");
				return true;
			}
			return false;
		}
		try
		{
			while (!Stop())
			{
				// Never while hours run or a page is made beside the frames: the game is theirs until they are collected - for
				// some seconds at most, else the making stops.
				if (!await Free(tree, Stop))
				{
					break;
				}
				var step = Stopwatch.StartNew();
				if (video.Next() is not { } frame)
				{
					break;
				}
				walking += step.ElapsedMilliseconds;
				step.Restart();
				// The first waits for the surface's copy of the borders' corners - and the first swept for the second view's
				// own; a picture never ready stops the making, as a frame read back undrawn would be the wrong size.
				bool stopped = false;
				for (int tries = 0; ; tries++)
				{
					if (picture is CWikiVideoSweepPicture swept)
					{
						swept.Show(video.Scene, frame, video.Mode, Size);
					}
					else
					{
						picture.Show(video.Scene, frame.Moment, video.Mode, Size);
					}
					if (picture.Drawn)
					{
						break;
					}
					if (tries >= MostTries)
					{
						Failure ??= Words.Text("WIKI_VIDEO_FAILED_UNDRAWN", "the map's surface could not draw a frame within $FRAMES$ frames",
							("FRAMES", MostTries.ToString(CultureInfo.InvariantCulture)));
						stopped = true;
						break;
					}
					await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
					if (stopped = Stop())
					{
						break;
					}
				}
				if (stopped)
				{
					break;
				}
				showing += step.Elapsed.TotalMilliseconds;
				if (picture is CWikiVideoSweepPicture shown && frame.Sweep is not null)
				{
					sweepMs += shown.SweepMilliseconds;
					sweepFrames++;
				}
				letters.Show(frame.Letters, picture.Visible, size);
				fronts.Show(frame.Moment, picture.Visible, size, frame.Sweep);
				overlay.CounterHeight = video.CounterHeight;
				overlay.Show(video.Scene, frame.Moment, picture.Visible, size, size.Y / 1080f);
				titles.Show(frame, video.Legend, size);
				await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
				// The game left while the frame was drawn: its picture is gone with it, and nothing is read back.
				if (Stop())
				{
					break;
				}
				step.Restart();
				int made = number++;
				// Copied back as the GPU gets to it, the next frames drawn meanwhile, where the renderer allows; else at once,
				// those copies still to come handed over first, so that the frames stay in order.
				if (!readbackAsked)
				{
					readbackAsked = true;
					readback = CWikiVideoReadback.Of(picture.Texture, Size);
				}
				if (readback is null || !readback.Copy(made, writer))
				{
					if (readback is not null)
					{
						bool back = await CopiesBack(readback, tree);
						string? lostCopy = readback.Failure;
						readback = null;
						// Copies that never came back: no frame after them, the film stops where they are missing.
						if (!back && !Stop() || lostCopy is not null)
						{
							Failure ??= lostCopy is not null ? CopyWrong(lostCopy) : CopiesLost;
							break;
						}
					}
					if (Stop())
					{
						break;
					}
					writer.Write(made, picture.Texture.GetImage());
				}
				reading += step.ElapsedMilliseconds;
				if (readback?.Failure is { } lost)
				{
					Failure ??= CopyWrong(lost);
					break;
				}
				Done = number;
				Day = frame.Date;
				if (writer.Failure is { } failure)
				{
					Failure ??= WriteFailed(failure);
					break;
				}
				if (number % 100 == 0)
				{
					GD.Print($"--export-video: {number} of {video.Frames} frames, {frame.Date}, {clock.ElapsedMilliseconds / 1000.0:0.0} s");
				}
			}
			// The copies still to come handed over - cancelled too, what was drawn being what was made - before the film is
			// closed and the picture let go.
			if (readback is not null)
			{
				bool back = await CopiesBack(readback, tree);
				Failure ??= readback.Failure is { } wrong ? CopyWrong(wrong) : back || _left ? null : CopiesLost;
			}
		}
		finally
		{
			GiveVsyncBack();
			if (_left)
			{
				// Nobody waits for it: what is in hand written, the film closed as far as it got (_ExitTree did the same).
				writer.Abandon();
			}
		}
		if (_left || !IsInstanceValid(this))
		{
			_writer = null;
			Cancelled = true;
			// Let go in _ExitTree already, where it ran; else here.
			FreePicture();
			return false;
		}
		// A Discord film is packed only from every frame: not one cancelled, and not one whose making failed half way.
		bool finished = await writer.Finish(pack: !Cancelled && Failure is null);
		_writer = null;
		long tiles = picture is CWikiVideoSweepPicture sent ? sent.TilesSentInAll : 0;
		FreePicture();
		if (writer.Failure is { } why)
		{
			Failure ??= WriteFailed(why);
		}
		bool written = finished && !Cancelled && Failure is null;
		Seconds = clock.ElapsedMilliseconds / 1000.0;
		Written = writer.Written;
		// A sample's films are read by the caller (Sample); the making's sums are told for a film alone.
		if (newWriter is not null)
		{
			if (Failure is not null)
			{
				GD.PrintErr($"--export-video: {Failure}");
			}
			return written;
		}
		Bytes = BytesOf(Output);
		if (Format == EWikiVideoFormat.Mp4 && Ffmpeg is not null)
		{
			GD.Print(Discord is { } discord
				? string.Create(CultureInfo.InvariantCulture, $"--export-video: preset discord, drawn {Size.X}x{Size.Y}, film {discord.Width}x{discord.Height} at {discord.Fps} a second, {writer.BitRate:#,0} bits a second, packed {writer.Tries} times")
				: string.Create(CultureInfo.InvariantCulture, $"--export-video: preset {CWikiVideoPresets.NameOf(Preset)}, {Size.X}x{Size.Y}, CRF {CWikiVideoPresets.Crf(Preset)}, x264 {CWikiVideoPresets.Speed(Preset)}"));
		}
		GD.Print(string.Create(CultureInfo.InvariantCulture,
			$"--export-video: {(written ? "wrote" : Cancelled ? "cancelled" : "FAILED")} {Output}: {Written} frames, {Written / (double)Fps:0.0} s of film at {Fps} a second, " +
			$"{Bytes:#,0} bytes ({Bytes / Math.Max(1, Written):#,0} a frame), " +
			$"in {Seconds:0.0} s ({1000 * Seconds / Math.Max(1, number):0} ms a frame: the record walked {walking / Math.Max(1, number)} ms, " +
			$"the land's colours {showing / Math.Max(1, number):0.0} ms - the sweeps' {sweepMs / Math.Max(1, sweepFrames):0.0} ms in the {sweepFrames} frames they were under way in, {tiles} tiles of their raster sent - " +
			$"read back {reading / Math.Max(1, number)} ms)"));
		if (Failure is not null)
		{
			GD.PrintErr($"--export-video: {Failure}");
		}
		return written;
	}

	/// <summary>The frames in the film once it is closed - in a folder, the pictures saved.</summary>
	public int Written { get; private set; }

	/// <summary>A file's bytes, or a folder's files' together; 0 where it cannot be read.</summary>
	private static long BytesOf(string path)
	{
		try
		{
			return Directory.Exists(path)
				? new DirectoryInfo(path).EnumerateFiles().Sum(f => f.Length)
				: File.Exists(path) ? new FileInfo(path).Length : 0;
		}
		catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
		{
			return 0;
		}
	}

	/// <summary>The most frames drawn while the copies asked of the GPU come back (<see cref="CopiesBack"/>).</summary>
	public const int MostCopyFrames = 600;

	/// <summary>Why a making stopped whose copies from the GPU did not all come back.</summary>
	private string CopiesLost => Words.Text("WIKI_VIDEO_FAILED_COPIES", "frames copied back from the GPU did not come back within $FRAMES$ frames",
		("FRAMES", MostCopyFrames.ToString(CultureInfo.InvariantCulture)));

	/// <summary>Why a making stopped whose copy from the GPU came back wrong; the detail as the copy tells it.</summary>
	private string CopyWrong(string why) => Words.Text("WIKI_VIDEO_FAILED_COPY", "a frame copied back from the GPU was wrong: $WHY$", ("WHY", why));

	/// <summary>Why a making stopped whose film could not be written; the detail as the writer, the system or ffmpeg tells it.</summary>
	private string WriteFailed(string why) => Words.Text("WIKI_VIDEO_FAILED_WRITE", "the film could not be written: $WHY$", ("WHY", why));

	/// <summary>
	/// Frames drawn until the copies asked of the GPU have come back and been handed to the writer - a few frames' worth, ten
	/// seconds at most - or the game is left, which lets the picture go and the writer take no more. True where all came
	/// back; else those still to come are dropped (<see cref="CWikiVideoReadback.Drop"/>), so that none reaches the film
	/// after a frame read back since, and the making stops.
	/// </summary>
	private async Task<bool> CopiesBack(CWikiVideoReadback readback, SceneTree tree)
	{
		for (int tries = 0; readback.Copying > 0 && tries < MostCopyFrames; tries++)
		{
			await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
			if (_left || !IsInstanceValid(this) || !IsInsideTree())
			{
				break;
			}
		}
		if (readback.Copying == 0)
		{
			return true;
		}
		readback.Drop();
		return false;
	}

	/// <summary>
	/// Leaving the tree - the game left, another loaded - stops the making, closes what was written so far and gives vsync
	/// back: here and not after the making's next wait, which a node freed with the game never comes back from.
	/// </summary>
	public override void _ExitTree()
	{
		Cancelled = true;
		_left = true;
		GiveVsyncBack();
		_writer?.Abandon();
		FreePicture();
	}

	/// <summary>Whether the tree was left while the video was made: nothing of the game or the pictures is touched after.</summary>
	private bool _left;

	/// <summary>What the frames are drawn through, from its making until it is let go (<see cref="FreePicture"/>).</summary>
	private IWikiMapPicture? _picture;

	/// <summary>
	/// The picture let go, once: a view of the map's surface taken out of the surface's list with its lookups, fog and
	/// materials - its viewport too where it is still there - or the flat canvas's viewport freed where it still stands.
	/// </summary>
	private void FreePicture()
	{
		IWikiMapPicture? picture = _picture;
		_picture = null;
		if (picture is CWikiMapCanvas && !IsInstanceValid(this))
		{
			// Its viewport was this node's child, and is gone with it.
			return;
		}
		picture?.Free();
	}

	/// <summary>The player's vsync, held off while the frames are made.</summary>
	private DisplayServer.VSyncMode _vsync;
	private bool _vsyncHeld;

	/// <summary>The player's vsync given back, once.</summary>
	private void GiveVsyncBack()
	{
		if (_vsyncHeld)
		{
			_vsyncHeld = false;
			DisplayServer.WindowSetVsyncMode(_vsync);
		}
	}

	private bool Fail(string why)
	{
		Failure = why;
		GD.PrintErr($"--export-video: {why}");
		return false;
	}

	/// <summary>
	/// The game's folders, for the credit in the bottom right corner (video.md, section 6): the play checksum worked out from
	/// them as the main menu does, and the frontmost mod's name. Without them the credit names the engine and the base game.
	/// </summary>
	public Content.CDirectorySettings? Directories { get; init; }

	/// <summary>The play checksum as the main menu shows it, worked out beside the record's reading; null where it cannot be.</summary>
	private static string? PlayLabel(Content.CDirectorySettings directories, string engineVersion)
	{
		try
		{
			string rules = Content.Rules.CRulesReader.Read(directories, _ => { }).Text;
			(byte[] hash, _) = Content.Checksum.CPlayChecksum.Compute(Content.Checksum.CChecksumSearchPath.ForPlay(directories),
				engineVersion, rules);
			return Content.Checksum.CPlayChecksum.Label(hash);
		}
		catch (Exception failed) when (failed is System.IO.IOException or UnauthorizedAccessException or ArgumentException)
		{
			return null;
		}
	}
}
