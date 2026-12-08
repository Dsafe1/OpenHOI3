using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;

/// <summary>
/// <c>OpenHOI3.SaveCheck video &lt;install&gt; &lt;save.hoi3&gt; [from=1939.9.1] [to=1945.5.8] [area=europe] [every=7] [speed=10]
/// [fps=10] [shading=factions] [overlay=numbers] [frames=FOLDER]</c>: a video of the war walked through without the client
/// (<c>docs/mechanics/video.md</c>) - every so many frames the date, the caption shown, the provinces in view a side and
/// what is drawn over the land - the armies' figures, or the counters - with the walk's time; with <c>frames=</c>, those
/// frames' land painted flat in the shading chosen as PNGs, the overlays not drawn. <c>speed=</c> is the war's days a
/// second and <c>fps=</c> the film's frames a second, each by default the other, else 10: a frame a day unless both are
/// given apart, and then each frame's hour is written after its date.
/// </summary>
internal static class CVideoCheck
{
	private const string Usage = "usage: OpenHOI3.SaveCheck video <install folder> <save.hoi3> [from=Y.M.D] [to=Y.M.D] [area=europe] [every=7] [speed=10] [fps=10] " +
		"[shading=factions|political|mixed] [overlay=numbers|counters|nothing] [frames=FOLDER]";

	public static int Run(string[] args)
	{
		if (args.Length < 3)
		{
			Console.Error.WriteLine(Usage);
			return 2;
		}
		string Option(string name, string fallback) => args.FirstOrDefault(a => a.StartsWith(name + "=", StringComparison.Ordinal))?[(name.Length + 1)..] ?? fallback;
		var warnings = new List<string>();
		var clock = Stopwatch.StartNew();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		(CGameState state, _) = CSaveLoader.Load(directories, map, localisation, CCountries.Load(directories, localisation, warnings.Add), args[2], null, null, warnings.Add);
		Console.WriteLine($"loaded in {clock.ElapsedMilliseconds} ms, the game at {state.Date}");
		var words = new CWikiWords(localisation.Localise);
		var record = new CWikiRecord(state, words) { Map = map };
		long Hour(string text, long fallback) => CDate.TryParse(text, out CDate date) ? (long)date.DayNumber * CGameState.HoursPerDay : fallback;
		long from = Hour(Option("from", ""), record.Began), to = Hour(Option("to", ""), state.TotalHours) + CGameState.HoursPerDay - 1;
		int every = int.Parse(Option("every", "7"));
		// Each by default the other - a frame a day - and both 10 where neither is given.
		int? speedGiven = CWikiVideoPlan.Rate(Option("speed", Option("fps", "10")), 10, CWikiVideoPlan.MostDaysPerSecond),
			fpsGiven = CWikiVideoPlan.Rate(Option("fps", Option("speed", "10")), 10, CWikiVideoPlan.MostFramesPerSecond);
		if (speedGiven is not { } speed || fpsGiven is not { } fps)
		{
			Console.Error.WriteLine($"speed= is from 1 to {CWikiVideoPlan.MostDaysPerSecond}, fps= from 1 to {CWikiVideoPlan.MostFramesPerSecond}");
			return 2;
		}
		string? frames = args.FirstOrDefault(a => a.StartsWith("frames=", StringComparison.Ordinal))?["frames=".Length..];
		if (CWikiVideoArea.View(Option("area", "europe"), state, map, 16.0 / 9) is not { } view)
		{
			Console.Error.WriteLine($"no such area; the presets: {string.Join(", ", CWikiVideoArea.Names)}, or x,y,width,height");
			return 2;
		}
		if (CWikiVideoPlan.ShadingNamed(Option("shading", "factions")) is not { } shading
			|| CWikiVideoPlan.OverlayNamed(Option("overlay", "numbers")) is not { } overlay)
		{
			Console.Error.WriteLine(Usage);
			return 2;
		}
		clock.Restart();
		var video = new CWikiWarVideo(record, map, view, from, to, fps, shading: shading, overlay: overlay, daysPerSecond: speed);
		if (speed != fps)
		{
			Console.WriteLine($"{speed} days and {fps} frames a second: a frame every {CWikiVideoTiming.HoursPerFrame(speed, fps):0.##} hours, " +
				$"{video.Frames} frames, {video.Frames / (double)fps:0.0} s of film");
		}
		Console.WriteLine($"view {view}, {video.Frames} frames, made in {clock.ElapsedMilliseconds} ms, shading {CWikiVideoPlan.NameOf(shading)}, " +
			$"overlay {CWikiVideoPlan.NameOf(overlay)}; sides: {string.Join(", ", video.Scene.Sides.Select((s, i) => $"{i + 1} {s.Label}"))}; " +
			$"legend: {string.Join(", ", video.Legend.Select(l => l.Label))}");
		if (frames is not null)
		{
			System.IO.Directory.CreateDirectory(frames);
		}
		clock.Restart();
		int n = 0;
		string lastCaption = "";
		while (video.Next() is { } frame)
		{
			// A frame's hour after its date where frames are not days: 25 June 1941 06:00.
			string when = speed == fps ? frame.Date : $"{frame.Date} {frame.Hour % CGameState.HoursPerDay:00}:00";
			if (frame.Caption.Length > 0 && frame.Caption != lastCaption)
			{
				Console.WriteLine($"  {when}: caption \"{frame.Caption}\"");
			}
			lastCaption = frame.Caption;
			if (n++ % every == 0)
			{
				CWikiMapBorders borders = frame.Moment.Layers.OfType<CWikiMapBorders>().First();
				var labels = frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapLabel>>().SelectMany(l => l.Items);
				string sides = string.Join(" ", borders.Sides.Values.GroupBy(s => s).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"));
				var counters = frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().SelectMany(l => l.Items).ToList();
				string over = overlay switch
				{
					EWikiVideoOverlay.Numbers => $"armies {string.Join(" ", labels.Select(l => $"{l.Text}@{l.At.X},{l.At.Y}"))}",
					EWikiVideoOverlay.Counters => $"{counters.Count} counters, by size mark {string.Join(" ", counters.GroupBy(c => c.Size).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"))}, " +
						$"the first {string.Join(" ", counters.Take(6).Select(c => $"{c.Type}/{c.Size}@{c.At.Province}"))}",
					_ => "nothing over the land",
				};
				Console.WriteLine($"{when}: sides {sides}; front {borders.Stressed.Count} pairs; {over}");
				if (frames is not null)
				{
					const int width = 960, height = 540;
					byte[] rgba = CWikiMapPainter.Paint(map.ProvinceAt, video.Scene, frame.Moment, shading, width, height);
					CPngFile.Write(System.IO.Path.Combine(frames, $"{(speed == fps ? "day" : "frame")}-{n - 1:D5}.png"), rgba, width, height);
				}
			}
		}
		Console.WriteLine($"walked {n} frames in {clock.ElapsedMilliseconds} ms");
		return 0;
	}
}
