using Godot;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Groups;

namespace OpenHOI3.Ui;

/// <summary>
/// What a <c>lean</c> group is drawn in (<c>docs/mechanics/uilanguage.md</c>, section 15.3): a viewport of the renderer's own
/// as large as the group's flat rectangle and some room round it - a key lifted off the plane, a shadow - in the screen's
/// pixels, its canvas holding the group's items; and the group's own item showing it through the mapping. It is drawn
/// while the group is seen, before the viewport the surface stands in.
/// </summary>
public sealed class CUiLeanBuffer
{
	/// <summary>The room kept round the flat rectangle, in units.</summary>
	private const double Room = 48;

	private readonly Rid _item;
	private readonly Rid _viewport;
	private readonly ShaderMaterial _material = new() { Shader = CUiEngineShaders.Lean };
	private CUiLean? _lean;
	private double _scale;

	/// <param name="item">The group's own canvas item, which shows it.</param>
	/// <param name="within">The viewport that item is drawn in.</param>
	public CUiLeanBuffer(Rid item, Rid within)
	{
		_item = item;
		Canvas = RenderingServer.CanvasCreate();
		_viewport = RenderingServer.ViewportCreate();
		RenderingServer.ViewportSetDisable3D(_viewport, true);
		RenderingServer.ViewportSetTransparentBackground(_viewport, true);
		RenderingServer.ViewportSetParentViewport(_viewport, within);
		RenderingServer.ViewportAttachCanvas(_viewport, Canvas);
		RenderingServer.ViewportSetUpdateMode(_viewport, RenderingServer.ViewportUpdateMode.WhenVisible);
		RenderingServer.ViewportSetActive(_viewport, true);
		RenderingServer.CanvasItemSetMaterial(item, _material.GetRid());
	}

	/// <summary>The canvas the group's children are drawn on, flat.</summary>
	public Rid Canvas { get; }

	/// <summary>Another scale of the screen's: the buffer as sharp as it.</summary>
	public void Sized(double scale)
	{
		if (_lean is { } lean && scale != _scale)
		{
			Lean(lean, scale);
		}
	}

	/// <summary>The mapping, and how many of the screen's pixels a unit is: the buffer sized, and the item drawn over all it covers.</summary>
	public void Lean(CUiLean lean, double scale)
	{
		_lean = lean;
		_scale = scale;
		CUiRect flat = lean.Rect.Inflate(Room);
		int width = Mathf.Max(2, Mathf.CeilToInt(flat.W * scale)), height = Mathf.Max(2, Mathf.CeilToInt(flat.H * scale));
		RenderingServer.ViewportSetSize(_viewport, width, height);
		var units = new Vector2((float)(width / flat.W), (float)(height / flat.H));
		RenderingServer.ViewportSetCanvasTransform(_viewport, Canvas,
			new Transform2D(new Vector2(units.X, 0f), new Vector2(0f, units.Y), new Vector2((float)-flat.X, (float)-flat.Y) * units));
		(double hingeX, double hingeY) = lean.Hinge;
		(double inX, double inY) = lean.In;
		double angle = System.Math.Clamp(lean.Angle, 0, CUiLean.Most) * System.Math.PI / 180;
		_material.SetShaderParameter("hinge", new Vector2((float)hingeX, (float)hingeY));
		_material.SetShaderParameter("inward", new Vector2((float)inX, (float)inY));
		_material.SetShaderParameter("sine", (float)System.Math.Sin(angle));
		_material.SetShaderParameter("cosine", (float)System.Math.Cos(angle));
		_material.SetShaderParameter("distance_to", (float)lean.Distance);
		_material.SetShaderParameter("flat_rect", new Vector4((float)flat.X, (float)flat.Y, (float)flat.W, (float)flat.H));
		CUiRect shown = lean.Bounds(flat);
		RenderingServer.CanvasItemClear(_item);
		RenderingServer.CanvasItemAddTextureRect(_item, new Rect2((float)shown.X, (float)shown.Y, (float)shown.W, (float)shown.H),
			RenderingServer.ViewportGetTexture(_viewport));
	}

	public void Free()
	{
		RenderingServer.FreeRid(_viewport);
		RenderingServer.FreeRid(Canvas);
	}
}
