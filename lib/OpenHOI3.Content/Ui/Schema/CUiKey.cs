using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Schema;

/// <summary>
/// A key of a schema (<c>docs/mechanics/uilanguage.md</c>, section 21.2, step 2): its name, the types it may be written
/// in - tried in order - its words, range and default, whether it may be bound, whether it may be given more than once,
/// and its capability and version where they are not its owner's. From this alone the reader validates it and the
/// reference lists it.
/// </summary>
public sealed record CUiKey(string Name) : CUiEntry(Name)
{
	public IReadOnlyList<CUiValueType> Types { get; init; } = Array.Empty<CUiValueType>();

	/// <summary>The words a <see cref="EUiType.Word"/> may be, written small.</summary>
	public IReadOnlyList<string> Words { get; init; } = Array.Empty<string>();

	/// <summary>Where the words are a table of the registry's: a group's effects, the states, the container kinds.</summary>
	public Func<CUiRegistry, IEnumerable<string>>? WordsFrom { get; init; }

	/// <summary>Words that are a capability of their own (<c>scroll = glide</c>: <c>glide</c>), by word.</summary>
	public IReadOnlyDictionary<string, string> WordCapabilities { get; init; } = new Dictionary<string, string>();

	/// <summary>Words that came in a later version than their key, by word.</summary>
	public IReadOnlyDictionary<string, CUiVersion> WordSince { get; init; } = new Dictionary<string, CUiVersion>();

	/// <summary>The type of each item of a <see cref="EUiType.List"/>, of each figure of a pair or of edges.</summary>
	public CUiValueType? Item { get; init; }

	/// <summary>A figure's floor and ceiling: one outside them is reported and held to it.</summary>
	public double? Least { get; init; }

	public double? Most { get; init; }

	/// <summary>What the key is where it is not given, as a file would write it; for the reference.</summary>
	public string? Default { get; init; }

	/// <summary>Whether a binding, <c>"[source.path]"</c>, may be the whole of its value (section 13.3).</summary>
	public bool Bindable { get; init; }

	/// <summary>Whether it may be given more than once; a key that may not keeps the first and reports the rest.</summary>
	public bool Repeats { get; init; }

	/// <summary>For a <see cref="EUiType.Block"/>: the schema its block is read by, from the registry at hand.</summary>
	public Func<CUiRegistry, CUiSchema>? Block { get; init; }

	/// <summary>
	/// A <c>when</c> (section 13.2): its conditions are the registry's, and any other key in it is one of its owner's,
	/// set while they hold.
	/// </summary>
	public bool IsWhen { get; init; }

	public bool TakesBlock
	{
		get
		{
			foreach (CUiValueType type in Types)
			{
				if (type.TakesBlock)
				{
					return true;
				}
			}
			return false;
		}
	}

	public bool TakesScalar
	{
		get
		{
			foreach (CUiValueType type in Types)
			{
				if (type.TakesScalar)
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>The types as the reports name them: <c>a length or a colour</c>.</summary>
	public string TypeNames
	{
		get
		{
			var names = new List<string>();
			foreach (CUiValueType type in Types)
			{
				names.Add(type.Name);
			}
			return names.Count switch
			{
				0 => "nothing",
				1 => names[0],
				_ => string.Join(", ", names.GetRange(0, names.Count - 1)) + " or " + names[^1],
			};
		}
	}
}
