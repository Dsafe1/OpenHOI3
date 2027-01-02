using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A battle on the map lies on the ground as if painted there (<c>docs/mechanics/mapbattles.md</c>, section 3): its shader works
/// every place and size out in the map's pixels, and asks the camera where a finished point is drawn and nothing else. Read from the
/// shader's own text, since a zoom or a lean asked anywhere else has the battle breathe and slide as the player zooms.
/// </summary>
public class BattleGroundTests
{
	private static string[] Code()
	{
		DirectoryInfo? folder = new(AppContext.BaseDirectory);
		while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "OpenHOI3.sln")))
		{
			folder = folder.Parent;
		}
		Assert.NotNull(folder);
		return File.ReadAllLines(Path.Combine(folder!.FullName, "src", "Map", "MapBattle.gdshader"))
			.Select(line => Regex.Replace(line, @"\s*//.*", "").Trim()).Where(line => line.Length > 0).ToArray();
	}

	[Fact]
	public void The_zoom_says_how_strong_things_are_and_never_where_or_how_large()
	{
		Assert.Equal(new[]
		{
			"uniform float zoom = 5.0;",
			"return lean_centre + screen / zoom;",                              // the camera itself
			"float far_smoke() { return smoothstep(0.7, 3.2, zoom); }",
			"float far_light() { return smoothstep(0.5, 1.4, zoom); }",
			"float drawn = max(half_width, 0.55 / zoom);",                      // a line's least width, a pixel
		}, Code().Where(line => Regex.IsMatch(line, @"\bzoom\b")));
	}

	[Fact]
	public void The_camera_is_asked_once_with_a_finished_point()
	{
		string[] code = Code();
		Assert.Equal(new[] { "vec2 on_screen(vec2 p) {", "VERTEX = on_screen(q.place);" }, code.Where(line => line.Contains("on_screen(")));
		int from = Array.FindIndex(code, line => line.StartsWith("vec2 on_screen(")), to = Array.IndexOf(code, "}", from);
		Assert.DoesNotContain(code.Where((line, index) => (index < from || index > to) && !line.StartsWith("uniform ")),
			line => line.Contains("lean_") && !line.Contains("lean_map"));
	}

	[Fact]
	public void What_the_zoom_makes_of_strength_and_of_a_lines_width_goes_nowhere_else()
	{
		string[] code = Code();
		// The two strengths are factors of a cover or a light alone.
		string[] uses = code.Where(line => Regex.IsMatch(line, @"far_(smoke|light)\(\)")).ToArray();
		Assert.All(uses, line => Assert.Matches(@"^(float (far_smoke|far_light|light_of|heart_of|own_light|there|shown)\b|(cover|strength|shown) \*=)", line));
		// Lines are the tracers and the trails, and their ends are not asked for their width.
		Assert.Equal(3, code.Count(line => line.Contains("thin(")));
	}
}
