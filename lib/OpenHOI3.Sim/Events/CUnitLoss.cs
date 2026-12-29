using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Events;

/// <summary>A brigade, ship or wing lost in the hour, kept until its end for <c>on_unit_lost</c>: its name, whose it was and where.</summary>
public readonly record struct CUnitLoss(string Name, CCountryTag Owner, int Province);
