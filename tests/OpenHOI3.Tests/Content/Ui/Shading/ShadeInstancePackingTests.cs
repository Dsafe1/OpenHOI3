using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Shading;
using static OpenHOI3.Tests.Content.Ui.Shading.ShadeFixture;

namespace OpenHOI3.Tests.Content.Ui.Shading;

/// <summary>
/// A node's own values packed into per-instance uniforms, at most 16 a shader (<c>docs/mechanics/uilanguage.md</c>,
/// section 15.4): only what a file uses, the widest first, each into the first slot with room.
/// </summary>
public class ShadeInstancePackingTests
{
	private static List<string> Layout(IEnumerable<CShadeInstanceValue> packed) =>
		packed.Select(v => $"{v.Name}@{v.Slot}.{v.Offset}").ToList();

	[Fact]
	public void What_the_tail_always_needs_takes_two_slots()
	{
		CShadeChecked result = Surface("\treturn vec4(1.0);");

		Assert.Equal(new[] { "shape@0.0", "size@1.0", "pixel@1.2" }, Layout(result.Instance));
		Assert.Equal(2, result.InstanceSlots);
	}

	[Fact]
	public void The_states_go_four_to_a_slot_beside_the_size_and_the_pixel()
	{
		CShadeChecked result = Surface("\treturn vec4(hover + held + chosen + checked + disabled + urgent + focus + open + changed + seed);");

		Assert.Empty(Reports(result));
		Assert.Equal(
			new[]
			{
				"shape@0.0", "size@1.0", "pixel@1.2", "seed@1.3", "hover@2.0", "held@2.1", "chosen@2.2", "checked@2.3",
				"disabled@3.0", "urgent@3.1", "focus@3.2", "open@3.3", "changed@4.0",
			},
			Layout(result.Instance));
	}

	[Fact]
	public void A_nodes_own_params_are_packed_with_the_rest_and_a_colour_keeps_a_slot_of_its_own()
	{
		CShadeChecked result = Check(@"shade 1
param float amount = 0.5;
param vec3 glow = vec3(1.0);
param color accent = #FF000080;
param vec2 lip = vec2(2.0, 5.0);
vec4 surface() { return vec4(glow * amount + vec3(lip, 0.0), 1.0) * accent; }", "amount", "glow", "accent", "lip");

		Assert.Empty(Reports(result));
		Assert.Equal(
			new[] { "shape@0.0", "accent@1.0", "glow@2.0", "pixel@2.3", "size@3.0", "lip@3.2", "amount@4.0" },
			Layout(result.Instance));
		CShadeInstanceValue accent = result.Instance.Single(v => v.Name == "accent");
		Assert.True(accent.Colour);
		Assert.Equal(new[] { 1.0, 0.0, 0.0, 128 / 255.0 }, accent.Defaults);
	}

	[Fact]
	public void Values_past_sixteen_slots_are_reported_with_the_count()
	{
		string parameters = string.Concat(Enumerable.Range(0, 15).Select(i => $"param vec4 p{i} = vec4(1.0);\n"));
		string sum = string.Join(" + ", Enumerable.Range(0, 15).Select(i => $"p{i}"));
		string[] perNode = Enumerable.Range(0, 15).Select(i => $"p{i}").ToArray();

		CShadeChecked result = Check($"shade 1\n{parameters}vec4 surface() {{ return {sum}; }}", perNode);

		Assert.Equal(
			"17:6: the node's own values need 17 per-instance uniforms (67 numbers, packed four to one), and a shader may have 16: set fewer params for each node, or use fewer states",
			Only(result));
		Assert.Equal(16, Check($"shade 1\n{parameters}vec4 surface() {{ return {sum}; }}", perNode[..14]).InstanceSlots);
	}

	[Fact]
	public void A_picture_or_a_name_the_file_lacks_is_not_set_for_each_node()
	{
		Assert.Equal(
			new[]
			{
				"1:1: 'missing' is set for each node, and the file has no param of that name",
				"2:15: the picture 'logo' cannot be set for each node: a picture is the material's",
			},
			Reports(Check("shade 1\nparam picture logo;\nvec4 surface() { return logo(uv); }", "missing", "logo")));
	}

	[Fact]
	public void The_layers_picture_brings_its_frame_and_base_its_fill()
	{
		Assert.Equal(new[] { "shape@0.0", "frame@1.0", "size@2.0", "pixel@2.2" }, Layout(Surface("\treturn picture(uv * picture_pixel);").Instance));
		Assert.Equal(new[] { "shape@0.0", "fill@1.0", "frame@2.0", "tint@3.0", "size@4.0", "pixel@4.2" },
			Layout(Surface("\treturn base * tint;").Instance));
	}
}
