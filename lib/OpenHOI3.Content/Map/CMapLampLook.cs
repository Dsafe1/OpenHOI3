namespace OpenHOI3.Content.Map;

/// <summary>
/// Ours: how a mod's map look has the political map lit, <c>lamp</c> of <c>interface/openhoi/maplook.txt</c>
/// (<c>docs/mechanics/mapdraw.md</c>, section 9): the land the player holds in the whole light - in the lobby the chosen
/// country's - and the rest by what it is to him, 0 in the dusk to 1 in the light. The effect files say what light and dusk
/// look like. Only what is drawn: the game knows nothing of it.
/// </summary>
/// <param name="Allies">The light on what his faction, his allies, his puppets and his own overlord hold.</param>
/// <param name="Seen">The light on other land he knows well: what his units and his neighbours' borders let him see.</param>
/// <param name="Spread">How many map pixels the light runs out over beyond what is lit.</param>
/// <param name="Time">The seconds the light takes to come to where it now belongs.</param>
/// <param name="Nobody">The light on all land where the map is nobody's: the lobby's until a country is chosen.</param>
public sealed record CMapLampLook(float Allies = 0.7f, float Seen = 0.35f, float Spread = 16f, float Time = 0.6f, float Nobody = 1f);
