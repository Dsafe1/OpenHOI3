using System.Linq;
using OpenHOI3.Content.Ui.Shading;

namespace OpenHOI3.Tests.Content.Ui.Shading;

/// <summary>The shading language's built-ins as the registry holds them (<c>docs/mechanics/uilanguage.md</c>, sections 15.4 and 21).</summary>
public class ShadeBuiltInsTests
{
	[Fact]
	public void Every_built_in_has_one_entry_a_capability_and_a_version()
	{
		Assert.Equal(CShadeBuiltIns.All.Count, CShadeBuiltIns.All.Select(b => b.Name).Distinct().Count());
		Assert.All(CShadeBuiltIns.All, b =>
		{
			Assert.StartsWith("shade", b.Capability);
			Assert.True(b.Version >= 1);
			Assert.False(string.IsNullOrWhiteSpace(b.Is));
			Assert.Equal(b.Kind == EShadeBuiltInKind.Function, b.Signatures.Count > 0);
		});
	}

	[Fact]
	public void The_engines_inputs_and_functions_are_the_specs_and_the_researchs_additions()
	{
		string[] engine =
		{
			"uv", "at", "size", "pixel", "time", "base", "seed", "hover", "held", "chosen", "checked", "disabled", "urgent",
			"focus", "open", "changed", "edge", "tint", "picture_pixel", "flash", "lit_for", "woken_for", "screen_uv", "picture", "picture_blurred",
			"noise", "hash", "screen", "screen_blurred", "content",
		};
		Assert.Equal(engine, CShadeBuiltIns.All.Where(b => b.Capability != CShadeBuiltIns.Language || b.Is != "GLSL ES 3.00's")
			.Select(b => b.Name));
		Assert.Equal(new[] { "screen_uv", "screen", "screen_blurred" }, CShadeBuiltIns.All.Where(b => b.Screen).Select(b => b.Name));
		Assert.Equal(new[] { "content" }, CShadeBuiltIns.All.Where(b => !b.Available).Select(b => b.Name));
		Assert.Equal(2, CShadeBuiltIns.Find("hash")!.Signatures.Count);
		Assert.Equal(2, CShadeBuiltIns.Find("atan")!.Signatures.Count);
	}

	[Fact]
	public void The_capabilities_are_the_language_and_the_engines_families()
	{
		Assert.Equal(
			new[]
			{
				"shade", "shade_seed", "shade_states", "shade_changed", "shade_edge", "shade_tint", "shade_picture", "shade_flash",
				"shade_lit_for", "shade_woken_for", "shade_screen", "shade_noise", "shade_group",
			},
			CShadeBuiltIns.Capabilities);
	}
}
