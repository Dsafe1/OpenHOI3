using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Ui.Groups;

namespace OpenHOI3.Ui;

/// <summary>
/// The map's camera told to the surfaces with a <c>lean</c> or a <c>sway</c> group (<c>docs/mechanics/uilanguage.md</c>, section
/// 15.3): each frame after the map's own and before the animator's, how fast it moves; nothing once that has settled, and
/// nothing at all while no such window is seen. It reads nothing of the game, so it is not held with the interface.
/// </summary>
public partial class CUiSwayClock : Node
{
	/// <summary>After the map's own frame, before the animator.</summary>
	private const int AfterTheMap = 900_000;

	private readonly List<CUiSurface> _surfaces = new();

	/// <summary>What is felt of the camera now.</summary>
	public CUiSway Sway { get; } = new();

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		ProcessPriority = AfterTheMap;
	}

	public void Tell(CUiSurface surface)
	{
		if (!_surfaces.Contains(surface))
		{
			_surfaces.Add(surface);
		}
	}

	public void Drop(CUiSurface surface) => _surfaces.Remove(surface);

	public override void _Process(double delta)
	{
		if (_surfaces.Count == 0)
		{
			return;
		}
		System.Numerics.Vector3 camera = default;
		if (Map.CMapView.Shown is { } map && IsInstanceValid(map))
		{
			(Vector2 centre, float zoom) = map.Felt;
			camera = new System.Numerics.Vector3(centre.X, centre.Y, zoom);
		}
		// And the front end's scene, that a `with_scene` group stays on.
		if (!(Sway.Advance(camera, delta, Gui.CInterfaceMotion.Sway) | CUiFrontScene.Moved()))
		{
			return;
		}
		foreach (CUiSurface surface in _surfaces)
		{
			if (IsInstanceValid(surface) && surface.IsVisibleInTree())
			{
				surface.Swayed();
			}
		}
	}
}
