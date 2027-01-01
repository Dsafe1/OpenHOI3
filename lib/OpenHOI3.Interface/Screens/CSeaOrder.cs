using OpenHOI3.Sim.Convoys;

namespace OpenHOI3.Interface.Screens;

/// <summary>Seas about to be marked, or with <see cref="ESeaMark.None"/> to have their marks taken off.</summary>
public sealed record CSeaOrder(int[] Seas, ESeaMark Mark);
