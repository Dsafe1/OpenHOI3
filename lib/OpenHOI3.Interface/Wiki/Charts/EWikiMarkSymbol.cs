namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>The symbol a chart's mark is drawn with. New symbols go at the end.</summary>
public enum EWikiMarkSymbol
{
	/// <summary>A small triangle pointing down: an encirclement formed.</summary>
	Pocket,

	/// <summary>A small ring: a country surrendered.</summary>
	Surrender,

	/// <summary>A small square: a war began or ended, a country joined.</summary>
	War,

	/// <summary>A small diamond: the month from which a country's losses outran what it put back (2026-12-04).</summary>
	Crossover,
}
