using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Shading;

namespace OpenHOI3.Tests.Content.Ui.Shading;

/// <summary>Files of the shading language written for the tests, and what the checker says of them.</summary>
public static class ShadeFixture
{
	public const string Path = "test.shade";

	/// <summary>A file checked as written.</summary>
	public static CShadeChecked Check(string text, params string[] perNode) => CShadeChecker.Check(text, Path, perNode);

	/// <summary>A file of version 1 whose entry point's body is <paramref name="body"/>, from the third line.</summary>
	public static CShadeChecked Surface(string body) => Check($"shade 1\nvec4 surface() {{\n{body}\n}}\n");

	/// <summary>Every error and warning as <c>line:column: message</c>.</summary>
	public static List<string> Reports(CShadeChecked result) =>
		result.Problems.Select(p => $"{p.Line}:{p.Column}: {(p.IsWarning ? "warning: " : "")}{p.Message}").ToList();

	/// <summary>The one problem a file has, as <c>line:column: message</c>.</summary>
	public static string Only(CShadeChecked result) => Assert.Single(Reports(result));

	/// <summary>The Godot text of a file that must check clean.</summary>
	public static CShadeGodotShader Write(string text, params string[] perNode)
	{
		CShadeChecked result = Check(text, perNode);
		Assert.Empty(Reports(result));
		return CShadeGodotWriter.Write(result);
	}

	/// <summary>The written lines of a file's own functions, trimmed: from its first const or function to the vertex stage.</summary>
	public static List<string> Body(CShadeGodotShader shader)
	{
		string[] lines = shader.Code.Split('\n');
		int start = System.Array.FindIndex(lines, l => l.StartsWith("const ") || l.StartsWith("vec4 s_") || l.StartsWith("float s_")
			|| l.StartsWith("vec2 s_") || l.StartsWith("vec3 s_") || l.StartsWith("int s_") || l.StartsWith("bool s_"));
		int end = System.Array.IndexOf(lines, "void vertex() {");
		return lines[start..end].Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
	}
}
