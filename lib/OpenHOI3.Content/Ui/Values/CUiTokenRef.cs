namespace OpenHOI3.Content.Ui.Values;

/// <summary>
/// A reference to a token of the theme, <c>@group.name</c> (<c>docs/mechanics/uilanguage.md</c>, section 8.1): the group
/// one of the registry's, <c>color</c> read as <c>colour</c>; followed only after every layer has been merged, by
/// <c>Interface/Ui</c>.
/// </summary>
public sealed record CUiTokenRef(string Group, string Name)
{
	/// <summary><c>@group.name</c> into its two halves, the group's spelling made the registry's; false where it is not of that form.</summary>
	public static bool TryParse(string text, out CUiTokenRef? token)
	{
		token = null;
		if (text.Length < 4 || text[0] != '@')
		{
			return false;
		}
		int dot = text.IndexOf('.');
		if (dot < 2 || dot == text.Length - 1)
		{
			return false;
		}
		string group = text[1..dot];
		string name = text[(dot + 1)..];
		if (!IsName(group) || !IsName(name))
		{
			return false;
		}
		token = new CUiTokenRef(Schema.CUiSpelling.Key(group), name);
		return true;
	}

	private static bool IsName(string text)
	{
		foreach (char c in text)
		{
			if (!(char.IsLetterOrDigit(c) || c == '_'))
			{
				return false;
			}
		}
		return text.Length > 0;
	}

	public override string ToString() => $"@{Group}.{Name}";
}
