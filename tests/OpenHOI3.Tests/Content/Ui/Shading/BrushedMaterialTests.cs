using System.Linq;
using OpenHOI3.Content.Ui.Shading;
using OpenHOI3.Tests.Docs;
using static OpenHOI3.Tests.Content.Ui.Shading.ShadeFixture;

namespace OpenHOI3.Tests.Content.Ui.Shading;

/// <summary>
/// The engine's first material, <c>brushed</c>, as shipped (<c>ui/shaders/brushed.shade</c>): read, checked and written
/// without a report, as every material the engine ships must be (<c>docs/mechanics/uilanguage.md</c>, sections 15.2 and
/// 15.4). That it looks right is seen in the client.
/// </summary>
public class BrushedMaterialTests
{
	private const string File = "ui/shaders/brushed.shade";

	private static CShadeChecked Brushed(params string[] perNode) =>
		CShadeChecker.Check(CRepositoryFiles.Read(File), File, perNode);

	[Fact]
	public void Brushed_checks_without_a_report_and_leans_on_the_edge()
	{
		CShadeChecked result = Brushed();

		Assert.Empty(Reports(result));
		Assert.Equal(new[] { "shade", "shade_edge", "shade_noise", "shade_states" }, result.Capabilities);
		Assert.Contains("edge", result.UsedBuiltIns);
		Assert.Equal(new[] { "hairline", "fire", "grain", "streak", "falloff", "lip", "foot", "lip_light" },
			result.File.Items.OfType<CShadeParam>().Select(p => p.Name));
		Assert.Equal(new CShadeCost(0, 0), result.Cost);
	}

	[Fact]
	public void Brushed_is_written_with_the_sentinel_and_its_values_in_four_slots()
	{
		CShadeChecked result = Brushed();
		CShadeGodotShader shader = CShadeGodotWriter.Write(result);

		Assert.Contains("uniform float openhoi_ok = 1.0;", shader.Code);
		Assert.Contains("uniform vec4 s_hairline : source_color = ", shader.Code);
		Assert.Equal(4, result.InstanceSlots);
		Assert.Equal(EShadeBlend.Mix, shader.Blend);
		Assert.False(shader.ReadsScreen);
	}

	[Fact]
	public void A_nodes_own_colour_is_handed_over_as_written_and_never_as_linear_light()
	{
		string code = CShadeGodotWriter.Write(Brushed("hairline", "fire")).Code;
		Assert.DoesNotContain(code.Split('\n'), line => line.StartsWith("instance uniform") && line.Contains("source_color"));
	}

	[Fact]
	public void Every_param_of_brushed_set_for_each_node_still_fits()
	{
		CShadeChecked result = Brushed("hairline", "fire", "grain", "streak", "falloff", "lip", "foot");

		Assert.Empty(Reports(result));
		Assert.Equal(8, result.InstanceSlots);
		Assert.True(result.InstanceSlots <= CShadeInstancePacking.Limit);
		CShadeGodotWriter.Write(result);
	}
}
