using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Shaders;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;

namespace OpenHOI3.Map;

/// <summary>
/// The markers of allied objectives on the map: at each province the played country is asked to take or has asked
/// others to take, <c>allied_objective</c> - a square of its <c>size</c> lying on the map, its north-east corner on
/// the province's label point - with a country's flag cut to the mask's green and framed by the frame of the rule
/// (<see cref="CObjectiveMarkers"/>), drawn through the install's <c>gfx/FX/masked3dflag.fx</c>, technique
/// <c>Masked3dFlag</c>. In the building pictures' group, so shown where they are. *Ours:* the flag is the country's
/// own picture, the whole of it a cell, as the shields' (<c>docs/mechanics/interface.md</c>, section 5). See
/// <c>docs/mechanics/provinceview.md</c>, section 6, and <c>reversing/findings/FINDINGS-maskedflag.md</c>, section 7.
/// </summary>
public partial class CObjectiveFlags : Node2D
{
	/// <summary>The marker's move from the label point, east and north, before its square is laid about it.</summary>
	private const float Shift = -2f;

	private CMap _map = null!;
	private CGameState _state = null!;
	private CGuiContext _gui = null!;
	private CMasked3dFlagType? _type;
	private Texture2D? _frame;
	private Texture2D? _mask;
	private Shader? _shader;
	private CGodotShader? _translation;
	private List<CObjectiveMarker> _markers = new();
	private Rect2 _view;

	public void Setup(CMap map, CGameState state, CGuiContext gui, CBillboardTypes billboards)
	{
		_map = map;
		_state = state;
		_gui = gui;
		_type = billboards.FindFlag(CBillboardTypes.AlliedObjective);
		if (_type is null)
		{
			CDiagnostics.Problem($"map: no Masked3dFlag '{CBillboardTypes.AlliedObjective}' is declared, so allied objectives have no marker");
			return;
		}
		_frame = _type.FrameFile.Length == 0 ? null : gui.Textures.LoadFromGamePath(_type.FrameFile, _type.File, _type.Line);
		_mask = _type.MaskFile.Length == 0 ? null : gui.Textures.LoadFromGamePath(_type.MaskFile, _type.File, _type.Line);
		(_shader, _translation) = gui.Effects.Get(CBillboardTypes.Masked3dFlagEffectFile, CBillboardTypes.Masked3dFlagTechnique,
			EShaderTarget.Canvas, "FrameTexture", device: CBillboardMaterial.MapObjectStates);
		if (_shader is null || _translation is null)
		{
			CDiagnostics.Problem($"map: '{CBillboardTypes.Masked3dFlagEffectFile}' gives no '{CBillboardTypes.Masked3dFlagTechnique}', so allied objectives have no marker");
		}
	}

	/// <summary>The markers to show; made again only where they changed.</summary>
	public void SetMarkers(List<CObjectiveMarker> markers)
	{
		if (markers.SequenceEqual(_markers))
		{
			return;
		}
		_markers = markers;
		foreach (Node child in GetChildren())
		{
			RemoveChild(child);
			child.QueueFree();
		}
		if (_type is null || _frame is null || _mask is null || _shader is null || _translation is null)
		{
			return;
		}
		foreach (CObjectiveMarker marker in markers)
		{
			if (_state.Country(marker.Flag) is not { } country || !_gui.Textures.Exists(country.FlagFile)
				|| _gui.Textures.LoadFromGamePath(country.FlagFile) is not { } flag
				|| marker.Province <= 0 || marker.Province >= _map.LabelPositions.Count)
			{
				continue;
			}
			var material = new ShaderMaterial { Shader = _shader };
			// The flag is its own picture, the whole of it one cell (FINDINGS-maskedflag.md, section 7).
			SetParameter(material, "FlagOffset", new Vector4(1f, 1f, 0f, 0f));
			float share = 1f / _type.Frames;
			SetParameter(material, "FrameOffset", new Vector2(share, System.Math.Min(marker.Frame, _type.Frames - 1) * share));
			SetTexture(material, "FlagTexture", flag);
			SetTexture(material, "MaskTexture", _mask);
			CMapPosition label = _map.LabelPositions[marker.Province];
			Vector2 middle = CWorldPoint.ToMap(label.X + Shift, label.Y + Shift, _map.Height).ToGodot();
			var square = new Rect2(middle.X - _type.Width / 2f, middle.Y - _type.Depth / 2f, _type.Width, _type.Depth);
			var node = new CObjectiveFlag { Name = $"Objective{marker.Province}" };
			node.Setup(_frame, material, square, _map.Width);
			node.ViewChanged(_view, Lean);
			AddChild(node);
		}
	}

	/// <summary>The leant camera's view, where a mod's map look leans it; null draws flat (<see cref="CLeanDraw"/>).</summary>
	public OpenHOI3.Interface.Map.CLeanView? Lean { get; set; }

	public void ViewChanged(Rect2 view)
	{
		_view = view;
		foreach (CObjectiveFlag node in GetChildren().OfType<CObjectiveFlag>())
		{
			node.ViewChanged(view, Lean);
		}
	}

	private void SetParameter(ShaderMaterial material, string fxName, Variant value)
	{
		foreach (CShaderUniform uniform in _translation!.Uniforms.Where(u => u.FxName == fxName && !u.Shared))
		{
			material.SetShaderParameter(uniform.Name, value);
		}
	}

	private void SetTexture(ShaderMaterial material, string texture, Texture2D value)
	{
		foreach (CShaderTexture sampler in _translation!.Textures.Where(t => t.Texture == texture))
		{
			material.SetShaderParameter(sampler.Name, value);
		}
	}
}
