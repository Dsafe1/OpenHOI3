using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// What a video made in the game is to show (<c>docs/mechanics/video.md</c>, section 8): the Wiki's export dialog's
/// choices - the region, a preset or the page's own map; the first and last day; the days and the frames a second; the shading and what
/// is drawn over the land; the file - and what
/// they are filled with for a page: a campaign's or a war's area and span, or the whole playthrough. Read from the record
/// and the page alone; nothing here draws or writes.
/// </summary>
public sealed class CWikiVideoPlan
{
	/// <summary>The region that is the page's own map's view (<see cref="PageView"/>), framed for a film.</summary>
	public const string PageRegion = "page";

	/// <summary>The presets offered, in the dialog's order (<see cref="CWikiVideoArea"/>).</summary>
	public static readonly string[] Presets = { "europe", "east", "mediterranean", "asia", "pacific", "world" };

	/// <summary>
	/// How far a page's view is grown on each side for a film, as a share of its larger side: a campaign's view is drawn
	/// tight about its battles, and a film wants the land about them.
	/// </summary>
	public const double Margin = 0.25;

	/// <summary>A page's view is at least this share of the map's height: a campaign of one battle is not a close-up of one province.</summary>
	public const double LeastShare = 0.09;

	/// <summary>A film of fewer days than this many seconds at the usual speed is slowed to last about so long, two days a second at the slowest.</summary>
	public const int ShortFilmSeconds = 12;

	public const int DefaultDaysPerSecond = 8, MostDaysPerSecond = 60;

	/// <summary>
	/// The frames a second: 30 by default, so that a frame is 6.4 hours of the war at the usual 8 days a second; the dialog's
	/// slider runs to <see cref="SliderFramesPerSecond"/>, and a figure typed to <see cref="MostFramesPerSecond"/>.
	/// </summary>
	public const int DefaultFramesPerSecond = 30, SliderFramesPerSecond = 60, MostFramesPerSecond = 120;

	/// <summary>What the film is called: the campaign's or the war's name, or the region's; the file is named after it.</summary>
	public string Title { get; set; } = "";

	/// <summary>A preset's name (<see cref="Presets"/>) or <see cref="PageRegion"/>.</summary>
	public string Region { get; set; } = "europe";

	/// <summary>The page's own map's view, framed for a film; null where the page has no map.</summary>
	public CWikiMapView? PageView { get; set; }

	/// <summary>What the page is - a campaign, a war or another - for the page region's name in the dialog.</summary>
	public EWikiKind? Subject { get; set; }

	/// <summary>The first and last day, as the dialog's boxes hold them: <c>1939-09-01</c>.</summary>
	public string From { get; set; } = "";

	public string To { get; set; } = "";

	public int DaysPerSecond { get; set; } = DefaultDaysPerSecond;

	/// <summary>The film's frames a second, each a moment <c>24 × days a second / frames a second</c> hours after the last (<see cref="CWikiVideoTiming"/>).</summary>
	public int FramesPerSecond { get; set; } = DefaultFramesPerSecond;

	/// <summary>
	/// The zoom, in hundredths, about the region's middle (<see cref="CWikiVideoFit.Zoomed"/>): 100 the region as it is, 200
	/// half as wide, 50 twice; from <see cref="CWikiVideoFit.LeastZoom"/> to <see cref="CWikiVideoFit.MostZoom"/>.
	/// </summary>
	public int Zoom { get; set; } = CWikiVideoFit.DefaultZoom;

	/// <summary>The film's path, or a folder's for its frames.</summary>
	public string Output { get; set; } = "";

	/// <summary>What it is written as: chosen in the dialog, or by the extension typed (<see cref="Target"/>).</summary>
	public EWikiVideoFormat Format { get; set; } = EWikiVideoFormat.Webm;

	/// <summary>
	/// How the land is coloured: one of the modes a reader chooses between over a Wiki map (<see cref="CWikiMapColouring.Offered"/>),
	/// the factions' by default, as every video was made until 8 December 2026.
	/// </summary>
	public EWikiMapMode Shading { get; set; } = EWikiMapMode.Factions;

	/// <summary>What is drawn over the land: the armies' men by default, the divisions' counters, or nothing.</summary>
	public EWikiVideoOverlay Overlay { get; set; } = EWikiVideoOverlay.Numbers;

	/// <summary>How an MP4 by ffmpeg is compressed (<see cref="CWikiVideoPresets"/>): <see cref="EWikiVideoPreset.Normal"/> by default.</summary>
	public EWikiVideoPreset Preset { get; set; } = EWikiVideoPreset.Normal;

	/// <summary>The film's length in seconds as its frames make it, not rounded: what the Discord preset's bit rate is worked out from.</summary>
	public double ExactSeconds => Frames / (double)Math.Max(1, FramesPerSecond);

	/// <summary>The Discord preset's film for this plan at <paramref name="width"/> by <paramref name="height"/> (<see cref="CWikiVideoDiscord.For"/>).</summary>
	public CWikiVideoDiscord Discord(int width, int height) => CWikiVideoDiscord.For(ExactSeconds, FramesPerSecond, width, height);

	/// <summary>The overlays a video is offered with, in the dialog's order, the default first.</summary>
	public static readonly IReadOnlyList<EWikiVideoOverlay> Overlays = new[]
	{
		EWikiVideoOverlay.Numbers, EWikiVideoOverlay.Counters, EWikiVideoOverlay.CountersAndNumbers, EWikiVideoOverlay.Nothing,
	};

	/// <summary>A shading by its name as a switch or a command gives it - <c>mixed</c>, <c>political</c>, <c>factions</c>, case aside; null for none.</summary>
	public static EWikiMapMode? ShadingNamed(string name) =>
		CWikiMapColouring.Offered.Cast<EWikiMapMode?>().FirstOrDefault(m => string.Equals(m.ToString(), name.Trim(), StringComparison.OrdinalIgnoreCase));

	/// <summary>
	/// An overlay by its name - <c>numbers</c>, <c>counters</c>, <c>counters-and-numbers</c>, <c>nothing</c>, case aside, the
	/// last also without its hyphens; null for none.
	/// </summary>
	public static EWikiVideoOverlay? OverlayNamed(string name) =>
		Overlays.Cast<EWikiVideoOverlay?>().FirstOrDefault(o => string.Equals(NameOf(o!.Value), name.Trim(), StringComparison.OrdinalIgnoreCase)
			|| string.Equals(o.ToString(), name.Trim(), StringComparison.OrdinalIgnoreCase));

	/// <summary>
	/// A switch's days or frames a second (<c>--video-speed=</c>, <c>--video-fps=</c>): <paramref name="fallback"/> where none
	/// is given; null - refused, as a shading of no name is - where what is given is no whole number from 1 to
	/// <paramref name="most"/>.
	/// </summary>
	public static int? Rate(string? text, int fallback, int most) =>
		text is null ? fallback
		: int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n >= 1 && n <= most ? n
		: null;

	/// <summary>A shading's name as a switch or a command writes it: <c>factions</c>.</summary>
	public static string NameOf(EWikiMapMode shading) => shading.ToString().ToLowerInvariant();

	/// <summary>An overlay's name as a switch or a command writes it: <c>numbers</c>, <c>counters-and-numbers</c>.</summary>
	public static string NameOf(EWikiVideoOverlay overlay) =>
		overlay == EWikiVideoOverlay.CountersAndNumbers ? "counters-and-numbers" : overlay.ToString().ToLowerInvariant();

	/// <summary>
	/// A campaign's or a war's own days and speed, as the page fills them, for the dialog's button that puts them back; null
	/// for any other page.
	/// </summary>
	public (string From, string To, int DaysPerSecond)? SubjectSpan { get; set; }

	/// <summary>
	/// The record's first and last hour: the span any video is cut to - the last, under a rule that restricts the reader's
	/// Wiki, the last hour of the day a year before the game's (<see cref="Until"/>).
	/// </summary>
	public long RecordFrom { get; set; }

	public long RecordTo { get; set; }

	/// <summary>
	/// The last hour a film may show under the game's rule on the Wiki's intelligence (<see cref="LastHourFor"/>), which
	/// <see cref="RecordTo"/> is cut to; null where the reader may see the whole record.
	/// </summary>
	public long? Until { get; set; }

	/// <summary>
	/// How far before the game's day a film ends under a rule that restricts the reader's Wiki (<c>video.md</c>, section 8;
	/// <c>wiki.md</c>, section 10): a year, the longest the espionage's lag holds foreign history back, so that the film
	/// shows only what the reader knows in full.
	/// </summary>
	public const int RestrictedDays = CDate.DaysPerYear;

	/// <summary>
	/// The last hour a film may show the reader <paramref name="access"/> is of: null where the whole record may be read
	/// (<see cref="CWikiAccess.FullAccess"/> - fog of war off, no country played, the end-of-game screen), else the last hour
	/// of the day <see cref="RestrictedDays"/> before the game's.
	/// </summary>
	public static long? LastHourFor(CWikiAccess access) => access.FullAccess ? null
		: CWikiRecord.HourOf(access.State.Date.AddDays(-RestrictedDays)) + CGameState.HoursPerDay - 1;

	/// <summary>
	/// Whether a film has anything to show the reader <paramref name="access"/> is of: false under a restricted rule while the
	/// record is younger than <see cref="RestrictedDays"/>, the day a film would end on coming before its first.
	/// </summary>
	public static bool HasDays(CWikiAccess access) =>
		LastHourFor(access) is not { } until || until >= access.Record.Began - access.Record.Began % CGameState.HoursPerDay;

	/// <summary>
	/// The plan for a page: a campaign's - its area, its first battle's start to its last's end, or today while one is still
	/// fought - a war's - its area, its declaration to its end, or today - and for any other page the whole playthrough over
	/// Europe, its map offered as a region where it has one. <paramref name="mapHeight"/> and <paramref name="aspect"/> frame
	/// the page's view; a map of no height frames none. <paramref name="until"/> is the last hour the reader may be shown
	/// (<see cref="LastHourFor"/>), null for none: every span is cut to it, and a campaign or a war begun after it is filmed
	/// as any other page.
	/// </summary>
	public static CWikiVideoPlan For(CWikiRecord r, CWikiPage? page, int mapWidth, int mapHeight, double aspect, long? until)
	{
		long began = r.Began - r.Began % CGameState.HoursPerDay, now = Math.Min(r.State.TotalHours, until ?? long.MaxValue);
		var plan = new CWikiVideoPlan
		{
			RecordFrom = began,
			RecordTo = now,
			Until = until,
			From = DateText(began),
			To = DateText(now),
			Title = r.Words.Text("WIKI_VIDEO_AREA_EUROPE", "Europe"),
		};
		if (page is null)
		{
			return plan;
		}
		if (ViewOf(page) is { } view && mapHeight > 0)
		{
			plan.PageView = Frame(view, mapWidth, mapHeight, aspect);
		}
		plan.Subject = page.Address.Kind;
		CWikiCampaign? campaign = null;
		int warNumber = 0;
		(long From, long To)? span = page.Address.Kind switch
		{
			EWikiKind.Campaign when int.TryParse(page.Address.Id, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)
				&& r.Campaign(id) is { Engagements.Count: > 0 } c => ((campaign = c).Engagements[0].Start, c.Battles.All(r.BattleOver) ? c.Engagements.Max(e => e.End) : now),
			// A war the record found over has no day it ended to film to: its page is filmed as any other.
			EWikiKind.War when int.TryParse(page.Address.Id, NumberStyles.Integer, CultureInfo.InvariantCulture, out int war) && war >= 1
				&& war <= r.State.Wars.Count && r.WarEndUnseen(war) < 0 => WarSpan(r, warNumber = war),
			_ => null,
		};
		// Begun after the last day the reader may be shown: filmed as any other page.
		if (span is { } begun && begun.From > now)
		{
			span = null;
		}
		// A campaign's or a war's own area fitted to its fighting (CWikiVideoFit), not its page's map grown: the page's map is
		// drawn for a page's picture, and a film wants the fighting filling it.
		if (span is not null && mapHeight > 0
			&& (campaign is not null ? CWikiVideoFit.Campaign(r, campaign, aspect) : CWikiVideoFit.War(r, warNumber, aspect)) is { } fitted)
		{
			plan.PageView = fitted;
		}
		if (span is { } s && plan.PageView is not null)
		{
			plan.Region = PageRegion;
			plan.Title = page.Title;
			long from = Math.Clamp(s.From, began, now), to = Math.Clamp(s.To, from, now);
			plan.From = DateText(from);
			plan.To = DateText(to);
			plan.DaysPerSecond = SpeedFor((int)CWikiRecord.Days(from, to));
			plan.SubjectSpan = (plan.From, plan.To, plan.DaysPerSecond);
		}
		return plan;
	}

	/// <summary>A war's span as its page tells it: its declaration, or the record's first hour where it was under way before; its end, or now.</summary>
	public static (long From, long To) WarSpan(CWikiRecord r, int war)
	{
		CPlaythroughTable started = r.T("war_started"), ended = r.T("war_ended");
		int startRow = started.Where(CWikiRecord.C(started, "war"), war).FirstOrDefault(-1);
		int endRow = ended.Where(CWikiRecord.C(ended, "war"), war).FirstOrDefault(-1);
		return (startRow >= 0 ? started.Hours[startRow] : r.Began, endRow >= 0 ? ended.Hours[endRow] : r.State.TotalHours);
	}

	/// <summary>The days a second for a film of so many days: the usual eight, slower for a short one so that it lasts about <see cref="ShortFilmSeconds"/> seconds.</summary>
	public static int SpeedFor(int days) => Math.Clamp(days / ShortFilmSeconds, 2, DefaultDaysPerSecond);

	/// <summary>The view of a page's first map: its infobox's, else the first strip's or slider's in its sections; null for none.</summary>
	public static CWikiMapView? ViewOf(CWikiPage page)
	{
		if (page.InfoboxMap is { } infobox && infobox.View.Width > 0)
		{
			return infobox.View;
		}
		foreach (CWikiBlock block in page.Sections.Concat(page.Statistics).SelectMany(s => Blocks(s.Blocks)))
		{
			if (block.MapStrip is { View.Width: > 0 } strip)
			{
				return strip.View;
			}
			if (block.MapSlider is { View.Width: > 0 } slider)
			{
				return slider.View;
			}
		}
		return null;
	}

	private static IEnumerable<CWikiBlock> Blocks(IEnumerable<CWikiBlock> blocks)
	{
		foreach (CWikiBlock block in blocks)
		{
			yield return block;
			if (block.Fold is { } fold)
			{
				foreach (CWikiBlock inner in Blocks(fold.Blocks))
				{
					yield return inner;
				}
			}
		}
	}

	/// <summary>
	/// A page's view framed for a film: grown by <see cref="Margin"/> of its larger side on each side, at least
	/// <see cref="LeastShare"/> of the map's height and no larger than the map, then shaped to the picture about its middle.
	/// </summary>
	public static CWikiMapView Frame(CWikiMapView view, int mapWidth, int mapHeight, double aspect)
	{
		double grow = Math.Max(view.Width, view.Height) * Margin;
		double minX = view.X - grow, maxX = view.X + view.Width + grow, minY = view.Y - grow, maxY = view.Y + view.Height + grow;
		double least = mapHeight * LeastShare;
		if (maxY - minY < least)
		{
			double cy = (minY + maxY) / 2;
			(minY, maxY) = (cy - least / 2, cy + least / 2);
		}
		if (mapWidth > 0 && maxX - minX > mapWidth)
		{
			(minX, maxX) = (0, mapWidth);
		}
		if (maxY - minY > mapHeight)
		{
			(minY, maxY) = (0, mapHeight);
		}
		// A view grown past the map's rows to the picture's shape - a war fought across the world - would show bands of no
		// map above and below: it is cut to the rows the world's preset shows instead, its sides cut with it.
		return CWikiVideoArea.KeptToRows(CWikiVideoArea.Shape(minX, minY, maxX, maxY, aspect, mapHeight), aspect, mapHeight);
	}

	/// <summary>A day as the dialog's boxes and a file's name write it: <c>1939-09-01</c>.</summary>
	public static string DateText(long hour)
	{
		CDate date = CDate.FromDayNumber((int)(hour / CGameState.HoursPerDay));
		return string.Create(CultureInfo.InvariantCulture, $"{date.Year:0000}-{date.Month:00}-{date.Day:00}");
	}

	/// <summary>A day typed into a box - <c>1939-09-01</c> or <c>1939.9.1</c> - as its first hour; null where it is no date.</summary>
	public static long? Hour(string text) =>
		CDate.TryParse(text.Trim().Replace('-', '.'), out CDate date) ? CWikiRecord.HourOf(date) : null;

	/// <summary>The first day a video from a save begins on where none is given (<c>video.md</c>, section 1), unless the game's day is earlier.</summary>
	public const string SwitchFrom = "1939.9.1";

	/// <summary>
	/// <c>--export-video=</c>'s first and last hour: the days given - a first day's first hour, a last day's last - or by
	/// default <see cref="SwitchFrom"/>, or the game's day where that is earlier, and the game's hour; the first never before
	/// the record's first hour, the last never after the game's. A day that is no date is taken as not given.
	/// </summary>
	public static (long From, long To) SwitchSpan(string from, string to, long began, long now)
	{
		long today = now - now % CGameState.HoursPerDay;
		long first = Hour(from) ?? Math.Min(Hour(SwitchFrom)!.Value, today);
		long last = Hour(to) is { } day ? day + CGameState.HoursPerDay - 1 : now;
		return (Math.Max(began, first), Math.Min(now, last));
	}

	/// <summary>
	/// What is wrong with the plan, as the dialog says it, or null where it may be made: a day that is no date, the last
	/// before the first, a span outside the record, a speed out of bounds, no file named.
	/// </summary>
	public string? Fault(CWikiWords w)
	{
		if (Hour(From) is not { } from)
		{
			return w.Text("WIKI_VIDEO_BAD_FROM", "The first day is not a date: write it as 1939-09-01.");
		}
		if (Hour(To) is not { } to)
		{
			return w.Text("WIKI_VIDEO_BAD_TO", "The last day is not a date: write it as 1945-05-08.");
		}
		if (to < from)
		{
			return w.Text("WIKI_VIDEO_BACKWARDS", "The last day comes before the first.");
		}
		if (to < RecordFrom || from > RecordTo)
		{
			return w.Text("WIKI_VIDEO_OUTSIDE", "The record runs from $FROM$ to $TO$: the days chosen are outside it.",
				("FROM", w.Date(RecordFrom)), ("TO", w.Date(RecordTo)));
		}
		if (DaysPerSecond < 1 || DaysPerSecond > MostDaysPerSecond)
		{
			return w.Text("WIKI_VIDEO_BAD_SPEED", "The speed is from 1 to $MOST$ days a second.", ("MOST", MostDaysPerSecond.ToString(CultureInfo.InvariantCulture)));
		}
		if (FramesPerSecond < 1 || FramesPerSecond > MostFramesPerSecond)
		{
			return w.Text("WIKI_VIDEO_BAD_FPS", "The frames a second are from 1 to $MOST$.", ("MOST", MostFramesPerSecond.ToString(CultureInfo.InvariantCulture)));
		}
		if (Zoom < CWikiVideoFit.LeastZoom || Zoom > CWikiVideoFit.MostZoom)
		{
			return w.Text("WIKI_VIDEO_BAD_ZOOM", "The zoom is from $LEAST$% to $MOST$%.",
				("LEAST", CWikiVideoFit.LeastZoom.ToString(CultureInfo.InvariantCulture)), ("MOST", CWikiVideoFit.MostZoom.ToString(CultureInfo.InvariantCulture)));
		}
		if (Region == PageRegion && PageView is null)
		{
			return w.Text("WIKI_VIDEO_NO_PAGE_MAP", "This page has no map to frame the video by.");
		}
		if (Output.Trim().Length == 0)
		{
			return w.Text("WIKI_VIDEO_NO_FILE", "Name the file to write.");
		}
		return null;
	}

	/// <summary>The days the plan's span holds, as cut to the record; 0 where its days are not dates.</summary>
	public int Days => Hour(From) is { } from && Hour(To) is { } to && to >= from
		? Math.Max(0, (int)CWikiRecord.Days(Math.Max(from, RecordFrom), Math.Min(to, RecordTo)))
		: 0;

	/// <summary>
	/// The film's frames: its span, cut to the record - the first day's first hour to the last day's last, or the record's
	/// last hour - in shares of a frame's hours (<see cref="CWikiVideoTiming.Frames"/>), as the video counts them; a day each
	/// where the frames a second are the days. 0 where its days are not dates or its speeds out of bounds.
	/// </summary>
	public int Frames
	{
		get
		{
			if (Hour(From) is not { } from || Hour(To) is not { } to || to < from || DaysPerSecond < 1 || FramesPerSecond < 1)
			{
				return 0;
			}
			long first = Math.Max(from, RecordFrom), last = Math.Min(to + CGameState.HoursPerDay - 1, RecordTo);
			return CWikiVideoTiming.Frames(first - first % CGameState.HoursPerDay, last, DaysPerSecond, FramesPerSecond);
		}
	}

	/// <summary>The film's length in seconds, a second begun counted whole.</summary>
	public int Seconds => (int)Math.Ceiling(Frames / (double)Math.Max(1, FramesPerSecond));

	/// <summary>A length of so many seconds as <c>m:ss</c>.</summary>
	public static string LengthOf(int seconds) => string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");

	/// <summary>
	/// How much of the war a frame is, as the dialog says it: "one a day" where the frames a second are the days, "one every
	/// 3 days", "one every 1.5 days", "one every 6.4 hours" - a tenth at most.
	/// </summary>
	public static string EveryText(CWikiWords w, int daysPerSecond, int fps)
	{
		if (daysPerSecond == fps)
		{
			return w.Text("WIKI_VIDEO_EVERY_DAY", "one a day");
		}
		double hours = CWikiVideoTiming.HoursPerFrame(daysPerSecond, fps);
		return hours > CGameState.HoursPerDay
			? w.Text("WIKI_VIDEO_EVERY_DAYS", "one every $N$ days", ("N", (hours / CGameState.HoursPerDay).ToString("0.#", CultureInfo.InvariantCulture)))
			: w.Text("WIKI_VIDEO_EVERY_HOURS", "one every $N$ hours", ("N", hours.ToString("0.#", CultureInfo.InvariantCulture)));
	}

	/// <summary>
	/// How long the film runs and what it is, under the speeds: "488 frames, one every 6.4 hours: 0:17 of video, 1920 by 1080,
	/// without sound.", or for the pictures "488 pictures, one every 6.4 hours, 1920 by 1080."; empty where there are no frames.
	/// </summary>
	public string LengthText(CWikiWords w, int width, int height)
	{
		int frames = Frames;
		if (frames <= 0)
		{
			return "";
		}
		string every = EveryText(w, DaysPerSecond, FramesPerSecond);
		string across = width.ToString(CultureInfo.InvariantCulture), high = height.ToString(CultureInfo.InvariantCulture);
		return Format == EWikiVideoFormat.Frames
			? w.Text("WIKI_VIDEO_LENGTH_FRAMES", "$PICTURES$, $EVERY$, $WIDTH$ by $HEIGHT$.",
				("PICTURES", w.CountedFigure(frames,"WIKI_VIDEO_PICTURES", "picture", "pictures")), ("EVERY", every), ("WIDTH", across), ("HEIGHT", high))
			: w.Text("WIKI_VIDEO_LENGTH", "$FRAMES$, $EVERY$: $LENGTH$ of video, $WIDTH$ by $HEIGHT$, without sound.",
				("FRAMES", w.CountedFigure(frames,"WIKI_VIDEO_FRAMES", "frame", "frames")), ("EVERY", every), ("LENGTH", LengthOf(Seconds)),
				("WIDTH", across), ("HEIGHT", high));
	}

	/// <summary>
	/// A file's name for a film: its title and its first and last day, <c>Polish campaign 1939-09-01 to 1939-10-06</c>, what a
	/// file name may not hold made '_'; a film with no title by <paramref name="untitled"/>, a word of the localisation's
	/// (<c>WIKI_VIDEO_FILE_STEM</c>, "Video").
	/// </summary>
	public static string FileStem(string title, string from, string to, string untitled)
	{
		string stem = CWikiHtml.FileStem(title.Length > 0 ? title : untitled, CDate.TryParse(from.Replace('-', '.'), out CDate first) ? first : CDate.FromDayNumber(0));
		return CDate.TryParse(to.Replace('-', '.'), out CDate last)
			? string.Create(CultureInfo.InvariantCulture, $"{stem} to {last.Year:0000}-{last.Month:00}-{last.Day:00}")
			: stem;
	}

	/// <summary>
	/// The path a video or its pictures go to in a folder: the stem with the format's extension - <c>.webm</c> or
	/// <c>.mp4</c> - or, for the pictures, a folder of the stem's name; " (2)" and on where one of the name is there already,
	/// never written over.
	/// </summary>
	public static string OutputIn(string folder, string stem, EWikiVideoFormat format)
	{
		for (int n = 1; ; n++)
		{
			string name = n == 1 ? stem : string.Create(CultureInfo.InvariantCulture, $"{stem} ({n})");
			string path = Path.Combine(folder, name + Extension(format));
			if (!File.Exists(path) && !Directory.Exists(path))
			{
				return format == EWikiVideoFormat.Frames ? path + Path.DirectorySeparatorChar : path;
			}
		}
	}

	/// <summary>
	/// A path typed, made the format's when another is chosen: its <c>.webm</c> or <c>.mp4</c>, or the slash after a folder,
	/// taken off and the format's put on - <c>war.webm</c> becomes <c>war.mp4</c>, or the folder <c>war/</c>.
	/// </summary>
	public static string WithFormat(string path, EWikiVideoFormat format)
	{
		string trimmed = path.Trim().TrimEnd('/', '\\');
		string extension = Path.GetExtension(trimmed).ToLowerInvariant();
		string stem = extension is ".webm" or ".mp4" ? trimmed[..^extension.Length] : trimmed;
		return format == EWikiVideoFormat.Frames ? stem + Path.DirectorySeparatorChar : stem + Extension(format);
	}

	/// <summary>A format's extension: <c>.webm</c>, <c>.mp4</c>, or none for a folder.</summary>
	public static string Extension(EWikiVideoFormat format) => format switch
	{
		EWikiVideoFormat.Webm => ".webm",
		EWikiVideoFormat.Mp4 => ".mp4",
		_ => "",
	};

	/// <summary>
	/// What a path names, by its own shape: a WebM for <c>.webm</c>, an MP4 for <c>.mp4</c>, a folder of pictures for a name
	/// ending in a slash or a folder already there; null for any other - <c>war.gif</c>, <c>war.mkv</c>, <c>frames</c> -
	/// which is never taken as a folder unasked (<see cref="Target"/>). The writer, the dialog, the switch and
	/// <see cref="Free"/> all ask this.
	/// </summary>
	public static EWikiVideoFormat? FormatOf(string path)
	{
		if (path.EndsWith('/') || path.EndsWith('\\') || Directory.Exists(path))
		{
			return EWikiVideoFormat.Frames;
		}
		return Path.GetExtension(path).ToLowerInvariant() switch
		{
			".webm" => EWikiVideoFormat.Webm,
			".mp4" => EWikiVideoFormat.Mp4,
			_ => null,
		};
	}

	/// <summary>
	/// What a path typed is written as, or why it cannot be: its extension's format (<see cref="FormatOf"/>) - a name of no
	/// extension a folder only where the pictures are <paramref name="chosen"/>, and then made one, a slash after it - and
	/// refused where it is neither a video's nor a folder's, or an MP4 with no encoder here. <paramref name="chosen"/> is null
	/// for the switch, where only the path says.
	/// </summary>
	public static (string Path, EWikiVideoFormat Format)? Target(string path, EWikiVideoFormat? chosen, CWikiVideoEncoders encoders,
		CWikiWords w, out string? fault)
	{
		fault = null;
		EWikiVideoFormat? format = FormatOf(path);
		if (format is null && chosen == EWikiVideoFormat.Frames && Path.GetExtension(path).Length == 0)
		{
			path += Path.DirectorySeparatorChar;
			format = EWikiVideoFormat.Frames;
		}
		if (format is not { } found)
		{
			fault = w.Text("WIKI_VIDEO_NOT_VIDEO", "A video's name ends in .webm or .mp4. For pictures in a folder, choose PNG under Format.");
			return null;
		}
		if (!encoders.Can(found))
		{
			fault = w.Text("WIKI_VIDEO_NO_MP4", "No MP4 encoder here: choose WebM, or install ffmpeg.");
			return null;
		}
		return (path, found);
	}

	/// <summary>
	/// A program by its name as the system would find it: a path given whole, if it is there, else the first folder of
	/// <paramref name="searchPath"/> (the system's <c>PATH</c>) that holds it, with <c>.exe</c> after it on Windows; null for none.
	/// </summary>
	public static string? FindProgram(string name, string? searchPath, bool windows)
	{
		if (name.Length == 0)
		{
			return null;
		}
		if (Path.IsPathRooted(name) || name.Contains('/') || name.Contains('\\'))
		{
			return File.Exists(name) ? name : windows && File.Exists(name + ".exe") ? name + ".exe" : null;
		}
		foreach (string folder in (searchPath ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
		{
			string path = Path.Combine(folder.Trim('"'), name);
			if (File.Exists(path))
			{
				return path;
			}
			if (windows && File.Exists(path + ".exe"))
			{
				return path + ".exe";
			}
		}
		return null;
	}

	/// <summary>
	/// Whether a path is inside a folder - the install, which is never written to: both made whole, compared without the
	/// case on Windows; and both again with their links followed, so that neither a link to the install nor the install's
	/// own path through a link leads in.
	/// </summary>
	public static bool Inside(string path, string folder, bool windows)
	{
		if (folder.Length == 0)
		{
			return false;
		}
		static string Whole(string p) => Path.GetFullPath(p).TrimEnd('/', '\\') + Path.DirectorySeparatorChar;
		StringComparison compare = windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
		string[] paths = { Whole(path), Whole(Real(path)) }, roots = { Whole(folder), Whole(Real(folder)) };
		return paths.Any(p => roots.Any(root => p.StartsWith(root, compare)));
	}

	/// <summary>
	/// A path with every link along it followed, as far as it exists - the rest, not made yet, after it as written; the path
	/// as written where a link cannot be read.
	/// </summary>
	public static string Real(string path)
	{
		try
		{
			string whole = Path.GetFullPath(path);
			string? root = Path.GetPathRoot(whole);
			if (string.IsNullOrEmpty(root))
			{
				return whole;
			}
			string real = root;
			string[] parts = whole[root.Length..].Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < parts.Length; i++)
			{
				string next = Path.Combine(real, parts[i]);
				FileSystemInfo info = Directory.Exists(next) ? new DirectoryInfo(next) : new FileInfo(next);
				if (!info.Exists)
				{
					return Path.Combine(new[] { next }.Concat(parts.Skip(i + 1)).ToArray());
				}
				real = info.LinkTarget is not null && info.ResolveLinkTarget(returnFinalTarget: true) is { } target ? Path.GetFullPath(target.FullName) : next;
			}
			return real;
		}
		catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
		{
			return path;
		}
	}

	/// <summary>
	/// A path the video may be written to without writing over anything: as given where nothing is there - or, for the
	/// frames' folder, an empty folder - else with " (2)", " (3)" and on after its name, before a film's extension. A
	/// folder is what the writer takes for one: a path ending in a slash, or a folder there (<see cref="FormatOf"/>).
	/// </summary>
	public static string Free(string path)
	{
		string trimmed = path.TrimEnd('/', '\\');
		bool folder = FormatOf(path) == EWikiVideoFormat.Frames;
		bool Taken(string p) => File.Exists(p) || (Directory.Exists(p) && (!folder || Directory.EnumerateFileSystemEntries(p).Any()));
		if (!Taken(trimmed))
		{
			return path;
		}
		string directory = Path.GetDirectoryName(trimmed) ?? "";
		string stem = folder ? Path.GetFileName(trimmed) : Path.GetFileNameWithoutExtension(trimmed);
		string extension = folder ? "" : Path.GetExtension(trimmed);
		for (int n = 2; ; n++)
		{
			string candidate = Path.Combine(directory, string.Create(CultureInfo.InvariantCulture, $"{stem} ({n}){extension}"));
			if (!File.Exists(candidate) && !Directory.Exists(candidate))
			{
				return folder ? candidate + Path.DirectorySeparatorChar : candidate;
			}
		}
	}

	/// <summary>
	/// A film's path the system's save dialog gave, kept as it is: that dialog asked the player before choosing a file there,
	/// so the file is taken away now and the film written in its place, as every other saving of the Wiki writes the path
	/// its dialog gave. A folder of that name is not taken away; it gets " (2)" and on, as a typed name does
	/// (<see cref="Free"/>). Throws as <see cref="File.Delete"/> does where the file cannot be taken away.
	/// </summary>
	public static string Replacing(string path)
	{
		string trimmed = path.TrimEnd('/', '\\');
		if (Directory.Exists(trimmed))
		{
			return Free(path);
		}
		File.Delete(trimmed);
		return path;
	}

	/// <summary>
	/// Whether anything was made at a path the video was written to: a file of some bytes, or a folder with something in
	/// it. A making cancelled or failed before its first frame made nothing, and says so, naming no path.
	/// </summary>
	public static bool Made(string path)
	{
		string trimmed = path.TrimEnd('/', '\\');
		return File.Exists(trimmed) ? new FileInfo(trimmed).Length > 0
			: Directory.Exists(trimmed) && Directory.EnumerateFileSystemEntries(trimmed).Any();
	}

	/// <summary>
	/// A film's file let go where it holds nothing - its making stopped before its first frame - so that no empty file is
	/// left and the next is not named " (2)" for it. A file with anything in it is kept.
	/// </summary>
	public static void DropEmpty(string path)
	{
		try
		{
			if (File.Exists(path) && new FileInfo(path).Length == 0)
			{
				File.Delete(path);
			}
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			// Left where it is: an empty file, said as nothing made all the same.
		}
	}

	/// <summary>
	/// What ffmpeg is told for an MP4 of frames piped to it raw, an argument each: never to write over a file there
	/// (<c>-n</c>), H.264 with its index at the front, and no sound - at CRF 19 and x264's <c>medium</c> for the
	/// <see cref="EWikiVideoPreset.Normal"/> preset, as every MP4 was made before the presets, or at the preset's own
	/// (<see cref="CWikiVideoPresets.Crf"/>, <see cref="CWikiVideoPresets.Speed"/>). The Discord preset's film is made
	/// otherwise (<see cref="CWikiVideoDiscord"/>).
	/// </summary>
	public static List<string> FfmpegArguments(string output, int width, int height, int fps, EWikiVideoPreset preset = EWikiVideoPreset.Normal)
	{
		List<string> arguments = FfmpegInput(width, height, fps, over: false);
		arguments.AddRange(FfmpegOutput(output, preset));
		return arguments;
	}

	/// <summary>
	/// ffmpeg's arguments for its input, the frames piped to it raw as RGBA of <paramref name="width"/> by
	/// <paramref name="height"/>: never writing over a file there (<c>-n</c>), or, for the estimate's own samples, over them
	/// (<paramref name="over"/>, <c>-y</c>).
	/// </summary>
	public static List<string> FfmpegInput(int width, int height, int fps, bool over) => new()
	{
		"-hide_banner", "-loglevel", "error", over ? "-y" : "-n", "-f", "rawvideo", "-pix_fmt", "rgba",
		"-s", string.Create(CultureInfo.InvariantCulture, $"{width}x{height}"),
		"-r", fps.ToString(CultureInfo.InvariantCulture), "-i", "-",
	};

	/// <summary>
	/// ffmpeg's arguments for an output of a preset packed by quality: no sound, H.264 at its CRF and speed, its index at
	/// the front - made <paramref name="scaledTo"/> first, by Lanczos, where given.
	/// </summary>
	public static List<string> FfmpegOutput(string output, EWikiVideoPreset preset, (int Width, int Height)? scaledTo = null)
	{
		var arguments = new List<string> { "-an" };
		if (scaledTo is { } size)
		{
			arguments.AddRange(new[] { "-vf", string.Create(CultureInfo.InvariantCulture, $"scale={size.Width}:{size.Height}:flags=lanczos") });
		}
		arguments.AddRange(new[]
		{
			"-c:v", "libx264", "-preset", CWikiVideoPresets.Speed(preset), "-crf", CWikiVideoPresets.Crf(preset).ToString(CultureInfo.InvariantCulture),
			"-pix_fmt", "yuv420p", "-movflags", "+faststart",
			output,
		});
		return arguments;
	}

	/// <summary>
	/// Where <c>--export-video=</c> writes, by the dialog's guards: null for a path inside the install, which is never
	/// written to (<see cref="Inside"/>); else the path, or " (2)" and on where something is there (<see cref="Free"/>).
	/// </summary>
	public static string? Switched(string output, string install, bool windows) =>
		Inside(output, install, windows) ? null : Free(output);
}
