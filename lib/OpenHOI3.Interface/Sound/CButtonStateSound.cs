namespace OpenHOI3.Interface.Sound;

/// <summary>
/// The sound a shown, switched-on button's look plays this frame, as the original's button sets its look again every
/// frame and plays as it does: the down sound every frame it is held and the up sound every frame it is up - with no check
/// that either is already playing - and the over sound only as the look turns to over. Empty for none. See
/// <c>docs/mechanics/sound.md</c>, section 5.
/// </summary>
public static class CButtonStateSound
{
	public static string Choose(bool held, bool hovered, bool wasOver, string over, string down, string up)
	{
		if (held)
		{
			return down;
		}
		if (hovered)
		{
			return wasOver ? "" : over;
		}
		return up;
	}
}
