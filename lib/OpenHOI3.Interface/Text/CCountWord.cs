using System;

namespace OpenHOI3.Interface.Text;

/// <summary>
/// The word that stands after a count. The original's are written for any count at once - <c>Division(s)</c>; a mod may give
/// this engine two of its own beside each, <c>OPENHOI_ONE_</c> and <c>OPENHOI_MANY_</c> before the original's key, and the one
/// that fits is taken. With none given it is the original's.
/// </summary>
public static class CCountWord
{
	public const string One = "OPENHOI_ONE_";
	public const string Many = "OPENHOI_MANY_";

	/// <param name="localise">Answers a key it has not with the key itself, as the localisation does.</param>
	public static string Of(Func<string, string> localise, string key, int count)
	{
		string own = (count == 1 ? One : Many) + key;
		string word = localise(own);
		return word == own ? localise(key) : word;
	}
}
