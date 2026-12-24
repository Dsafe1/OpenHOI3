using System;
using Godot;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Groups;
using OpenHOI3.Interface.Ui.Shapes;

namespace OpenHOI3.Ui;

/// <summary>
/// A plate that stands up off a leaning plane, on the client (<c>docs/mechanics/uilanguage.md</c>, section 15.3): a canvas item over
/// the one that shows the plane, that shows the plate's part of the same flat picture on a lean of its own (<see cref="CUiRaise"/>).
/// </summary>
public sealed class CUiLeanPlate
{
	private readonly Rid _item = RenderingServer.CanvasItemCreate();
	private readonly ShaderMaterial _material = new() { Shader = CUiEngineShaders.Raise };

	public CUiLeanPlate()
	{
		RenderingServer.CanvasItemSetMaterial(_item, _material.GetRid());
	}

	/// <summary>How it stands now.</summary>
	public CUiRaise Raise { get; private set; } = new(new CUiLean(new CUiRect(0, 0, 1, 1), 0, "bottom", 1), CUiRect.Empty, 0);

	/// <summary>Its corners cut off, and how solid its front is.</summary>
	public (Vector4 Cuts, float Front) Face { get; private set; }

	/// <summary>Whether it was named in this frame.</summary>
	public bool Named { get; set; }

	/// <summary>Drawn over the item that shows the plane; nowhere while there is none.</summary>
	public void StandOn(Rid shown) => RenderingServer.CanvasItemSetParent(_item, shown);

	public void Free() => RenderingServer.FreeRid(_item);

	/// <param name="flat">What the plane's picture holds of it.</param>
	/// <param name="scale">How many of the screen's pixels a unit is.</param>
	/// <param name="moved">How far the plane is moved with the camera.</param>
	/// <returns>Whether it stands otherwise than it did.</returns>
	public bool Set(CUiRaise raise, CUiShape shape, Color edge, Color lip, CUiRect flat, double scale, Vector2 moved, Texture2D picture)
	{
		if (raise == Raise)
		{
			return false;
		}
		Raise = raise;
		Face = (new Vector4((float)shape.CutUpperLeft, (float)shape.CutUpperRight, (float)shape.CutLowerRight, (float)shape.CutLowerLeft), edge.A);
		CUiLean own = raise.Own;
		double angle = Math.Clamp(own.Angle, 0, CUiLean.Most) * Math.PI / 180;
		(double hingeX, double hingeY) = own.Hinge;
		(double inX, double inY) = own.In;
		(double footX, double footY) = raise.Foot;
		_material.SetShaderParameter(HingeAt, new Vector2((float)hingeX, (float)hingeY));
		_material.SetShaderParameter(Inward, new Vector2((float)inX, (float)inY));
		_material.SetShaderParameter(Sine, (float)Math.Sin(angle));
		_material.SetShaderParameter(Cosine, (float)Math.Cos(angle));
		_material.SetShaderParameter(DistanceTo, (float)own.Distance);
		_material.SetShaderParameter(FlatRect, Figures(flat));
		_material.SetShaderParameter(PlateRect, Figures(raise.Plate));
		_material.SetShaderParameter(Cuts, Face.Cuts);
		_material.SetShaderParameter(FootAt, new Vector2((float)footX, (float)footY));
		_material.SetShaderParameter(Grown, (float)raise.Scale);
		_material.SetShaderParameter(OffBy, (float)(raise.By * raise.Share));
		// As figures: a Color given to a uniform that is no source_color is handed over as it is written.
		_material.SetShaderParameter(EdgeColour, new Vector4(edge.R, edge.G, edge.B, edge.A));
		_material.SetShaderParameter(LipColour, new Vector4(lip.R, lip.G, lip.B, lip.A * (float)raise.Share));
		_material.SetShaderParameter(DimOf, (float)(own.Dim * (1 - raise.Share)));
		_material.SetShaderParameter(DeepOf, (float)Math.Max(1, own.Deep));
		_material.SetShaderParameter(PixelOf, (float)(1 / Math.Max(scale, 0.01)));
		CUiRect seen = raise.Bounds().Inflate(1);
		RenderingServer.CanvasItemClear(_item);
		RenderingServer.CanvasItemAddSetTransform(_item, new Transform2D(0f, moved));
		RenderingServer.CanvasItemAddTextureRect(_item, new Rect2((float)seen.X, (float)seen.Y, (float)seen.W, (float)seen.H), picture.GetRid());
		return true;
	}

	private static Vector4 Figures(CUiRect rect) => new((float)rect.X, (float)rect.Y, (float)rect.W, (float)rect.H);

	private static readonly StringName HingeAt = "hinge", Inward = "inward", Sine = "sine", Cosine = "cosine", DistanceTo = "distance_to",
		FlatRect = "flat_rect", PlateRect = "plate", Cuts = "cuts", FootAt = "foot", Grown = "grown", OffBy = "by", EdgeColour = "edge_colour",
		LipColour = "lip_colour", DimOf = "dim", DeepOf = "deep", PixelOf = "pixel";
}
