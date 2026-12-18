using Godot;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, under an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): the map as drawn read back over
/// itself by MapScreen.gdshader, under the interface - a layer of the view's own, before the interface's - blurred
/// towards the top of the screen as the camera leans, and graded as the look asks.
/// </summary>
public partial class CMapView
{
	private CanvasLayer? _screenLayer;
	private ColorRect? _screenRect;
	private ShaderMaterial? _screenMaterial;

	/// <summary>
	/// The map held out of focus - its blur in halvings of the screen's detail and how much of its light is held back -
	/// which the lobby's arrival eases to nought (<c>frontendlook.md</c>, section 7). Drawn only under the new look.
	/// </summary>
	public (float Blur, float Dark) Focus { get; set; }

	/// <summary>How much of the map's colour is held back, 0 to 1: a game's opening brings it from grey to its colours.</summary>
	public float FocusGrey { get; set; }

	/// <summary>The pass made where the look asks for any of it, its strengths set for the lean as it now is.</summary>
	private void StepScreen()
	{
		CMapLook look = _mapLook;
		bool wanted = NewLook && (look.TiltShift > 0f || look.Vignette > 0f || look.Grain > 0f || look.Grade > 0f
			|| Focus.Blur > 0f || Focus.Dark > 0f || FocusGrey > 0f);
		if (!wanted)
		{
			if (_screenLayer is not null)
			{
				_screenLayer.Visible = false;
			}
			return;
		}
		if (_screenLayer is null)
		{
			_screenMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://src/Map/MapScreen.gdshader") };
			_screenLayer = new CanvasLayer { Name = "MapScreen", Layer = 1 };
			_screenRect = new ColorRect { Name = "Pass", Material = _screenMaterial, MouseFilter = Control.MouseFilterEnum.Ignore };
			_screenRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			_screenLayer.AddChild(_screenRect);
			AddChild(_screenLayer);
			MoveChild(_screenLayer, 0);
		}
		_screenLayer.Visible = true;
		float lean = Mathf.Clamp(ShownTilt / Mathf.Max(0.01f, look.TiltClose), 0f, 1f);
		_screenMaterial!.SetShaderParameter("tilt_shift", look.TiltShift * lean);
		_screenMaterial.SetShaderParameter("vignette", look.Vignette);
		_screenMaterial.SetShaderParameter("grain", look.Grain);
		_screenMaterial.SetShaderParameter("grade", look.Grade);
		_screenMaterial.SetShaderParameter("focus_blur", Focus.Blur);
		_screenMaterial.SetShaderParameter("focus_dark", Focus.Dark);
		_screenMaterial.SetShaderParameter("focus_grey", FocusGrey);
	}
}
