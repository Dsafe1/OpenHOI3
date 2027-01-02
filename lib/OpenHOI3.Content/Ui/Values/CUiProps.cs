using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Values;

/// <summary>
/// A block's keys, in the order written, each checked against its schema and typed by it. A key is found without regard
/// to case, as the files' are; one that may be given once is kept once, the first.
/// </summary>
public sealed class CUiProps
{
	public static readonly CUiProps Empty = new(new List<CUiProp>());

	private readonly List<CUiProp> _props;

	public CUiProps(List<CUiProp> props)
	{
		_props = props;
	}

	public IReadOnlyList<CUiProp> All => _props;

	public int Count => _props.Count;

	/// <summary>The first value of a key, or null.</summary>
	public CUiValue? Get(string key)
	{
		foreach (CUiProp prop in _props)
		{
			if (string.Equals(prop.Key, key, StringComparison.OrdinalIgnoreCase))
			{
				return prop.Value;
			}
		}
		return null;
	}

	/// <summary>Every value of a key that may be given more than once, in order.</summary>
	public IEnumerable<CUiValue> Every(string key)
	{
		foreach (CUiProp prop in _props)
		{
			if (string.Equals(prop.Key, key, StringComparison.OrdinalIgnoreCase))
			{
				yield return prop.Value;
			}
		}
	}

	public bool Has(string key) => Get(key) is not null;

	/// <summary>A word's, a name's or a text's text; the fallback where the key is not given or is not one.</summary>
	public string Text(string key, string fallback = "")
	{
		return Get(key) is { Form: EUiValueForm.Text or EUiValueForm.Word } value ? value.Text : fallback;
	}

	/// <summary>The names of a list: <c>omit = { a b }</c>.</summary>
	public IReadOnlyList<string> Names(string key)
	{
		var names = new List<string>();
		foreach (CUiValue value in Every(key))
		{
			if (value.Form == EUiValueForm.List)
			{
				foreach (CUiValue item in value.Items)
				{
					names.Add(item.Text);
				}
			}
		}
		return names;
	}
}
