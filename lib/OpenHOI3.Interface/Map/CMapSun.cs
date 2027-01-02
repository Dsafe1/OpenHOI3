using System;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): where the sun stands over the
/// world at an hour of a day - the longitude it is overhead at and its declination - for the map's day and night. The
/// game's hour is taken as Greenwich's; the year as 365 days, the equinox on its 80th.
/// </summary>
public static class CMapSun
{
	/// <summary>The longitude the sun is overhead at, in degrees east, at an hour of Greenwich's day (fractions allowed).</summary>
	public static float OverheadLongitude(float hour)
	{
		float longitude = (12f - hour) * 15f;
		return longitude > 180f ? longitude - 360f : longitude <= -180f ? longitude + 360f : longitude;
	}

	/// <summary>The sun's declination, in degrees north, on a day of the year counted from 1.</summary>
	public static float Declination(int dayOfYear)
	{
		return 23.44f * MathF.Sin(2f * MathF.PI * (dayOfYear - 81) / 365f);
	}

	/// <summary>The day of the year of a date, counted from 1, with no leap day.</summary>
	public static int DayOfYear(int month, int day)
	{
		ReadOnlySpan<int> before = stackalloc int[] { 0, 31, 59, 90, 120, 151, 181, 212, 243, 273, 304, 334 };
		return before[Math.Clamp(month, 1, 12) - 1] + day;
	}

	/// <summary>The sine of the sun's height over the horizon at a latitude and longitude, as the effect works it out.</summary>
	public static float Elevation(float latitude, float longitude, float overhead, float declination)
	{
		float phi = latitude * MathF.PI / 180f;
		float delta = declination * MathF.PI / 180f;
		float h = (longitude - overhead) * MathF.PI / 180f;
		return MathF.Sin(phi) * MathF.Sin(delta) + MathF.Cos(phi) * MathF.Cos(delta) * MathF.Cos(h);
	}
}
