using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Ui.Schema;

/// <summary>
/// What a block may hold (<c>docs/mechanics/uilanguage.md</c>, section 21.2, step 2): its keys by name, and how it takes
/// what is not one of them - nodes, entries named by the mod (a style's layers, a theme's tokens), any key at all (a
/// template's parameters), or the keys of the kind its <c>kind</c> names. The reader validates every block by one, and
/// nothing reads a key outside its schema.
/// </summary>
public sealed class CUiSchema
{
	private readonly Dictionary<string, CUiKey> _keys;

	public CUiSchema(string name, IEnumerable<CUiKey> keys)
	{
		Name = name;
		_keys = new Dictionary<string, CUiKey>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiKey key in keys)
		{
			_keys[key.Name] = key;                      // a later key of one name stands before an earlier: With's way
		}
	}

	/// <summary>What the reports call it: a kind's name, <c>a style</c>, <c>a layer</c>.</summary>
	public string Name { get; }

	public IReadOnlyCollection<CUiKey> Keys => _keys.Values;

	/// <summary>Whether a block entry named after a node kind is a child node (section 10).</summary>
	public bool TakesNodes { get; init; }

	/// <summary>How an entry of a name the mod chooses is read: a layer, a token, a block a template's hole is filled with.</summary>
	public CUiKey? Each { get; init; }

	/// <summary>Whether any other key is kept as written and checked later, where what it may be is known.</summary>
	public bool Open { get; init; }

	/// <summary>
	/// Whether a quoted text of an open block's that names a token is read as an expression where it is one: a material's
	/// parameters, a layer's own among them (<see cref="OpenWith"/>), whose types only its shader knows (<c>docs/mechanics/uilanguage.md</c>, section 15.2).
	/// </summary>
	public bool Formulas { get; init; }

	/// <summary>Whether any other key is so kept where the block has this key: a layer's material's parameters.</summary>
	public string? OpenWith { get; init; }

	/// <summary>What a <c>when</c> in the block may set beside its conditions: a style's, a state's keys; the schema itself where null.</summary>
	public Func<CUiRegistry, CUiSchema>? WhenOwner { get; init; }

	/// <summary>Which table a <c>kind</c> in the block names.</summary>
	public EUiKinded Kinded { get; init; }

	/// <summary>Whether a <see cref="Kinded"/> block must say its kind.</summary>
	public bool KindRequired { get; init; }

	public CUiKey? Find(string key)
	{
		return _keys.TryGetValue(CUiSpelling.Key(key), out CUiKey? found) ? found : null;
	}

	/// <summary>A copy with these keys added, or put in the place of keys of their names.</summary>
	public CUiSchema With(params CUiKey[] keys)
	{
		return Copy(Name, _keys.Values.Concat(keys));
	}

	/// <summary>A copy with the keys of these names taken out.</summary>
	public CUiSchema Without(params string[] names)
	{
		var gone = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
		return Copy(Name, _keys.Values.Where(key => !gone.Contains(key.Name)));
	}

	/// <summary>A copy under another name, with every key of this one and these.</summary>
	public CUiSchema Named(string name, params CUiKey[] keys)
	{
		return Copy(name, _keys.Values.Concat(keys));
	}

	private CUiSchema Copy(string name, IEnumerable<CUiKey> keys)
	{
		return new CUiSchema(name, keys)
		{
			TakesNodes = TakesNodes, Each = Each, Open = Open, Kinded = Kinded, KindRequired = KindRequired, OpenWith = OpenWith,
			WhenOwner = WhenOwner,
		};
	}

	public CUiSchema WithNodes(bool takesNodes)
	{
		return new CUiSchema(Name, _keys.Values)
		{
			TakesNodes = takesNodes, Each = Each, Open = Open, Kinded = Kinded, KindRequired = KindRequired, OpenWith = OpenWith,
			WhenOwner = WhenOwner,
		};
	}

	public override string ToString() => Name;
}
