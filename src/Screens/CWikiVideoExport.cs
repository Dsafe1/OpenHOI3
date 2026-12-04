using System;
using System.Diagnostics;
using System.Globalization;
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
/// A video of the war written from a loaded game's record (<c>docs/mechanics/video.md</c>): <c>--export-video=</c>'s. A
/// day a frame, each drawn off-screen at the video's size through the map's own surface - or flat, where the map has none
/// - as the Wiki's maps are drawn: the land in the factions' mode, the front and the countries' borders over it, the
/// armies' men, the date, the caption and the legend; each frame read back and handed to the writer. It reads the record
/// and the map, and the game runs no hour while it does.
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
	public string From { get; init; } = "";
	public string To { get; init; } = "";
	public int Fps { get; init; } = 8;
	public Vector2I Size { get; init; } = new(1920, 1080);
	public double CaptionSeconds { get; init; } = 2.6;
	public string Ffmpeg { get; init; } = "ffmpeg";

	/// <summary>Writes the video; true where every frame was written.</summary>
	public async Task<bool> Run()
	{
		Name = "WikiVideo";
		if (!CWiki.Available(State))
		{
			GD.PrintErr("--export-video: the game keeps no record - only an enhanced game's does (wiki.md, section 1)");
			return false;
		}
		var clock = Stopwatch.StartNew();
		var words = new CWikiWords(Localise);
		var record = new CWikiRecord(State, words) { Map = Map };
		if (CWikiVideoArea.View(Area, State, Map, (double)Size.X / Size.Y) is not { } view)
		{
			GD.PrintErr($"--video-area={Area}: no such area - {string.Join(", ", CWikiVideoArea.Names)}, or x,y,width,height in map pixels");
			return false;
		}
		long Hour(string text, long fallback) => CDate.TryParse(text.Replace('-', '.'), out CDate date) ? (long)date.DayNumber * CGameState.HoursPerDay : fallback;
		long from = Math.Max(record.Began, Hour(From, Hour("1939.9.1", record.Began)));
		long to = Math.Min(State.TotalHours, Hour(To, State.TotalHours) + CGameState.HoursPerDay - 1);
		if (to < from)
		{
			GD.PrintErr($"--export-video: nothing between {words.Date(from)} and {words.Date(to)}");
			return false;
		}
		var video = new CWikiWarVideo(record, Map, view, from, to, Fps, CaptionSeconds);
		CWikiMapRaster raster = CWikiMapRaster.Of(Map.ProvinceAt, view);
		CWikiVideoEdges edges = CWikiVideoEdges.Of(raster);
		GD.Print($"--export-video: {video.Frames} frames, {words.Date(video.From)} to {words.Date(video.To)}, view {view}, " +
			$"{(Surface is null ? "flat" : "through the map's surface")}, made in {clock.ElapsedMilliseconds} ms");

		IWikiMapPicture picture = Surface is not null
			? new CWikiMapMirror(Surface.Mirror(this), Map, view)
			: new CWikiMapCanvas(this, GD.Load<Shader>(ShaderPath), raster);
		// Through the surface the far map's paper mutes the colours: they are laid over again. Flat, they are as given.
		CWikiVideoWash? wash = Surface is not null ? new CWikiVideoWash(raster, Map.IsSea) : null;
		if (wash is not null)
		{
			picture.Canvas.AddChild(wash);
		}
		var fronts = new CWikiVideoFronts(edges);
		var overlay = new CWikiMapOverlay();
		var titles = new CWikiVideoTitles();
		picture.Canvas.AddChild(fronts);
		picture.Canvas.AddChild(overlay);
		picture.Canvas.AddChild(titles);
		var writer = new CWikiVideoWriter(Output, Fps, Ffmpeg);
		SceneTree tree = GetTree();
		var size = new Vector2(Size.X, Size.Y);
		DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);

		clock.Restart();
		long walking = 0, reading = 0;
		int number = 0;
		while (true)
		{
			var step = Stopwatch.StartNew();
			if (video.Next() is not { } frame)
			{
				break;
			}
			walking += step.ElapsedMilliseconds;
			// The first waits for the surface's copy of the borders' corners.
			for (int tries = 0; ; tries++)
			{
				picture.Show(video.Scene, frame.Moment, EWikiMapMode.Factions, Size);
				if (picture.Drawn || tries > 600)
				{
					break;
				}
				await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
			}
			wash?.Show(CWikiMapColouring.Of(video.Scene, frame.Moment, EWikiMapMode.Factions), picture.Visible, size);
			fronts.Show(frame.Moment, picture.Visible, size);
			overlay.Show(video.Scene, frame.Moment, picture.Visible, size, size.Y / 1080f);
			titles.Show(frame, video.Scene.Legend, size);
			await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
			step.Restart();
			Image image = picture.Texture.GetImage();
			reading += step.ElapsedMilliseconds;
			writer.Write(number++, image);
			if (writer.Failure is { } failure)
			{
				GD.PrintErr($"--export-video: {failure}");
				break;
			}
			if (number % 100 == 0)
			{
				GD.Print($"--export-video: {number} of {video.Frames} frames, {frame.Date}, {clock.ElapsedMilliseconds / 1000.0:0.0} s");
			}
		}
		bool written = await writer.Finish();
		picture.Free();
		double seconds = clock.ElapsedMilliseconds / 1000.0;
		GD.Print(string.Create(CultureInfo.InvariantCulture,
			$"--export-video: {(written ? "wrote" : "FAILED")} {Output}: {number} frames, {number / (double)Fps:0.0} s of film at {Fps} a second, " +
			$"in {seconds:0.0} s ({1000 * seconds / Math.Max(1, number):0} ms a frame: the record walked {walking / Math.Max(1, number)} ms, read back {reading / Math.Max(1, number)} ms)"));
		if (writer.Failure is { } why)
		{
			GD.PrintErr($"--export-video: {why}");
		}
		return written;
	}
}
