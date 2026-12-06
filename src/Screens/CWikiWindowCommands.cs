using System.Collections.Generic;
using Godot;
using ImGuiNET;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Screens;

/// <summary>
/// The Wiki's URL commands run (<c>wiki.md</c>, section 5, <i>URL commands</i>; <see cref="CWikiCommands"/>): an address
/// <c>wiki://export/...</c> typed into the address box or followed as a link is read; its page opened in the tab, as a link
/// to it would open it, where it is not the page shown; and, once that page is made and drawn and no hours run, what it
/// names saved through the menus' own savings - each asking where with the system's save dialog. A table, a chart or a map
/// is found by its place on the page (<see cref="CWikiCommandParts"/>), the folds it stands in opened, a slider stepped to
/// the step asked, and taken as it is drawn, as a right click would take it. A command is no page: the address box goes
/// back to the page's address, and no tab's history keeps it. What is wrong is said on the bar, never more.
/// </summary>
public sealed partial class CWikiWindow
{
	/// <summary>
	/// A command being run: what it is, the tab it was asked in, and when it was asked - or when what it names was looked for;
	/// and whether a mod's page handed it over, which then saves only through the system's save dialog, never straight into
	/// the Wiki's folder, and puts nothing on the clipboard.
	/// </summary>
	private (CWikiCommand Command, CWikiTab Tab, ulong Since, bool Looking, bool ByMod)? _command;

	/// <summary>What a command waits to be drawn: a table, with the sort it asks for; a chart; a map's part and its step (-1 for the one shown).</summary>
	private CWikiTable? _commandTable;
	private (int Column, bool? Down)? _commandSort;
	private CWikiChart? _commandChart;
	private (object Part, int Step)? _commandMap;

	/// <summary>Whether the map about to be offered is the command's, taken for it and not offered in a menu.</summary>
	private bool _commandTaking;

	/// <summary>How long a command waits for its page to be made and drawn, and then for what it names to be drawn: thirty seconds, and ten.</summary>
	private const ulong CommandPageWaitMs = 30_000, CommandPartWaitMs = 10_000;

	/// <summary>
	/// A command's address followed - typed, or a link: read, its page opened where it is not the one shown, and run once
	/// that page is drawn (<see cref="AdvanceCommand"/>); what is wrong with it said on the bar. One a mod gave - handed over
	/// by its Lua, or a link in its text (<paramref name="byMod"/>) - is run only where the system has a save dialog to ask
	/// the player where (<see cref="CWikiCommands.Saving"/>): a mod may offer a saving, but never write a file, copy to the
	/// clipboard or start a video nobody chose.
	/// </summary>
	private void RunCommand(CWikiAddress address, bool byMod = false)
	{
		// A command is not a page: the box shows the page again.
		_address = Tab.Current.ToString();
		_found.Clear();
		DropCommand();
		if (CWikiCommands.Parse(address, _wiki.Words, out string? fault) is not { } command)
		{
			Toast(fault ?? "");
			GD.Print($"Wiki command not run: {fault}");
			return;
		}
		if (CWikiCommands.Saving(command, byMod, CWikiExport.HasDialog) == EWikiCommandSaving.Refused)
		{
			Toast(CWikiExport.ModRefusedText(_wiki.Words));
			GD.Print($"Wiki command of a mod's not run, nothing to ask the player where: {address}");
			return;
		}
		GD.Print(byMod ? $"Wiki command of a mod's: {address}" : $"Wiki command: {address}");
		if (command.Page is { } page && !page.Equals(Tab.Current))
		{
			Navigate(page, remember: true);
		}
		_command = (command, Tab, Time.GetTicksMsec(), false, byMod);
	}

	private void DropCommand()
	{
		_command = null;
		_commandTable = null;
		_commandSort = null;
		_commandChart = null;
		_commandMap = null;
		_commandTaking = false;
	}

	/// <summary>
	/// Once a frame, after the window's: the command run once its page is made and drawn in its tab, shown, and no hours run;
	/// then, for a table, a chart or a map, taken once it is drawn. One whose tab has left its page is dropped, unsaid; one
	/// that waits too long is given up, and the bar says so.
	/// </summary>
	private void AdvanceCommand()
	{
		if (_command is not { } running)
		{
			return;
		}
		(CWikiCommand command, CWikiTab tab, ulong since, bool looking, bool byMod) = running;
		CWikiWords w = _wiki.Words;
		if (!_tabs.Contains(tab) || command.Page is { } wanted && !tab.Current.Equals(wanted))
		{
			DropCommand();
			return;
		}
		ulong now = Time.GetTicksMsec();
		if (now - since > (looking ? CommandPartWaitMs : CommandPageWaitMs))
		{
			DropCommand();
			Toast(looking
				? w.Text("WIKI_CMD_NOT_DRAWN", "Not saved: what the command names was not drawn. Open the page, pause the game and try again.")
				// At the top speed hours run back to back, and a command waits for a moment none runs: the usual cause.
				: w.Text("WIKI_CMD_NO_WAIT", "Not saved: the command's page was not shown in time. Pause the game and try again."));
			return;
		}
		if (looking || _gameBusy())
		{
			return;
		}
		CWikiPage? page = null;
		if (command.Page is not null)
		{
			if (!ReferenceEquals(tab, Tab) || !_shown || tab.Stale || tab.DrawnFrames < 2)
			{
				return;
			}
			if (tab.Page is null)
			{
				DropCommand();
				Toast(tab.Message);
				return;
			}
			page = tab.Page;
		}
		string? fault = null;
		switch (command.Name)
		{
			case "page":
				if (command.Value("as") == "png")
				{
					Export.AskPicture(page!, MadeOn(tab), byMod);
				}
				else
				{
					Export.SavePage(page!, MadeOn(tab), byMod);
				}
				break;
			case "card":
				fault = Card(page!, command.Value("style") ?? CWikiCommands.Card, byMod);
				break;
			case "video":
				fault = Video.Command(page, command, byMod);
				break;
			case "table":
				if (CWikiCommandParts.Table(page!, command, w, out fault) is { } table)
				{
					OpenFolds(page!, table.Folds);
					_commandTable = table.Table;
					_commandSort = table.Sort is { } column ? (column, table.Down) : null;
					_command = running with { Since = now, Looking = true };
					return;
				}
				break;
			case "chart":
				if (CWikiCommandParts.Chart(page!, command, w, out fault) is { } chart)
				{
					OpenFolds(page!, chart.Folds);
					_commandChart = chart.Chart;
					_command = running with { Since = now, Looking = true };
					return;
				}
				break;
			case "map":
				if (CWikiCommandParts.Map(page!, command, w, out fault) is { } map)
				{
					OpenFolds(page!, map.Folds);
					// A slider or a switch stepped to the step asked, and stopped: drawn at it, taken at it.
					if (map.Part is CWikiMapScene scene && map.Step is { } step)
					{
						_sliders.GetValue(scene, _ => new((0, false, 0))).Value = (step, false, 0);
					}
					_commandMap = (map.Part, map.Step ?? -1);
					_command = running with { Since = now, Looking = true };
					return;
				}
				break;
		}
		DropCommand();
		if (fault is not null)
		{
			Toast(fault);
			GD.Print($"Wiki command not run: {fault}");
		}
	}

	/// <summary>A card, one without pictures or a war's squares, as the Share menu makes them; what is wrong, or null.</summary>
	private string? Card(CWikiPage page, string style, bool byMod)
	{
		CWikiWords w = _wiki.Words;
		if (style == CWikiCommands.Squares)
		{
			if (page.Squares is not { } squares)
			{
				return w.Text("WIKI_CMD_NO_SQUARES", "Only a war's page has its squares.");
			}
			// The squares go to the clipboard with no dialog to answer: never for a mod.
			if (byMod)
			{
				return CWikiExport.ModRefusedText(w);
			}
			DisplayServer.ClipboardSet(squares);
			Toast(w.Text("WIKI_SQUARES_COPIED", "Copied the war in squares"));
			return null;
		}
		if (!CWikiCard.Has(page))
		{
			return w.Text("WIKI_CARD_NONE", "This page has no infobox to make a card of");
		}
		if (_cardWanted is not null || _cardPainter?.Busy == true)
		{
			return w.Text("WIKI_CMD_CARD_BUSY", "A card is being made: try again in a moment.");
		}
		_cardWanted = (page, MadeOn(Tab), style == CWikiCommands.NoPictures, byMod, false);
		return null;
	}

	/// <summary>The folds a part stands in opened, the outermost first, as find opens them to reach what it found.</summary>
	private void OpenFolds(CWikiPage page, List<CWikiFold> folds)
	{
		_drawing = page;
		foreach (CWikiFold fold in folds)
		{
			string key = PartKey(fold);
			if (fold.Open == Expanded(key))
			{
				Flip(key);
			}
		}
		_drawing = null;
	}

	/// <summary>
	/// Whether the map about to be offered at its draw - its part and the step or frame drawn - is the one a command waits
	/// for: then it is taken for the command (<see cref="OfferMap"/>), not offered.
	/// </summary>
	private bool MapCommanded(object part, int step)
	{
		if (_carding || _commandMap is not { } wanted || !ReferenceEquals(wanted.Part, part) || wanted.Step >= 0 && wanted.Step != step)
		{
			return false;
		}
		_commandMap = null;
		_commandTaking = true;
		return true;
	}

	/// <summary>A chart or a map taken for a command: asked for as "as PNG" asks for it, under the name it gives.</summary>
	private void TakeCommanded(SharedPicture picture)
	{
		_commandTaking = false;
		bool byMod = _command?.ByMod == true;
		DropCommand();
		if (Tab.Stale || Tab.Page is not { } page)
		{
			return;
		}
		if (_pictureWanted is not null)
		{
			Toast(_wiki.Words.Text("WIKI_CMD_PICTURE_BUSY", "A picture is being made: try again in a moment."));
			return;
		}
		_pictureWanted = (picture, PictureStem(page, picture), byMod);
	}

	/// <summary>
	/// The sort a command asks of the table being drawn, kept as a click on its heading keeps it - the way a first click
	/// sorts where it names none - once; and whether the table is the command's.
	/// </summary>
	private bool TableCommanded(CWikiTable table, string sortKey)
	{
		if (_carding || !ReferenceEquals(table, _commandTable))
		{
			return false;
		}
		if (_commandSort is { } sort)
		{
			Tab.Sorted[sortKey] = (sort.Column, sort.Down ?? table.Columns[sort.Column].Figure);
			_commandSort = null;
		}
		return true;
	}

	/// <summary>The command's table saved, drawn with its rows in the order shown: as "as CSV" saves it.</summary>
	private void TakeCommandedTable(CWikiPage page, CWikiTable table, int[] order)
	{
		bool byMod = _command?.ByMod == true;
		DropCommand();
		SaveTableCsv(page, table, order, MadeOn(Tab), byMod);
	}

	/// <summary>
	/// A command's link under the mouse: what it does, for it opens no page to preview - as a click would run it here, a
	/// mod's (<paramref name="byMod"/>) or the player's, with the save dialog or without (<see cref="CWikiCommands.Saving"/>);
	/// one that cannot be read, what is wrong with it, as a click would say.
	/// </summary>
	private void CommandPreview(CWikiAddress address, bool byMod)
	{
		CWikiWords w = _wiki.Words;
		ImGui.BeginTooltip();
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 340 * Em);
		ImGui.TextUnformatted(CWikiCommands.Parse(address, w, out string? fault) is { } command
			? CWikiCommands.SavingText(CWikiCommands.Saving(command, byMod, CWikiExport.HasDialog), w)
			: fault ?? "");
		Coloured(Muted, address.ToString());
		ImGui.PopTextWrapPos();
		ImGui.EndTooltip();
	}
}
