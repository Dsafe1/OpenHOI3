using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What one command got when a sector was cut: its number, its divisions and the positions.</summary>
public sealed record CJournalSectorShare(int Command, int Divisions, IReadOnlyList<int> Provinces);
