using System.Collections.Generic;

namespace OpenHOI3.Content.Map;

/// <summary>
/// How a mod would have the map's surface drawn under this engine, <c>interface/openhoi/maplook.txt</c>
/// (<c>docs/mechanics/mapdraw.md</c>, section 9): in an enhanced game alone, over what <c>map/default.map</c> says for the
/// original - which reads that file too, and draws as it says.
/// </summary>
/// <param name="NearAtEveryHeight">
/// The near view's pictures, techniques and sea at every height, where <c>terrain_sheet_heights</c> has the original
/// take the far view's above its first height. The far view's other parts - the country names, the counters - go by
/// that height as before.
/// </param>
/// <param name="BorderCutoff">The height under which the land borders are drawn, in place of <c>border_cutoff</c>; null keeps it.</param>
/// <param name="CountryColours">
/// A colour for each country tag given one, drawn on the map in place of its own while the effect files draw the mod's
/// map colours - the player's Legacy map off (shaders.md, section 2). Only the map: the game keeps each
/// country's own colour for everything else, the ledger, the charts and the original. Null for none.
/// </param>
/// <param name="TiltClose">
/// How far the map's camera leans back from straight down when closest, in radians, while the effect files draw the mod's
/// map - the player's Legacy map off: nought, the original's camera at every height.
/// </param>
/// <param name="TiltFrom">The camera's height above which it does not lean.</param>
/// <param name="TiltTo">The height under which it leans the whole <paramref name="TiltClose"/>.</param>
/// <param name="DayNight">Whether the map has day and night by the game's hour, while the effect files draw the mod's map.</param>
/// <param name="Globe">
/// Where the map's longitudes and latitudes are, for the day and night: the column of Greenwich, the row of the equator
/// counted from the south as the positions files count, and the map pixels a degree is across and up.
/// </param>
/// <param name="TiltShift">How far the top of the screen is blurred when the camera leans its most, in mipmap levels.</param>
/// <param name="Vignette">How much the screen's corners are darkened over the map.</param>
/// <param name="Grain">The strength of a film grain over the map.</param>
/// <param name="Grade">How far the map's shadows go cold and its lights warm.</param>
/// <param name="LayerFade">
/// The seconds the province names, the country names and the counters take to fade in or out as the camera crosses the
/// height that shows or hides them; nought, the original's, shows and hides them at once.
/// </param>
/// <param name="TiltSway">
/// Ours: how much more or less the leant camera leans for a moment as it moves, as a share of its lean - more as it goes
/// north or comes down, less as it goes south or rises - settling again as it stops; nought, a lean by the height alone.
/// </param>
/// <param name="ScreensBlur">
/// Ours: behind a country screen, in place of the original's picture, what lies under it - the map, the log, the minimap
/// and the outliner, kept up - blurred by so many mipmap levels; nought, the original's picture and the minimap and the
/// outliner taken down.
/// </param>
/// <param name="ScreensDark">How much that is darkened, 0 to 1.</param>
/// <param name="TurnSway">
/// Ours: how far the leant camera turns for a moment as it moves east or west, in radians at the most, looking on the way
/// it goes and settling as it stops; nought, never turned.
/// </param>
/// <param name="CounterMotion">Ours: how the unit counters move from place to place; null, as the original's, at once.</param>
public sealed record CMapLook(bool NearAtEveryHeight = false, float? BorderCutoff = null,
	IReadOnlyDictionary<string, Sim.CColor>? CountryColours = null, float TiltClose = 0f, float TiltFrom = 300f,
	float TiltTo = 60f, bool DayNight = false, (float Greenwich, float Equator, float DegreeX, float DegreeY) Globe = default,
	float TiltShift = 0f, float Vignette = 0f, float Grain = 0f, float Grade = 0f, float LayerFade = 0f, float TiltSway = 0f,
	float ScreensBlur = 0f, float ScreensDark = 0f, float TurnSway = 0f,
	CCounterMotionLook? CounterMotion = null)
{
	/// <summary>Nothing declared: the map as <c>default.map</c> says.</summary>
	public static readonly CMapLook None = new();

	/// <summary>
	/// How far the camera leans at a height: nothing above <see cref="TiltFrom"/>, the whole <see cref="TiltClose"/> under
	/// <see cref="TiltTo"/>, eased between.
	/// </summary>
	public float TiltAt(float height)
	{
		if (TiltClose <= 0f || TiltFrom <= TiltTo)
		{
			return 0f;
		}
		float s = System.Math.Clamp((TiltFrom - height) / (TiltFrom - TiltTo), 0f, 1f);
		return TiltClose * s * s * (3f - 2f * s);
	}
}
