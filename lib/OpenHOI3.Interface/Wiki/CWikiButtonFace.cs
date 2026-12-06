using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The face of the button the engine adds for the Wiki where no mod declares one (<c>docs/mechanics/wiki.md</c>, section
/// 1): a frame of the alert icons' strip, the small square buttons the game puts up under its top bar, with no icon on it,
/// and the colour those icons are drawn in, for the button's own mark. Made from whatever strip the install or a mod has,
/// so it looks as that strip's alerts do. The strip's frames are one bevel each with a picture inside; a frame with
/// nothing inside is made of the frames that tell (green, not the red of a warning), each pixel the second darkest of
/// theirs where there are four or more, else the darkest: the bevel and the ground are the same in each, and a picture is
/// lighter than the ground and stands in a different place in each, so most of them have ground at any pixel. Worked in
/// the strip's own pixels, so a strip at any resolution gives a face of its own size.
/// </summary>
public sealed class CWikiButtonFace
{
	/// <summary>A frame's width and height, in the strip's pixels.</summary>
	public int Width { get; }
	public int Height { get; }

	/// <summary>The face, red, green, blue and alpha a byte each, row by row from the top.</summary>
	public byte[] Pixels { get; }

	/// <summary>The colour of the strip's pictures on the frames that tell: the lightest quarter of their pixels, averaged.</summary>
	public CColor Mark { get; }

	private CWikiButtonFace(int width, int height, byte[] pixels, CColor mark)
	{
		Width = width;
		Height = height;
		Pixels = pixels;
		Mark = mark;
	}

	/// <summary>How much lighter than its frame's middle ground a pixel is to count as the picture's.</summary>
	private const float PictureOverGround = 1.3f;

	/// <summary>
	/// The face from a strip of <paramref name="frames"/> frames side by side, its pixels red, green, blue and alpha a byte
	/// each; null where the strip holds no frame.
	/// </summary>
	public static CWikiButtonFace? From(byte[] strip, int width, int height, int frames)
	{
		if (frames < 1 || height < 1 || width / frames < 1 || strip.Length < width * height * 4)
		{
			return null;
		}
		int frameWidth = width / frames;
		int Offset(int frame, int x, int y) => (y * width + frame * frameWidth + x) * 4;
		float Light(int at) => 0.2126f * strip[at] + 0.7152f * strip[at + 1] + 0.0722f * strip[at + 2];
		// The middle half each way, where a picture stands.
		int left = frameWidth / 4, right = frameWidth - frameWidth / 4, top = height / 4, bottom = height - height / 4;
		IEnumerable<int> Middle(int frame)
		{
			for (int y = top; y < bottom; y++)
			{
				for (int x = left; x < right; x++)
				{
					yield return Offset(frame, x, y);
				}
			}
		}
		List<int> telling = Enumerable.Range(0, frames).Where(f => Middle(f).Sum(at => strip[at + 1] - strip[at]) > 0).ToList();
		if (telling.Count == 0)
		{
			telling = Enumerable.Range(0, frames).ToList();
		}
		int rank = telling.Count >= 4 ? 1 : 0;
		var face = new byte[frameWidth * height * 4];
		// A pixel's frames, their lightness and their order, made once and filled again for each pixel.
		var at = new int[telling.Count];
		var lights = new float[telling.Count];
		var order = new int[telling.Count];
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < frameWidth; x++)
			{
				// Ordered by lightness, the earlier frame first among equals: put in as each comes, past those lighter alone.
				for (int i = 0; i < telling.Count; i++)
				{
					at[i] = Offset(telling[i], x, y);
					lights[i] = Light(at[i]);
					int j = i;
					while (j > 0 && lights[order[j - 1]] > lights[i])
					{
						order[j] = order[j - 1];
						j--;
					}
					order[j] = i;
				}
				int chosen = at[order[rank]];
				Array.Copy(strip, chosen, face, (y * frameWidth + x) * 4, 4);
			}
		}
		var picture = new List<int>();
		foreach (int frame in telling)
		{
			List<int> middle = Middle(frame).ToList();
			if (middle.Count == 0)
			{
				continue;
			}
			float ground = middle.Select(Light).OrderBy(l => l).ElementAt(middle.Count / 2);
			picture.AddRange(middle.Where(m => Light(m) > ground * PictureOverGround));
		}
		CColor mark = CColor.White;
		if (picture.Count > 0)
		{
			List<int> lightest = picture.OrderByDescending(Light).Take(Math.Max(1, picture.Count / 4)).ToList();
			mark = new CColor((float)lightest.Average(m => strip[m]) / 255f, (float)lightest.Average(m => strip[m + 1]) / 255f,
				(float)lightest.Average(m => strip[m + 2]) / 255f);
		}
		return new CWikiButtonFace(frameWidth, height, face, mark);
	}
}
