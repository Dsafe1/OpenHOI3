using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// A <c>.shade</c> file written as a Godot canvas shader: its text, a map from each written line back to the file's
/// line, and what the engine sets - the params that are plain uniforms, the node's own values packed into per-instance
/// uniforms, whether the layer's picture, the screen or the lightning's flash are read. The sentinel uniform
/// <see cref="Sentinel"/> is always written: Godot's compiled shader lists it only where the text compiled (section 15.4).
/// </summary>
public sealed class CShadeGodotShader
{
	/// <summary>The uniform always written, whose presence in the compiled shader's list says the text compiled.</summary>
	public const string Sentinel = "openhoi_ok";

	/// <summary>The uniform the layer's own picture is set on: its texture, the sheet that holds its frame.</summary>
	public const string PictureUniform = "ui_picture";

	/// <summary>The global uniform of the lightning's brightness, added once by the engine before any shader is compiled.</summary>
	public const string FlashUniform = "ui_flash";

	/// <summary>The global uniform of how long the front end's scene has been lit, added with it.</summary>
	public const string LitForUniform = "ui_lit_for";

	/// <summary>The global uniform of how long ago an animation last woke the materials, added with them.</summary>
	public const string WokenForUniform = "ui_woken_for";

	/// <summary>
	/// The global uniform of the clock a material reads as <c>time</c>, added with them: how fast it goes, and what it stands at
	/// where it does not go at all (<c>docs/mechanics/uilanguage.md</c>, section 14.2).
	/// </summary>
	public const string ClockUniform = "ui_clock";

	/// <summary>The prefix of the per-instance uniforms, numbered from nought.</summary>
	public const string InstancePrefix = "ui_node";

	internal CShadeGodotShader(string code, IReadOnlyList<int> lineMap, IReadOnlyList<CShadeGodotUniform> uniforms,
		IReadOnlyList<CShadeInstanceValue> instance, bool readsPicture, bool readsScreen, bool usesFlash, EShadeBlend blend)
	{
		Code = code;
		LineMap = lineMap;
		Uniforms = uniforms;
		Instance = instance;
		ReadsPicture = readsPicture;
		ReadsScreen = readsScreen;
		UsesFlash = usesFlash;
		Blend = blend;
	}

	public string Code { get; }

	/// <summary>For each written line, from the first, the <c>.shade</c> line it came from; nought for the writer's own.</summary>
	public IReadOnlyList<int> LineMap { get; }

	public IReadOnlyList<CShadeGodotUniform> Uniforms { get; }

	public IReadOnlyList<CShadeInstanceValue> Instance { get; }

	/// <summary>Whether the layer's picture is read: set on <see cref="PictureUniform"/>, its frame among the node's values.</summary>
	public bool ReadsPicture { get; }

	/// <summary>Whether the screen behind is read, so that it is copied before the node is drawn.</summary>
	public bool ReadsScreen { get; }

	public bool UsesFlash { get; }

	/// <summary>Whether a picture is read blurred, which its halvings are needed for.</summary>
	public bool ReadsBlurred => Code.Contains("ui_fn_read_blurred(", StringComparison.Ordinal);

	public EShadeBlend Blend { get; }

	/// <summary>The <c>.shade</c> line a written line (counted from one) came from; nought where it is the writer's own.</summary>
	public int ShadeLine(int writtenLine) =>
		writtenLine >= 1 && writtenLine <= LineMap.Count ? LineMap[writtenLine - 1] : 0;
}
