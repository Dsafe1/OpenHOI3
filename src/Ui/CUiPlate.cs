using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The ground of something of the engine's that is no window, drawn in a style of the mod's under what the engine draws in
/// it: the tooltip's box, in the style <c>tooltip</c> (<c>docs/mechanics/uilanguage.md</c>, section 16). As large as its
/// parent, laid out and painted again only as that is resized or another theme or density is taken; as it comes up the whole comes in over the time of the style's
/// <c>transition</c>. It takes no pointer, and is not held with the interface: it reads nothing of the game.
/// </summary>
public partial class CUiPlate : Control, IUiMoving
{
	private readonly CUiClient _client;
	private readonly string _style;
	private readonly CUiTreeNode _node;
	private readonly CUiTree _tree;
	private CUiCanvasPainter? _painter;
	private CUiComputedStyle _face = CUiComputedStyle.None;
	private Vector2 _drawn;
	private double _shownSince;
	private object? _look;

	public CUiPlate(CUiClient client, string style)
	{
		_client = client;
		_style = style;
		Name = "UiPlate";
		MouseFilter = MouseFilterEnum.Ignore;
		ShowBehindParent = true;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_node = new CUiTreeNode(client.Set.Registry.Kinds["free"], CUiProps.Empty, "", 0, System.Array.Empty<Content.Ui.CUiWhen>());
		_tree = CUiTree.Of(style, _node);
		TreeEntered += () => client.LookChanged += TakeLook;
		TreeExiting += () =>
		{
			client.LookChanged -= TakeLook;
			_painter?.Free();
			_painter = null;
			_drawn = Vector2.Zero;
		};
	}

	/// <summary>Painted in the new look at once where it is up: the words on it are in the new theme's inks already.</summary>
	private void TakeLook()
	{
		if (IsVisibleInTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	public override void _Notification(int what)
	{
		if (!IsInsideTree())
		{
			return;
		}
		if (what == NotificationVisibilityChanged && IsVisibleInTree())
		{
			_shownSince = CUiAnimator.Now;
			_client.Animator(this).Want(this);
		}
		else if (what == NotificationResized && IsVisibleInTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	public bool Resolve(double now)
	{
		if (!IsVisibleInTree())
		{
			return false;
		}
		_painter ??= new CUiCanvasPainter(_client, GetCanvasItem());
		if (_drawn != Size || !ReferenceEquals(_look, _client.Look))
		{
			_drawn = Size;
			_look = _client.Look;
			_face = new CUiStyleSheet(_client.Look, null, _client.StyleChains).Compute(_style, null, null, _node);
			var root = new CUiBox { Kind = EUiBoxKind.Free, Node = _node.Id, Width = CUiLength.Units(Size.X), Height = CUiLength.Units(Size.Y) };
			CUiLayout.Run(root, new CUiLayoutOptions(_client.Measure), Size.X, Size.Y);
			var styles = new Dictionary<int, CUiComputedStyle> { [_node.Id] = _face };
			_painter.Paint(CUiCanvasPlan.Build(new CUiDrawListBuilder(_tree, root, styles, _client.Look) { Pictures = _client.Pictures }.Build().Commands));
		}
		double share = _face.Transition.Time <= 0 ? 1 : System.Math.Clamp((now - _shownSince) / _face.Transition.Time, 0, 1);
		if (GetParent() is CanvasItem box && box.Modulate.A != (float)share)
		{
			box.Modulate = box.Modulate with { A = (float)share };
		}
		return share < 1;
	}
}
