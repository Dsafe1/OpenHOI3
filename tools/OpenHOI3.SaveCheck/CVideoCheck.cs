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
/// <c>OpenHOI3.SaveCheck video &lt;install&gt; &lt;save.hoi3&gt; [from=1939.9.1] [to=1945.5.8] [area=europe] [every=7] [fps=10]
/// [frames=FOLDER]</c>: a video of the war walked through without the client (<c>docs/mechanics/video.md</c>) - every
/// so many days the date, the caption shown, the provinces in view a side and the armies written on the map, with the
/// walk's time; with <c>frames=</c>, those days painted flat in the factions' mode as PNGs.
/// </summary>
internal static class CVideoCheck
{
	public static int Run(string[] args)
	{
		if (args.Length < 3)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck video <install folder> <save.hoi3> [from=Y.M.D] [to=Y.M.D] [area=europe] [every=7] [fps=10] [frames=FOLDER]");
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
		int every = int.Parse(Option("every", "7")), fps = int.Parse(Option("fps", "10"));
		string? frames = args.FirstOrDefault(a => a.StartsWith("frames=", StringComparison.Ordinal))?["frames=".Length..];
		if (CWikiVideoArea.View(Option("area", "europe"), state, map, 16.0 / 9) is not { } view)
		{
			Console.Error.WriteLine($"no such area; the presets: {string.Join(", ", CWikiVideoArea.Names)}, or x,y,width,height");
			return 2;
		}
		clock.Restart();
		var video = new CWikiWarVideo(record, map, view, from, to, fps);
		Console.WriteLine($"view {view}, {video.Frames} frames, made in {clock.ElapsedMilliseconds} ms; sides: {string.Join(", ", video.Scene.Sides.Select((s, i) => $"{i + 1} {s.Label}"))}");
		if (frames is not null)
		{
			System.IO.Directory.CreateDirectory(frames);
		}
		clock.Restart();
		int n = 0;
		string lastCaption = "";
		while (video.Next() is { } frame)
		{
			if (frame.Caption.Length > 0 && frame.Caption != lastCaption)
			{
				Console.WriteLine($"  {frame.Date}: caption \"{frame.Caption}\"");
			}
			lastCaption = frame.Caption;
			if (n++ % every == 0)
			{
				CWikiMapBorders borders = frame.Moment.Layers.OfType<CWikiMapBorders>().First();
				var labels = frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapLabel>>().SelectMany(l => l.Items);
				string sides = string.Join(" ", borders.Sides.Values.GroupBy(s => s).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"));
				Console.WriteLine($"{frame.Date}: sides {sides}; front {borders.Stressed.Count} pairs; armies {string.Join(" ", labels.Select(l => $"{l.Text}@{l.At.X},{l.At.Y}"))}");
				if (frames is not null)
				{
					const int width = 960, height = 540;
					byte[] rgba = CWikiMapPainter.Paint(map.ProvinceAt, video.Scene, frame.Moment, EWikiMapMode.Factions, width, height);
					CPngFile.Write(System.IO.Path.Combine(frames, $"day-{n - 1:D5}.png"), rgba, width, height);
				}
			}
		}
		Console.WriteLine($"walked {n} frames in {clock.ElapsedMilliseconds} ms");
		return 0;
	}
}
