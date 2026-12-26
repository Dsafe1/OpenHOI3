using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Groups;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The <c>lean</c> and the <c>sway</c> groups of a declared window (<c>docs/mechanics/uilanguage.md</c>, section 15.3): a leaning
/// one's plane made, sized and leant - with what is in it, elements too - and either moved as the map's camera is, without
/// anything laid out or painted for it.
/// </summary>
public partial class CUiSurface
{
	/// <summary>The tree's groups that lean or sway: those of the tree on screen, taken again with it.</summary>
	private readonly List<CUiTreeNode> _groups = new();

	/// <summary>The nodes a style may stand up off a leaning plane, and the group each is in.</summary>
	private readonly List<(CUiTreeNode Node, CUiTreeNode Group)> _raisers = new();

	/// <summary>Kept as the tree is taken: a node in a <c>lean</c> group one of whose faces is <c>raise</c>d.</summary>
	private void FindRaiser(CUiTreeNode node)
	{
		for (CUiTreeNode? at = node.Parent; at is not null; at = at.Parent)
		{
			if (IsLean(at))
			{
				if (StyleChainOf(node).Any(style => style.Props.Has("raise") || style.States.Any(block => block.Props.Has("raise"))))
				{
					_raisers.Add((node, at));
				}
				return;
			}
		}
	}

	/// <summary>Every plate that stands up now as far as its face has it, and those that lie down again let go.</summary>
	private void RaisePlates()
	{
		if (_raisers.Count == 0)
		{
			return;
		}
		foreach ((CUiTreeNode node, CUiTreeNode group) in _raisers)
		{
			if (!_layout.Boxes.TryGetValue(node.Id, out CUiBox? box) || !_life.TryGetValue(group.Id, out CUiNodeLife? life) || life.Lean is not { } pane
				|| (LiveStyle(node.Id) ?? _layout.Styles.GetValueOrDefault(node.Id)) is not { Raise: > 0.001 } style)
			{
				continue;
			}
			double Figure(string key, double without) => group.Props.Get(key) is { } value ? Look.NumberOf(value) : without;
			Color Tone(string key) => group.Props.Get(key) is { } value && Look.ColourOf(value) is var tone
				? new Color((float)tone.R, (float)tone.G, (float)tone.B, (float)tone.A) : Colors.Transparent;
			pane.Raise(node.Id, new CUiRaise(new CUiLean(box.Rect, 0, "bottom", 1), box.Rect, style.Raise)
			{
				By = Figure("raise_by", 18), Turn = Figure("raise_turn", 0.5), Near = Figure("raise_near", 0.05),
			}, style.Shape, Tone("raise_edge"), Tone("raise_lip"));
		}
		foreach (CUiTreeNode group in _groups)
		{
			if (_life.TryGetValue(group.Id, out CUiNodeLife? life) && life.Lean is { } pane)
			{
				pane.Raised();
			}
		}
	}

	/// <summary>How the front end's scene stands now, in the window's own coordinates (a <c>with_scene</c> group's).</summary>
	private Transform2D ScenePose()
	{
		Transform2D own = GetGlobalTransformWithCanvas();
		return own.AffineInverse() * CUiFrontScene.Pose * own;
	}

	private static bool IsLean(CUiTreeNode node) => node.Kind.Name == "group" && node.Props.Text("effect") == "lean";

	/// <summary>The plane a node stands on; null for one on the window itself.</summary>
	private CUiLeanPane? LeanOver(CUiTreeNode node)
	{
		for (CUiTreeNode? at = node.Parent; at is not null; at = at.Parent)
		{
			if (IsLean(at))
			{
				return LifeOf(at.Id).Lean;
			}
		}
		return null;
	}

	/// <summary>A group's plane, made where it stands in the window as its first element is put there, or as it is first laid out.</summary>
	private CUiLeanPane LeanOf(CUiTreeNode node, CUiBox box, Control? first)
	{
		CUiNodeLife life = LifeOf(node.Id);
		if (life.Lean is null)
		{
			if (_keptLeans.Remove(KeyOfLean(node), out CUiLeanPane? kept))
			{
				life.Lean = kept;
				CoverLean(node, box, kept);
				return kept;
			}
			life.Lean = new CUiLeanPane(this);
			(Control into, _) = StandsIn(node, null);
			into.AddChild(life.Lean);
			if (first is not null && first.GetParent() == into)
			{
				into.MoveChild(life.Lean, first.GetIndex());
			}
			UnderLaterWindows(life.Lean, node);
			CoverLean(node, box, life.Lean);
		}
		return life.Lean;
	}

	private void CoverLean(CUiTreeNode node, CUiBox box, CUiLeanPane pane)
	{
		pane.Face.Group = node.Id;
		if (CUiLean.Of(node, box.Rect, Look) is { } lean)
		{
			pane.Cover(new Vector2((float)_root.W, (float)_root.H), lean, PixelScale());
		}
	}

	private void LayGroups()
	{
		foreach (CUiTreeNode node in _groups)
		{
			if (!IsLean(node))
			{
				continue;
			}
			if (!_layout.Boxes.TryGetValue(node.Id, out CUiBox? box))
			{
				if (_life.TryGetValue(node.Id, out CUiNodeLife? gone) && gone.Lean is { } unseen)
				{
					unseen.Visible = false;
				}
				continue;
			}
			CUiLeanPane pane = LeanOf(node, box, null);
			pane.Visible = true;
			CoverLean(node, box, pane);
		}
		FollowCamera();
	}

	/// <summary>Whether anything of a group's takes the pointer at a point of its flat plane, a part of the mod's or an element.</summary>
	internal bool HasAt(int group, Vector2 point) => !Buried && _hits?.Within(group, point.X, point.Y) is not null;

	/// <summary>Told of the camera while it has such a group.</summary>
	private void FollowCamera()
	{
		if (_groups.Count > 0 && IsInsideTree())
		{
			_client.SwayClockIn(this).Tell(this);
		}
	}

	/// <summary>
	/// The planes of a window being restyled, by which of its groups each is of: a group is the same one under another look, so what
	/// stands in it stays there and is not taken out of the renderer's tree and put back.
	/// </summary>
	private readonly Dictionary<string, CUiLeanPane> _keptLeans = new();

	private string KeyOfLean(CUiTreeNode group)
	{
		int nth = 0;
		foreach (CUiTreeNode node in _groups)
		{
			if (node == group)
			{
				break;
			}
			nth += IsLean(node) && node.Window == group.Window ? 1 : 0;
		}
		return $"{group.Window}/{nth}";
	}

	/// <summary>The planes put by before the window's tree is taken again. What was painted on them is painted afresh on the ones it then has.</summary>
	private void KeepLeans()
	{
		foreach (CUiTreeNode node in _groups)
		{
			if (_life.TryGetValue(node.Id, out CUiNodeLife? life) && life.Lean is { } pane && _keptLeans.TryAdd(KeyOfLean(node), pane))
			{
				life.Lean = null;
				_painter?.Free();
				_repaint = true;
			}
		}
	}

	/// <summary>Whatever plane the window no longer has let go, its elements back in what they stood in as they were made.</summary>
	private void LetGoLeans()
	{
		foreach (CUiLeanPane pane in _keptLeans.Values)
		{
			foreach (Node child in pane.Content.GetChildren())
			{
				if (child is Control control && _seatOf.TryGetValue(control, out CUiSeat? seat) && seat.Home is { } home && IsInstanceValid(home))
				{
					control.Reparent(home, false);
				}
				else if (child is CUiRail)
				{
					child.Reparent(_window, false);         // a list's, which goes with its list
				}
			}
			pane.QueueFree();
		}
		_keptLeans.Clear();
	}

	/// <summary>The map's camera is felt otherwise: each plane leant, each group moved.</summary>
	internal void Swayed()
	{
		if (_layout is null || _stale)
		{
			return;
		}
		PoseGroups();
		_painter?.Sway();
		SwayElements();
	}

	private Vector2 SwayOf(int node)
	{
		if (_client.SwayClock?.Sway is not { } sway || (sway.X == 0 && sway.Y == 0) || _tree.Nodes[node].Props.Get("sway") is not { } by)
		{
			return Vector2.Zero;
		}
		double units = Look.NumberOf(by);
		return new Vector2((float)(-sway.X * units), (float)(-sway.Y * units));
	}

	/// <summary>Every leaning plane as it is now: leant by its declaration, the camera and its own animation, where that and those of what it stands in have moved it.</summary>
	private void PoseGroups()
	{
		foreach (CUiTreeNode node in _groups)
		{
			if (!IsLean(node) || !_life.TryGetValue(node.Id, out CUiNodeLife? life) || life.Lean is not { } pane
				|| !_layout.Boxes.TryGetValue(node.Id, out CUiBox? box) || CUiLean.Of(node, box.Rect, Look) is not { } lean)
			{
				continue;
			}
			var carried = Vector2.Zero;
			double opacity = 1, further = (_client.SwayClock?.Sway.X ?? 0) * lean.SwayAngle;
			for (CUiTreeNode? at = node; at is not null; at = at.Parent)
			{
				if (at.Kind.Name != "view" && MotionOf(at.Id) is { } motion)
				{
					carried += new Vector2((float)motion.Dx, (float)motion.Dy);
					opacity *= motion.Opacity;
					further += at == node ? motion.Lean : 0;
				}
			}
			(_, Vector2 origin) = StandsIn(node, null);
			pane.Pose(lean.Further(further), carried, origin, SwayOf(node.Id), opacity, takes: !_leaving && !IsAway(node));
		}
		RaisePlates();
	}

	/// <summary>The elements in a <c>sway</c> group moved with what the surface draws of it.</summary>
	private void SwayElements()
	{
		if (_groups.Count == 0)
		{
			return;
		}
		foreach (CUiSeat seat in _seats)
		{
			if (!IsInstanceValid(seat.Control) || NodeOf(seat) is not { } node)
			{
				continue;
			}
			var by = Vector2.Zero;
			for (CUiTreeNode? at = node.Parent; at is not null && !IsLean(at); at = at.Parent)
			{
				if (at.Kind.Name == "group" && at.Props.Text("effect") == "sway")
				{
					by += SwayOf(at.Id);
				}
			}
			if (by != seat.SwayedBy)
			{
				seat.Control.Position += by - seat.SwayedBy;
				seat.SwayedBy = by;
			}
		}
	}

	/// <summary>The pointer as it lies on the plane a node stands on: the point itself for one on the window; null where the plane is not under it.</summary>
	private Vector2? PointerOn(int node, Vector2 point) => LeanOver(_tree.Nodes[node]) is not { } pane ? point
		: pane.FlatAt(pane.GetTransform().AffineInverse() * point);
}
