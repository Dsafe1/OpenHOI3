using System.Collections.Generic;
using Godot;
using Godot.Collections;

namespace OpenHOI3.Ui.Materials;

/// <summary>
/// What words a refused shader (<c>docs/mechanics/uilanguage.md</c>, section 15.4, step 3): Godot has no call that says
/// whether a shader compiled, and sends its errors to its log alone, at the moment the code is set. A logger installed
/// once for the run (<c>OS.AddLogger</c>) keeps, only while it is listening, each error of the shader kind - the written
/// text's line and Godot's message - and passes over every other.
/// </summary>
public partial class CUiShaderLogger : Logger
{
	/// <summary>Godot's kind of error for a shader's.</summary>
	private const int ShaderError = 3;

	private readonly object _lock = new();
	private readonly List<(int Line, string Message)> _caught = new();
	private bool _listening;

	/// <summary>Starts keeping what a shader's compiling says.</summary>
	public void Listen()
	{
		lock (_lock)
		{
			_caught.Clear();
			_listening = true;
		}
	}

	/// <summary>Stops, and answers what was said: each error's written line and its message.</summary>
	public List<(int Line, string Message)> Stop()
	{
		lock (_lock)
		{
			_listening = false;
			return new List<(int, string)>(_caught);
		}
	}

	public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify,
		int errorType, Array<ScriptBacktrace> scriptBacktraces)
	{
		lock (_lock)
		{
			if (!_listening || errorType != ShaderError)
			{
				return;
			}
			string message = rationale.Length > 0 ? rationale : code;
			_caught.Add((line, message));
		}
	}
}
