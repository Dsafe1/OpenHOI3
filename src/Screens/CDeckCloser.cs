using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Events;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Ui;

namespace OpenHOI3.Screens;

/// <summary>
/// Closes a whole deck of events or messages once the player has said yes to it, in the game's own yes-or-no dialog: *ours*, for a mod
/// that declares the key (<c>docs/mechanics/uilanguage.md</c>, section 11.8). Those that were in the deck as he was asked go, all in
/// one frame, and what came since stays: he was not asked of it.
/// </summary>
public sealed partial class CDeckCloser : Control
{
	private CGuiContext _context = null!;
	private CConfirmDialog? _dialog;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context)
	{
		_context = context;
	}

	public override void _Ready()
	{
		Name = "DeckCloser";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_context.CloseDeck = Ask;
	}

	public override void _ExitTree()
	{
		// The interface's context outlives a game, and this does not.
		if (_context.CloseDeck == Ask)
		{
			_context.CloseDeck = null;
		}
	}

	/// <summary>The place a pile's question stands in where it has a veil of its own up, the offers'; null for any other pile.</summary>
	public Func<IReadOnlyList<IUiDeckHolder>, COfferStage?>? StageOf { get; set; }

	private void Ask(string deck, IReadOnlyList<IUiDeckHolder> cards)
	{
		List<IUiDeckHolder> closing = cards.Where(card => card.MayClose).ToList();
		if (closing.Count == 0 || _dialog is { IsOpen: true })
		{
			return;
		}
		var asked = new CDeckClosing(deck, closing.Count, cards.Count - closing.Count);
		Func<string, string> localise = _context.Localisation.Localise;
		COfferStage? stage = StageOf?.Invoke(cards);
		_dialog = CConfirmDialog.Open(stage is null ? this : stage.Question, _context, "DefaultConfirm", asked.Head(localise), asked.Question(localise),
			new CDialogSubject(asked.Asks), overVeil: stage is not null);
		if (_dialog is { } put)
		{
			stage?.Ask(() => put.IsOpen);
		}
		if (_dialog is not null)
		{
			_dialog.Agreed += () => Close(closing);
		}
	}

	private static void Close(List<IUiDeckHolder> cards)
	{
		foreach (IUiDeckHolder card in cards)
		{
			if (card is Node node && IsInstanceValid(node) && node.IsInsideTree() && !node.IsQueuedForDeletion())
			{
				card.CloseWithDeck();
			}
		}
	}
}
