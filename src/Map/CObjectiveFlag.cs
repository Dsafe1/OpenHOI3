using Godot;

namespace OpenHOI3.Map;

/// <summary>
/// One allied objective's marker on the map: its square, the frame texture drawn whole over it through the marker's own
/// material - the install's <c>masked3dflag.fx</c>, fed its flag, mask and frame - on each copy of the map the view
/// reaches. A canvas item of its own, since a canvas item has one material and each marker's flag and frame are its
/// own. See <c>docs/mechanics/provinceview.md</c>, section 6.
/// </summary>
public partial class CObjectiveFlag : Node2D
{
	private Texture2D _frame = null!;
	private Rect2 _square;
	private float _mapWidth;
	private Rect2 _view;

	public void Setup(Texture2D frame, ShaderMaterial material, Rect2 square, float mapWidth)
	{
		_frame = frame;
		_square = square;
		_mapWidth = mapWidth;
		Material = material;
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
	}

	public void ViewChanged(Rect2 view)
	{
		_view = view;
		QueueRedraw();
	}

	public override void _Draw()
	{
		for (int copy = -1; copy <= 1; copy++)
		{
			Rect2 here = _square with { Position = _square.Position + new Vector2(copy * _mapWidth, 0f) };
			if (_view.Intersects(here))
			{
				DrawTextureRect(_frame, here, tile: false);
			}
		}
	}
}
