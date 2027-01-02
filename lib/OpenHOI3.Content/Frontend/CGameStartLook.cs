namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's game start, <c>game_start</c> of <c>interface/openhoi/frontend.txt</c>: the sound heard as Play is pressed or a
/// save is loaded, the track that then plays under the loading screen at a share <see cref="Dim"/> of the music's
/// loudness, and the seconds it takes to come up to the whole of it from the game's first frame - the game's first song;
/// and <see cref="Leave"/>, the seconds the lobby takes to go after Play is pressed - its window told, the map going down
/// into blur and black - before the loading screen comes up, nought where it goes at once; and
/// <see cref="OpeningEvent"/>, an event fired for the player once a new game has opened - the camera come down onto its
/// country - nought for none.
/// See <c>docs/mechanics/frontendlook.md</c>, section 3.
/// </summary>
public sealed record CGameStartLook(string Sound, string Music, float Dim, float FadeIn, float Leave = 0f, int OpeningEvent = 0)
{
	public const float DefaultDim = 0.3f;
	public const float DefaultFadeIn = 3f;
}
