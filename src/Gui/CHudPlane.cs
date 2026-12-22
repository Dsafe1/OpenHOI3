using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Interface.Ui.Groups;

namespace OpenHOI3.Gui;

/// <summary>
/// The in-game interface's plane on the client (<c>docs/mechanics/uilanguage.md</c>, section 15.3), where a mod's
/// <c>hud.txt</c> turns it on: each part of the interface that stands on it - a holder that fills the screen, with the
/// windows it shows - is put under a 2D node, and that node is given the plane's lean at the middle of what the part shows.
/// **The nodes themselves lean**, so what is pressed is what is seen, the words are drawn as sharp as ever, and nothing is
/// copied from the screen. A control cannot be slanted; a node over it can.
/// <para>It follows the map's camera and reads nothing of the game, so it is not held while the hours run. **With the camera
/// still it does nothing** once the plane has come to rest.</para>
/// </summary>
public partial class CHudPlane : Node
{
	private readonly List<Node2D> _carriers = new();
	private CUiPlaneMotion? _motion;
	private int _frames;

	/// <summary>Before the interface language's animator, which places what stands beside what this moves; after the map's own frame.</summary>
	private const int AfterTheMap = 900_000;

	/// <summary>How the plane stands now.</summary>
	public CUiPlanePose Pose => _motion?.Pose ?? CUiPlanePose.Rest;

	/// <summary>Turned on as the mod tunes it, or left off where it says nothing: then nothing is carried and every holder stands as it always did.</summary>
	public void Setup(CHudPlaneLook? look)
	{
		_motion = look is null ? null : new CUiPlaneMotion(look);
		Name = "HudPlane";
		ProcessMode = ProcessModeEnum.Always;
		ProcessPriority = AfterTheMap;
	}

	/// <summary>
	/// What is added to the interface's layer for a holder: a node over it that leans - or, with the plane off, itself.
	/// </summary>
	public Node Carry(Control holder) => _motion is null ? holder : Carrier(holder);

	/// <summary>
	/// Holders that lean as one put in the layer from an index on - a plate and the picture laid in it: what stands after them
	/// begins at the index answered.
	/// </summary>
	public int Stand(Node layer, int index, params Control[] holders)
	{
		IReadOnlyList<Node> nodes = _motion is null ? holders : new Node[] { Carrier(holders) };
		foreach (Node node in nodes)
		{
			layer.AddChild(node);
			layer.MoveChild(node, index++);
		}
		return index;
	}

	private Node2D Carrier(params Control[] holders)
	{
		var carrier = new Node2D { Name = "Carrier" + holders[0].GetType().Name };
		foreach (Control holder in holders)
		{
			Put(carrier, holder);
		}
		_carriers.Add(carrier);
		return carrier;
	}

	private static void Put(Node2D carrier, Control holder)
	{
		carrier.AddChild(holder);
		// A control under a 2D node has nothing to be anchored to: it is given the canvas's size itself, once it is in the tree
		// and whenever the canvas changes. Its anchors put at its corner first: one anchored across may not be sized.
		void Fill()
		{
			holder.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
			holder.Position = Vector2.Zero;
			holder.Size = holder.GetViewportRect().Size;
		}
		holder.Ready += Fill;
		holder.TreeEntered += () => holder.GetTree().Root.SizeChanged += Fill;
		holder.TreeExiting += () => holder.GetTree().Root.SizeChanged -= Fill;
	}

	/// <summary>What stands in the layer for a holder: its carrier, or itself where it is not carried.</summary>
	public static Node Standing(Node holder) => holder.GetParent() is Node2D carrier ? carrier : holder;

	public override void _Process(double delta)
	{
		if (_motion is null)
		{
			return;
		}
		Vector2 screen = GetViewport().GetVisibleRect().Size;
		System.Numerics.Vector3 camera = default;
		if (Map.CMapView.Shown is { } map && IsInstanceValid(map))
		{
			(Vector2 centre, float zoom) = map.View;
			camera = new System.Numerics.Vector3(centre.X, centre.Y, zoom);
		}
		bool moved = _motion.Advance(camera, delta, CInterfaceMotion.Sway, screen.X, screen.Y);
		// Leant and still - the camera at a steady speed - looked at again now and then, for a window come up or gone.
		if (!moved && (_motion.Pose == CUiPlanePose.Rest || ++_frames % 8 != 0))
		{
			return;
		}
		for (int i = _carriers.Count - 1; i >= 0; i--)
		{
			Node2D carrier = _carriers[i];
			if (!IsInstanceValid(carrier))
			{
				_carriers.RemoveAt(i);
				continue;
			}
			if (!carrier.IsInsideTree())
			{
				continue;
			}
			Transform2D lean = _motion.Pose != CUiPlanePose.Rest && Shown(carrier) is { } rect ? Lean(rect.GetCenter(), screen) : Transform2D.Identity;
			if (carrier.Transform != lean)
			{
				carrier.Transform = lean;
			}
		}
	}

	private Transform2D Lean(Vector2 at, Vector2 screen)
	{
		CUiPlaneLean lean = CUiPlaneMotion.At(_motion!.Pose, at.X, at.Y, screen.X, screen.Y);
		return new Transform2D(new Vector2((float)lean.XX, (float)lean.XY), new Vector2((float)lean.YX, (float)lean.YY), new Vector2((float)lean.X, (float)lean.Y));
	}

	/// <summary>What a carrier's holders show of the interface that is on the plane, where it stands unleant; null for nothing.</summary>
	private static Rect2? Shown(Node2D carrier)
	{
		Rect2? shown = null;
		Transform2D back = carrier.GetGlobalTransform().AffineInverse();
		// By index, no array of children made: this runs every frame the plane moves.
		for (int i = 0, holders = carrier.GetChildCount(); i < holders; i++)
		{
			if (carrier.GetChild(i) is not Control { Visible: true } holder)
			{
				continue;
			}
			for (int j = 0, parts = holder.GetChildCount(); j < parts; j++)
			{
				Node part = holder.GetChild(j);
				shown = Window(part, back, shown);
				if (part is CGuiWindow)
				{
					continue;
				}
				for (int k = 0, inner = part.GetChildCount(); k < inner; k++)
				{
					shown = Window(part.GetChild(k), back, shown);
				}
			}
		}
		return shown;
	}

	private static Rect2? Window(Node part, Transform2D back, Rect2? shown)
	{
		if (part is not CGuiWindow window || !window.IsVisibleInTree() || window.OnPlane is not { } drawn || drawn.Size.X <= 0f)
		{
			return shown;
		}
		Rect2 here = back * window.GetGlobalTransform() * drawn;
		return shown is { } union ? union.Merge(here) : here;
	}
}
