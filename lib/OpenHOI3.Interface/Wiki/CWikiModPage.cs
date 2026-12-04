using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content.Mods;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A mod's own page (<c>docs/mechanics/wiki.md</c>, section 4, <i>A mod's page</i>): <c>wiki://mod/BlackICE 15.1</c> -
/// what its <c>.mod</c> file says of it, the first paragraph of its readme where its folder has one, and what of it the
/// record saw in this game: its events fired, its decisions taken, and the brigades, ships and air groups of its unit types
/// that came into service and were built. An event or a decision is the mod's where the file it was read from is in the
/// mod's folder; a unit type, where the mod's folder holds its file (<c>units/&lt;type&gt;.txt</c>). Nothing is said of
/// the mod that it does not say itself.
/// </summary>
public static class CWikiModPage
{
	public static CWikiAddress Address(CMod mod) => new(EWikiKind.Mod, mod.Name);

	/// <summary>The lists' index with a section of the mods laid over the install, each a link to its page; the index as it was where none is.</summary>
	public static CWikiPage AddToIndex(CWikiRecord r, CWikiPage index, IReadOnlyList<CMod> mods)
	{
		if (mods.Count == 0)
		{
			return index;
		}
		var list = new CWikiList();
		foreach (CMod mod in mods)
		{
			list.Items.Add(new List<CWikiRun> { new(mod.Name, Address(mod)) });
		}
		var section = new CWikiSection(r.Words.Text("WIKI_LISTS_MODS", "Modifications"));
		section.Blocks.Add(new CWikiBlock { List = list });
		index.Sections.Add(section);
		return index;
	}

	/// <summary>How many rows its tables show before "Show all".</summary>
	public const int Cap = 15;

	public static CWikiPage? Build(CWikiRecord r, string id, IReadOnlyList<CMod> mods)
	{
		int at = -1;
		for (int i = 0; i < mods.Count; i++)
		{
			if (string.Equals(mods[i].Name, id.Trim(), StringComparison.OrdinalIgnoreCase))
			{
				at = i;
			}
		}
		if (at < 0)
		{
			return null;
		}
		CMod mod = mods[at];
		CWikiWords w = r.Words;
		var page = new CWikiPage(Address(mod), mod.Name)
		{
			Kind = w.Text("WIKI_KIND_MOD", "Modification"),
			From = Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.Today)))),
			InfoboxTitle = mod.Name,
		};
		// The infobox: what its descriptor says, as written.
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_MOD_FILE", "Descriptor"), Value = Plain(mod.VirtualPath) });
		if (mod.PathAsWritten is { Length: > 0 } path)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_MOD_FOLDER", "Folder"), Value = Plain(path) });
		}
		if (mod.Archive is { Length: > 0 } archive)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_MOD_ARCHIVE", "Archive"), Value = Plain(archive) });
		}
		if (mod.UserDir is { Length: > 0 } user)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_MOD_USER_DIR", "Player's folder"), Value = Plain(user) });
		}
		if (mod.Dependencies.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_MOD_DEPENDS", "Depends on"), Value = Plain(string.Join("\n", mod.Dependencies)) });
		}
		if (mod.ReplacePaths.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_MOD_REPLACES", "Folders replaced"), Value = Plain(CWikiWords.Figure(mod.ReplacePaths.Count)) });
		}
		if (mod.Engine is { Length: > 0 } engine)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_MOD_ENGINE", "Made for engine"), Value = Plain(engine) });
		}
		if (mods.Count > 1)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_MOD_ORDER", "Laid"), Value = Plain(w.Text("WIKI_MOD_ORDER", "$NTH$ of $N$",
				("NTH", w.Ordinal(at + 1).ToLowerInvariant()), ("N", w.Count(mods.Count)))) });
		}

		// What of it the record saw.
		string prefix = (mod.PathAsWritten ?? "").Replace('\\', '/').TrimEnd('/') + "/";
		bool Ours(string file) => prefix.Length > 1 && file.Replace('\\', '/').StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
		var events = new Dictionary<int, int>();
		foreach ((int id2, var firings) in r.EventFirings())
		{
			if (r.EventOf(id2) is { } e && Ours(e.File))
			{
				events[id2] = firings.Count;
			}
		}
		CPlaythroughTable decisions = r.T("decision");
		var files = r.State.Decisions.GroupBy(d => d.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().File, StringComparer.Ordinal);
		var taken = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int row = 0; row < decisions.Count; row++)
		{
			string key = r.Text(decisions[row, CWikiRecord.C(decisions, "decision")]);
			if (files.TryGetValue(key, out string? file) && Ours(file))
			{
				taken[key] = taken.GetValueOrDefault(key) + 1;
			}
		}
		var types = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
		bool OurType(string type)
		{
			if (!types.TryGetValue(type, out bool ours))
			{
				ours = mod.Folder is { } folder && type.Length > 0 && type.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
					&& File.Exists(Path.Combine(folder, "units", type + ".txt"));
				types[type] = ours;
			}
			return ours;
		}
		// Brigades that came into service after the start, by type; and those its factories delivered.
		CPlaythroughTable created = r.T("brigade_created"), produced = r.T("produced");
		var service = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int row = 0; row < created.Count; row++)
		{
			string type = r.Text(created[row, CWikiRecord.C(created, "type")]);
			if (!r.AtStart(created.Hours[row]) && OurType(type))
			{
				service[type] = service.GetValueOrDefault(type) + 1;
			}
		}
		var built = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int row = 0; row < produced.Count; row++)
		{
			string type = r.Text(produced[row, CWikiRecord.C(produced, "type")]);
			if (OurType(type))
			{
				built[type] = built.GetValueOrDefault(type) + 1;
			}
		}

		// The lead: what it is, and what of it fired.
		page.Lead.AddRange(w.Runs("WIKI_MOD_LEAD", "$NAME$ is a modification laid over the game in this playthrough$REPLACES$.", ("NAME", Bold(mod.Name)),
			("REPLACES", Plain(mod.ReplacePaths.Count > 0 ? w.Text("WIKI_MOD_REPLACES", ", replacing $N$ of the install's folders whole",
				("N", w.Count(mod.ReplacePaths.Count))) : ""))));
		var did = new List<List<CWikiRun>>();
		if (events.Count > 0)
		{
			did.Add(Plain(w.Text("WIKI_MOD_EVENTS_FIRED", "$N$ fired $TIMES$", ("N", w.Counted(events.Count, "WIKI_N_OF_ITS_EVENTS", "of its events", "of its events")),
				("TIMES", w.Text("WIKI_MOD_IN_ALL", "$N$ in all", ("N", w.Times(events.Values.Sum())))))));
		}
		if (taken.Count > 0)
		{
			did.Add(Plain(w.Text("WIKI_MOD_DECISIONS_TAKEN", "$N$ were taken $TIMES$", ("N", w.Counted(taken.Count, "WIKI_N_OF_ITS_DECISIONS", "of its decisions", "of its decisions")),
				("TIMES", w.Text("WIKI_MOD_IN_ALL", "$N$ in all", ("N", w.Times(taken.Values.Sum())))))));
		}
		if (service.Count > 0)
		{
			did.Add(Plain(w.Text("WIKI_MOD_UNITS", "$N$ of its unit types came into service", ("N", w.Counted(service.Values.Sum(), "WIKI_N_BRIGADES_SHIPS_GROUPS",
				"brigade, ship or air group", "brigades, ships and air groups")))));
		}
		if (did.Count > 0)
		{
			page.Lead.AddRange(w.Runs("WIKI_MOD_DID", " In this playthrough $WHAT$.", ("WHAT", List(w, did))));
		}

		AddReadme(r, page, mod);
		AddEvents(r, page, events);
		AddDecisions(r, page, taken);
		AddUnits(r, page, service, built);
		return page;
	}

	/// <summary>The first paragraph of its readme, as its folder holds one - its words, a heading's marks taken off - with the file named.</summary>
	private static void AddReadme(CWikiRecord r, CWikiPage page, CMod mod)
	{
		CWikiWords w = r.Words;
		if (mod.Folder is not { } folder || !Directory.Exists(folder))
		{
			return;
		}
		string? file = Directory.EnumerateFiles(folder).Where(f => Path.GetFileNameWithoutExtension(f).Equals("readme", StringComparison.OrdinalIgnoreCase))
			.OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault();
		if (file is null)
		{
			return;
		}
		var lines = new List<string>();
		try
		{
			foreach (string line in File.ReadLines(file).Take(200))
			{
				string text = line.Trim().TrimStart('#').Trim();
				if (text.Length == 0)
				{
					if (lines.Count > 0)
					{
						break;
					}
					continue;
				}
				lines.Add(text);
			}
		}
		catch (IOException)
		{
			return;
		}
		// Its lines as they stand, a title over its words.
		string first = string.Join("\n", lines);
		if (first.Length == 0)
		{
			return;
		}
		if (first.Length > 600)
		{
			first = first[..600].TrimEnd() + "…";
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_MOD_README", "In its own words"));
		section.Text(Plain(first));
		section.Blocks.Add(new CWikiBlock { Note = w.Text("WIKI_NOTE_MOD_README", "The first paragraph of the mod's $FILE$, as written.", ("FILE", Path.GetFileName(file))) });
		page.Sections.Add(section);
	}

	/// <summary>Its events that fired, the most often first: each a link to its page where it has one.</summary>
	private static void AddEvents(CWikiRecord r, CWikiPage page, Dictionary<int, int> events)
	{
		CWikiWords w = r.Words;
		if (events.Count == 0)
		{
			return;
		}
		var table = new CWikiTable { Sortable = true, Cap = Cap };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_EVENT", "Event"), false), (w.Text("WIKI_COL_ID", "Id"), true), (w.Text("WIKI_COL_FIRED", "Fired"), true) });
		foreach ((int id, int count) in events.OrderByDescending(p => p.Value).ThenBy(p => p.Key))
		{
			var e = r.EventOf(id)!;
			bool shown = CWikiEventPage.Shown(r, e);
			string title = shown ? CWikiEventPage.Title(r, e, r.EventFirings()[id]) : e.Title.Length > 0 ? e.Title : id.ToString(System.Globalization.CultureInfo.InvariantCulture);
			table.Rows.Add((new List<List<CWikiRun>> { shown ? new() { new CWikiRun(title, CWikiEventPage.Address(id)) } : new() { new CWikiRun(title, Muted: true) },
				Plain(id.ToString(System.Globalization.CultureInfo.InvariantCulture)), Plain(CWikiWords.Figure(count)) }, false));
			table.Keys.Add(new IComparable[] { title, id, count });
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_MOD_EVENTS", "Its events in this playthrough"));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_MOD_EVENTS", "Every event read from a file in the mod's folder that fired, and how often; a hidden event, which shows no window, is greyed and has no page.") });
		page.Sections.Add(section);
	}

	/// <summary>Its decisions taken, the most often first.</summary>
	private static void AddDecisions(CWikiRecord r, CWikiPage page, Dictionary<string, int> taken)
	{
		CWikiWords w = r.Words;
		if (taken.Count == 0)
		{
			return;
		}
		// Those with a title, each a row; those with none - a mod's bookkeeping, keys and no words - one line under them, not a
		// row of keys each, which would read as a dump of the mod's script.
		var table = new CWikiTable { Sortable = true, Cap = Cap };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_DECISION", "Decision"), false), (w.Text("WIKI_COL_TAKEN", "Taken"), true) });
		int untitled = 0;
		long untitledTimes = 0;
		foreach ((string key, int count) in taken.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal))
		{
			if (!w.Has(key + "_title"))
			{
				untitled++;
				untitledTimes += count;
				continue;
			}
			string title = w.Game(key + "_title");
			table.Rows.Add((new List<List<CWikiRun>> { Plain(title), Plain(CWikiWords.Figure(count)) }, false));
			table.Keys.Add(new IComparable[] { title, count });
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_MOD_DECISIONS", "Its decisions in this playthrough"));
		if (table.Rows.Count > 0)
		{
			section.Blocks.Add(new CWikiBlock { Table = table });
		}
		if (untitled > 0)
		{
			section.Text(Plain(table.Rows.Count > 0
				? w.Text("WIKI_MOD_UNTITLED_DECISIONS_MORE", "And $N$ with no title, taken $TIMES$ in all.", ("N", w.Counted(untitled, "WIKI_N_DECISIONS", "decision", "decisions")),
					("TIMES", w.Times(untitledTimes)))
				: untitled == 1
					? w.Text("WIKI_MOD_UNTITLED_DECISION_ONE", "One decision with no title was taken, $TIMES$ in all.", ("TIMES", w.Times(untitledTimes)))
					: w.Text("WIKI_MOD_UNTITLED_DECISIONS", "$N$ with no title were taken, $TIMES$ in all.", ("N", CWikiWords.Capital(w.Counted(untitled, "WIKI_N_DECISIONS", "decision", "decisions"))),
						("TIMES", w.Times(untitledTimes)))));
		}
		section.Explain(w.Text("WIKI_NOTE_MOD_DECISIONS", "Every decision read from a file in the mod's folder that a country took, and how often; those the mod gives no title, its own bookkeeping, are counted together."));
		page.Sections.Add(section);
	}

	/// <summary>The brigades, ships and air groups of its unit types: those that came into service, and those built.</summary>
	private static void AddUnits(CWikiRecord r, CWikiPage page, Dictionary<string, int> service, Dictionary<string, int> built)
	{
		CWikiWords w = r.Words;
		if (service.Count == 0 && built.Count == 0)
		{
			return;
		}
		// Built only where the record tells production: an older one has none of it, not none built.
		bool told = r.T("produced").Count > 0;
		var table = new CWikiTable { Sortable = true, Cap = Cap };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_TYPE", "Type"), false), (w.Text("WIKI_COL_INTO_SERVICE", "Came into service"), true) });
		if (told)
		{
			table.Columns.Add((w.Text("WIKI_COL_BUILT", "Built"), true));
		}
		foreach (string type in service.Keys.Union(built.Keys).OrderByDescending(t => service.GetValueOrDefault(t)).ThenByDescending(t => built.GetValueOrDefault(t))
			.ThenBy(t => t, StringComparer.Ordinal))
		{
			string name = w.Game(type);
			var cells = new List<List<CWikiRun>> { Plain(name), Plain(CWikiWords.Figure(service.GetValueOrDefault(type))) };
			var keys = new List<IComparable> { name, service.GetValueOrDefault(type) };
			if (told)
			{
				cells.Add(Plain(CWikiWords.Figure(built.GetValueOrDefault(type))));
				keys.Add(built.GetValueOrDefault(type));
			}
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_MOD_UNITS", "Its unit types in this playthrough"));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = told
			? w.Text("WIKI_NOTE_MOD_UNITS", "Brigades, ships and air groups of the types whose files are in the mod's folder. Came into service: first seen on the map after the record's first day, built or given by an event. Built: delivered by a country's production.")
			: w.Text("WIKI_NOTE_MOD_UNITS_SERVICE", "Brigades, ships and air groups of the types whose files are in the mod's folder, first seen on the map after the record's first day, built or given by an event."),
			Note = told ? null : w.Text("WIKI_NOTE_MOD_UNITS_NOT_BUILT", "This record was begun before the Wiki kept what production delivered, so it has none of it.") });
		page.Sections.Add(section);
	}
}
