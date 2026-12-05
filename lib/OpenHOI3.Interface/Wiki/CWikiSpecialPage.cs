using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Checksum;
using OpenHOI3.Content.Mods;
using OpenHOI3.Sim.Rules;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The Wiki's page about itself, <c>wiki://special</c>, as an encyclopedia's Special:Version (<c>docs/mechanics/wiki.md</c>,
/// section 4, <i>About the Wiki</i>): the software it runs on as the engine knows it (<see cref="CWikiEngineFacts"/>), the
/// mods laid over the install as their <c>.mod</c> files give them, and its credits. Every word a key a mod may give.
/// A section is a method of its own, called in its place from <see cref="Build"/>: one more is one more call there.
/// </summary>
public static class CWikiSpecialPage
{
	public static readonly CWikiAddress Address = new(EWikiKind.Special, "");

	/// <summary>The BlackICE forum, where what goes wrong with the Wiki is reported: <c>WIKI_SPECIAL_FORUM_URL</c> gives another.</summary>
	public const string ForumUrl = "https://forum.paradoxplaza.com/forum/forums/blackice.467/";

	/// <summary>Its title, as the bar's menu and the search name it.</summary>
	public static string Title(CWikiWords w) => w.Text("WIKI_SPECIAL_TITLE", "About the Wiki");

	public static CWikiPage Build(CWikiRecord r, CWikiEngineFacts facts, IReadOnlyList<CMod> mods)
	{
		CWikiWords w = r.Words;
		var page = new CWikiPage(Address, Title(w))
		{
			Kind = w.Text("WIKI_KIND_SPECIAL", "Special page"),
			From = Plain(w.Text("WIKI_SPECIAL_FROM", "From the Wiki, the chronicle of this playthrough")),
		};
		page.Lead.AddRange(Plain(w.Text("WIKI_SPECIAL_LEAD",
			"What this Wiki runs on: the engine and the game it reads, the modifications laid over the game, and the people it thanks.")));
		AddVersion(r, page, facts);
		AddMods(r, page, mods);
		AddUrlCommands(r, page);
		AddCredits(r, page);
		return page;
	}

	/// <summary>
	/// The URL commands (<see cref="CWikiCommands"/>), each under its name: what it saves, how it is written, its
	/// parameters and what each means, and an example to click, which runs it.
	/// </summary>
	private static void AddUrlCommands(CWikiRecord r, CWikiPage page)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SPECIAL_COMMANDS", "URL commands"));
		section.Text(Plain(w.Text("WIKI_SPECIAL_COMMANDS_LEAD",
			"Anything the Wiki's menus save can also be saved by its address: paste one into the address bar and choose where to save. A developer may ask you for one when looking into a problem.")));
		foreach (CWikiCommandInfo command in CWikiCommands.All)
		{
			section.Blocks.Add(new CWikiBlock { Subheading = command.Name, Paragraph = Plain(w.Text(command.Key, command.Meaning)) });
			string syntax = CWikiCommands.Prefix + command.Name + "?" + string.Join("&", command.Parameters.Select(p => p.Name + "=…"));
			section.Text(Plain(w.Text("WIKI_SPECIAL_COMMAND_SYNTAX", "Written $SYNTAX$", ("SYNTAX", syntax))));
			var table = new CWikiTable { Fit = true };
			table.Columns.Add((w.Text("WIKI_SPECIAL_COL_PARAMETER", "Parameter"), false));
			table.Columns.Add((w.Text("WIKI_SPECIAL_COL_MEANING", "What it is"), false));
			foreach (CWikiCommandParameter parameter in command.Parameters)
			{
				string name = parameter.Required ? w.Text("WIKI_SPECIAL_PARAMETER_NEEDED", "$NAME$ (needed)", ("NAME", parameter.Name)) : parameter.Name;
				table.Rows.Add((new List<List<CWikiRun>> { Plain(name), Plain(w.Text(parameter.Key, parameter.Meaning)) }, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			CWikiAddress example = CWikiAddress.Parse(command.Example)!.Value;
			section.Text(w.Runs("WIKI_SPECIAL_COMMAND_EXAMPLE", "For example $EXAMPLE$", ("EXAMPLE", new List<CWikiRun> { new(command.Example, example) })));
		}
		page.Sections.Add(section);
	}

	/// <summary>The software, a row each, as the engine states it: what it was not told is left out.</summary>
	private static void AddVersion(CWikiRecord r, CWikiPage page, CWikiEngineFacts facts)
	{
		CWikiWords w = r.Words;
		var table = new CWikiTable();
		table.Columns.Add((w.Text("WIKI_SPECIAL_COL_SOFTWARE", "Software"), false));
		table.Columns.Add((w.Text("WIKI_SPECIAL_COL_VERSION", "Version"), false));
		void Row(string software, List<CWikiRun> version) => table.Rows.Add((new List<List<CWikiRun>> { Plain(software), version }, false));

		if (facts.EngineVersion is { } engine)
		{
			Row(Screens.CVersionText.Name, Plain(engine.Trim().Length > 0 ? engine.Trim() : w.Text("WIKI_SPECIAL_FROM_SOURCES", "Run from its sources")));
		}
		if (facts.PlayChecksum is { Length: > 0 } play)
		{
			Row(w.Text("WIKI_SPECIAL_PLAY_CHECKSUM", "Play checksum"), new List<CWikiRun>
			{
				new(play) { Hint = w.Text("WIKI_SPECIAL_PLAY_CHECKSUM_HINT", "The engine's and the game's files summed, as the main menu shows it: two machines that share it may play one game.") },
			});
		}
		if (facts.Godot is { Length: > 0 } godot)
		{
			Row(w.Text("WIKI_SPECIAL_GODOT", "Godot Engine"), Plain(godot));
		}
		if (facts.Lua is { Length: > 0 } lua)
		{
			Row(w.Text("WIKI_SPECIAL_LUA", "Lua, for the game's scripts"), Plain(lua));
		}
		if (facts.FileChecksum is { } files)
		{
			Row(w.Text("WIKI_SPECIAL_GAME", "Hearts of Iron III: Their Finest Hour"), new List<CWikiRun>
			{
				new($"{CFileChecksum.VersionName} ({CFileChecksum.Letters(files)})")
				{
					Hint = w.Text("WIKI_SPECIAL_GAME_HINT", "The label the original game's main menu shows for these files: its version's name, and in brackets the checksum of the files it reads."),
				},
			});
		}
		CRules rules = r.State.Rules;
		string[] without = rules.Without.Select(CFixes.Name).ToArray();
		Row(w.Text("WIKI_SPECIAL_RULES", "Rules"), Plain(!rules.Enhanced ? w.Text("WIKI_SPECIAL_RULES_FAITHFUL", "The original's")
			: without.Length == 0 ? w.Text("WIKI_SPECIAL_RULES_ENHANCED", "Enhanced, with every fix")
			: w.Text("WIKI_SPECIAL_RULES_WITHOUT", "Enhanced, without $FIXES$", ("FIXES", string.Join(", ", without)))));

		var section = new CWikiSection(w.Text("WIKI_SPECIAL_VERSION", "Version"));
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Sections.Add(section);
	}

	/// <summary>
	/// The mods laid over the install, front first - the order a file is looked for in them - each as its <c>.mod</c> file
	/// gives it, a link to its page; the base game alone where there is none.
	/// </summary>
	private static void AddMods(CWikiRecord r, CWikiPage page, IReadOnlyList<CMod> mods)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SPECIAL_MODS", "Modifications"));
		page.Sections.Add(section);
		if (mods.Count == 0)
		{
			section.Text(Plain(w.Text("WIKI_SPECIAL_NO_MODS", "None: the game is played as installed.")));
			return;
		}
		section.Text(Plain(w.Text("WIKI_SPECIAL_MODS_ORDER", "Front first, the order a file is looked for in them.")));
		bool folders = mods.Any(m => m.PathAsWritten is { Length: > 0 }), archives = mods.Any(m => m.Archive is { Length: > 0 }),
			engines = mods.Any(m => m.Engine is { Length: > 0 });
		var table = new CWikiTable();
		table.Columns.Add(("#", true));
		table.Columns.Add((w.Text("WIKI_SPECIAL_COL_MOD", "Name"), false));
		table.Columns.Add((w.Text("WIKI_INFO_MOD_FILE", "Descriptor"), false));
		if (folders)
		{
			table.Columns.Add((w.Text("WIKI_INFO_MOD_FOLDER", "Folder"), false));
		}
		if (archives)
		{
			table.Columns.Add((w.Text("WIKI_INFO_MOD_ARCHIVE", "Archive"), false));
		}
		if (engines)
		{
			table.Columns.Add((w.Text("WIKI_INFO_MOD_ENGINE", "Made for engine"), false));
		}
		for (int i = 0; i < mods.Count; i++)
		{
			CMod mod = mods[i];
			var cells = new List<List<CWikiRun>>
			{
				Plain(CWikiWords.Figure(i + 1)),
				new() { new CWikiRun(mod.Name, CWikiModPage.Address(mod)) },
				Plain(mod.VirtualPath),
			};
			if (folders)
			{
				cells.Add(Plain(mod.PathAsWritten ?? ""));
			}
			if (archives)
			{
				cells.Add(Plain(mod.Archive ?? ""));
			}
			if (engines)
			{
				cells.Add(Plain(mod.Engine ?? ""));
			}
			table.Rows.Add((cells, false));
		}
		section.Blocks.Add(new CWikiBlock { Table = table });
	}

	/// <summary>The Wiki's thanks, and where to report what goes wrong with it: the forum a link that opens in the browser.</summary>
	private static void AddCredits(CWikiRecord r, CWikiPage page)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SPECIAL_CREDITS", "Credits"));
		var forum = new List<CWikiRun> { CWikiRun.WebLink(w.Text("WIKI_SPECIAL_FORUM", "the BlackICE forum"), w.Text("WIKI_SPECIAL_FORUM_URL", ForumUrl)) };
		section.Text(w.Runs("WIKI_SPECIAL_THANKS",
			"The Wiki was built with and for BlackICE: thanks to the BlackICE team for their mod and their help. Problems with the Wiki can be reported on $FORUM$.",
			("FORUM", forum)));
		page.Sections.Add(section);
	}
}
