using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Shading;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>
/// The registry (<c>docs/mechanics/uilanguage.md</c>, sections 5, 20.3 and 21): every entry has a schema where it has
/// keys, a capability and a version; every key a type it is read by; every block it names a schema that can be made.
/// </summary>
public class UiRegistryTests
{
	private static readonly CUiRegistry Registry = CUiRegistry.Standard;

	[Fact]
	public void Every_entry_has_a_name_a_capability_and_a_version_this_engine_has()
	{
		List<CUiEntry> entries = Registry.Entries().ToList();
		Assert.True(entries.Count > 300, $"only {entries.Count} entries");
		foreach (CUiEntry entry in entries)
		{
			Assert.False(string.IsNullOrWhiteSpace(entry.Name), entry.ToString());
			Assert.False(string.IsNullOrWhiteSpace(entry.CapabilityName), entry.Name);
			Assert.True(entry.Since == CUiVersion.First || entry.Since == CUiVersion.Later, $"{entry.Name} came in {entry.Since}");
			Assert.Null(entry.SupersededBy);
		}
		Assert.Equal(CUiVersion.First, Registry.Version);
	}

	[Fact]
	public void Every_kind_variant_and_effect_has_a_schema_and_a_line_for_the_reference()
	{
		foreach (CUiKind kind in Registry.Kinds.Values)
		{
			Assert.NotNull(kind.Schema);
			Assert.False(string.IsNullOrEmpty(kind.Doc), kind.Name);
			Assert.Equal(kind.IsElement, kind.GuiKeywords.Count > 0);
		}
		foreach (CUiVariant variant in Registry.LayerKinds.Values.Concat(Registry.AnimationKinds.Values).Concat(Registry.ChangeKinds.Values))
		{
			Assert.NotNull(variant.Schema);
			Assert.False(string.IsNullOrEmpty(variant.Doc), variant.Name);
		}
		foreach (var effect in Registry.Effects.Values)
		{
			Assert.False(string.IsNullOrEmpty(effect.Doc), effect.Name);
		}
	}

	[Fact]
	public void Every_key_has_a_type_and_every_block_and_word_it_names_can_be_made()
	{
		var seen = new HashSet<CUiSchema>();
		var pending = new Stack<CUiSchema>(Registry.Schemas()
			.Concat(Registry.TopLevel.Values.Where(key => key.Block is not null).Select(key => key.Block!(Registry)))
			.Append(Registry.ConditionsSchema).Append(Registry.ActionsSchema));
		while (pending.Count > 0)
		{
			CUiSchema schema = pending.Pop();
			if (!seen.Add(schema))
			{
				continue;
			}
			foreach (CUiKey key in schema.Keys.Append(schema.Each).OfType<CUiKey>())
			{
				Assert.True(key.Types.Count > 0, $"{schema.Name}'s {key.Name} has no type");
				foreach (CUiValueType type in key.Types)
				{
					switch (type.Type)
					{
						case EUiType.Block:
							Assert.NotNull(key.Block);
							CUiSchema block = key.Block!(Registry);
							if (!seen.Contains(block))
							{
								pending.Push(block);
							}
							break;
						case EUiType.Word:
							Assert.True(key.Words.Count > 0 || key.WordsFrom?.Invoke(Registry).Any() == true, $"{schema.Name}'s {key.Name} has no words");
							break;
						case EUiType.List:
						case EUiType.Pair:
						case EUiType.Edges:
							Assert.NotNull(key.Item);
							break;
					}
				}
			}
		}
		Assert.True(seen.Count > 40, $"only {seen.Count} schemas");
	}

	[Fact]
	public void A_kind_written_under_its_name_never_hides_a_key_every_one_of_its_table_takes()
	{
		Assert.Empty(Registry.AnimationKinds.Keys.Intersect(CUiAnimations.Common.Select(key => key.Name)));
		Assert.Empty(Registry.ChangeKinds.Keys.Intersect(CUiChangeKinds.Common.Select(key => key.Name)));
	}

	[Fact]
	public void The_capabilities_are_the_entries_names_and_the_families_they_name()
	{
		// The last four as stage 1's windows were built: a press done, a shield drawn, a list gliding, a fact published.
		foreach (string capability in new[] { "row", "meter", "meter_blocks", "fill", "hover", "brushed",
			"roll", "element", "ramp", "mix", "window", "theme", "density", "press", "shield", "glide", "fact", "deck", "scroll", "shut", "shade", "urgent", "node", "view", "print", "embolden",
			"item", "slider", "field", "press_right", "act", "openhoi_battle_marker" })
		{
			Assert.True(Registry.Has(capability), capability);
		}
		// Specified and read, their computing or drawing not built: a later version's (section 24) - the last three as src/Ui
		// was built: computed, not drawn.
		foreach (string capability in new[] { "snow", "tilt", "glass",
			"clip_shape" })
		{
			Assert.False(Registry.Has(capability), capability);
			Assert.Equal(CUiVersion.Later, Registry.Capabilities[capability]);
			Assert.True(Registry.WithVersion(CUiVersion.Later).Has(capability), capability);
		}
		Assert.False(Registry.Has("hologram"));
	}

	/// <summary>A file that names in <c>requires</c> what a key of its own carries is read, wherever the key stands.</summary>
	[Fact]
	public void Every_capability_a_key_carries_is_one_a_file_may_require()
	{
		List<CUiKey> keys = Registry.EveryKey().ToList();
		Assert.True(keys.Count > 200, $"only {keys.Count} keys");
		foreach (string capability in keys.Select(key => key.Capability).OfType<string>().Concat(keys.SelectMany(key => key.WordCapabilities.Values)).Distinct())
		{
			Assert.True(Registry.Capabilities.ContainsKey(capability), capability);
		}
		foreach (string capability in new[] { "item_text", "shut_point", "animation_wakes", "animation_back", "animation_stay", "deck_close", "tooltips_beside", "top_bar_over", "sound_leave", "theme_animation", "theme_codes", "theme_cursors",
			"theme_effect", "theme_material", "theme_picture", "theme_sound" })
		{
			Assert.True(Registry.Has(capability), capability);
		}
	}

	[Fact]
	public void The_shading_built_ins_are_rows_of_the_registry_with_their_capabilities()
	{
		Assert.Equal(CShadeBuiltIns.All.Count, Registry.ShadeBuiltIns.Count);
		Assert.Equal("shade_noise", Registry.ShadeBuiltIns["hash"].CapabilityName);
		Assert.Equal(CUiVersion.First, Registry.ShadeBuiltIns["edge"].Since);
		foreach (string capability in CShadeBuiltIns.Capabilities.Where(capability => capability != "shade_group"))
		{
			Assert.True(Registry.Has(capability), capability);
		}
		// `content` is reserved and not built: its capability waits for a later version, and a file requiring it is
		// told so.
		Assert.False(Registry.Has("shade_group"));
		Assert.Equal(CUiVersion.Later, Registry.Capabilities["shade_group"]);
		Assert.True(Registry.WithVersion(CUiVersion.Later).Has("shade_group"));
		Assert.Equal(CUiVersion.First, CUiVersion.OfShade(1));
	}

	[Fact]
	public void The_stage_0_set_of_section_22_2_is_registered()
	{
		foreach (string kind in new[] { "row", "column", "grid", "stack", "free", "label", "rule", "picture", "spacer", "key", "button", "icon", "text" })
		{
			Assert.True(Registry.Kinds.ContainsKey(kind), kind);
		}
		Assert.True(Registry.Materials.ContainsKey("brushed"));
		Assert.Equal(new[] { "theme", "density" }, Registry.Axes.Keys);
	}
}
