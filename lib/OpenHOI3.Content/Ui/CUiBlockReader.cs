using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Ui.Effects;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// Reads a block by its schema - the one validation, generic over the registry (<c>docs/mechanics/uilanguage.md</c>,
/// sections 5, 20.1 and 21.2). Each entry is, in this order: a key of the schema (or of the kind its <c>kind</c> names),
/// a child node where the block takes nodes, an entry of a name the mod chooses where the schema has one, or any key
/// where the schema is open. Anything else is reported with the nearest names there are: an unknown key is passed over,
/// an unknown kind of node makes the window or template it is in fail.
/// </summary>
internal static class CUiBlockReader
{
	/// <summary>A block's keys; its child nodes, where the schema takes them, added to <paramref name="children"/>.</summary>
	/// <param name="whenOwner">What a <c>when</c> in the block may set beside its conditions; the schema where not given.</param>
	public static CUiProps Read(ClausewitzNode block, CUiSchema schema, CUiRead read, List<CUiNode>? children, CUiSchema? whenOwner = null)
	{
		var props = new List<CUiProp>();
		var given = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		IReadOnlyList<CUiSchema> variants = Variants(block, schema, read, out CUiSchema? variant);
		bool open = schema.Open || (schema.OpenWith is { } with && block.Get(with) is not null);
		whenOwner ??= schema.WhenOwner?.Invoke(read.Registry);
		foreach (ClausewitzNode entry in block.Children)
		{
			if (entry.Key is null)
			{
				read.Report(entry.Line, entry.IsBlock
					? $"a block with no key in {schema.Name}; passed over"
					: $"`{entry.Value}` stands alone in {schema.Name}, where keys are wanted; passed over");
				continue;
			}
			CUiKey? key = schema.Find(entry.Key) ?? variant?.Find(entry.Key);
			if (key is null && variant is null)
			{
				key = variants.Select(other => other.Find(entry.Key)).FirstOrDefault(found => found is not null && Fits(found, entry));
			}
			if (key is not null && Fits(key, entry))
			{
				if (!key.Repeats && !given.Add(key.Name))
				{
					read.Report(entry.Line, $"`{key.Name}` is given twice in {schema.Name}; the first is taken");
					continue;
				}
				Superseded(key, entry.Line, read);
				if (key.Since > read.Registry.Version)
				{
					read.Report(entry.Line, $"`{key.Name}` came in OpenHOI3 {key.Since}; this engine is {read.Registry.Version}; passed over");
					continue;
				}
				string fault = "";
				CUiValue? value = key.IsWhen
					? When(entry, whenOwner ?? schema, read)
					: CUiValueReader.Read(entry, key, read, out fault);
				if (value is null)
				{
					read.Report(entry.Line, fault + "; passed over");
					continue;
				}
				props.Add(new CUiProp(key.Name, Canonical(key, value), entry.Line));
				continue;
			}
			if (entry.IsBlock && schema.TakesNodes && read.Registry.Kinds.TryGetValue(entry.Key, out CUiKind? kind))
			{
				if (children is not null && ReadNode(entry, kind, read) is { } node)
				{
					children.Add(node);
				}
				continue;
			}
			if (schema.Each is { } each && Fits(each, entry))
			{
				CUiValue? value = CUiValueReader.Read(entry, each, read, out string fault);
				if (value is null)
				{
					read.Report(entry.Line, $"`{entry.Key}`: {fault}; passed over");
					continue;
				}
				props.Add(new CUiProp(entry.Key, value, entry.Line));
				continue;
			}
			if (open)
			{
				CUiValue? value = (schema.Formulas || schema.OpenWith is not null) && CUiValueReader.Formula(entry, read) is { } formula ? formula
					: CUiValueReader.Read(entry, CUiKeys.Any(entry.Key), read, out _);
				props.Add(new CUiProp(entry.Key, value!, entry.Line) { Unchecked = true });
				continue;
			}
			if (key is not null)
			{
				read.Report(entry.Line, $"`{key.Name}` wants {CUiValueReader.Article(key.TypeNames)}, not " +
					$"{(entry.IsBlock ? "a block" : $"`{entry.Value}`")}; passed over");
				continue;
			}
			IEnumerable<string> names = schema.Keys.Select(k => k.Name).Concat(variant?.Keys.Select(k => k.Name) ?? Enumerable.Empty<string>());
			if (entry.IsBlock && schema.TakesNodes)
			{
				read.Fault(entry.Line, $"no kind of node is called `{entry.Key}`" + CUiNearest.Suggest(entry.Key, read.Registry.Kinds.Keys.Concat(names)));
				continue;
			}
			read.Report(entry.Line, $"`{entry.Key}` is no key of {schema.Name}" + CUiNearest.Suggest(entry.Key, names) + "; passed over");
		}
		return new CUiProps(props);
	}

	/// <summary>The nodes of a block that holds nothing else: a hole's filling, a patch's new block.</summary>
	public static IReadOnlyList<CUiNode> ReadNodes(ClausewitzNode block, CUiRead read)
	{
		var nodes = new List<CUiNode>();
		foreach (ClausewitzNode entry in block.Children)
		{
			if (entry.IsBlock && entry.Key is not null && read.Registry.Kinds.TryGetValue(entry.Key, out CUiKind? kind))
			{
				if (ReadNode(entry, kind, read) is { } node)
				{
					nodes.Add(node);
				}
				continue;
			}
			if (entry.IsBlock && entry.Key is not null)
			{
				read.Fault(entry.Line, $"no kind of node is called `{entry.Key}`" + CUiNearest.Suggest(entry.Key, read.Registry.Kinds.Keys));
				continue;
			}
			read.Report(entry.Line, $"`{entry.Key ?? entry.Value}` stands among nodes, where only nodes are; passed over");
		}
		return nodes;
	}

	/// <summary>A node of a kind of the registry's, with its keys and its children.</summary>
	public static CUiNode? ReadNode(ClausewitzNode entry, CUiKind kind, CUiRead read)
	{
		Superseded(kind, entry.Line, read);
		if (kind.Since > read.Registry.Version)
		{
			read.Fault(entry.Line, $"a {kind.Name} came in OpenHOI3 {kind.Since}; this engine is {read.Registry.Version}");
		}
		List<CUiNode>? children = kind.TakesNodes ? new List<CUiNode>() : null;
		CUiProps props = Read(entry, kind.Schema, read, children, kind.Schema.WithNodes(false));
		var node = new CUiNode(kind, props, children ?? (IReadOnlyList<CUiNode>)CUiNode.None, read.File, entry.Line);
		bool named = props.Get("name") is { } name && (name.Form == EUiValueForm.Param || name.Text.Length > 0);
		if (kind.IsElement && !named)
		{
			read.Fault(entry.Line, $"a {kind.Name} needs the name of its element of the .gui files");
		}
		else if (kind.Family == EUiKindFamily.Hole && !named)
		{
			read.Fault(entry.Line, "a block needs a name, which a use fills it by");
		}
		else if (ReferenceEquals(kind, read.Registry.Kinds.GetValueOrDefault("use")) && node.Template.Length == 0)
		{
			read.Fault(entry.Line, "a use needs the template it uses");
		}
		return node;
	}

	/// <summary>
	/// A <c>when</c>: its conditions, all of which must hold, and the keys of its owner it sets while they do
	/// (section 13.2). A <c>not</c> inside holds conditions alone.
	/// </summary>
	private static CUiValue When(ClausewitzNode entry, CUiSchema owner, CUiRead read)
	{
		CUiSchema conditions = read.Registry.ConditionsSchema;
		CUiSchema schema = ReferenceEquals(owner, conditions)
			? conditions
			: new CUiSchema($"a when of {owner.Name}", owner.Keys.Where(key => !key.IsWhen).Concat(conditions.Keys))
			{
				Each = owner.Each, Open = owner.Open,
			};
		if (!entry.IsBlock)
		{
			read.Report(entry.Line, "a when is a block of conditions");
			return new CUiValue { Form = EUiValueForm.Block, Block = CUiProps.Empty, Line = entry.Line };
		}
		CUiProps props = Read(entry, schema, read, null, conditions);
		return new CUiValue { Form = EUiValueForm.Block, Block = props, Line = entry.Line };
	}

	/// <summary>A <c>kind</c>'s value written as the registry writes it.</summary>
	private static CUiValue Canonical(CUiKey key, CUiValue value)
	{
		return key.Name == "kind" && value.Form == EUiValueForm.Text
			? new CUiValue { Form = EUiValueForm.Text, Text = value.Text.ToLowerInvariant(), Line = value.Line }
			: value;
	}

	/// <summary>
	/// For a block whose <c>kind</c> names a row of a table: that row's schema, and every row's where it names none, by
	/// which a key is still known. An unknown kind is reported with the kinds there are.
	/// </summary>
	private static IReadOnlyList<CUiSchema> Variants(ClausewitzNode block, CUiSchema schema, CUiRead read, out CUiSchema? variant)
	{
		variant = null;
		if (schema.Kinded == EUiKinded.None)
		{
			return Array.Empty<CUiSchema>();
		}
		(string table, IReadOnlyDictionary<string, CUiEntry> rows, Func<CUiEntry, CUiSchema> schemaOf) = Table(schema.Kinded, read.Registry);
		ClausewitzNode? kind = block.Get("kind");
		// An animation or a change written under its kind's name - `flash = { ... }` in a change - is of that kind.
		if (kind is null && schema.Kinded is EUiKinded.Animation or EUiKinded.Change && block.Key is { } implied
			&& rows.TryGetValue(implied, out CUiEntry? named))
		{
			variant = schemaOf(named);
			return new[] { variant };
		}
		if (kind is { IsBlock: false })
		{
			if (rows.TryGetValue(kind.Value!, out CUiEntry? row))
			{
				Superseded(row, kind.Line, read);
				variant = schemaOf(row);
				return new[] { variant };
			}
			read.Report(kind.Line, $"no {table} is called `{kind.Value}`; the kinds are {string.Join(", ", rows.Keys)}" +
				CUiNearest.Suggest(kind.Value!, rows.Keys));
		}
		else if (schema.KindRequired && (schema.Kinded != EUiKinded.Effect || block.Get("use") is null))
		{
			read.Report(block.Line, $"{schema.Name} needs a kind: {string.Join(", ", rows.Keys)}");
		}
		return rows.Values.Select(schemaOf).ToList();
	}

	private static (string, IReadOnlyDictionary<string, CUiEntry>, Func<CUiEntry, CUiSchema>) Table(EUiKinded kinded, CUiRegistry registry)
	{
		static Dictionary<string, CUiEntry> Of<T>(IEnumerable<T> rows, Func<T, bool>? take = null) where T : CUiEntry =>
			rows.Where(row => take?.Invoke(row) ?? true).ToDictionary(row => row.Name, row => (CUiEntry)row, StringComparer.OrdinalIgnoreCase);
		return kinded switch
		{
			EUiKinded.Layer => ("kind of layer", Of(registry.LayerKinds.Values), row => ((CUiVariant)row).Schema),
			EUiKinded.Animation => ("kind of animation", Of(registry.AnimationKinds.Values), row => ((CUiVariant)row).Schema),
			EUiKinded.Change => ("kind of change", Of(registry.ChangeKinds.Values), row => ((CUiVariant)row).Schema),
			_ => ("effect", Of(registry.Effects.Values, effect => !effect.IsGroup), row => ((CUiEffectKind)row).Schema),
		};
	}

	/// <summary>Whether an entry's form, a scalar or a block, is one the key takes.</summary>
	private static bool Fits(CUiKey key, ClausewitzNode entry) => entry.IsBlock ? key.TakesBlock : key.TakesScalar;

	private static void Superseded(CUiEntry entry, int line, CUiRead read)
	{
		if (entry.SupersededBy is { } replacement)
		{
			read.Report(line, $"`{entry.Name}` is superseded by `{replacement}`, and kept only so that older files read");
		}
	}
}
