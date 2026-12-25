using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Ui.Shading;

namespace OpenHOI3.Ui.Materials;

/// <summary>
/// A written <c>.shade</c> file compiled by Godot (<c>docs/mechanics/uilanguage.md</c>, section 15.4, steps 2 and 3).
/// **The verdict is the sentinel**: the writer always declares <c>uniform float openhoi_ok</c>, and only a shader that
/// compiled lists it among its uniforms. **The words are the logger's**, kept while the code is set and each written line
/// mapped back to the file's by the writer's map. The global uniform <c>ui_flash</c> is added before the first shader is
/// compiled, so that one that reads the lightning's flash finds it.
/// </summary>
public static class CUiShadeCompiler
{
	private static CUiShaderLogger? _logger;
	private static bool _flashAdded;

	/// <summary>The compiled shader, or null and why: each of Godot's errors at the file's line where it maps to one.</summary>
	public static Shader? Compile(CShadeGodotShader written, string path, out List<string> refused) =>
		Compile(written.Code, written.ShadeLine, path, out refused);

	/// <summary>A text compiled, each written line mapped back to its file's by <paramref name="shadeLine"/>; nought for the writer's own.</summary>
	public static Shader? Compile(string code, Func<int, int> shadeLine, string path, out List<string> refused)
	{
		AddFlash();
		if (_logger is null)
		{
			_logger = new CUiShaderLogger();
			OS.AddLogger(_logger);
		}
		var shader = new Shader();
		// Listening until the verdict is had: on 4.7.1 the text is compiled when the uniforms are first asked for, not
		// as it is set, and Godot's words come then.
		_logger.Listen();
		shader.Code = code;
		bool compiled = shader.GetShaderUniformList().Any(uniform =>
			uniform.AsGodotDictionary().TryGetValue("name", out Variant name) && name.AsString() == CShadeGodotShader.Sentinel);
		List<(int Line, string Message)> caught = _logger.Stop();
		refused = new List<string>();
		if (compiled)
		{
			return shader;
		}
		foreach ((int line, string message) in caught)
		{
			int fileLine = shadeLine(line);
			refused.Add(fileLine > 0
				? $"{path}:{fileLine}: {message} (line {line} of the text written from it)"
				: $"{path}: {message} (line {line} of the text written from it, the engine's own)");
		}
		if (refused.Count == 0)
		{
			refused.Add($"{path}: the renderer refused the text written from it and said nothing more");
		}
		return null;
	}

	/// <summary>The lightning's brightness as a global uniform, added once by the engine (section 15.4).</summary>
	public static void AddFlash()
	{
		if (_flashAdded)
		{
			return;
		}
		_flashAdded = true;
		// Nothing else adds it, and asking the renderer for its list is for the editor alone: it says so as an error.
		RenderingServer.GlobalShaderParameterAdd(CShadeGodotShader.FlashUniform, RenderingServer.GlobalShaderParameterType.Float, 0f);
		RenderingServer.GlobalShaderParameterAdd(CShadeGodotShader.LitForUniform, RenderingServer.GlobalShaderParameterType.Float, NoScene);
		RenderingServer.GlobalShaderParameterAdd(CShadeGodotShader.WokenForUniform, RenderingServer.GlobalShaderParameterType.Float, NoScene);
	}

	/// <summary>How long the scene has been lit where there is none: past anything a shader does as it comes on.</summary>
	private const float NoScene = 1e6f;

	/// <summary>Sets how many seconds the front end's scene has been lit; null where none is seen.</summary>
	public static void SetLitFor(float? seconds)
	{
		if (_flashAdded)
		{
			RenderingServer.GlobalShaderParameterSet(CShadeGodotShader.LitForUniform, seconds ?? NoScene);
		}
	}

	/// <summary>How long after a waking its clock is told on, in seconds: what a material does with it has long ended.</summary>
	private const double WakingTold = 5;

	private static double _wokenAt = -1;

	/// <summary>
	/// An animation with <c>wakes = yes</c> has begun: from this frame on the materials' <c>woken_for</c> counts from nought, told anew before
	/// each frame is drawn for a few seconds and then no more, so that it costs nothing at rest.
	/// </summary>
	public static void Wake()
	{
		if (!_flashAdded)
		{
			return;
		}
		if (_wokenAt < 0)
		{
			RenderingServer.FramePreDraw += TellWaking;
		}
		_wokenAt = CUiAnimator.Now;
	}

	private static void TellWaking()
	{
		double since = CUiAnimator.Now - _wokenAt;
		if (since > WakingTold)
		{
			RenderingServer.FramePreDraw -= TellWaking;
			_wokenAt = -1;
			since = NoScene;
		}
		RenderingServer.GlobalShaderParameterSet(CShadeGodotShader.WokenForUniform, (float)since);
	}

	/// <summary>Sets the lightning's brightness this frame.</summary>
	public static void SetFlash(float flash)
	{
		if (_flashAdded)
		{
			RenderingServer.GlobalShaderParameterSet(CShadeGodotShader.FlashUniform, flash);
		}
	}
}
