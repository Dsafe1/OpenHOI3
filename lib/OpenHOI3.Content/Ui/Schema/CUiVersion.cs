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
