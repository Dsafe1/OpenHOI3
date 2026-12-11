using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The Wiki's URL commands (<c>docs/mechanics/wiki.md</c>, section 5, <i>URL commands</i>): an address that saves what a
/// menu of the window saves - <c>wiki://export/table?page=country/GER&amp;n=3</c> - typed into the address box or followed as
/// a link, so that a developer may ask a player for one line and get the file back. Exactly the menus' savings and nothing
/// more, and each asks where to save as the menus do. The registry of the commands, their parameters and an example of each
/// (<see cref="All"/>), and the reading of one, are here, tested in <c>WikiCommandsTests</c>; the window runs them.
/// </summary>
public static class CWikiCommands
{
	/// <summary>What every command's address begins with.</summary>
	public const string Prefix = CWikiAddress.Scheme + "export/";

	private const string Bare = "export/";

	/// <summary>A card's styles, as the Share menu names them: the card, a card without pictures, a war's squares.</summary>
	public const string Card = "card", NoPictures = "nopictures", Squares = "squares";

	private static CWikiCommandParameter PageOf(string command, bool required = true) => new("page", EWikiCommandValue.Page, required,
		"WIKI_CMD_" + command.ToUpperInvariant() + "_PAGE",
		required
			? "The page, as its address is written: country/GER, or war/5@1940-05-10 for the page as it read on that day."
			: "The page the video is of, as its address is written: its map can be the region. Left out, none.");

	/// <summary>Every command, in the order the Wiki lists them.</summary>
	public static readonly IReadOnlyList<CWikiCommandInfo> All = new List<CWikiCommandInfo>
	{
		new("page", "WIKI_CMD_PAGE", "The page, as Share's \"Save page (HTML)\" or \"Save picture (PNG)\" saves it.",
			new[]
			{
				PageOf("page"),
				new CWikiCommandParameter("as", EWikiCommandValue.Choice, false, "WIKI_CMD_PAGE_AS",
					"html, a web page holding everything the page shows (the default); png, a picture of the window showing it.", new[] { "html", "png" }),
			},
			Prefix + "page?page=country/GER&as=html"),
		new("table", "WIKI_CMD_TABLE", "A table of the page as CSV, as a right click on it saves it.",
			new[]
			{
				PageOf("table"),
				new CWikiCommandParameter("n", EWikiCommandValue.Number, false, "WIKI_CMD_TABLE_N",
					"The table's place among the page's tables, counted from 1 in the page's order."),
				new CWikiCommandParameter("caption", EWikiCommandValue.Text, false, "WIKI_CMD_TABLE_CAPTION",
					"Or the table by its caption, as its file is named: Battles, or Battles (2) where two share it."),
				new CWikiCommandParameter("sort", EWikiCommandValue.Number, false, "WIKI_CMD_TABLE_SORT",
					"The column to sort it by, counted from 1, as a click on the column's heading sorts it."),
				new CWikiCommandParameter("desc", EWikiCommandValue.Choice, false, "WIKI_CMD_TABLE_DESC",
					"1 to sort from the largest down, or Z to A; 0 the other way. Left out, as a first click sorts.", new[] { "0", "1" }),
			},
			Prefix + "table?page=country/GER&n=1"),
		new("chart", "WIKI_CMD_CHART", "A chart of the page as a picture, as a right click on it saves it.",
			new[]
			{
				PageOf("chart"),
				new CWikiCommandParameter("n", EWikiCommandValue.Number, true, "WIKI_CMD_CHART_N",
					"The chart's place among the page's charts, counted from 1 in the page's order."),
			},
			Prefix + "chart?page=country/GER&n=1"),
		new("map", "WIKI_CMD_MAP", "A map of the page as a picture, with its caption and legend, as a right click on it saves it. An infobox's map is not one of them.",
			new[]
			{
				PageOf("map"),
				new CWikiCommandParameter("n", EWikiCommandValue.Number, true, "WIKI_CMD_MAP_N",
					"The map's place among the page's maps, counted from 1 in the page's order."),
				new CWikiCommandParameter("step", EWikiCommandValue.Number, false, "WIKI_CMD_MAP_STEP",
					"A slider's or a switch's step, or a strip's frame, counted from 1. Left out, the one shown, or the first frame."),
			},
			Prefix + "map?page=country/GER&n=1&step=1"),
		new("card", "WIKI_CMD_CARD", "The page's card, or a war's squares, as Share makes them.",
			new[]
			{
				PageOf("card"),
				new CWikiCommandParameter("style", EWikiCommandValue.Choice, false, "WIKI_CMD_CARD_STYLE",
					"card, the infobox and the lead's first sentence as a picture (the default); nopictures, the same without flags, portraits or maps; squares, a war's squares, copied as text.",
					new[] { Card, NoPictures, Squares }),
			},
			Prefix + "card?page=country/GER&style=card"),
		new("video", "WIKI_CMD_VIDEO", "A video of the map, as \"Save map video…\" makes it: the game is paused while it is made.",
			new[]
			{
				PageOf("video", required: false),
				new CWikiCommandParameter("region", EWikiCommandValue.Choice, false, "WIKI_CMD_VIDEO_REGION",
					"page, around the page's own map (a campaign's or a war's area); or europe, east, mediterranean, asia, pacific, world. Left out, the page's where it has one, else europe.",
					new[] { CWikiVideoPlan.PageRegion }.Concat(CWikiVideoPlan.Presets).ToArray()),
				new CWikiCommandParameter("from", EWikiCommandValue.Date, false, "WIKI_CMD_VIDEO_FROM",
					"The first day, 1939-09-01. Left out, the page's first, else the record's."),
				new CWikiCommandParameter("to", EWikiCommandValue.Date, false, "WIKI_CMD_VIDEO_TO",
					"The last day, 1940-06-25. Left out, the page's last, else the record's."),
				new CWikiCommandParameter("speed", EWikiCommandValue.Number, false, "WIKI_CMD_VIDEO_SPEED",
					"Days a second, from 1 to 60. Left out, as the video's dialog sets it."),
				new CWikiCommandParameter("fps", EWikiCommandValue.Number, false, "WIKI_CMD_VIDEO_FPS",
					"Frames a second, from 1 to 120: each frame a moment 24 × speed / fps hours after the last, a day where fps is the speed. Left out, as the video's dialog sets it."),
				new CWikiCommandParameter("zoom", EWikiCommandValue.Number, false, "WIKI_CMD_VIDEO_ZOOM",
					"The region zoomed about its middle, from 50 to 200 hundredths - 150 or 150% - closer above 100, 50 twice as wide. Left out, 100, the region as it is."),
				new CWikiCommandParameter("format", EWikiCommandValue.Choice, false, "WIKI_CMD_VIDEO_FORMAT",
					"webm, or mp4 where this machine can make one. Left out, as the video's dialog sets it.", new[] { "webm", "mp4" }),
				new CWikiCommandParameter("shading", EWikiCommandValue.Choice, false, "WIKI_CMD_VIDEO_SHADING",
					"How the land is coloured: factions, political or mixed, as the Wiki's map modes. Left out, as the video's dialog sets it.",
					CWikiMapColouring.Offered.Select(mode => CWikiVideoPlan.NameOf(mode)).ToArray()),
				new CWikiCommandParameter("overlay", EWikiCommandValue.Choice, false, "WIKI_CMD_VIDEO_OVERLAY",
					"What is drawn over the land: numbers, each army's men; counters, the divisions where they stand; counters-and-numbers, the counters with each army's men lettered onto its land under them; or nothing. Left out, as the video's dialog sets it.",
					CWikiVideoPlan.Overlays.Select(overlay => CWikiVideoPlan.NameOf(overlay)).ToArray()),
				new CWikiCommandParameter("preset", EWikiCommandValue.Choice, false, "WIKI_CMD_VIDEO_PRESET",
					"How an MP4 is compressed: quality, drawn twice as large and sharper; normal; low, a smaller file a little softer; or discord, under 20 MB, made as low where low already fits. Left out, as the video's dialog sets it.",
					CWikiVideoPresets.Offered.Select(preset => CWikiVideoPresets.NameOf(preset)).ToArray()),
			},
			Prefix + "video?region=europe&from=1939-09-01&to=1940-06-25&speed=8&fps=30&format=webm"),
	};

	/// <summary>A command by its name, case aside; null where there is none.</summary>
	public static CWikiCommandInfo? Find(string name) =>
		All.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

	/// <summary>
	/// What follows <c>wiki://export/</c> in an address typed or a link - with or without the scheme, case aside - or null
	/// where it is no command's.
	/// </summary>
	public static string? Rest(string text)
	{
		string t = text.Trim();
		if (t.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
		{
			return t[Prefix.Length..];
		}
		return t.StartsWith(Bare, StringComparison.OrdinalIgnoreCase) ? t[Bare.Length..] : null;
	}

	/// <summary>
	/// How a command saves (section 5, <i>URL commands</i>): one the player typed, or followed as a link of the Wiki's own
	/// pages, asks with the system's save dialog, or saves into <c>openhoi_wiki/</c> where there is none; one a mod gave -
	/// handed over by its Lua, or a link in its text (<paramref name="byMod"/>) - only asks, and with no dialog is refused.
	/// A war's squares go to the clipboard with no dialog at all: the player's, never a mod's.
	/// </summary>
	public static EWikiCommandSaving Saving(CWikiCommand command, bool byMod, bool hasDialog)
	{
		if (command.Name == "card" && command.Value("style") == Squares)
		{
			return byMod ? EWikiCommandSaving.Refused : EWikiCommandSaving.Clipboard;
		}
		return hasDialog ? EWikiCommandSaving.Asks : byMod ? EWikiCommandSaving.Refused : EWikiCommandSaving.Folder;
	}

	/// <summary>What a command's link says it does, on hover, as <see cref="Saving"/> decides it.</summary>
	public static string SavingText(EWikiCommandSaving saving, CWikiWords w) => saving switch
	{
		EWikiCommandSaving.Asks => w.Text("WIKI_CMD_PREVIEW", "A command: it asks where to save, then saves."),
		EWikiCommandSaving.Folder => w.Text("WIKI_CMD_PREVIEW_FOLDER",
			"A command: this system has no save dialog to ask where, so it saves at once into openhoi_wiki/ - a video where its File box says."),
		EWikiCommandSaving.Clipboard => w.Text("WIKI_CMD_PREVIEW_CLIPBOARD", "A command: it copies the war in squares to the clipboard."),
		_ => w.Text("WIKI_CMD_PREVIEW_REFUSED",
			"A mod's command: what a mod asks for is saved only where the system's save dialog asks you where, and here it cannot - it saves nothing."),
	};

	/// <summary>The command at an address of <see cref="EWikiKind.Export"/>, read as <see cref="Parse(string, CWikiWords, out string?)"/> reads it.</summary>
	public static CWikiCommand? Parse(CWikiAddress address, CWikiWords w, out string? fault) =>
		Parse(Prefix + address.Id, w, out fault);

	/// <summary>
	/// A command's address read and checked, or null with what is wrong with it, as the bar says it - listing what would be
	/// right: the commands, a command's parameters, a parameter's choices. What only a page can answer - whether it has a
	/// table 3 - is <see cref="CWikiCommandParts"/>'s, once the page is made.
	/// </summary>
	public static CWikiCommand? Parse(string text, CWikiWords w, out string? fault)
	{
		fault = null;
		string rest = Rest(text) ?? text.Trim();
		int question = rest.IndexOf('?');
		string name = (question < 0 ? rest : rest[..question]).Trim().Trim('/');
		string query = question < 0 ? "" : rest[(question + 1)..];
		if (Find(name) is not { } info)
		{
			fault = w.Text("WIKI_CMD_UNKNOWN", "\"$NAME$\" is no command. The commands: $CHOICES$.",
				("NAME", name), ("CHOICES", string.Join(", ", All.Select(c => c.Name))));
			return null;
		}
		var values = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (string pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
		{
			int equals = pair.IndexOf('=');
			string key = Unescape(equals < 0 ? pair : pair[..equals]).Trim().ToLowerInvariant();
			string value = Unescape(equals < 0 ? "" : pair[(equals + 1)..]).Trim();
			// A zoom written as a share, 150%, as --video-zoom= and the dialog take it; kept as its figure.
			if (key == "zoom" && value.EndsWith('%'))
			{
				value = value[..^1].TrimEnd();
			}
			if (info.Parameters.FirstOrDefault(p => p.Name == key) is not { } parameter)
			{
				fault = w.Text("WIKI_CMD_BAD_PARAMETER", "\"$NAME$\" is not a parameter of $COMMAND$. Its parameters: $CHOICES$.",
					("NAME", key), ("COMMAND", info.Name), ("CHOICES", string.Join(", ", info.Parameters.Select(p => p.Name))));
				return null;
			}
			if (values.ContainsKey(key))
			{
				fault = w.Text("WIKI_CMD_TWICE", "$NAME$ is given twice.", ("NAME", key));
				return null;
			}
			if (Fault(parameter, value, w) is { } wrong)
			{
				fault = wrong;
				return null;
			}
			values[key] = parameter.Value == EWikiCommandValue.Choice ? value.ToLowerInvariant() : value;
		}
		foreach (CWikiCommandParameter needed in info.Parameters.Where(p => p.Required && !values.ContainsKey(p.Name)))
		{
			fault = w.Text("WIKI_CMD_MISSING", "$COMMAND$ needs $NAME$=: $MEANING$ For example $EXAMPLE$",
				("COMMAND", info.Name), ("NAME", needed.Name), ("MEANING", w.Text(needed.Key, needed.Meaning)), ("EXAMPLE", info.Example));
			return null;
		}
		if (info.Name == "table" && values.ContainsKey("n") == values.ContainsKey("caption"))
		{
			fault = w.Text("WIKI_CMD_TABLE_WHICH", "Name the table by one of n= (its place on the page, from 1) or caption=, not both and not neither.");
			return null;
		}
		if (info.Name == "table" && values.ContainsKey("desc") && !values.ContainsKey("sort"))
		{
			fault = w.Text("WIKI_CMD_TABLE_DESC_ALONE", "desc= says which way to sort: give the column too, sort=.");
			return null;
		}
		if (info.Name == "video" && values.GetValueOrDefault("region") == CWikiVideoPlan.PageRegion && !values.ContainsKey("page"))
		{
			fault = w.Text("WIKI_CMD_VIDEO_NO_PAGE", "region=page frames the video by a page's map: give the page too, page=.");
			return null;
		}
		CWikiAddress? page = values.TryGetValue("page", out string? address) ? CWikiAddress.Parse(address) : null;
		return new CWikiCommand(info, page, values);
	}

	/// <summary>What is wrong with a parameter's value, or null where nothing is.</summary>
	private static string? Fault(CWikiCommandParameter parameter, string value, CWikiWords w)
	{
		switch (parameter.Value)
		{
			case EWikiCommandValue.Page:
				if (CWikiAddress.Parse(value) is not { } page || page.Kind == EWikiKind.Export)
				{
					return w.Text("WIKI_CMD_BAD_PAGE", "page=$VALUE$ is no page's address: write it as country/GER, or wiki://war/5.", ("VALUE", value));
				}
				return null;
			case EWikiCommandValue.Number:
				bool number = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n >= 1;
				if (number && ((parameter.Name == "speed" && n > CWikiVideoPlan.MostDaysPerSecond) || (parameter.Name == "fps" && n > CWikiVideoPlan.MostFramesPerSecond)
					|| (parameter.Name == "zoom" && (n < CWikiVideoFit.LeastZoom || n > CWikiVideoFit.MostZoom))))
				{
					number = false;
				}
				return number ? null : parameter.Name switch
				{
					"zoom" => w.Text("WIKI_CMD_BAD_ZOOM", "zoom=$VALUE$: the zoom is from $LEAST$ to $MOST$, in hundredths.",
						("VALUE", value), ("LEAST", CWikiVideoFit.LeastZoom.ToString(CultureInfo.InvariantCulture)),
						("MOST", CWikiVideoFit.MostZoom.ToString(CultureInfo.InvariantCulture))),
					"speed" => w.Text("WIKI_CMD_BAD_SPEED", "speed=$VALUE$: the speed is from 1 to $MOST$ days a second.",
						("VALUE", value), ("MOST", CWikiVideoPlan.MostDaysPerSecond.ToString(CultureInfo.InvariantCulture))),
					"fps" => w.Text("WIKI_CMD_BAD_FPS", "fps=$VALUE$: the frames a second are from 1 to $MOST$.",
						("VALUE", value), ("MOST", CWikiVideoPlan.MostFramesPerSecond.ToString(CultureInfo.InvariantCulture))),
					_ => w.Text("WIKI_CMD_BAD_NUMBER", "$NAME$=$VALUE$ is not a number from 1.", ("NAME", parameter.Name), ("VALUE", value)),
				};
			case EWikiCommandValue.Choice:
				return parameter.Choices.Contains(value, StringComparer.OrdinalIgnoreCase) ? null
					: w.Text("WIKI_CMD_BAD_CHOICE", "$NAME$=$VALUE$ is not one of: $CHOICES$.",
						("NAME", parameter.Name), ("VALUE", value), ("CHOICES", string.Join(", ", parameter.Choices)));
			case EWikiCommandValue.Date:
				return CWikiVideoPlan.Hour(value) is not null ? null
					: w.Text("WIKI_CMD_BAD_DATE", "$NAME$=$VALUE$ is not a date: write it as 1939-09-01.", ("NAME", parameter.Name), ("VALUE", value));
			default:
				return value.Length > 0 ? null : w.Text("WIKI_CMD_EMPTY", "$NAME$= is empty.", ("NAME", parameter.Name));
		}
	}

	/// <summary>A query's part with its escapes undone, as a link escapes it; one that is no escape kept as it is.</summary>
	private static string Unescape(string text)
	{
		try
		{
			return Uri.UnescapeDataString(text);
		}
		catch (UriFormatException)
		{
			return text;
		}
	}
}
