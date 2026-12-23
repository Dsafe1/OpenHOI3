using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A page's two sides in the colours a video of the war gives them (<c>docs/mechanics/wiki.md</c>, section 5a;
/// <c>video.md</c>, section 3): each side its leading country's faction's - Axis grey, Allies blue, Comintern red, or the
/// others' at war amber - as <see cref="CWikiVideoSides"/> works it out at an hour, so that a campaign's, a war's and an
/// encirclement's maps read as the video does. Two sides of one colour - two of the Axis at war, or neither in a faction -
/// are told apart, the second taking the first of the others not taken.
/// </summary>
public static class CWikiMapFactions
{
	/// <summary>How much of a holder's own colour a page's map lets through its side's, and how far it fades the land of no side: the video's.</summary>
	public const double Tint = 0.05, Fade = 0.86;

	/// <summary>The colours a second side takes where the first has its own, in order.</summary>
	private static readonly (byte R, byte G, byte B)[] Instead =
	{
		CWikiVideoSides.OthersColour, CFactionColours.Allies, CFactionColours.Comintern, CFactionColours.Axis,
		CFactionColours.Spare[0], CFactionColours.Spare[1],
	};

	/// <summary>
	/// The two sides' shades: each leading country's side at the first of <paramref name="hours"/> it stood on one - a
	/// country annexed by the war's end stands on none then - else the others' at war; the second told apart from the first.
	/// </summary>
	public static (CWikiMapShade First, CWikiMapShade Second) Of(CWikiRecord r, string lead1, string lead2, IEnumerable<long> hours)
	{
		(byte R, byte G, byte B)? first = null, second = null;
		foreach (long hour in hours.Distinct())
		{
			if (first is not null && second is not null)
			{
				break;
			}
			var sides = new CWikiVideoSides(r, hour);
			if (first is null && sides.SideOf(lead1) is > 0 and int s1)
			{
				first = sides.Colour(s1);
			}
			if (second is null && sides.SideOf(lead2) is > 0 and int s2)
			{
				second = sides.Colour(s2);
			}
		}
		(byte R, byte G, byte B) a = first ?? CWikiVideoSides.OthersColour, b = second ?? CWikiVideoSides.OthersColour;
		if (a == b)
		{
			b = Instead.First(c => c != a);
		}
		return (CWikiMapShade.Colour(a.R, a.G, a.B), CWikiMapShade.Colour(b.R, b.G, b.B));
	}
}
