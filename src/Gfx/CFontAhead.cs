using System;
using OpenHOI3.Content.Gui;

namespace OpenHOI3.Gfx;

/// <summary>
/// A large font's distance fields and the texels of its picture, worked out before the font is made
/// (<see cref="CGuiFonts.BeginAhead"/>): nothing of the engine's is touched, so any thread may.
/// </summary>
public sealed class CFontAhead
{
	private readonly CDistanceFieldWork _work;
	private readonly Lazy<byte[]> _pixels;

	public CFontAhead(CFontDescriptor descriptor, CGlyphPage page)
	{
		_work = new CDistanceFieldWork(descriptor, page);
		_pixels = new Lazy<byte[]>(() => CDistanceFieldFont.Pixels(Atlas));
	}

	public CDistanceFieldAtlas Atlas => _work.Finish();

	public byte[] Pixels => _pixels.Value;

	public bool Done => _pixels.IsValueCreated;

	/// <summary>All of it on the thread that calls; whoever asks for the font meanwhile makes the rest.</summary>
	public void WorkAlone()
	{
		_work.WorkAlone();
		_ = Pixels;
	}
}
