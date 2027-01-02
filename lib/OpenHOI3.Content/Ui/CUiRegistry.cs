using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Effects;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Shading;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// The registry of the interface language (<c>docs/mechanics/uilanguage.md</c>, sections 5 and 21): every node kind,
/// key, value type, layer kind, condition, source, format, action, animation, ease, effect, material, change kind,
/// marker and axis there is, each with its schema, its capability's name and the version that added it. A table of
/// constants, not state: <see cref="Standard"/> is the engine's, and the reader, the validation and the reference are
/// all walked from it. A capability is added by a row of one of its tables (section 21.2), and an instance with a row
/// more (<see cref="WithKind"/>, <see cref="WithVersion"/>) is how a test follows that path without changing the engine's.
/// </summary>
public sealed class CUiRegistry
{
	private CUiRegistry(CUiVersion version, IEnumerable<CUiKind> kinds, IEnumerable<CUiEffectKind> effects)
	{
		Version = version;
		Kinds = Table(kinds, kind => kind.Name);
		Effects = Table(effects, effect => effect.Name);
		LayerKinds = Table(CUiLayerKinds.All, kind => kind.Name);
		AnimationKinds = Table(CUiAnimations.All, kind => kind.Name);
		ChangeKinds = Table(CUiChangeKinds.All, kind => kind.Name);
		Materials = Table(CUiMaterials.All, material => material.Name);
		TokenGroups = Table(CUiTokenGroups.All, group => group.Name);
		States = Table(CUiStates.All, state => state.Name);
		Sources = Table(CUiSources.All, source => source.Name);
		Formats = Table(CUiFormats.All, format => format.Name);
		Functions = Table(CUiFunctions.All, function => function.Name);
		Anchors = Table(CUiAnchors.All, anchor => anchor.Name);
		Axes = Table(CUiAxes.All, axis => axis.Name);
		MarkerKinds = Table(CUiMarkerKinds.All, marker => marker.Name);
		OwnWindows = Table(CUiOwnWindows.All, window => window.Name);
		ValueTypes = CUiValueTypes.All;
		Eases = new HashSet<string>(CUiEases.Names, StringComparer.OrdinalIgnoreCase);
		ShadeBuiltIns = Table(CShadeBuiltIns.All.Select(ShadeEntry), entry => entry.Name);

		ConditionsSchema = new CUiSchema("a when", CUiConditions.All);
		ActionsSchema = new CUiSchema("a press", CUiActions.All);
		AnimationSchema = new CUiSchema("an animation", CUiAnimations.Common
			.Concat(AnimationKinds.Keys.Select(name => CUiKeys.Either(CUiKeys.Block(name, r => r.AnimationSchema), CUiKeys.Any(name))
				with { Repeats = true, Capability = name })))
		{
			Kinded = EUiKinded.Animation,
		};
		ChangeSchema = new CUiSchema("a change", CUiChangeKinds.Common
			.Concat(ChangeKinds.Keys.Select(name => CUiKeys.Either(CUiKeys.Block(name, r => r.ChangeSchema), CUiKeys.Colour(name))
				with { Repeats = true, Capability = name })))
		{
			Kinded = EUiKinded.Change,
		};
		// A layer of a style that inherits may leave its kind to the layer of its name in the style it inherits, as a state
		// does: whether one of the chain gives it is the cross check's (CUiCrossCheck.StyleLayers).
		LayerSchema = new CUiSchema("a layer", CUiLayerKinds.Common) { Kinded = EUiKinded.Layer, OpenWith = "material" };
		LayerOverrideSchema = new CUiSchema("a layer's change", CUiLayerKinds.Common) { Kinded = EUiKinded.Layer, Open = true };
		LayersSchema = new CUiSchema("a style's layers", Array.Empty<CUiKey>())
		{
			Each = CUiKeys.Block("layer", r => r.LayerSchema) with { Doc = "a layer, under a name of the style's own" },
		};
		StateSchema = new CUiSchema("a state", StateKeys())
		{
			Each = CUiKeys.Block("layer", r => r.LayerOverrideSchema) with { Doc = "a layer of the style's, by its name" },
		};
		StyleSchema = new CUiSchema("a style", StyleKeys()
			.Concat(States.Keys.Select(state => CUiKeys.Block(state, r => r.StateSchema) with { Capability = state })))
		{
			WhenOwner = r => r.StateSchema,
		};
		TokensSchema = new CUiSchema("tokens", TokenGroups.Values.Select(group => CUiKeys.Block(group.Name, _ =>
			new CUiSchema($"{group.Name} tokens", Array.Empty<CUiKey>()) { Each = group.Value with { Name = group.Name } })
			with { Capability = group.Name, Doc = group.Doc }));
		DensitySchema = new CUiSchema("a density", new[]
		{
			CUiKeys.Name("name"), CUiKeys.Text("title"), CUiKeys.Name("parent") with { Doc = "the density whose tokens it begins from" },
			CUiKeys.Bool("offered") with { Default = "yes", Doc = "whether the player is given it to choose; `no`: had by its `below` alone" },
			CUiKeys.Length("below") with { Doc = "taken by itself on a canvas narrower" },
			CUiKeys.Number("least_scale", 0, 4) with { Doc = "had only where a unit is drawn at least so many pixels large; under it the default is", Capability = "density_scale" },
			CUiKeys.Block("tokens", r => r.TokensSchema),
		});
		GroundSchema = new CUiSchema("a ground", new[] { CUiKeys.Name("name"), CUiKeys.Block("tokens", r => r.TokensSchema) });
		CanvasSchema = new CUiSchema("the canvas", new[]
		{
			CUiKeys.Number("least_scale", 0.25, 1) with { Doc = "the least the canvas is shrunk by to fit a small window" },
		});
		ThemeSchema = new CUiSchema("a theme", new[]
		{
			CUiKeys.Name("name"), CUiKeys.Text("title"), CUiKeys.Name("parent"), CUiKeys.Bool("default"),
			CUiKeys.Bool("offered") with { Default = "yes", Doc = "whether the options show it; `no`: had by its name alone, or by another's `by_nation`", Capability = "theme_by_nation" },
			CUiKeys.Block("by_nation", _ => Open("a theme's nations")) with { Doc = "the theme had in its place while a nation is played: `{ SOV = poster_brick }`", Capability = "theme_by_nation" },
			CUiKeys.List("prepare", CUiValueTypes.Text) with { Doc = "pictures read while a game loads: those its styles draw only under a condition, which would be read as a page first opens", Capability = "theme_prepare" },
			CUiKeys.Word("dates", "as_written", "day_first") with { Doc = "every date a window or a tooltip shows: as the game writes it, or as the top bar's, `15 February 1936`" },
			CUiKeys.Word("manpower", "as_top_bar", "as_written") with { Default = "as_top_bar", Doc = "manpower on every screen and tooltip, where `hud.txt` has the top bar write it short: as the top bar does, or as the original writes it", Capability = "theme_manpower" },
			CUiKeys.Block("tokens", r => r.TokensSchema),
			CUiKeys.Block("style", r => r.StyleSchema) with { Repeats = true, Doc = "a style standing, under this theme, before the top level's" },
			CUiKeys.Block("density", r => r.DensitySchema) with { Repeats = true, Doc = "what a density changes under this theme alone" },
			CUiKeys.Word("codes", "keep", "theme") with { Default = "keep", Doc = "what a text that keeps the original's colour escapes does under this theme: `theme`, each letter its `colour.code_X`", Capability = "theme_codes" },
			CUiKeys.Block("material", r => r.MaterialSchema) with { Repeats = true, Doc = "a material standing, under this theme, before the top level's or the engine's", Capability = "theme_material" },
			CUiKeys.Block("ground", r => r.GroundSchema) with { Repeats = true, Doc = "what its tokens are on some of its plates, for all that stands on them", Capability = "ground" },
			CUiKeys.Block("effect", r => r.EffectSchema) with { Repeats = true, Doc = "an effect standing before the top level's", Capability = "theme_effect" },
			CUiKeys.Block("animation", r => r.NamedAnimationSchema) with { Repeats = true, Doc = "an animation standing before the top level's", Capability = "theme_animation" },
			CUiKeys.Block("picture", _ => InPlace) with { Repeats = true, Doc = "a picture drawn, wherever a window names it, in place of another", Capability = "theme_picture" },
			CUiKeys.Block("sound", _ => InPlace) with { Repeats = true, Doc = "a sound played in place of another", Capability = "theme_sound" },
			CUiKeys.Text("cursors") with { Doc = "the folder of its mouse cursors, by the original's names, or `original`: the install's own", Capability = "theme_cursors" },
			CUiKeys.Block("ramp", _ => Ramp) with { Repeats = true, Doc = "a number made a colour: `{ name = threat at = { 0 @colour.dim } }`" },
		});
		WindowSchema = CUiSharedKeys.Of("a window", true, CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiWindowKind.WindowKeys);
		TemplateSchema = new CUiSchema("a template", new[]
		{
			CUiKeys.Name("name"),
			CUiKeys.List("params", CUiValueTypes.Name) with { Doc = "the parameters a use must give" },
			CUiKeys.Block("defaults", _ => Open("a template's defaults")) with { Doc = "parameters a use may give, with what they are where not" },
		}) { TakesNodes = true };
		PatchSchema = new CUiSchema("a patch", new[]
		{
			CUiKeys.Name("window"), CUiKeys.Name("template"),
			new CUiKey("when") { Types = new[] { CUiValueTypes.Block }, Block = r => r.ConditionsSchema, IsWhen = true },
			CUiKeys.Block("replace", _ => PatchReplace) with { Repeats = true },
			CUiKeys.Block("add", _ => PatchAdd) with { Repeats = true },
			CUiKeys.Block("set", _ => PatchSet) with { Repeats = true },
			CUiKeys.List("hide", CUiValueTypes.Name) with { Repeats = true },
		}) { WhenOwner = r => r.ConditionsSchema };
		ColumnsSchema = new CUiSchema("a columns set", new[]
		{
			CUiKeys.Name("name"),
			CUiKeys.Block("col", _ => Column) with { Repeats = true },
		});
		MaterialSchema = new CUiSchema("a material", new[]
		{
			CUiKeys.Name("name"),
			CUiKeys.Text("shader") with { Doc = "a .shade file of the mod's, by its path" },
			CUiKeys.Block("params", _ => new CUiSchema("a material's parameters", Array.Empty<CUiKey>()) { Open = true, Formulas = true }),
			CUiKeys.Colour("fallback") with { Doc = "what the layer is filled with where the shader cannot be used" },
		});
		EffectSchema = new CUiSchema("an effect", new[] { CUiKeys.Name("name"), CUiKeys.Name("kind") })
		{
			Kinded = EUiKinded.Effect, KindRequired = true,
		};
		NamedAnimationSchema = AnimationSchema.With(CUiKeys.Name("name"));
		MarkerSchema = new CUiSchema("a marker", new[]
		{
			CUiKeys.Name("name"), CUiKeys.Name("style"),
			CUiKeys.Name("theme") with { Doc = "the marker as this theme alone has it, whole, in place of the one declared for all", Capability = "theme_marker" },
			CUiKeys.Length("reach") with { Default = "24", Doc = "how far from its place a click on the map is a click on what it marks" },
			CUiKeys.Pair("offset") with { Doc = "how far from its place its middle stands: `{ 0 -30 }`, over it" },
			CUiKeys.Length("lift") with { Default = "0", Doc = "how far above its place it stands once the camera is at `lifts`' second height, so that what is there is seen under it" },
			CUiKeys.Pair("lifts") with { Doc = "the camera's heights between which it goes up by `lift` as the camera rises: `{ 190 330 }`" },
			CUiKeys.Integer("most", 0) with { Doc = "how many are shown at once at the most, the largest battles; of the allied battles' marker" },
			CUiKeys.Pair("fades") with { Doc = "the camera's heights between which it is gone as the camera rises: `{ 300 420 }`; of the allied battles' marker" },
			CUiKeys.Block("views", _ => MarkerViews) with { Doc = "a second view from far off, and the camera's heights it is opened and closed at", Capability = "marker_views" },
			CUiWindowKind.Animation("enter") with { Doc = "how it comes, the first time it is there to be seen" },
			CUiWindowKind.Animation("leave") with { Doc = "how it goes, as what it marks is over" },
		}) { TakesNodes = true };

		TopLevel = Table(new[]
		{
			CUiKeys.List("requires", CUiValueTypes.Name) with { Repeats = true, Doc = "the capabilities the file needs" },
			CUiKeys.Block("theme", r => r.ThemeSchema) with { Repeats = true },
			CUiKeys.Block("density", r => r.DensitySchema) with { Repeats = true },
			CUiKeys.Block("canvas", r => r.CanvasSchema) with { Repeats = true, Doc = "how small the canvas may be drawn" },
			CUiKeys.Block("style", r => r.StyleSchema) with { Repeats = true },
			CUiKeys.Block("columns", r => r.ColumnsSchema) with { Repeats = true },
			CUiKeys.Block("template", r => r.TemplateSchema) with { Repeats = true },
			CUiKeys.Block("window", r => r.WindowSchema) with { Repeats = true },
			CUiKeys.Block("patch", r => r.PatchSchema) with { Repeats = true },
			CUiKeys.Block("material", r => r.MaterialSchema) with { Repeats = true },
			CUiKeys.Block("effect", r => r.EffectSchema) with { Repeats = true },
			CUiKeys.Block("animation", r => r.NamedAnimationSchema) with { Repeats = true },
			CUiKeys.Block("marker", r => r.MarkerSchema) with { Repeats = true },
			CUiKeys.List("masks", CUiValueTypes.Name) with { Repeats = true, Doc = "sprites that are masks, to be tinted" },
		}, key => key.Name);

		Capabilities = GatherCapabilities();
	}

	/// <summary>The engine version this registry is of: a capability added later is not had.</summary>
	public CUiVersion Version { get; }

	public IReadOnlyDictionary<string, CUiKind> Kinds { get; }
	public IReadOnlyDictionary<string, CUiEffectKind> Effects { get; }
	public IReadOnlyDictionary<string, CUiVariant> LayerKinds { get; }
	public IReadOnlyDictionary<string, CUiVariant> AnimationKinds { get; }
	public IReadOnlyDictionary<string, CUiVariant> ChangeKinds { get; }
	public IReadOnlyDictionary<string, CUiEngineMaterial> Materials { get; }
	public IReadOnlyDictionary<string, CUiTokenGroup> TokenGroups { get; }
	public IReadOnlyDictionary<string, CUiEntry> States { get; }
	public IReadOnlyDictionary<string, CUiSource> Sources { get; }
	public IReadOnlyDictionary<string, CUiFormat> Formats { get; }
	public IReadOnlyDictionary<string, CUiFunction> Functions { get; }
	public IReadOnlyDictionary<string, CUiAnchor> Anchors { get; }
	public IReadOnlyDictionary<string, CUiAxis> Axes { get; }
	public IReadOnlyDictionary<string, CUiMarkerKind> MarkerKinds { get; }

	/// <summary>The engine's own windows, which no <c>.gui</c> file declares.</summary>
	public IReadOnlyDictionary<string, CUiOwnWindow> OwnWindows { get; }
	public IReadOnlyList<CUiValueType> ValueTypes { get; }
	public IReadOnlySet<string> Eases { get; }

	/// <summary>
	/// The shading language's built-ins (section 15.4) as rows of the registry: each its name, its capability
	/// (<c>shade</c>, <c>shade_noise</c>...) and the engine version its language version came in
	/// (<see cref="CUiVersion.OfShade"/>); one reserved and not built (<c>content</c>) waits for a later version.
	/// </summary>
	public IReadOnlyDictionary<string, CUiEntry> ShadeBuiltIns { get; }

	private static CUiEntry ShadeEntry(CShadeBuiltIn builtIn) => new(builtIn.Name)
	{
		Capability = builtIn.Capability,
		Since = builtIn.Available ? CUiVersion.OfShade(builtIn.Version) : CUiVersion.Later,
		Doc = builtIn.Is,
	};

	/// <summary>A file's top-level keys, each with the schema of its block (section 6).</summary>
	public IReadOnlyDictionary<string, CUiKey> TopLevel { get; }

	/// <summary>Every capability's name, with the earliest version any row of it came in.</summary>
	public IReadOnlyDictionary<string, CUiVersion> Capabilities { get; }

	public CUiSchema ConditionsSchema { get; }
	public CUiSchema ActionsSchema { get; }
	public CUiSchema AnimationSchema { get; }
	public CUiSchema NamedAnimationSchema { get; }
	public CUiSchema ChangeSchema { get; }
	public CUiSchema LayerSchema { get; }
	public CUiSchema LayerOverrideSchema { get; }
	public CUiSchema LayersSchema { get; }
	public CUiSchema StateSchema { get; }
	public CUiSchema StyleSchema { get; }
	public CUiSchema TokensSchema { get; }
	public CUiSchema ThemeSchema { get; }
	public CUiSchema DensitySchema { get; }
	public CUiSchema GroundSchema { get; }
	public CUiSchema CanvasSchema { get; }
	public CUiSchema WindowSchema { get; }
	public CUiSchema TemplateSchema { get; }
	public CUiSchema PatchSchema { get; }
	public CUiSchema ColumnsSchema { get; }
	public CUiSchema MaterialSchema { get; }
	public CUiSchema EffectSchema { get; }
	public CUiSchema MarkerSchema { get; }

	/// <summary>A marker's second view (section 11.7).</summary>
	public static readonly CUiSchema MarkerViews = new("a marker's views", new[]
	{
		CUiKeys.Number("opens", least: 0) with { Doc = "the camera's height it opens under, coming down: from there it stands as it is laid out" },
		CUiKeys.Number("closes", least: 0) with { Doc = "the height it closes over, rising; higher than `opens`, so that it never goes to and fro at one height" },
		CUiKeys.Point("size") with { Doc = "its box in the far view, in the middle of its own: what is pressed and pointed at there" },
		CUiKeys.Length("grip") with { Default = "3", Doc = "how far past its box, in either view, it is still pressed and pointed at" },
		CUiKeys.Motion("as") with { Doc = "a `motion` token for the way from the one to the other" },
		CUiKeys.Time("time") with { Default = "0.22" },
		CUiKeys.Ease("ease") with { Default = "in_out_cubic" },
		CUiKeys.Time("wait") with { Default = "0.08", Doc = "how long the pointer has to be on a small one before it opens under it" },
	});

	public static readonly CUiSchema Ramp = new("a ramp", new[]
	{
		CUiKeys.Name("name"),
		CUiKeys.List("at", CUiValueTypes.Any) with { Repeats = true, Doc = "`{ figure colour }`, a stop" },
	});

	public static readonly CUiSchema InPlace = new("what a theme has in place of another", new[]
	{
		CUiKeys.Text("name") with { Doc = "what the windows and the styles call it: a sprite, a sound of the game's, or a file by its path" },
		CUiKeys.Text("file") with { Doc = "what stands for it: a file of the mod's, a sprite or a sound of the game's" },
	});

	public static readonly CUiSchema PatchReplace = new("a patch's replace", new[] { CUiKeys.Name("block") }) { TakesNodes = true };

	public static readonly CUiSchema PatchAdd = new("a patch's add", new[]
	{
		CUiKeys.Name("block"),
		CUiKeys.Word("at", "start", "end") with { Default = "end" },
		CUiKeys.Name("before"),
		CUiKeys.Name("after"),
	}) { TakesNodes = true };

	public static readonly CUiSchema PatchSet = new("a patch's set", new[] { CUiKeys.Name("node") }) { Open = true };

	public static readonly CUiSchema Column = new("a column", new[]
	{
		CUiKeys.Name("name"),
		CUiKeys.Length("width"),
		CUiKeys.Length("least"),
		CUiKeys.Length("most"),
		CUiKeys.Word("align", "left", "centre", "right") with { Default = "left" },
	});

	public static readonly CUiSchema Corners = new("corners", new[]
	{
		CUiKeys.Length("upper_left"), CUiKeys.Length("upper_right"), CUiKeys.Length("lower_left"), CUiKeys.Length("lower_right"),
	});

	public static readonly CUiSchema Notches = new("a shape's notches", new[] { CUiKeys.Length("left"), CUiKeys.Length("right") });

	public static readonly CUiSchema Shape = new("a shape", new[]
	{
		CUiKeys.Either(CUiKeys.Length("cut"), CUiKeys.Block("cut", _ => Corners)) with { Doc = "a straight cut at each corner, or one for all" },
		CUiKeys.Either(CUiKeys.Length("round"), CUiKeys.Block("round", _ => Corners)) with { Doc = "a radius at each corner, or one for all" },
		CUiKeys.Block("notch", _ => Notches) with { Doc = "a side pushed in to a point at its middle, so far: an arrow's tail" },
		CUiKeys.Number("slant") with { Default = "0", Doc = "its head so far to the right of its foot, or to the left where under nought; no shadow's" },
	});

	public static readonly CUiSchema Sounds = new("a style's sounds", new[]
	{
		CUiKeys.Sound("hover"), CUiKeys.Sound("press"),
		CUiKeys.Sound("leave") with { Doc = "as the pointer or the keyboard's choice leaves it, but after a press of it", Capability = "sound_leave" },
		CUiKeys.Number("volume", 0, 1) with { Default = "1", Doc = "how loud a file of the mod's is, beside the player's volume" },
		// A window coming and going plays nothing yet, nor is a repeat held off (src/Ui).
		CUiKeys.Sound("open") with { Since = CUiVersion.Later }, CUiKeys.Sound("close") with { Since = CUiVersion.Later },
		CUiKeys.Time("once") with { Doc = "a repeat held off this long", Since = CUiVersion.Later },
	});

	/// <summary>What a style's <c>text</c> block holds: a text's keys (section 9.4).</summary>
	public static readonly CUiSchema TextBlock = new("a style's text", CUiSharedKeys.TextKeys.Where(key => key.Name is not ("change" or "sample")));

	/// <summary>What a state of a style may change (section 9.3), beside its layers by their names.</summary>
	private static IEnumerable<CUiKey> StateKeys() => new[]
	{
		CUiKeys.Block("text", _ => TextBlock),
		CUiKeys.Edges("pad"),
		CUiKeys.Number("raise", 0, 1) with { Doc = "in a `lean` group: how far it stands up off the plane, by the group's `raise_` keys", Capability = "raise" },
		CUiKeys.Number("lift"), CUiKeys.Point("shift") with { Doc = "moved so many units, across and down" },
		CUiKeys.Number("opacity", 0, 1),
		CUiKeys.Number("scale", least: 0),
		CUiKeys.Block("shape", _ => Shape),
		CUiKeys.Motion("transition") with { Doc = "how coming into this state is shown" },
	};

	/// <summary>A style's own keys (section 9), its states' blocks added from the table of states.</summary>
	private static IEnumerable<CUiKey> StyleKeys() => new[]
	{
		CUiKeys.Name("name"),
		CUiKeys.Name("parent"),
		CUiKeys.Name("ground") with { Doc = "the theme's ground that begins with it, for all that is in it and laid over it; `none` ends one", Capability = "ground" },
		CUiKeys.Block("shape", _ => Shape),
		CUiKeys.Block("layers", r => r.LayersSchema),
		CUiKeys.Block("text", _ => TextBlock),
		CUiKeys.Edges("pad"),
		CUiKeys.Number("raise", 0, 1) with { Doc = "in a `lean` group: how far it stands up off the plane, by the group's `raise_` keys", Capability = "raise" },
		CUiKeys.Number("lift"), CUiKeys.Point("shift") with { Doc = "moved so many units, across and down" },
		CUiKeys.Number("opacity", 0, 1),
		CUiKeys.Number("scale", least: 0),
		CUiKeys.Motion("transition"),
		CUiKeys.Block("sound", _ => Sounds),
		CUiKeys.Block("change", r => r.ChangeSchema),
		CUiKeys.Word("snap", "pixel", "unit", "none"),
		new CUiKey("when") { Types = new[] { CUiValueTypes.Block }, Block = r => r.ConditionsSchema, IsWhen = true, Repeats = true },
		CUiKeys.Block("state", r => r.StateSchema.With(CUiKeys.Name("name"))) with { Repeats = true, Doc = "a state of the mod's own, by its name" },
	};

	private static CUiSchema Open(string name) => new(name, Array.Empty<CUiKey>()) { Open = true };

	/// <summary>A copy of this registry with a kind added, or put in the place of the kind of its name.</summary>
	public CUiRegistry WithKind(CUiKind kind)
	{
		var kinds = Kinds.Values.Where(other => !other.Name.Equals(kind.Name, StringComparison.OrdinalIgnoreCase)).Append(kind);
		return new CUiRegistry(Version, kinds, Effects.Values);
	}

	/// <summary>A copy of this registry with an effect added, or put in the place of the effect of its name.</summary>
	public CUiRegistry WithEffect(CUiEffectKind effect)
	{
		var effects = Effects.Values.Where(other => !other.Name.Equals(effect.Name, StringComparison.OrdinalIgnoreCase)).Append(effect);
		return new CUiRegistry(Version, Kinds.Values, effects);
	}

	/// <summary>The same tables, as an engine of another version has them.</summary>
	public CUiRegistry WithVersion(CUiVersion version)
	{
		return new CUiRegistry(version, Kinds.Values, Effects.Values);
	}

	/// <summary>Whether this engine has a capability: a row of it came in this version or before.</summary>
	public bool Has(string capability)
	{
		return Capabilities.TryGetValue(capability, out CUiVersion since) && since <= Version;
	}

	/// <summary>Every entry of every table, for the reference and for the test that each has a schema, a capability and a version.</summary>
	public IEnumerable<CUiEntry> Entries()
	{
		foreach (CUiKind kind in Kinds.Values)
		{
			yield return kind;
			foreach (CUiKey key in kind.Schema.Keys)
			{
				yield return key;
			}
		}
		foreach (CUiEffectKind effect in Effects.Values)
		{
			yield return effect;
			foreach (CUiKey key in effect.Schema.Keys)
			{
				yield return key;
			}
		}
		foreach (IEnumerable<CUiVariant> table in new[] { LayerKinds.Values, AnimationKinds.Values, ChangeKinds.Values })
		{
			foreach (CUiVariant variant in table)
			{
				yield return variant;
				foreach (CUiKey key in variant.Schema.Keys)
				{
					yield return key;
				}
			}
		}
		IEnumerable<CUiEntry> rows = Materials.Values.Cast<CUiEntry>().Concat(TokenGroups.Values).Concat(States.Values)
			.Concat(Sources.Values).Concat(Formats.Values).Concat(Functions.Values).Concat(Anchors.Values).Concat(Axes.Values)
			.Concat(MarkerKinds.Values).Concat(OwnWindows.Values).Concat(ValueTypes).Concat(TopLevel.Values).Concat(ConditionsSchema.Keys)
			.Concat(ActionsSchema.Keys).Concat(ShadeBuiltIns.Values);
		foreach (CUiEntry row in rows)
		{
			yield return row;
		}
	}

	/// <summary>The schemas every entry with keys has, for the test of section 20.3.</summary>
	public IEnumerable<CUiSchema> Schemas()
	{
		foreach (CUiKind kind in Kinds.Values)
		{
			yield return kind.Schema;
		}
		foreach (CUiEffectKind effect in Effects.Values)
		{
			yield return effect.Schema;
		}
		foreach (CUiVariant variant in LayerKinds.Values.Concat(AnimationKinds.Values).Concat(ChangeKinds.Values))
		{
			yield return variant.Schema;
		}
	}

	/// <summary>Every key a file may write, at its top level or however deep in the blocks below it.</summary>
	public IEnumerable<CUiKey> EveryKey()
	{
		var seen = new HashSet<CUiKey>(ReferenceEqualityComparer.Instance);
		var left = new Queue<CUiKey>(TopLevel.Values.Concat(Schemas().SelectMany(schema => schema.Keys)).Concat(LayerSchema.Keys)
			.Concat(StateSchema.Keys).Concat(ConditionsSchema.Keys).Concat(ActionsSchema.Keys));
		while (left.TryDequeue(out CUiKey? key))
		{
			if (!seen.Add(key))
			{
				continue;
			}
			yield return key;
			if (key.Block?.Invoke(this) is not { } block)
			{
				continue;
			}
			foreach (CUiKey below in block.Each is { } each ? block.Keys.Append(each) : block.Keys)
			{
				left.Enqueue(below);
			}
		}
	}

	private Dictionary<string, CUiVersion> GatherCapabilities()
	{
		var capabilities = new Dictionary<string, CUiVersion>(StringComparer.OrdinalIgnoreCase);
		void Add(string name, CUiVersion since)
		{
			if (!capabilities.TryGetValue(name, out CUiVersion known) || since < known)
			{
				capabilities[name] = since;
			}
		}
		void AddKeys(IEnumerable<CUiKey> keys, CUiEntry owner)
		{
			foreach (CUiKey key in keys)
			{
				// A key of a kind is of the kind's capability unless it names its own.
				if (key.Capability is not null)
				{
					Add(key.Capability, key.Since);
				}
				foreach (KeyValuePair<string, string> word in key.WordCapabilities)
				{
					Add(word.Value, key.WordSince.GetValueOrDefault(word.Key, key.Since));
				}
			}
			Add(owner.CapabilityName, owner.Since);
		}
		foreach (CUiKind kind in Kinds.Values)
		{
			AddKeys(kind.Schema.Keys, kind);
		}
		foreach (CUiEffectKind effect in Effects.Values)
		{
			AddKeys(effect.Schema.Keys, effect);
		}
		foreach (CUiVariant variant in LayerKinds.Values.Concat(AnimationKinds.Values).Concat(ChangeKinds.Values))
		{
			AddKeys(variant.Schema.Keys, variant);
		}
		foreach (CUiEntry row in Materials.Values.Cast<CUiEntry>().Concat(TokenGroups.Values).Concat(States.Values)
			.Concat(Sources.Values).Concat(Formats.Values).Concat(Functions.Values).Concat(Anchors.Values).Concat(Axes.Values)
			.Concat(MarkerKinds.Values).Concat(OwnWindows.Values).Concat(TopLevel.Values).Concat(ConditionsSchema.Keys).Concat(ActionsSchema.Keys)
			.Concat(ShadeBuiltIns.Values))
		{
			Add(row.CapabilityName, row.Since);
		}
		foreach (CUiKey key in EveryKey())
		{
			if (key.Capability is not null)
			{
				Add(key.Capability, key.Since);
			}
			foreach (KeyValuePair<string, string> word in key.WordCapabilities)
			{
				Add(word.Value, key.WordSince.GetValueOrDefault(word.Key, key.Since));
			}
		}
		return capabilities;
	}

	/// <summary>The engine's own; made after every static schema above, which its tables name.</summary>
	public static CUiRegistry Standard { get; } = new(CUiVersion.First, CUiKinds.All, CUiEffects.All);

	private static Dictionary<string, T> Table<T>(IEnumerable<T> rows, Func<T, string> name)
	{
		var table = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
		foreach (T row in rows)
		{
			table[name(row)] = row;
		}
		return table;
	}
}
