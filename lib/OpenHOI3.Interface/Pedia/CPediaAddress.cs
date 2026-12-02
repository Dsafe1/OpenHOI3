using System;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A page's address, <c>ohp://battle/2206</c>: its kind and its id - a war's or a battle's number, a leader's or a unit's
/// id, a country's tag - the record's own, the same in every copy of a playthrough, so that a link one player copies opens
/// the same page for another in the same game (<c>docs/mechanics/pedia.md</c>, section 3).
/// </summary>
public readonly record struct CPediaAddress(EPediaKind Kind, string Id)
{
	public const string Scheme = "ohp://";

	/// <summary>The main page.</summary>
	public static readonly CPediaAddress Main = new(EPediaKind.Main, "");

	public override string ToString() => Id.Length == 0 ? $"{Scheme}{Kind.ToString().ToLowerInvariant()}" : $"{Scheme}{Kind.ToString().ToLowerInvariant()}/{Id}";

	/// <summary>An address typed or pasted - with or without its scheme - or null where it names no kind.</summary>
	public static CPediaAddress? Parse(string text)
	{
		string t = text.Trim();
		if (t.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase))
		{
			t = t[Scheme.Length..];
		}
		int slash = t.IndexOf('/');
		// The main page needs no id: ohp://main.
		if (slash < 0 && Enum.TryParse(t, ignoreCase: true, out EPediaKind alone) && alone is EPediaKind.Main or EPediaKind.Countries)
		{
			return new CPediaAddress(alone, "");
		}
		if (slash <= 0 || slash == t.Length - 1 || !Enum.TryParse(t[..slash], ignoreCase: true, out EPediaKind kind)
			|| int.TryParse(t[..slash], out _))
		{
			return null;
		}
		return new CPediaAddress(kind, t[(slash + 1)..].Trim('/'));
	}
}
