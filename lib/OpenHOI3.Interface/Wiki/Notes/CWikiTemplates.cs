using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki.Notes;

/// <summary>
/// The templates of a page of the player's notes (<c>docs/mechanics/wiki.md</c>, section 8.1): <c>{{infobox …}}</c>,
/// <c>{{map|…}}</c>, <c>{{chart|…}}</c>, <c>{{card|…}}</c> and <c>{{figure|…}}</c>, each answered from the pages of the
/// Wiki's own as they are made - never a figure typed - or shown as typed, in red, with why; and <c>{{note|…}}</c> (or
/// <c>{{efn|…}}</c>), the player's own "[?]", its text as typed behind it. One a page being made: the pages it pulls are
/// made once each, at most <see cref="MostPages"/>.
/// </summary>
public sealed class CWikiTemplates
{
	/// <summary>The most pages one page of notes pulls: each is made whole.</summary>
	public const int MostPages = 20;

	private readonly CWikiTextSource _source;
	private readonly Dictionary<CWikiAddress, CWikiPage?> _pulled = new();

	public CWikiTemplates(CWikiTextSource source)
	{
		_source = source;
	}

	/// <summary>The kinds an infobox template names, by the word written after "infobox".</summary>
	private static readonly Dictionary<string, EWikiKind> InfoboxKinds = new(StringComparer.Ordinal)
	{
		["country"] = EWikiKind.Country,
		["battle"] = EWikiKind.Battle,
		["war"] = EWikiKind.War,
		["commander"] = EWikiKind.Leader,
		["leader"] = EWikiKind.Leader,
		["unit"] = EWikiKind.Unit,
		["province"] = EWikiKind.Province,
		["ship"] = EWikiKind.Ship,
		["campaign"] = EWikiKind.Campaign,
		["encirclement"] = EWikiKind.Pocket,
		["pocket"] = EWikiKind.Pocket,
	};

	/// <summary>A template's or a figure's name as it is matched: lower case, an underscore a space, spaces as one.</summary>
	public static string Name(string text) => Regex.Replace(text.Trim().ToLowerInvariant().Replace('_', ' '), @"\s+", " ");

	/// <summary>
	/// A template answered, <paramref name="typed"/> its whole text with its braces: words to stand in its line, a block to
	/// stand on its own - a map, a chart, a card - or the page whose infobox it takes; else its text in red, with why.
	/// </summary>
	public (List<CWikiRun>? Runs, CWikiBlock? Block, CWikiPage? Infobox) Expand(string typed)
	{
		CWikiWords w = _source.Words;
		List<string> parts = Split(typed[2..^2]);
		string name = Name(parts[0]);
		if (name is "note" or "efn")
		{
			// A "[?]" where it is written, the rest of the template - bars and all - the text behind it. It pulls nothing, so
			// it is read in a saved page's box of notes too.
			string hint = string.Join("|", parts.Skip(1)).Trim();
			return hint.Length == 0 ? Raw(typed, w.Text("WIKI_TEXT_NOTE_EMPTY", "A note has its text after a bar: {{note|Counted from the war's first day.}}"))
				: (new List<CWikiRun> { CWikiRun.HintMark(hint) }, null, null);
		}
		if (!_source.Pulls)
		{
			// Read without the Wiki to pull from (a saved page's box of notes): the template as it was written, muted.
			return (new List<CWikiRun> { new(typed, Muted: true) }, null, null);
		}
		var positional = new List<string>();
		string? caption = null;
		int day = 0;
		foreach (string part in parts.Skip(1))
		{
			string trimmed = part.Trim();
			if (trimmed.StartsWith('@'))
			{
				if (CWikiAsOf.Split("x" + trimmed) is not (_, int asOf))
				{
					return Raw(typed, w.Text("WIKI_TEXT_BAD_DAY", "A day is written @ and the date: @1941-06-22."));
				}
				day = asOf;
			}
			else if (Regex.Match(trimmed, @"^caption\s*=(.*)$", RegexOptions.Singleline | RegexOptions.IgnoreCase) is { Success: true } m)
			{
				// An empty caption - the form the bar's menu writes, not yet filled in - is none: the page's own note stands.
				caption = m.Groups[1].Value.Trim() is { Length: > 0 } given ? given : null;
			}
			else
			{
				positional.Add(trimmed);
			}
		}
		string Arg(int i) => i < positional.Count ? positional[i] : "";
		if (name == "infobox" || name.StartsWith("infobox ", StringComparison.Ordinal))
		{
			string kindWord = name.Length > "infobox".Length ? name["infobox ".Length..] : "";
			CWikiAddress? address;
			if (kindWord.Length == 0)
			{
				address = Address(Arg(0));
			}
			else if (InfoboxKinds.TryGetValue(kindWord, out EWikiKind kind) && Arg(0).Length > 0)
			{
				address = new CWikiAddress(kind, kind == EWikiKind.Country ? Arg(0).ToUpperInvariant() : Arg(0));
			}
			else
			{
				return Raw(typed, InfoboxKinds.ContainsKey(kindWord)
					? w.Text("WIKI_TEXT_INFOBOX_WHICH", "Say whose infobox: {{infobox country|GER}}.")
					: w.Text("WIKI_TEXT_INFOBOX_KIND", "There is no infobox of this kind: country, battle, war, commander, unit, province, ship, campaign or encirclement."));
			}
			(CWikiPage? page, string? why) = Pull(address, day);
			if (page is null)
			{
				return Raw(typed, why!);
			}
			return page.HasInfobox ? (null, null, page) : Raw(typed, w.Text("WIKI_TEXT_NO_INFOBOX", "That page has no infobox."));
		}
		switch (name)
		{
			case "map":
			{
				EWikiMapMode? mode = null;
				if (Arg(1).Length > 0)
				{
					// A mode by its one name, case aside: not a number, and not a list of names, which the enum's parsing takes.
					if (Enum.GetValues<EWikiMapMode>().Where(each => string.Equals(each.ToString(), Arg(1), StringComparison.OrdinalIgnoreCase))
						.Select(each => (EWikiMapMode?)each).FirstOrDefault() is not { } chosen)
					{
						return Raw(typed, w.Text("WIKI_TEXT_MAP_MODE", "There is no map mode of this name: roles, political, mixed or factions."));
					}
					mode = chosen;
				}
				(CWikiPage? page, string? why) = Pull(Address(Arg(0)), day);
				if (page is null)
				{
					return Raw(typed, why!);
				}
				if (MapOf(page, mode) is not { } strip)
				{
					return Raw(typed, w.Text("WIKI_TEXT_NO_MAP", "That page has no map."));
				}
				return (null, new CWikiBlock { MapStrip = strip, Note = caption }, null);
			}
			case "chart":
			{
				(CWikiPage? page, string? why) = Pull(Address(Arg(0)), day);
				if (page is null)
				{
					return Raw(typed, why!);
				}
				if (ChartOf(page, Arg(1)) is not { } found)
				{
					return Raw(typed, Arg(1).Length == 0 ? w.Text("WIKI_TEXT_NO_CHART", "That page has no chart.")
						: w.Text("WIKI_TEXT_NO_SUCH_CHART", "That page has no chart of that number or under that heading."));
				}
				return (null, new CWikiBlock { Chart = found.Chart, Note = caption ?? found.Note, Hint = found.Hint }, null);
			}
			case "card":
			{
				(CWikiPage? page, string? why) = Pull(Address(Arg(0)), day);
				if (page is null)
				{
					return Raw(typed, why!);
				}
				if (!CWikiCard.Has(page))
				{
					return Raw(typed, w.Text("WIKI_TEXT_NO_CARD", "That page has no infobox to make a card of."));
				}
				CDate on = CDate.FromDayNumber(page.Address.AsOfDay > 0 ? page.Address.AsOfDay : _source.Today);
				return (null, new CWikiBlock { Card = page, CardFooter = CWikiCard.Footer(w, page.Address, on), Note = caption }, null);
			}
			case "figure":
			{
				int asOf = day > 0 ? day : _source.Day;
				(List<CWikiRun>? runs, string? why) = CWikiFigures.Figure(_source, positional, asOf);
				return runs is null ? Raw(typed, why!) : (runs, null, null);
			}
			default:
				return Raw(typed, w.Text("WIKI_TEXT_NO_TEMPLATE", "There is no template of this name: infobox, map, chart, card, figure or note."));
		}
	}

	private static (List<CWikiRun>?, CWikiBlock?, CWikiPage?) Raw(string typed, string why) => (new List<CWikiRun> { CWikiRun.Raw(typed, why) }, null, null);

	/// <summary>An address written with or without <c>wiki://</c>; null for none.</summary>
	private static CWikiAddress? Address(string text) => text.Length == 0 ? null : CWikiAddress.Parse(text);

	/// <summary>
	/// The page at an address, as of the template's day, the page's own - an old revision's - or as it stands: made once,
	/// and only one of the Wiki's own that may be made beside the frame. Null and why where there is none.
	/// </summary>
	private (CWikiPage? Page, string? Why) Pull(CWikiAddress? address, int day)
	{
		CWikiWords w = _source.Words;
		if (address is not { } a)
		{
			return (null, w.Text("WIKI_TEXT_BAD_ADDRESS", "That is no address of a page of the Wiki's."));
		}
		if (!Pulled(a))
		{
			return (null, w.Text("WIKI_TEXT_NOT_PULLED", "A template takes only a page of the Wiki's own: not a page of yours, a search, a history or a mod's page."));
		}
		int asOf = a.AsOfDay > 0 ? a.AsOfDay : day > 0 ? day : _source.Day;
		CWikiAddress at = asOf > 0 && asOf < _source.Today ? a with { AsOfDay = asOf } : a.Present;
		if (_pulled.TryGetValue(at, out CWikiPage? made))
		{
			return made is null ? (null, w.Text("WIKI_TEXT_NO_PAGE", "There is no page at that address.")) : (made, null);
		}
		if (_pulled.Count >= MostPages)
		{
			return (null, w.Text("WIKI_TEXT_TOO_MANY", "A page may pull from at most $N$ pages.", ("N", CWikiWords.Figure(MostPages))));
		}
		CWikiPage? page;
		try
		{
			page = _source.Page!(at);
		}
		catch (Exception e) when (e is KeyNotFoundException or ArgumentOutOfRangeException or IndexOutOfRangeException or InvalidOperationException or FormatException)
		{
			OpenHOI3.Content.CDiagnostics.Warn($"Wiki: a note's template could not make {at}: {e.Message}");
			page = null;
		}
		_pulled[at] = page;
		return page is null ? (null, w.Text("WIKI_TEXT_NO_PAGE", "There is no page at that address.")) : (page, null);
	}

	/// <summary>Whether a template may pull a page of this kind: one of the Wiki's own, made beside the frame.</summary>
	private static bool Pulled(CWikiAddress address) => CWiki.MadeBeside(address)
		&& address.Kind is not (EWikiKind.Note or EWikiKind.Talk or EWikiKind.Search or EWikiKind.History or EWikiKind.Compare
			or EWikiKind.Redirect or EWikiKind.Disambiguation);

	/// <summary>
	/// A page's map as a strip: its infobox's, else the first strip of its body, else its first slider's last moment; in
	/// the mode asked for, else the scene's own; null where it has none.
	/// </summary>
	public static CWikiMapStrip? MapOf(CWikiPage page, EWikiMapMode? mode)
	{
		CWikiMapStrip? found = null;
		if (page.InfoboxMap is { Moments.Count: > 0 } map)
		{
			found = CWikiMapStrip.Of(map);
		}
		else
		{
			foreach (CWikiBlock block in Blocks(page).Select(b => b.Block))
			{
				if (block.MapStrip is { Frames.Count: > 0 } strip)
				{
					found = strip;
					break;
				}
				if (block.MapSlider is { Moments.Count: > 0 } slider)
				{
					var last = new CWikiMapScene { View = slider.View, Mode = slider.Mode, Prefers = slider.Prefers };
					last.Layers.AddRange(slider.Layers);
					last.Moments.Add(slider.Moments[^1]);
					last.Legend.AddRange(slider.Legend);
					last.Sides.AddRange(slider.Sides);
					foreach ((string tag, CWikiMapShade colour) in slider.Countries)
					{
						last.Countries[tag] = colour;
					}
					found = CWikiMapStrip.Of(last);
					break;
				}
			}
		}
		if (found is null)
		{
			return null;
		}
		// Laid out as on its page: a slider's moments stepped through, a pocket's in a row.
		var shown = new CWikiMapStrip { View = found.View, Scene = found.Scene, Mode = found.Scene is null ? null : mode ?? found.Scene.Mode ?? found.Mode, Layout = found.Layout };
		shown.Frames.AddRange(found.Frames);
		shown.Legend.AddRange(found.Legend);
		return shown;
	}

	/// <summary>
	/// A page's chart by its number from 1 - its sections in order, then its statistics and its trivia, a fold's where it
	/// stands - or the first under a heading; the first where none is asked. Null where there is none.
	/// </summary>
	public static CWikiBlock? ChartOf(CWikiPage page, string which)
	{
		var charts = Blocks(page).Where(b => b.Block.Chart is not null).ToList();
		if (which.Length == 0)
		{
			return charts.Count > 0 ? charts[0].Block : null;
		}
		if (int.TryParse(which, out int number))
		{
			return number >= 1 && number <= charts.Count ? charts[number - 1].Block : null;
		}
		return charts.FirstOrDefault(c => string.Equals(c.Heading.Trim(), which.Trim(), StringComparison.OrdinalIgnoreCase)).Block;
	}

	/// <summary>Every block of a page's body in order, with the heading of its section: a fold's blocks where it stands.</summary>
	private static IEnumerable<(string Heading, CWikiBlock Block)> Blocks(CWikiPage page)
	{
		static IEnumerable<CWikiBlock> Within(IEnumerable<CWikiBlock> blocks)
		{
			foreach (CWikiBlock block in blocks)
			{
				yield return block;
				if (block.Fold is { } fold)
				{
					foreach (CWikiBlock inner in Within(fold.Blocks))
					{
						yield return inner;
					}
				}
			}
		}
		foreach (CWikiSection section in page.Sections.Concat(page.Statistics).Concat(page.Trivia))
		{
			foreach (CWikiBlock block in Within(section.Blocks))
			{
				yield return (section.Heading, block);
			}
		}
	}

	/// <summary>A template's text parted at each <c>|</c> not inside a link or another template.</summary>
	public static List<string> Split(string inner)
	{
		var parts = new List<string>();
		int depth = 0, start = 0;
		for (int i = 0; i < inner.Length; i++)
		{
			if (i + 1 < inner.Length && (inner[i] == '[' && inner[i + 1] == '[' || inner[i] == '{' && inner[i + 1] == '{'))
			{
				depth++;
				i++;
			}
			else if (i + 1 < inner.Length && depth > 0 && (inner[i] == ']' && inner[i + 1] == ']' || inner[i] == '}' && inner[i + 1] == '}'))
			{
				depth--;
				i++;
			}
			else if (inner[i] == '|' && depth == 0)
			{
				parts.Add(inner[start..i]);
				start = i + 1;
			}
		}
		parts.Add(inner[start..]);
		return parts;
	}
}
