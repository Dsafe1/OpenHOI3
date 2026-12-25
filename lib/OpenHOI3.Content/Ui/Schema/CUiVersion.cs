using System;
using System.Globalization;

namespace OpenHOI3.Content.Ui.Schema;

/// <summary>
/// The engine version a capability of the interface language came in (<c>docs/mechanics/uilanguage.md</c>, section 21):
/// major, minor and patch, compared in that order, written <c>1.1.0</c>.
/// </summary>
public readonly record struct CUiVersion(int Major, int Minor, int Patch) : IComparable<CUiVersion>
{
	/// <summary>The first engine with the interface language: the release after 1.0.0. Every entry of stage 0 is of it.</summary>
	public static readonly CUiVersion First = new(1, 1, 0);

	/// <summary>
	/// The version a row waits for whose computing or drawing is not built yet (<c>uilanguagenotes.md</c>, *Found while building
	/// Interface/Ui*): specified and read, but not had, so that <c>requires</c> tells a capability specified from one
	/// that works. A row moves to the version it is built in.
	/// </summary>
	public static readonly CUiVersion Later = new(1, 2, 0);

	/// <summary>
	/// The engine version each version of the shading language came in, the first the language's 1 (section 15.4): the
	/// shading built-ins' versions are the language's, made the registry's by this table.
	/// </summary>
	public static CUiVersion OfShade(int languageVersion) => languageVersion switch
	{
		1 => First,
		_ => Later,
	};

	public int CompareTo(CUiVersion other)
	{
		int major = Major.CompareTo(other.Major);
		if (major != 0)
		{
			return major;
		}
		int minor = Minor.CompareTo(other.Minor);
		return minor != 0 ? minor : Patch.CompareTo(other.Patch);
	}

	public static bool operator <(CUiVersion a, CUiVersion b) => a.CompareTo(b) < 0;
	public static bool operator >(CUiVersion a, CUiVersion b) => a.CompareTo(b) > 0;
	public static bool operator <=(CUiVersion a, CUiVersion b) => a.CompareTo(b) <= 0;
	public static bool operator >=(CUiVersion a, CUiVersion b) => a.CompareTo(b) >= 0;

	/// <summary><c>1.2</c> or <c>1.2.3</c>; false for anything else.</summary>
	public static bool TryParse(string text, out CUiVersion version)
	{
		version = default;
		string[] parts = text.Split('.');
		if (parts.Length is < 2 or > 3)
		{
			return false;
		}
		var numbers = new int[3];
		for (int i = 0; i < parts.Length; i++)
		{
			if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]))
			{
				return false;
			}
		}
		version = new CUiVersion(numbers[0], numbers[1], numbers[2]);
		return true;
	}

	public override string ToString() => $"{Major}.{Minor}.{Patch}";
}
