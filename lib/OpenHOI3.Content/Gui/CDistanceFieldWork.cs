using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OpenHOI3.Content.Gui;

/// <summary>
/// A <see cref="CDistanceFieldAtlas"/> in the making: its glyphs' fields worked out one at a time by whoever has the time for
/// it - a thread of its own beside the loading (<see cref="WorkAlone"/>) - and what is left of them by every core once the
/// atlas is asked for (<see cref="Finish"/>). The same atlas comes of it whoever worked out which glyph
/// (<c>docs/performance.md</c>, section 62).
/// </summary>
public sealed class CDistanceFieldWork
{
	private readonly CGlyphPage _page;
	private readonly KeyValuePair<int, CFontGlyph>[] _glyphs;
	private readonly float[]?[] _fields;
	private readonly Lazy<CDistanceFieldAtlas> _atlas;

	/// <summary>The next glyph nobody has taken yet.</summary>
	private int _next = -1;

	public CDistanceFieldWork(CFontDescriptor descriptor, CGlyphPage page)
	{
		_page = page;
		_glyphs = descriptor.Glyphs.ToArray();
		_fields = new float[_glyphs.Length][];
		_atlas = new Lazy<CDistanceFieldAtlas>(Make);
	}

	/// <summary>Whether the atlas is made, and <see cref="Finish"/> answers at once.</summary>
	public bool Done => _atlas.IsValueCreated;

	/// <summary>The glyphs nobody has taken, one after another on the thread that calls, and then the atlas.</summary>
	public void WorkAlone()
	{
		TakeGlyphs();
		Finish();
	}

	/// <summary>The atlas: what is left of it made on every core.</summary>
	public CDistanceFieldAtlas Finish() => _atlas.Value;

	private CDistanceFieldAtlas Make()
	{
		Parallel.For(0, Environment.ProcessorCount, _ => TakeGlyphs());
		// A glyph the thread beside has taken and not finished is worked out here again, which is a few thousandths of a second,
		// rather than waited for: that thread may be the one the machine leaves waiting.
		Parallel.For(0, _glyphs.Length, index =>
		{
			if (Inked(index) && Volatile.Read(ref _fields[index]) is null)
			{
				Work(index);
			}
		});
		return CDistanceFieldAtlas.Pack(_glyphs, _fields);
	}

	private void TakeGlyphs()
	{
		for (int index = Interlocked.Increment(ref _next); index < _glyphs.Length; index = Interlocked.Increment(ref _next))
		{
			if (Inked(index))
			{
				Work(index);
			}
		}
	}

	private bool Inked(int index)
	{
		CFontGlyph glyph = _glyphs[index].Value;
		return glyph.Width > 0 && glyph.Height > 0 && _page.InkHeight(glyph) > 0;
	}

	private void Work(int index)
	{
		Volatile.Write(ref _fields[index], CDistanceField.Make(_page, _glyphs[index].Value, CDistanceFieldAtlas.Padding, CDistanceFieldAtlas.Range,
			CDistanceFieldAtlas.Supersample));
	}
}
