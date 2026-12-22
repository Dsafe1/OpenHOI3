using Godot;

namespace OpenHOI3.Ui;

/// <summary>
/// The surface's own part of a <c>lean</c> group on the group's flat plane (<see cref="CUiLeanPane"/>): what the surface paints of the
/// group is painted on it, and the pointer over a <c>key</c> of the mod's or a plate that swallows it is the surface's.
/// </summary>
public partial class CUiLeanFace : Control, IUiTips
{
	private readonly CUiSurface _surface;

	public CUiLeanFace(CUiSurface surface)
	{
		_surface = surface;
		Name = "Face";
		MouseFilter = MouseFilterEnum.Stop;
	}

	/// <summary>The group's node in the tree as it is now: another as the tree is made again.</summary>
	public int Group { get; set; }

	public (string Text, Vector2 At)? Tip => _surface.Tip;

	public override bool _HasPoint(Vector2 point) => _surface.TakesAt(Group, point);

	public override void _GuiInput(InputEvent @event) => _surface.Input_(@event, Group, this);

	public override void _Notification(int what)
	{
		if (what == NotificationMouseExit && IsInstanceValid(_surface))
		{
			_surface.PointerGone();
		}
	}
}
