using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Events;

/// <summary>A province taken by force in the hour, kept until its end for <c>on_province_captured</c>: who holds it now, and who did.</summary>
public readonly record struct CProvinceCapture(int Province, CCountryTag By, CCountryTag? From);
