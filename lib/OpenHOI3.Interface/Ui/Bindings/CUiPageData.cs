using System;
using System.Text.Json;

namespace OpenHOI3.Interface.Ui.Bindings;

/// <summary>
/// What a native page gathered, as its declared window reads it (<c>docs/mechanics/uilanguage.md</c>, section 13.3): the
/// table its Lua answered, by a path of names and places - <c>focus.days</c>, <c>rows.1.name</c>, a list's first entry its
/// first. Nothing here reads the game; the page did, where it may.
/// </summary>
public sealed class CUiPageData
{
	private readonly JsonElement _root;

	private CUiPageData(JsonElement root)
	{
		_root = root;
	}

	/// <summary>The data of a page's hand-over; null for a text that is none.</summary>
	public static CUiPageData? Read(string json)
	{
		try
		{
			using JsonDocument document = JsonDocument.Parse(json);
			return new CUiPageData(document.RootElement.Clone());
		}
		catch (JsonException)
		{
			return null;
		}
	}

	/// <summary>What stands at a path, as a text; null where nothing does, or a table.</summary>
	public string? Value(string path) => Find(path) is not { } found ? null : found.ValueKind switch
	{
		JsonValueKind.String => found.GetString(),
		JsonValueKind.Number => found.GetRawText(),
		JsonValueKind.True => "yes",
		JsonValueKind.False => "no",
		_ => null,
	};

	/// <summary>Whether something is at a path that is not false, empty or nought: what a <c>when</c>'s <c>data</c> asks.</summary>
	public bool Holds(string path) => Find(path) is { } found && found.ValueKind switch
	{
		JsonValueKind.String => found.GetString() is { Length: > 0 },
		JsonValueKind.Number => found.GetDouble() != 0,
		JsonValueKind.True => true,
		JsonValueKind.Array => found.GetArrayLength() > 0,
		JsonValueKind.Object => found.EnumerateObject().MoveNext(),
		_ => false,
	};

	/// <summary>How many entries a list at a path has; nought where there is no list - an empty table of Lua's is none.</summary>
	public int Count(string path) => Find(path) is { ValueKind: JsonValueKind.Array } list ? list.GetArrayLength() : 0;

	private JsonElement? Find(string path)
	{
		JsonElement at = _root;
		foreach (string step in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
		{
			if (at.ValueKind == JsonValueKind.Array)
			{
				// Counted from one, as the Lua that made it counts.
				if (!int.TryParse(step, out int place) || place < 1 || place > at.GetArrayLength())
				{
					return null;
				}
				at = at[place - 1];
			}
			else if (at.ValueKind != JsonValueKind.Object || !at.TryGetProperty(step, out at))
			{
				return null;
			}
		}
		return at;
	}
}
