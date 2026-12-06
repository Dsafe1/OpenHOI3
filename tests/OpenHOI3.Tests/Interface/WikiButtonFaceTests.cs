using OpenHOI3.Interface.Wiki;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The face of the engine's own Wiki button (<c>docs/mechanics/wiki.md</c>, section 1): a frame of the alert icons' strip
/// with its picture taken away, made of the frames that tell, and the colour of their pictures for its mark.
/// </summary>
public sealed class WikiButtonFaceTests
{
	private const int Side = 8;
	private static readonly byte[] Bevel = { 100, 100, 100, 255 };
	private static readonly byte[] Green = { 40, 90, 70, 255 };
	private static readonly byte[] Red = { 110, 40, 40, 255 };
	private static readonly byte[] Picture = { 190, 230, 160, 255 };
	private static readonly byte[] Speck = { 20, 50, 40, 255 };

	/// <summary>
	/// Five frames of eight by eight: a bevel round each, four on green with a light picture of a pixel each in another
	/// place - the first with a dark speck too - and one on red with a light picture of its own.
	/// </summary>
	private static byte[] Strip()
	{
		const int frames = 5, width = Side * frames;
		var strip = new byte[width * Side * 4];
		void Put(int frame, int x, int y, byte[] colour) => colour.CopyTo(strip, (y * width + frame * Side + x) * 4);
		for (int frame = 0; frame < frames; frame++)
		{
			for (int y = 0; y < Side; y++)
			{
				for (int x = 0; x < Side; x++)
				{
					bool edge = x == 0 || y == 0 || x == Side - 1 || y == Side - 1;
					Put(frame, x, y, edge ? Bevel : frame == 4 ? Red : Green);
				}
			}
		}
		Put(0, 3, 3, Picture);
		Put(1, 4, 3, Picture);
		Put(2, 3, 4, Picture);
		Put(3, 4, 4, Picture);
		Put(0, 2, 2, Speck);
		Put(4, 3, 3, new byte[] { 250, 200, 200, 255 });
		return strip;
	}

	private static byte[] At(CWikiButtonFace face, int x, int y) => face.Pixels[((y * face.Width + x) * 4)..((y * face.Width + x) * 4 + 4)];

	[Fact]
	public void The_frame_is_the_bevel_and_the_ground_of_the_frames_that_tell_with_no_picture()
	{
		CWikiButtonFace face = CWikiButtonFace.From(Strip(), Side * 5, Side, 5)!;
		Assert.Equal((Side, Side), (face.Width, face.Height));
		Assert.Equal(Bevel, At(face, 0, 0));
		Assert.Equal(Bevel, At(face, 7, 5));
		// Every picture taken away, and the speck one frame has: the second darkest of four is the ground.
		foreach ((int x, int y) in new[] { (3, 3), (4, 3), (3, 4), (4, 4), (2, 2), (5, 5) })
		{
			Assert.Equal(Green, At(face, x, y));
		}
	}

	[Fact]
	public void The_mark_is_the_colour_of_the_pictures_on_the_frames_that_tell()
	{
		CWikiButtonFace face = CWikiButtonFace.From(Strip(), Side * 5, Side, 5)!;
		Assert.Equal(190 / 255f, face.Mark.R, 3);
		Assert.Equal(230 / 255f, face.Mark.G, 3);
		Assert.Equal(160 / 255f, face.Mark.B, 3);
	}

	[Fact]
	public void A_strip_with_no_frame_gives_no_face()
	{
		Assert.Null(CWikiButtonFace.From(Strip(), Side * 5, Side, 0));
		Assert.Null(CWikiButtonFace.From(new byte[4], 1, 1, 2));
	}
}
