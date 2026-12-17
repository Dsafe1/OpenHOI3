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
/// given apart, and then each frame's hour is written after its date. With <c>sweeps=1</c>, the borders that move planned
/// over the view as a film through the map's surface plans them - how many, of which seeds, the fields' texels and the
/// planning's time - and the frames they are under way in counted. <c>area=campaign:N</c> or <c>war:N</c> fits the view to
/// that campaign's or war's fighting as the Wiki's video dialog does, and <c>zoom=</c> zooms it about its middle (50 to 200).
/// </summary>
internal static class CVideoCheck
{
	private const string Usage = "usage: OpenHOI3.SaveCheck video <install folder> <save.hoi3> [from=Y.M.D] [to=Y.M.D] [area=europe] [every=7] [speed=10] [fps=10] " +
		"[shading=factions|political|mixed] [overlay=numbers|counters|counters-and-numbers|nothing] [frames=FOLDER] [sweeps=1] [zoom=100]";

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
		string areaName = Option("area", "europe");
		if ((CWikiVideoFit.IsSubject(areaName) ? CWikiVideoFit.Subject(record, areaName, 16.0 / 9) : CWikiVideoArea.View(areaName, state, map, 16.0 / 9)) is not { } area)
		{
			Console.Error.WriteLine($"no such area; the presets: {string.Join(", ", CWikiVideoArea.Names)}, campaign:N or war:N, or x,y,width,height");
			return 2;
		}
		if (CWikiVideoFit.ZoomOf(args.FirstOrDefault(a => a.StartsWith("zoom=", StringComparison.Ordinal))?["zoom=".Length..]) is not { } zoom)
		{
			Console.Error.WriteLine($"zoom= is from {CWikiVideoFit.LeastZoom} to {CWikiVideoFit.MostZoom}");
			return 2;
		}
		bool unkept = areaName.Equals("world", StringComparison.OrdinalIgnoreCase) || areaName.Contains(',');
		CWikiMapView view = CWikiVideoFit.Zoomed(area, zoom, 16.0 / 9, map.Width, map.Height, keptToRows: !unkept);
		if (CWikiVideoFit.IsSubject(areaName) || zoom != CWikiVideoFit.DefaultZoom)
		{
			Console.WriteLine($"area {areaName}: {area}, at a zoom of {zoom}: {view}");
		}
		if (areaName.StartsWith(CWikiVideoFit.CampaignArea, StringComparison.OrdinalIgnoreCase)
			&& int.TryParse(areaName[CWikiVideoFit.CampaignArea.Length..], out int campaignId) && record.Campaign(campaignId) is { } campaign
			&& CWikiVideoFit.CampaignGround(record, campaign) is { } ground)
		{
			var shapes = ground.Select(id => map.Shapes[id]).ToList();
			Console.WriteLine($"campaign {campaign.Display} of war {campaign.War}: {campaign.Battles.Count} battles, {CWikiCampaignMap.Fields(map, campaign).Count} fields, fought over " +
				$"{ground.Count} provinces, x {shapes.Min(s => s.MinX)} to {shapes.Max(s => s.MaxX)}, y {shapes.Min(s => s.MinY)} to {shapes.Max(s => s.MaxY)}");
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
		bool counted = overlay is EWikiVideoOverlay.Counters or EWikiVideoOverlay.CountersAndNumbers;
		if (counted)
		{
			Motion(video, map);
		}
		if (frames is not null)
		{
			System.IO.Directory.CreateDirectory(frames);
		}
		// With sweeps=1, the borders that move planned as a film through the map's surface plans them (video.md, section 4).
		CWikiVideoSweeps? sweeps = null;
		int sweptFrames = 0, mostUnderWay = 0, heldFrames = 0;
		long heldBack = 0;
		if (Option("sweeps", "0") == "1")
		{
			clock.Restart();
			CWikiMapRaster raster = CWikiMapRaster.Of(map.ProvinceAt, view);
			CWikiVideoEdges edges = CWikiVideoEdges.Of(raster);
			sweeps = video.Sweep(raster, edges, new CWikiVideoChains(edges));
			long texels = sweeps.All.Sum(s => (long)s.Texels.Length + s.RingTexels.Length);
			var windows = sweeps.All.Select(s => s.End - s.Start).OrderBy(h => h).ToList();
			Console.WriteLine($"sweeps: {sweeps.All.Count} planned in {sweeps.PlannedIn} ms ({clock.ElapsedMilliseconds} ms with the raster and its edges), " +
				$"{string.Join(", ", sweeps.All.GroupBy(s => s.Seeds).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key}"))}; " +
				$"{sweeps.All.Count(s => s.Provinces.Length > 1)} regions of {sweeps.All.Where(s => s.Provinces.Length > 1).Sum(s => s.Provinces.Length)} provinces; " +
				$"{texels:#,0} texels of fields and rings, {texels * 8 / 1024 / 1024.0:0.0} MB; " +
				$"windows {(windows.Count == 0 ? "none" : $"median {windows[windows.Count / 2]:0.#} h, shortest {windows[0]:0.#} h, longest {windows[^1]:0.#} h")} " +
				$"(at least {sweeps.Least:0.#} h, {CWikiVideoSweeps.LeastFrames} frames); {sweeps.Slots} slots");
		}
		clock.Restart();
		int n = 0;
		string lastCaption = "";
		var steps = new CCounterSteps();
		var figures = new CFiguresOverFront(map);
		while (video.Next() is { } frame)
		{
			if (frame.Sweep is { } swept)
			{
				sweptFrames++;
				mostUnderWay = Math.Max(mostUnderWay, swept.Sweeps.Active.Count);
			}
			// The provinces whose change the frame's whole hour tells but whose sweep has not begun at its moment: kept as they were.
			if (sweeps is not null && sweeps.Waiting > 0)
			{
				heldBack += sweeps.Waiting;
				heldFrames++;
			}
			// A frame's hour after its date where frames are not days: 25 June 1941 06:00.
			string when = speed == fps ? frame.Date : $"{frame.Date} {frame.Hour % CGameState.HoursPerDay:00}:00";
			if (frame.Caption.Length > 0 && frame.Caption != lastCaption)
			{
				Console.WriteLine($"  {when}: caption \"{frame.Caption}\"");
			}
			lastCaption = frame.Caption;
			if (overlay == EWikiVideoOverlay.Numbers)
			{
				figures.Frame(frame.Moment);
			}
			if (counted)
			{
				steps.Frame(frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().SelectMany(l => l.Items));
			}
			if (n++ % every == 0)
			{
				CWikiMapBorders borders = frame.Moment.Layers.OfType<CWikiMapBorders>().First();
				var labels = frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapLabel>>().SelectMany(l => l.Items);
				string sides = string.Join(" ", borders.Sides.Values.GroupBy(s => s).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"));
				var counters = frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().SelectMany(l => l.Items).ToList();
				// The letters as a frame has them: the figure, its middle in the view's texels, its angle and capitals' height, faded so far.
				string lettered = string.Join(" ", frame.Letters.Select(l =>
					$"{l.Text}@{l.X:0},{l.Y:0}/{l.Angle:0}°/{l.Height:0.#}{(l.Alpha < 1 ? $"/a{l.Alpha:0.##}" : "")}"));
				string over = overlay switch
				{
					EWikiVideoOverlay.Numbers => $"armies {string.Join(" ", labels.Select(l => $"{l.Text}@{l.At.X},{l.At.Y}"))}",
					EWikiVideoOverlay.CountersAndNumbers => $"{counters.Count} counters; lettered {lettered}",
					EWikiVideoOverlay.Counters => $"{counters.Count} counters ({counters.Count(c => c.Between is not null)} on their way), by size mark {string.Join(" ", counters.GroupBy(c => c.Size).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"))}, " +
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
		Console.WriteLine($"walked {n} frames in {clock.ElapsedMilliseconds} ms" +
			(sweeps is null ? "" : $"; sweeps under way in {sweptFrames} of them, at most {mostUnderWay} at once; " +
				$"{heldBack} provinces in {heldFrames} frames kept their holder's before a sweep not yet begun"));
		if (overlay == EWikiVideoOverlay.Numbers)
		{
			Console.WriteLine(figures.Told());
		}
		if (counted)
		{
			Console.WriteLine(steps.Told());
		}
		return 0;
	}

	/// <summary>
	/// The divisions' legs over the film (<c>video.md</c>, section 4, <i>Moving</i>): how many glide, jump or go to sea, how
	/// many glides' setting out is the record's; and where the record keeps it, how the estimate would have done on them -
	/// exact, and within a day and a few hours.
	/// </summary>
	private static void Motion(CWikiWarVideo video, CMap map)
	{
		var clock = Stopwatch.StartNew();
		CWikiVideoMotion motion = video.Motion;
		Console.WriteLine($"legs worked out in {clock.ElapsedMilliseconds} ms: {motion.Legs} legs, {motion.Glides} glided ({motion.Recorded} set out as the record has it, " +
			$"{motion.Glides - motion.Recorded} estimated), {motion.Jumps} jumped, {motion.AtSea} to or from the sea; " +
			(motion.SetOutKeptFrom == long.MaxValue ? "the record keeps no setting out" : $"setting out kept from {CDate.FromDayNumber((int)(motion.SetOutKeptFrom / CGameState.HoursPerDay))}"));
		List<long> takes = motion.AllLegs.Where(l => l.Kind == EWikiVideoLeg.Glide).Select(l => l.Arrival - l.SetOut).OrderBy(h => h).ToList();
		if (takes.Count > 0)
		{
			Console.WriteLine($"  a glide takes {takes[takes.Count / 4]}, {takes[takes.Count / 2]} and {takes[takes.Count * 3 / 4]} hours at its quarters; " +
				$"{takes.Count(h => h <= 6)} take 6 hours or less");
		}
		List<CWikiVideoLeg> kept =motion.AllLegs.Where(l => l.Kind == EWikiVideoLeg.Glide && l.SetOutRecorded && l.Since >= motion.SetOutKeptFrom).ToList();
		if (kept.Count > 0)
		{
			long Estimate(CWikiVideoLeg l) => Math.Max(l.Since, l.Arrival - CWikiVideoMotion.EstimateHours);
			int exact = kept.Count(l => Estimate(l) == l.SetOut), near = kept.Count(l => Math.Abs(Estimate(l) - l.SetOut) <= 28);
			int straightOn = kept.Count(l => l.SetOut == l.Since);
			Console.WriteLine($"  of {kept.Count} glides set out as the record has it: {straightOn} straight on from an arrival; the estimate exact for {exact} " +
				$"({100.0 * exact / kept.Count:0}%), within 28 hours for {near} ({100.0 * near / kept.Count:0}%)");
		}
		var hops = motion.AllLegs.Where(l => l.Kind != EWikiVideoLeg.Sea && Array.BinarySearch(map.Neighbours[l.From], l.To) < 0).ToList();
		if (hops.Count > 0)
		{
			double Apart(CWikiVideoLeg l) => Math.Sqrt(Math.Pow(map.Positions[l.From].X - map.Positions[l.To].X, 2) + Math.Pow(map.Positions[l.From].Y - map.Positions[l.To].Y, 2));
			var apart = hops.Select(Apart).OrderBy(d => d).ToList();
			Console.WriteLine($"  {hops.Count} between land provinces that do not touch, {hops.Count(l => l.Kind == EWikiVideoLeg.Glide)} glided as hops; " +
				$"apart {apart[apart.Count / 2]:0} map pixels at the median, {apart[apart.Count * 9 / 10]:0} at the ninth tenth; " +
				$"apart up to 40, 80, 120, 240, 480 map pixels and more: {string.Join(" ", new[] { 40.0, 80, 120, 240, 480, double.MaxValue }.Select((d, i) => apart.Count(a => a <= d && (i == 0 || a > new[] { 0.0, 40, 80, 120, 240, 480 }[i]))))}");
		}
	}
}
