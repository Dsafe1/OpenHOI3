using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Commands;

namespace OpenHOI3.Screens;

/// <summary>
/// The dialog an offer to the player opens from its icon: <c>eu3dialog.gui</c>'s <c>DefaultDialog</c>,
/// centred where its file puts it, the proposer's flag on the left and the player's on the right, the
/// kind's title and the offer's text, and Accept and Decline, each posting the answer. Accept's Enter is
/// taken away; Decline keeps Escape. Every frame it declines once its time is up. Any number may be open,
/// one over another. *Ours*: where a mod declares <see cref="PopupName"/> it is that, a popup in a pile as the events' are, with
/// the top bar in use, and both keys answer the one on top (<see cref="COfferKeys"/>).
/// See <c>docs/mechanics/agreements.md</c>, section 10.
/// </summary>
public sealed partial class COfferAskDialog : Control, Ui.IUiDeckHolder
{
	public const string WindowName = "DefaultDialog";

	/// <summary>The window of a mod's that an offer is put to the player in, in the original's dialog's place.</summary>
	public const string PopupName = "openhoi_offer";

	public static bool IsPopup(CGuiContext context) => context.Types.FindWindow(PopupName) is not null;

	/// <summary>What Enter or Escape is to this offer now; null for the original's dialog, whose buttons hear their keys as any do.</summary>
	public Func<EOfferKey>? Key { get; set; }

	/// <summary>Answered: by the player's hand, or because its time was up.</summary>
	public event Action<bool>? Answered;

	/// <summary>Up and waiting for its answer.</summary>
	public bool IsUp => !_answered && !IsQueuedForDeletion() && Window is { } window && window.IsVisibleInTree();

	/// <summary>Taken out of the pile, to stand beside it.</summary>
	public bool IsApart => Window?.OwnSurface?.Apart == true;

	/// <summary>Whether another window lies over one of its two buttons, or an event or a report is in front of it at all.</summary>
	public bool IsCovered => Window?.OwnSurface is { } surface && (surface.UnderAnotherDeck || Covers(surface, "AgreeButton") || Covers(surface, "DeclineButton"));

	private bool Covers(Ui.CUiSurface surface, string button) =>
		Window?.TryFindButton(button) is { } found && found.IsVisibleInTree() && surface.LiesUnder(found.GetGlobalRect().GetCenter());

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private COffer _offer = null!;

	public CGuiWindow? Window { get; private set; }

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, COffer offer)
	{
		_context = context;
		_simulation = simulation;
		_offer = offer;
	}

	public override void _Ready()
	{
		Name = WindowName;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		bool popup = Key is not null;
		Window = CGuiWindow.Create(_context, popup ? PopupName : WindowName);
		if (Window is null)
		{
			return;
		}
		// Where a mod gives the dialog a motion it is readied hidden and shown once filled, so its way in plays
		// (frontendlook.md, section 8).
		if (Window.HasMotion)
		{
			Window.ShowQuietly(false);
		}
		CGuiWindow.PutUp(this, Window);
		Func<string, string> localise = _context.Localisation.Localise;
		CGameState state = _simulation.State;
		if (state.Country(_offer.Actor) is { } proposer)
		{
			Window.TryFindIcon("LeftShield")?.SetCountry(proposer);
		}
		if (state.Country(_offer.Recipient) is { } player)
		{
			Window.TryFindIcon("RightShield")?.SetCountry(player);
		}
		if (popup)
		{
			// The title alone says what is offered and not by whom, which a popup under others has to say by itself.
			Window.Publish("from", COfferAskText.Name(state, _offer.Actor));
			Window.KeepsEscape = () => Key?.Invoke() is EOfferKey.Answers or EOfferKey.Held;
		}
		if (Window.FindTextBox("Title") is { } title)
		{
			title.Text = COfferAskText.Title(localise, _offer);
		}
		if (Window.FindTextBox("Description") is { } description)
		{
			description.Text = COfferAskText.Description(localise, state, _offer);
		}
		if (Window.FindButton("AgreeButton") is { } agree)
		{
			agree.SetText(localise("ACCEPT"));
			if (popup)
			{
				agree.HearsKey = Hears;
			}
			else
			{
				agree.ClearShortcut();
			}
			agree.Pressed += () => Answer(EOfferStage.Accepted);
		}
		if (Window.FindButton("DeclineButton") is { } decline)
		{
			decline.SetText(localise("DECLINE"));
			decline.HearsKey = popup ? Hears : null;
			decline.Pressed += () => Answer(EOfferStage.Declined);
		}
		if (Window.HasMotion)
		{
			Window.Visible = true;
		}
	}

	public override void _Process(double delta)
	{
		if (_answered)
		{
			return;
		}
		if (!COfferAskText.StaysOpen(_simulation.State, _offer))
		{
			Answer(EOfferStage.Declined, byHand: false);
		}
	}

	/// <summary>A press of a key answers, one held down does not go on answering.</summary>
	private bool Hears(InputEventKey key) => !key.Echo && Key?.Invoke() == EOfferKey.Answers;

	/// <summary>What its buttons left of their two keys while it is on top - one held down, or pressed in the moment it came there - is nobody's.</summary>
	public override void _UnhandledKeyInput(InputEvent @event)
	{
		if (@event is InputEventKey { Pressed: true, Keycode: Godot.Key.Enter or Godot.Key.KpEnter or Godot.Key.Escape }
			&& Key?.Invoke() is EOfferKey.Answers or EOfferKey.Held)
		{
			GetViewport().SetInputAsHandled();
		}
	}

	/// <summary>With its whole pile, which the player is asked of first and told what it does: declined.</summary>
	public bool MayClose => !_answered;

	public void CloseWithDeck() => Answer(EOfferStage.Declined, withDeck: true);

	/// <summary>The answer posted, nothing tested, and the dialog gone.</summary>
	private bool _answered;

	private void Answer(EOfferStage stage, bool byHand = true, bool withDeck = false)
	{
		if (_answered || IsQueuedForDeletion())
		{
			return;
		}
		_answered = true;
		Answered?.Invoke(byHand);
		_simulation.Post(new COfferCommand(_offer with { Stage = stage }));
		// A mod's declared window goes its own way out, and this once it has (uilanguage.md, section 14).
		if (Window is { IsDeclared: true } declared)
		{
			CGuiWindow.FreeGoing(this, declared, withDeck);
			return;
		}
		// Hidden first where a mod gives it a way out, and gone once that has played.
		if (Window is { HasMotion: true, Visible: true } window && IsInsideTree())
		{
			window.Visible = false;
			CGuiWindow.FreeAfter(this, window.MotionOut + 0.05f);
			return;
		}
		QueueFree();
	}
}
