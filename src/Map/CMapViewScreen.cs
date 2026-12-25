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
	/// <summary>The shader parameters this file sets, each name made once: a name given as text is a new tracked
	/// StringName at every call, and set every frame they kept the collector busy (frontendlook.md, section 10).</summary>
	private static class ShaderNamesMapViewScreen
	{
		public static readonly Godot.StringName N_focus_blur = "focus_blur";
		public static readonly Godot.StringName N_focus_dark = "focus_dark";
		public static readonly Godot.StringName N_focus_grey = "focus_grey";
		public static readonly Godot.StringName N_grade = "grade";
		public static readonly Godot.StringName N_grade_lights = "grade_lights";
		public static readonly Godot.StringName N_grade_shadows = "grade_shadows";
		public static readonly Godot.StringName N_grain = "grain";
		public static readonly Godot.StringName N_tilt_shift = "tilt_shift";
		public static readonly Godot.StringName N_vignette = "vignette";
		public static readonly Godot.StringName N_vignette_from = "vignette_from";
	}

	private CanvasLayer? _screenLayer;
	private ColorRect? _screenRect;
	private ShaderMaterial? _screenMaterial;

	/// <summary>The look whose colours and vignette's edge the pass was last given.</summary>
	private CMapLook? _screenLook;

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
		if (!ReferenceEquals(look, _screenLook))
		{
			_screenLook = look;
			_screenMaterial!.SetShaderParameter(ShaderNamesMapViewScreen.N_grade_shadows, new Vector3(look.GradeShadows.X, look.GradeShadows.Y, look.GradeShadows.Z));
			_screenMaterial.SetShaderParameter(ShaderNamesMapViewScreen.N_grade_lights, new Vector3(look.GradeLights.X, look.GradeLights.Y, look.GradeLights.Z));
			_screenMaterial.SetShaderParameter(ShaderNamesMapViewScreen.N_vignette_from, look.VignetteFrom);
		}
		float lean = Mathf.Clamp(ShownTilt / Mathf.Max(0.01f, look.TiltClose), 0f, 1f);
		_screenMaterial!.SetShaderParameter(ShaderNamesMapViewScreen.N_tilt_shift, look.TiltShift * lean);
		_screenMaterial.SetShaderParameter(ShaderNamesMapViewScreen.N_vignette, look.Vignette);
		_screenMaterial.SetShaderParameter(ShaderNamesMapViewScreen.N_grain, look.Grain);
		_screenMaterial.SetShaderParameter(ShaderNamesMapViewScreen.N_grade, look.Grade);
		_screenMaterial.SetShaderParameter(ShaderNamesMapViewScreen.N_focus_blur, Focus.Blur);
		_screenMaterial.SetShaderParameter(ShaderNamesMapViewScreen.N_focus_dark, Focus.Dark);
		_screenMaterial.SetShaderParameter(ShaderNamesMapViewScreen.N_focus_grey, FocusGrey);
	}
}
