using System;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// The room a save's years are read through, one after another (<c>docs/mechanics/playthrough.md</c>, section 4): the
/// letters' bytes and a block's plain form, each kept and grown as a larger one comes, so that the thousands of years of a
/// long game's record are not each an array of their own.
/// </summary>
public sealed class CPlaythroughBlockBuffer
{
	/// <summary>A block's bytes, as its letters were decoded.</summary>
	public byte[] Packed { get; private set; } = Array.Empty<byte>();

	/// <summary>A block's plain form, inflated.</summary>
	public byte[] Plain { get; private set; } = Array.Empty<byte>();

	/// <summary>The packed bytes' room, at least so many.</summary>
	public byte[] PackedRoom(int bytes)
	{
		if (Packed.Length < bytes)
		{
			Packed = new byte[Math.Max(bytes, 2 * Packed.Length)];
		}
		return Packed;
	}

	/// <summary>The plain form's room, at least so many, its first <paramref name="kept"/> bytes kept where it grows.</summary>
	public byte[] Room(int bytes, int kept = 0)
	{
		if (Plain.Length < bytes)
		{
			byte[] grown = new byte[Math.Max(bytes, 2 * Plain.Length)];
			Plain.AsSpan(0, kept).CopyTo(grown);
			Plain = grown;
		}
		return Plain;
	}
}
