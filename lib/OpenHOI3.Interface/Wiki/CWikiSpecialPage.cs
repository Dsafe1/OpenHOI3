using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Checksum;
using OpenHOI3.Content.Mods;
using OpenHOI3.Sim.Rules;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The Wiki's page about itself, <c>wiki://special</c>, as an encyclopedia's Special:Version (<c>docs/mechanics/wiki.md</c>,
/// section 4, <i>About the Wiki</i>): how to use it, the software it runs on as the engine knows it (<see cref="CWikiEngineFacts"/>), the
/// mods laid over the install as their <c>.mod</c> files give them, the URL commands, and its credits. Every word a key a mod may give.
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
		};
		AddWhy(r, page);
		AddHowTo(r, page);
		AddVersion(r, page, facts);
		AddMods(r, page, mods);
		AddUrlCommands(r, page);
		AddCredits(r, page);
		return page;
	}

	/// <summary>
	/// What the Wiki is for, the page's lead before anything else: four paragraphs, each a key of its own.
	/// </summary>
	private static void AddWhy(CWikiRecord r, CWikiPage page)
	{
		CWikiWords w = r.Words;
		page.Lead.AddRange(Plain(string.Join("\n\n",
			w.Text("WIKI_SPECIAL_WHY_1",
				"This wiki is a tool that lets you fully immerse yourself in the world you are shaping through your playthrough."),
			w.Text("WIKI_SPECIAL_WHY_2",
				"Playing this game is not just about colouring a map, keeping everything in your head or sharing a few screenshots as an AAR. It is now also about the small things and the great feats: the story of a few who won against impossible odds, or how the greatest encirclement in human history came to be."),
			w.Text("WIKI_SPECIAL_WHY_3", "Here you can write your own history and read it back in the familiar form of a wiki."),
			w.Text("WIKI_SPECIAL_WHY_4", "Create your own story."))));
	}

	/// <summary>
	/// How to use the Wiki, first: an item each for the Alt and a click into it from the game, its tabs, its window and the
	/// player's own notes - each its name in bold and a sentence or two, as the window and the game take them.
	/// </summary>
	private static void AddHowTo(CWikiRecord r, CWikiPage page)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SPECIAL_HOWTO", "How to use the Wiki"));
		var list = new CWikiList();
		void Item(string labelKey, string label, string key, string english) =>
			list.Items.Add(new List<CWikiRun> { new(w.Text(labelKey, label), Bold: true), new(" " + w.Text(key, english)) });
		Item("WIKI_SPECIAL_HOWTO_ALT_LABEL", "Alt+Click.", "WIKI_SPECIAL_HOWTO_ALT",
			"Hold Alt and click something in the game to open its page here: a unit, a province, a battle, a commander, a flag, a row of the outliner or a message. The click does nothing else in the game.");
		Item("WIKI_SPECIAL_HOWTO_TABS_LABEL", "Tabs.", "WIKI_SPECIAL_HOWTO_TABS",
			"Ctrl+Click a link, or click it with the middle button, to open it in a new tab; hold Shift as well to go to it at once. Ctrl+T opens a new tab and Ctrl+W closes one. Tabs are not saved with the game.");
		Item("WIKI_SPECIAL_HOWTO_WINDOW_LABEL", "The window.", "WIKI_SPECIAL_HOWTO_WINDOW",
			"Drag its edges or corners to resize it, and its title bar to move it; it opens again where you left it. Ctrl+F finds words on the page.");
		Item("WIKI_SPECIAL_HOWTO_NOTES_LABEL", "Your notes.", "WIKI_SPECIAL_HOWTO_NOTES",
			"New article, in the menu at the right of the address bar, starts a page of your own. The Talk tab at the top of a page holds your notes on it. Both are kept in the save.");
		section.Blocks.Add(new CWikiBlock { List = list });
		page.Sections.Add(section);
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
		string[] with = rules.With.Select(CChoices.Name).ToArray();
		if (with.Length > 0)
		{
			Row(w.Text("WIKI_SPECIAL_CHOICES", "The mod's choices"), Plain(string.Join(", ", with)));
		}

		var section = new CWikiSection(w.Text("WIKI_SPECIAL_VERSION", "Version"));
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Sections.Add(section);
	}

	/// <summary>
	/// The mods laid over the install, front first - the order a file is looked for in them, numbered in the column
	/// "Order" - each as its <c>.mod</c> file gives it, a link to its page; the base game alone where there is none.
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
		bool folders = mods.Any(m => m.PathAsWritten is { Length: > 0 }), archives = mods.Any(m => m.Archive is { Length: > 0 }),
			engines = mods.Any(m => m.Engine is { Length: > 0 });
		var table = new CWikiTable();
		table.Columns.Add((w.Text("WIKI_SPECIAL_COL_ORDER", "Order"), true));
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

	/// <summary>Who built the Wiki, and where to report what goes wrong with it: the forum a link that opens in the browser.</summary>
	private static void AddCredits(CWikiRecord r, CWikiPage page)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SPECIAL_CREDITS", "Credits"));
		var forum = new List<CWikiRun> { CWikiRun.WebLink(w.Text("WIKI_SPECIAL_FORUM", "the BlackICE forum"), w.Text("WIKI_SPECIAL_FORUM_URL", ForumUrl)) };
		section.Text(w.Runs("WIKI_SPECIAL_BUILT_BY",
			"The Wiki was built by the BlackICE team. Problems with it can be reported on $FORUM$.",
			("FORUM", forum)));
		page.Sections.Add(section);
	}
}
