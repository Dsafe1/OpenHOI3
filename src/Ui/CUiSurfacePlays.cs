using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>Of a declared window's surface (<see cref="CUiSurface"/>), the nodes' own animations and the window's sounds (sections 14 and 9.5).</summary>
public partial class CUiSurface
{
	/// <summary>The nodes with an animation of their own.</summary>
	private readonly List<CUiTreeNode> _animated = new();

	/// <summary>Each node that came to be there - the window first laid out, or a variant that has it - begins its <c>on = shown</c>.</summary>
	private void PlayShown(double now)
	{
		foreach (CUiTreeNode node in _animated)
		{
			CUiNodeLife life = LifeOf(node.Id);
			// Laid out while it is hidden - a switch of look caught up with - it has not come: it does as it is seen (ShownAgain).
			bool there = _layout.Boxes.ContainsKey(node.Id) && (IsVisibleInTree() || !IsInsideTree());
			Hold(node, life);
			if (there && !life.There && !life.IsAway)
			{
				PlayOwn(node, "shown", now);
			}
			life.There = there;
		}
	}

	/// <summary>
	/// Seen again after it was hidden, or hidden: what a node plays as it is <c>shown</c> it plays each time its window is opened,
	/// begun in the frame it is, and nothing it ended at stays - but what is played out and back (<c>back = yes</c>), which is where
	/// what it is on has it: a node that is away is not shown, and does not come.
	/// </summary>
	private void ShownAgain()
	{
		bool seen = IsVisibleInTree();
		foreach (CUiTreeNode node in _animated)
		{
			CUiNodeLife life = LifeOf(node.Id);
			foreach (CUiHeldPlay held in life.Held ?? Array.Empty<CUiHeldPlay>())
			{
				bool holds = Holds(node, held);
				if (held.Clock.At(CUiAnimator.Now) != (holds ? held.Clock.Length : 0))
				{
					_repose = true;
				}
				held.Clock.Rest(holds);
			}
			if (!seen)
			{
				if (life.Play is { } played && CUiAnimationPlay.Stays(played.Spec))
				{
					life.Play = null;
					_repose = true;
				}
				life.There = false;
			}
			else if (!life.There && _layout.Boxes.ContainsKey(node.Id))
			{
				life.There = true;
				if (!life.IsAway)
				{
					PlayOwn(node, "shown", CUiAnimator.Now);
				}
				_client.Animator(this).Want(this);
			}
		}
		if (seen && _repose)
		{
			_repose = false;
			_rebuild = true;                                // whatever had gone is back where it is declared
			_client.Animator(this).Want(this);
		}
	}

	private bool _repose;

	/// <summary>The animations of a node that are played out and back (<c>back = yes</c>), read once, each resting where what it is on has it.</summary>
	private void Hold(CUiTreeNode node, CUiNodeLife life)
	{
		if (life.Held is not null)
		{
			return;
		}
		List<CUiHeldPlay> held = node.Props.Every("animate").Select(animation => CUiAnimationPlay.Read(animation, Look)).OfType<CUiAnimationPlay.Spec>()
			.Where(CUiAnimationPlay.GoesBack).Select(spec => new CUiHeldPlay(spec.Props.Text("on", "shown"), spec, Holds(node, spec.Props.Text("on", "shown")))).ToList();
		if (held.Count > 0)
		{
			life.Held = held;
			_active.Add(node.Id);
		}
	}

	/// <summary>Whether what such an animation is on holds now: a fact that is <c>yes</c>, or a state the node is in.</summary>
	private bool Holds(CUiTreeNode node, string on) =>
		string.Equals(FactOf(on), "yes", StringComparison.OrdinalIgnoreCase) || LifeOf(node.Id).States.Contains(on);

	private bool Holds(CUiTreeNode node, CUiHeldPlay held) => Holds(node, held.On);

	/// <summary>Each of those sent the way what it is on has it now, from where it stands.</summary>
	private void TurnHeld(CUiTreeNode node, double now)
	{
		if (!_life.TryGetValue(node.Id, out CUiNodeLife? life) || life.Held is null)
		{
			return;
		}
		foreach (CUiHeldPlay held in life.Held)
		{
			bool holds = Holds(node, held);
			if (holds == held.Clock.Out)
			{
				continue;
			}
			held.Clock.Turn(holds, now);
			_active.Add(node.Id);
			if (holds)
			{
				Sound(held.Spec);
			}
		}
	}

	/// <summary>
	/// Whether a node, or something it stands in, is on its way out by such an animation, or gone: neither the pointer nor the keyboard
	/// reaches it, and it makes no sound for them.
	/// </summary>
	private bool IsAway(CUiTreeNode node)
	{
		if (_animated.Count == 0)
		{
			return false;
		}
		for (CUiTreeNode? at = node; at is not null; at = at.Parent)
		{
			if (_life.TryGetValue(at.Id, out CUiNodeLife? life) && life.IsAway)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>A node's animation for what happened - <c>shown</c>, or a state it came into - begun, where it has one.</summary>
	private void PlayOwn(CUiTreeNode node, string on, double now)
	{
		foreach (CUiValue animation in node.Props.Every("animate"))
		{
			if (CUiAnimationPlay.Read(animation, Look) is not { } spec || !spec.Props.Text("on", "shown").Equals(on, StringComparison.OrdinalIgnoreCase)
				|| CUiAnimationPlay.GoesBack(spec))
			{
				continue;
			}
			if (node.IsElement && SeatOf(node) is { Bare: false } && spec.Props.Text("layer").Length == 0 && spec.Kind is "scale" or "turn")
			{
				_client.NotBuilt("animate own", "an element drawn by its own picture grown or turned: its style's layers are, the picture stands");
			}
			CUiNodeLife life = LifeOf(node.Id);
			if (CUiPulse.Of(spec, now, Look) is { Count: > 0 } pulses)
			{
				life.Pulses = pulses;
			}
			if (spec.Kind != "pulse")
			{
				life.Play = (spec with { Parts = spec.Parts.Where(part => part.Kind != "pulse").ToList() }, now);
			}
			_active.Add(node.Id);
			Sound(spec);
		}
	}

	// ---- its sounds -------------------------------------------------------------------------------------------------

	/// <summary>The sound an animation names, played as it begins; and the materials' clock started, where it <c>wakes</c> them.</summary>
	private void Sound(CUiAnimationPlay.Spec animation)
	{
		if (animation.Props.Text("wakes").Equals("yes", StringComparison.OrdinalIgnoreCase))
		{
			Materials.CUiShadeCompiler.Wake();
		}
		if (animation.Props.Get("sound") is not { } sound)
		{
			return;
		}
		Play(Look.SoundOf(sound), animation.Props.Get("volume") is { } volume ? (float)Look.NumberOf(volume) : 1f);
	}

	/// <summary>The mod's own files its animations and its keys play, read before any is first played.</summary>
	public void LoadSounds()
	{
		foreach (CUiProp prop in _declared.Props.All.Concat(_tree.Nodes.SelectMany(node => node.Props.All)))
		{
			foreach (CUiValue value in CUiValueWalk.Values(prop.Value))
			{
				if (value.Block?.Get("sound") is { Block: null } sound && Look.SoundOf(sound) is var file && IsFile(file))
				{
					_client.Context.Sounds?.LoadFile(file);
				}
			}
		}
		// And those of its styles, asked of them and not of a layout there may not be yet.
		foreach (CUiStyle style in _tree.Nodes.SelectMany(StyleChainOf).Distinct())
		{
			foreach (CUiProp heard in style.Props.Get("sound")?.Block?.All ?? CUiProps.Empty.All)
			{
				if (heard.Key != "volume" && Look.SoundOf(heard.Value) is var file && IsFile(file))
				{
					_client.Context.Sounds?.LoadFile(file);
				}
			}
		}
	}

	private static bool IsFile(string sound) => sound.Contains('/') || sound.Contains('.');
}
