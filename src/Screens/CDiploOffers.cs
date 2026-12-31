using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Screens;

/// <summary>
/// The bar of offers made to the player, under the top bar: <c>diplomessageicons_window</c> at
/// <c>diplomessageicon_start</c>, an icon for each offer - the kind's frame and the proposer's flag -
/// oldest on the left, 40 apart, as many as the bar's width holds; one more waits unseen. An icon blinks
/// from its 120th hour and declines its offer at its 168th, shown or not. A left click opens the offer's
/// dialog and takes the icon away; a right click declines the offer at once. See
/// <c>docs/mechanics/agreements.md</c>, section 10.
/// </summary>
public sealed partial class CDiploOffers : Control
{
	private const string BarName = "diplomessageicons_window";

	private const string IconWindowName = "diplomessageicon_entry_window";
	private const string StartName = "diplomessageicon_start";
	private const string OffsetName = "diplomessageicon_offset";

	private sealed class COfferIcon
	{
		public required COffer Offer { get; init; }
		public required long ShownAt { get; init; }
		public required CGuiWindow Window { get; init; }
		public CGuiButton? Button { get; init; }
	}

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountryTag _player;
	private CGuiWindow? _bar;
	private float _step = 40f;
	private double _clock;
	private readonly List<COfferIcon> _icons = new();

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountryTag player)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
	}

	public override void _Ready()
	{
		Name = "DiploOffers";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_bar = CGuiWindow.Create(_context, BarName);
		if (_bar is null)
		{
			return;
		}
		AddChild(_bar);
		CGuiPoint start = _context.Types.FindPosition(StartName)?.Position ?? default;
		_bar.MoveTo(new Vector2(start.X, start.Y));
		CGuiPoint offset = _context.Types.FindPosition(OffsetName)?.Position ?? default;
		var iconType = _context.Types.FindWindow(IconWindowName);
		_step = (iconType?.Size.X ?? 20) + offset.X;
		_simulation.State.OfferAsked += Heard;
	}

	public override void _ExitTree()
	{
		_simulation.State.OfferAsked -= Heard;
	}

	/// <summary>
	/// An offer made, heard where the game makes it - on the hours' thread while they run beside the frame - and put on
	/// the bar on this one once they are collected, the hour it was made at kept: it lapses a week after that.
	/// </summary>
	private void Heard(COffer offer)
	{
		long madeAt = _simulation.State.TotalHours;
		_simulation.OnMain(() => Asked(offer, madeAt));
	}

	/// <summary>An offer made to the player: a new icon at the end of the bar.</summary>
	private void Asked(COffer offer, long shownAt)
	{
		// A playback shows none: nobody is there to answer one (docs/replay.md, section 12).
		if (!_simulation.TakesCommands)
		{
			return;
		}
		if (_bar is null || offer.Recipient != _player || COfferAskText.Kind(offer) == 0
			|| CGuiWindow.CreateEntry(_context, IconWindowName) is not { } window)
		{
			return;
		}
		Func<string, string> localise = _context.Localisation.Localise;
		var icon = new COfferIcon { Offer = offer, ShownAt = shownAt, Window = window, Button = window.FindButton("diplomessageicon_button") };
		CTooltip Tooltip()
		{
			(string text, string delayed) = COfferAskText.IconTooltip(localise, _simulation.State, offer, shownAt);
			return new CTooltip { Text = text, Delayed = delayed };
		}
		if (icon.Button is { } button)
		{
			button.SetFrame(COfferAskText.Kind(offer));
			button.Tooltip = Tooltip;
			button.Pressed += () => Open(icon);
			button.RightPressed += () => Decline(icon);
		}
		if (window.FindTextBox("flag") is { } flag)
		{
			flag.Text = "@" + offer.Actor.Value;
			// The flag answers by itself, as the button does: it hangs below the button, over nothing.
			flag.Tooltip = Tooltip;
			// Taking the mouse for that, it hands the button the clicks that fall on the button.
			flag.GuiInput += input =>
			{
				if (input is InputEventMouseButton { Pressed: true } press && icon.Button is { } under
					&& under.GetGlobalRect().HasPoint(flag.GetGlobalTransform() * press.Position))
				{
					if (press.ButtonIndex == MouseButton.Left)
					{
						Open(icon);
						flag.AcceptEvent();
					}
					else if (press.ButtonIndex == MouseButton.Right)
					{
						Decline(icon);
						flag.AcceptEvent();
					}
				}
			};
		}
		// The ring drawn over the flag says nothing and takes no mouse: the flag under it answers.
		if (window.TryFindIcon("messageicon_bg_overlay") is { } overlay)
		{
			overlay.MouseFilter = MouseFilterEnum.Ignore;
		}
		_bar.AddChild(window);
		_icons.Add(icon);
		Layout();
		// Every new offer sounds, unless the sound is already playing (docs/mechanics/sound.md, section 7).
		_context.Sounds?.PlayUnlessPlaying(OfferSound);
	}

	/// <summary>What an offer's icon coming into the bar sounds.</summary>
	public const string OfferSound = "diplomaticoffer";

	/// <summary>Oldest on the left, a step apart, every icon whose place starts within the bar's width.</summary>
	private void Layout()
	{
		if (_bar is null)
		{
			return;
		}
		float x = 0f;
		float width = _bar.Size.X;
		int shown = 0;
		foreach (COfferIcon icon in _icons)
		{
			icon.Window.Visible = x <= width;
			shown += icon.Window.Visible ? 1 : 0;
			icon.Window.MoveTo(new Vector2(x, 0f));
			x += _step;
		}
		// Ours: a mod's look may say that more wait than the bar has room for (agreements.md, section 10).
		_bar.Publish("shown", shown.ToString(System.Globalization.CultureInfo.InvariantCulture));
		_bar.Publish("waiting", (_icons.Count - shown).ToString(System.Globalization.CultureInfo.InvariantCulture));
	}

	/// <summary>Every frame: an icon blinking from its 120th hour, and one declining its offer at its 168th.</summary>
	public override void _Process(double delta)
	{
		_clock += CInterfaceMotion.Step(delta);
		Stand();
		KeyNow(Top());                                          // so that a key knows how long the one on top has been there
		long now = _simulation.State.TotalHours;
		foreach (COfferIcon icon in _icons.ToArray())
		{
			if (COfferAskText.Lapsed(icon.ShownAt, now))
			{
				Decline(icon);
				continue;
			}
			bool blinks = COfferAskText.Blinks(icon.ShownAt, now);
			if (icon.Window.IsDeclared)
			{
				if (icon.Button is { } declared)
				{
					declared.Urgent = blinks;               // its style shows it (uilanguage.md, section 9.3)
				}
			}
			else if (icon.Button is { } button)
			{
				button.Modulate = new Color(1f, 1f, 1f, blinks && CInterfaceMotion.Animations ? COfferAskText.BlinkAlpha(_clock) : 1f);
			}
		}
	}

	/// <summary>Where the popups stand and the one veil under them all. The session puts it in place; without one they stand here.</summary>
	public COfferStage? Stage { get; set; }

	/// <summary>Told as a popup opens, before it is up.</summary>
	public Action? Opening { get; set; }

	/// <summary>The country screen, or what else of a screen's kind is open now; null for none.</summary>
	public Func<object?>? ScreenNow { get; set; }

	/// <summary>Whether Enter and Escape are something else's altogether: the game's menu is up.</summary>
	public Func<bool>? KeysElsewhere { get; set; }

	/// <summary>The screen the popups came up over, which stays under them; one opened after is looked at without them (<see cref="Stand"/>).</summary>
	private object? _screenUnder;

	/// <summary>The offers open as popups, for a mod that declares one, and whom Enter and Escape answer among them.</summary>
	private readonly List<COfferAskDialog> _open = new();
	private readonly COfferKeys _keys = new();

	private void Open(COfferIcon icon)
	{
		Remove(icon);
		var dialog = new COfferAskDialog();
		dialog.Setup(_context, _simulation, icon.Offer);
		if (!COfferAskDialog.IsPopup(_context))
		{
			AddChild(dialog);
			return;
		}
		dialog.Key = () => IsTyping ? EOfferKey.GoesOn : Top() is var top && KeyNow(top) is var key && top == dialog ? key : EOfferKey.GoesOn;
		dialog.Answered += byHand =>
		{
			_open.Remove(dialog);
			if (byHand)
			{
				_keys.Answered(dialog);
			}
		};
		_open.Add(dialog);
		_screenUnder = ScreenNow?.Invoke();
		if (Stage is { } stage)
		{
			Opening?.Invoke();
			stage.Shown = true;
			stage.Popups.AddChild(dialog);
			Stand();
		}
		else
		{
			AddChild(dialog);
		}
	}

	/// <summary>
	/// The veil under the popups for as long as one waits, and not while a screen opened since is up: that was asked for to be
	/// looked at, so the popups are out of its way until it is shut.
	/// </summary>
	private void Stand()
	{
		if (Stage is not { } stage)
		{
			return;
		}
		object? screen = ScreenNow?.Invoke();
		bool aside = screen is not null && !ReferenceEquals(screen, _screenUnder);
		if (screen is null)
		{
			_screenUnder = null;
		}
		if (aside)
		{
			if (stage.Shown)
			{
				stage.Shown = false;
				stage.Drop();
			}
			return;
		}
		stage.Shown = true;
		stage.Want(Top()?.Window?.OwnSurface);
	}

	/// <summary>Whether something is typed into or asked, whose Enter and Escape they are.</summary>
	private bool IsTyping => Stage?.IsAsking == true || KeysElsewhere?.Invoke() == true || _context.KeyboardFocus is { HasKeyboard: true } || _context.TypingElsewhere?.Invoke() == true;

	private EOfferKey KeyNow(COfferAskDialog? top) => _keys.Of(top, top?.IsCovered == true, Time.GetTicksUsec() / 1_000_000.0);

	/// <summary>The open offer on top: the pile's last drawn, and only once the pile is empty the last drawn of those taken out to stand beside it.</summary>
	private COfferAskDialog? Top()
	{
		COfferAskDialog? top = null;
		foreach (COfferAskDialog dialog in _open)
		{
			if (IsInstanceValid(dialog) && dialog.IsUp && (top is null || (dialog.IsApart == top.IsApart ? dialog.IsGreaterThan(top) : top.IsApart)))
			{
				top = dialog;
			}
		}
		return top;
	}

	private void Decline(COfferIcon icon)
	{
		Remove(icon);
		_simulation.Post(new COfferCommand(icon.Offer with { Stage = EOfferStage.Declined }));
	}

	private void Remove(COfferIcon icon)
	{
		if (!_icons.Remove(icon))
		{
			return;
		}
		icon.Window.QueueFree();
		Layout();
	}
}
