using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Ui;

namespace OpenHOI3.Screens;

/// <summary>
/// What the offers open as popups stand before: **one veil for all of them, over everything but the top bar**. *Ours*, for a mod
/// whose popup says <c>veil = { covers = under_bar }</c> (<c>docs/mechanics/uilanguage.md</c>, section 16). Nothing is cut out of the
/// veil: while it is up the top bar itself, and what hangs from it, is put over it in the interface's order - so its edge is
/// whatever a theme draws, and it is read and pressed as ever - and put back once the veil has gone. The popups' own place,
/// <see cref="Popups"/>, is over both. It reads nothing of the game and eases on while hours run.
/// </summary>
public sealed partial class COfferStage : Control
{
	/// <summary>Seconds it takes to come in and to go.</summary>
	private const float InTime = 0.2f;
	private const float OutTime = 0.16f;

	private readonly CUiVeil _veil = new();
	private readonly List<Node> _before = new();
	private readonly List<Node> _over = new();

	/// <summary>Where each node put over the veil stood: just after which other, in the order they stood in.</summary>
	private readonly List<(Node Node, Node? After)> _stood = new();

	private (double Blur, double Dark, Color Into) _look;
	private bool _wanted;
	private float _amount;

	/// <summary>Where the popups stand, the session puts it just over this.</summary>
	public Control Popups { get; } = new() { Name = "OfferPopups", MouseFilter = MouseFilterEnum.Ignore };

	/// <summary>Where the question of closing them all stands: over the veil, which lies over the popups meanwhile.</summary>
	public Control Question { get; } = new() { Name = "OfferQuestion", MouseFilter = MouseFilterEnum.Ignore };

	private Func<bool>? _asks;

	/// <summary>Whether that question is open: Enter and Escape are its own.</summary>
	public bool IsAsking => _asks is not null;

	/// <summary>
	/// The question put up, until it is answered: **the same veil goes over the popups and an event's window**, so that all but the top
	/// bar is blurred, once. The bar is in use as it is under the popups.
	/// </summary>
	public void Ask(Func<bool> open)
	{
		_asks = open;
		Rest();
		Raise();
		SetProcess(true);
	}

	/// <summary>The popups and their question seen, or out of the way of a screen.</summary>
	public bool Shown
	{
		get => Popups.Visible;
		set
		{
			Popups.Visible = value;
			Question.Visible = value;
		}
	}

	/// <summary>Told as the veil is asked for and as it is let go: what of the bar's window hangs over the map may go with the rest.</summary>
	public Action<bool>? Veiled { get; set; }

	/// <summary>Whether the top bar stands over the veil now.</summary>
	public bool IsRaised => _stood.Count > 0;

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <param name="bar">The top bar and what hangs from it: over the veil and under the popups.</param>
	/// <param name="over">What comes up over the popups: an event's window.</param>
	public void Setup(IEnumerable<Node> bar, IEnumerable<Node> over)
	{
		_before.AddRange(bar);
		_over.AddRange(over);
	}

	public override void _Ready()
	{
		Name = "OfferStage";
		MouseFilter = MouseFilterEnum.Ignore;
		ProcessMode = ProcessModeEnum.Always;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Popups.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Question.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(_veil);
		_veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Visible = false;
		SetProcess(false);
	}

	/// <summary>The veil asked for, as the popup on top declares it - the same again changes nothing - or let go.</summary>
	public void Want(CUiSurface? popup)
	{
		if (popup?.VeilUnderBar is not { } look)
		{
			if (_wanted && !IsAsking)                         // a question asked of offers that lapse under it keeps the veil till it is answered
			{
				_wanted = false;
				Veiled?.Invoke(false);
				SetProcess(true);
			}
			return;
		}
		if (look != _look)
		{
			_look = look;
			_veil.Take("screen", look.Blur, look.Dark, look.Into);
		}
		_veil.SetPixelScale(popup.PixelScale());
		if (!_wanted)
		{
			_wanted = true;
			Veiled?.Invoke(true);
			Raise();
			SetProcess(true);
		}
	}

	/// <summary>Gone at once, as a screen opens over the popups.</summary>
	public void Drop()
	{
		if (_wanted)
		{
			_wanted = false;
			Veiled?.Invoke(false);
		}
		_amount = 0f;
		Settle();
	}

	/// <summary>Something done to the interface's order as it is without the veil: the bar put back for it, and over the veil again.</summary>
	public void AtRest(Action change)
	{
		bool raised = IsRaised;
		Rest();
		change();
		if (raised)
		{
			Raise();
		}
	}

	public override void _Process(double delta)
	{
		if (_asks?.Invoke() == false)
		{
			_asks = null;
			bool raised = IsRaised;
			Rest();
			if (raised)
			{
				Raise();
			}
		}
		float step = !CInterfaceMotion.Animations ? 1f : (float)CInterfaceMotion.Step(delta) / (_wanted ? InTime : OutTime);
		_amount = Mathf.Clamp(_amount + (_wanted ? step : -step), 0f, 1f);
		Settle();
	}

	private void Settle()
	{
		_veil.Modulate = new Color(1f, 1f, 1f, 1f - (1f - _amount) * (1f - _amount));
		// While it goes it takes nothing: what was under it is the player's again.
		_veil.MouseFilter = _wanted ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
		if (_amount <= 0f && !_wanted)
		{
			Rest();
			Visible = false;
		}
		SetProcess(IsAsking || _amount != (_wanted ? 1f : 0f));
	}

	private void Raise()
	{
		if (IsRaised || GetParent() is not { } layer)
		{
			return;
		}
		Visible = true;
		var moving = new List<Node>();
		foreach (Node node in layer.GetChildren())
		{
			if (_before.Contains(node) || _over.Contains(node))
			{
				moving.Add(node);
			}
		}
		foreach (Node node in moving)
		{
			_stood.Add((node, node.GetIndex() is > 0 and var at ? layer.GetChild(at - 1) : null));
		}
		Node last = this;
		foreach (Node node in moving)
		{
			if (_before.Contains(node))
			{
				After(layer, node, last);
				last = node;
			}
		}
		// The popups, and an event's window over them; both under the veil while the question stands over it.
		Node bar = last;
		if (!IsAsking)
		{
			After(layer, Popups, bar);
		}
		else if (Popups.GetIndex() > GetIndex())
		{
			layer.MoveChild(Popups, GetIndex());                // in the veil's place, which goes one up
		}
		last = Popups;
		foreach (Node node in moving)
		{
			if (_over.Contains(node))
			{
				After(layer, node, last);
				last = node;
			}
		}
		After(layer, Question, IsAsking ? bar : last);
	}

	private void Rest()
	{
		if (GetParent() is { } layer)
		{
			// In the order they stood in, so that one that stood after another finds it there again.
			foreach ((Node node, Node? after) in _stood)
			{
				if (!IsInstanceValid(node) || node.GetParent() != layer)
				{
					continue;
				}
				if (after is null)
				{
					layer.MoveChild(node, 0);
				}
				else if (IsInstanceValid(after) && after.GetParent() == layer)
				{
					After(layer, node, after);
				}
			}
		}
		_stood.Clear();
	}

	private static void After(Node layer, Node node, Node other)
	{
		int at = other.GetIndex();
		layer.MoveChild(node, node.GetIndex() < at ? at : at + 1);
	}
}
