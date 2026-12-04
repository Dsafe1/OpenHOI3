using System.Threading;
using Godot;

namespace OpenHOI3.Screens;

/// <summary>
/// A video's frames read back from the GPU without stalling it (<c>docs/mechanics/video.md</c>, section 6): each frame's
/// picture copied once it is drawn (<see cref="RenderingDevice.TextureGetDataAsync"/>) - the copy ordered before anything
/// drawn into it after - and handed to the writer when it comes back, some frames later and in the order asked, while the
/// next frames are drawn. Only under
/// a renderer of a <see cref="RenderingDevice"/>'s, and for a picture of eight-bit RGBA at the film's size (<see cref="Of"/>);
/// else the frames are read back at once (<see cref="Texture2D.GetImage"/>), which waits for the GPU to finish everything
/// it was given.
/// </summary>
public sealed class CWikiVideoReadback
{
	private readonly RenderingDevice _device;
	private readonly Rid _texture;
	private readonly Vector2I _size;
	private int _copying;

	private CWikiVideoReadback(RenderingDevice device, Rid texture, Vector2I size)
	{
		_device = device;
		_texture = texture;
		_size = size;
	}

	/// <summary>
	/// A readback of a picture drawn at least once, where the renderer has a rendering device and the picture is eight-bit
	/// RGBA of <paramref name="size"/>; null else.
	/// </summary>
	public static CWikiVideoReadback? Of(Texture2D picture, Vector2I size)
	{
		if (RenderingServer.GetRenderingDevice() is not { } device)
		{
			return null;
		}
		Rid texture = RenderingServer.TextureGetRdTexture(picture.GetRid());
		if (!texture.IsValid)
		{
			return null;
		}
		using RDTextureFormat format = device.TextureGetFormat(texture);
		bool taken = format.Format is RenderingDevice.DataFormat.R8G8B8A8Unorm or RenderingDevice.DataFormat.R8G8B8A8Srgb
			&& format.Width == size.X && format.Height == size.Y && format.Mipmaps == 1 && format.ArrayLayers == 1;
		return taken ? new CWikiVideoReadback(device, texture, size) : null;
	}

	/// <summary>The copies asked for that have not come back yet.</summary>
	public int Copying => Volatile.Read(ref _copying);

	/// <summary>Why a copy came back unusable, or null.</summary>
	public string? Failure { get; private set; }

	private volatile bool _dropped;

	/// <summary>
	/// Hands no copy to the writer from now on, those still to come let go as they come: for a making that gave up waiting
	/// for them, so that no late frame reaches the film after a newer one.
	/// </summary>
	public void Drop() => _dropped = true;

	/// <summary>
	/// The picture as it was last drawn copied back as frame <paramref name="number"/>, and handed to the writer when it
	/// comes; false where the copy could not be asked for, and nothing is handed over.
	/// </summary>
	public bool Copy(int number, CWikiVideoWriter writer)
	{
		Interlocked.Increment(ref _copying);
		// The callable's target is this readback, never a node: a copy that comes back after the game is left is still
		// handed to the writer, which lets it go.
		Error error = _device.TextureGetDataAsync(_texture, 0, Callable.From((byte[] data) => Copied(number, writer, data)));
		if (error != Error.Ok)
		{
			Interlocked.Decrement(ref _copying);
			return false;
		}
		return true;
	}

	private void Copied(int number, CWikiVideoWriter writer, byte[] data)
	{
		try
		{
			if (_dropped)
			{
				return;
			}
			if (data.Length != _size.X * _size.Y * 4)
			{
				Failure ??= $"frame {number} came back as {data.Length} bytes, not {_size.X * _size.Y * 4}";
				return;
			}
			writer.Write(number, Image.CreateFromData(_size.X, _size.Y, false, Image.Format.Rgba8, data));
		}
		finally
		{
			Interlocked.Decrement(ref _copying);
		}
	}
}
