using System;
using System.Runtime.InteropServices;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Screens;

/// <summary>
/// An MP4 of H.264 written by Windows' own encoder, through Media Foundation's sink writer (<c>docs/mechanics/video.md</c>,
/// section 1): nothing shipped and nothing installed - <c>mfplat.dll</c> and <c>mfreadwrite.dll</c> are the system's.
/// The frames go in as NV12 (<see cref="CNv12"/>), a frame a sample, timed in tenths of a microsecond; the encoder is asked
/// for <see cref="CWikiVideoEncoders.MediaFoundationBitRate"/>. The interfaces are called through their tables of methods,
/// in the order the Windows SDK declares them - no COM wrappers, no package. Used from one thread only, the writer's.
/// <b>Not run on Windows yet</b>: written to the SDK's declarations and compiled, the choice of it tested, the encoding
/// itself not (the worklist's <i>Loose ends</i>).
/// </summary>
public sealed unsafe class CWikiVideoMediaFoundation : IDisposable
{
	private const uint MfVersion = 0x0002_0070, StartupLite = 1;
	private const uint InterlaceProgressive = 2;

	private static readonly Guid MajorType = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
	private static readonly Guid SubType = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
	private static readonly Guid AverageBitRate = new("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
	private static readonly Guid InterlaceMode = new("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
	private static readonly Guid FrameSize = new("1652c33d-d6b2-4012-b834-72030849a37d");
	private static readonly Guid FrameRate = new("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
	private static readonly Guid PixelAspectRatio = new("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
	private static readonly Guid DefaultStride = new("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
	private static readonly Guid Video = new("73646976-0000-0010-8000-00aa00389b71");
	private static readonly Guid H264 = new("34363248-0000-0010-8000-00aa00389b71");
	private static readonly Guid Nv12 = new("3231564e-0000-0010-8000-00aa00389b71");
	private static readonly Guid VideoEncoders = new("f79eac7d-e545-4387-bdee-d647d7bde42a");
	private static readonly Guid YuvMatrix = new("3e23d450-2c75-4d25-a00e-b91670d12327");
	private static readonly Guid NominalRange = new("c21b8ee5-b956-4071-8daf-325edf5cab11");

	/// <summary>MFVideoTransferMatrix_BT601 and MFNominalRange_16_235.</summary>
	private const uint MatrixBt601 = 2, Range16To235 = 2;

	// The places in the tables of methods: IUnknown's three, then IMFAttributes' thirty, then each interface's own.
	private const int Release = 2;
	private const int SetUInt32 = 21, SetUInt64 = 22, SetGuid = 24;
	private const int SetSampleTime = 36, SetSampleDuration = 38, AddBuffer = 42;
	private const int Lock = 3, Unlock = 4, SetCurrentLength = 6;
	private const int AddStream = 3, SetInputMediaType = 4, BeginWriting = 5, WriteSample = 6, FinalizeWriting = 11;

	[StructLayout(LayoutKind.Sequential)]
	private struct TypeInfo
	{
		public Guid Major;
		public Guid Sub;
	}

	[DllImport("mfplat.dll")]
	private static extern int MFStartup(uint version, uint flags);

	[DllImport("mfplat.dll")]
	private static extern int MFShutdown();

	[DllImport("mfplat.dll")]
	private static extern int MFCreateMediaType(out IntPtr type);

	[DllImport("mfplat.dll")]
	private static extern int MFCreateSample(out IntPtr sample);

	[DllImport("mfplat.dll")]
	private static extern int MFCreateMemoryBuffer(uint length, out IntPtr buffer);

	[DllImport("mfplat.dll")]
	private static extern int MFTEnumEx(Guid category, uint flags, TypeInfo* input, TypeInfo* output, out IntPtr activates, out uint count);

	[DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)]
	private static extern int MFCreateSinkWriterFromURL(string url, IntPtr byteStream, IntPtr attributes, out IntPtr writer);

	[DllImport("ole32.dll")]
	private static extern int CoInitializeEx(IntPtr reserved, uint model);

	[DllImport("ole32.dll")]
	private static extern void CoUninitialize();

	private static readonly Lazy<bool> Probed = new(() =>
	{
		if (!OperatingSystem.IsWindows())
		{
			return false;
		}
		// On a thread of its own, its COM apartment its own: the main thread's is left as the engine set it.
		bool found = false;
		var thread = new System.Threading.Thread(() => found = Probe()) { IsBackground = true, Name = "Media Foundation probe" };
		thread.Start();
		thread.Join();
		return found;
	});

	/// <summary>
	/// Whether Windows' H.264 encoder can be used here: on Windows, Media Foundation's libraries there - an N edition has
	/// none until its Media Feature Pack is installed - started, and an encoder to H.264 listed. Asked once.
	/// </summary>
	public static bool Available => Probed.Value;

	private static bool Probe()
	{
		bool comHeld = false;
		try
		{
			if (!NativeLibrary.TryLoad("mfplat.dll", out _) || !NativeLibrary.TryLoad("mfreadwrite.dll", out _))
			{
				return false;
			}
			comHeld = CoInitializeEx(IntPtr.Zero, 0) >= 0;
			if (MFStartup(MfVersion, StartupLite) < 0)
			{
				return false;
			}
			try
			{
				var output = new TypeInfo { Major = Video, Sub = H264 };
				// Only what the sink writer, made with no attributes, will use: software encoders that work synchronously
				// (MFT_ENUM_FLAG_SYNCMFT), sorted as the system prefers them (MFT_ENUM_FLAG_SORTANDFILTER). A machine with a
				// hardware or an asynchronous encoder alone is not told MP4 is there.
				if (MFTEnumEx(VideoEncoders, 0x1 | 0x40, null, &output, out IntPtr activates, out uint count) < 0)
				{
					return false;
				}
				for (uint i = 0; i < count; i++)
				{
					Let(((IntPtr*)activates)[i]);
				}
				Marshal.FreeCoTaskMem(activates);
				return count > 0;
			}
			finally
			{
				MFShutdown();
			}
		}
		catch (Exception failed) when (failed is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
		{
			return false;
		}
		finally
		{
			if (comHeld)
			{
				CoUninitialize();
			}
		}
	}

	private readonly int _width, _height, _fps;
	private readonly byte[] _nv12;
	private IntPtr _writer;
	private uint _stream;
	private bool _started, _comHeld;
	private long _frames;

	/// <summary>
	/// The writer opened on <paramref name="path"/> for frames of the size, <paramref name="fps"/> a second; throws where it
	/// cannot be. Never over a file there, as the WebM and ffmpeg: the path is taken first as a new, empty file - one
	/// appearing since it was made free stops the making - which the sink writer then writes, and let go again where the
	/// writer cannot be opened.
	/// </summary>
	public CWikiVideoMediaFoundation(string path, int width, int height, int fps)
	{
		_width = width;
		_height = height;
		_fps = fps;
		_nv12 = new byte[CNv12.Length(width, height)];
		new System.IO.FileStream(path, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write).Dispose();
		int hr = CoInitializeEx(IntPtr.Zero, 0);
		_comHeld = hr >= 0;
		try
		{
			// Inside the try, so that COM is let go where Media Foundation will not start.
			Check(MFStartup(MfVersion, StartupLite), "MFStartup");
			_started = true;
			Check(MFCreateSinkWriterFromURL(path, IntPtr.Zero, IntPtr.Zero, out _writer), "MFCreateSinkWriterFromURL");
			IntPtr output = MediaType(H264, width, height, fps);
			try
			{
				Check(Call(output, SetUInt32, AverageBitRate, (uint)CWikiVideoEncoders.MediaFoundationBitRate), "MF_MT_AVG_BITRATE");
				Colours(output);
				uint stream;
				Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint*, int>)Method(_writer, AddStream))(_writer, output, &stream), "AddStream");
				_stream = stream;
			}
			finally
			{
				Let(output);
			}
			IntPtr input = MediaType(Nv12, width, height, fps);
			try
			{
				Check(Call(input, SetUInt32, DefaultStride, (uint)width), "MF_MT_DEFAULT_STRIDE");
				Colours(input);
				Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, IntPtr, int>)Method(_writer, SetInputMediaType))(_writer, _stream, input, IntPtr.Zero), "SetInputMediaType");
			}
			finally
			{
				Let(input);
			}
			Check(((delegate* unmanaged[Stdcall]<IntPtr, int>)Method(_writer, BeginWriting))(_writer), "BeginWriting");
		}
		catch
		{
			Dispose();
			// The path taken for it let go, where nothing was written in it.
			CWikiVideoPlan.DropEmpty(path);
			throw;
		}
	}

	/// <summary>
	/// The colours the frames are made in (<see cref="CNv12"/>): BT.601's matrix, limited range - so that a player does not
	/// take a film of 1080 lines for BT.709, whose reds and greens differ a little. Declared on the frames handed in and on
	/// the film, matching.
	/// </summary>
	private static void Colours(IntPtr type)
	{
		Check(Call(type, SetUInt32, YuvMatrix, MatrixBt601), "MF_MT_YUV_MATRIX");
		Check(Call(type, SetUInt32, NominalRange, Range16To235), "MF_MT_VIDEO_NOMINAL_RANGE");
	}

	/// <summary>A media type of video: its kind, its size, its frames a second, progressive and of square pixels.</summary>
	private static IntPtr MediaType(Guid kind, int width, int height, int fps)
	{
		Check(MFCreateMediaType(out IntPtr type), "MFCreateMediaType");
		try
		{
			Guid video = Video;
			Guid sub = kind;
			Guid major = MajorType, subType = SubType;
			Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, Guid*, int>)Method(type, SetGuid))(type, &major, &video), "MF_MT_MAJOR_TYPE");
			Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, Guid*, int>)Method(type, SetGuid))(type, &subType, &sub), "MF_MT_SUBTYPE");
			Check(Call(type, SetUInt32, InterlaceMode, InterlaceProgressive), "MF_MT_INTERLACE_MODE");
			Check(Call(type, SetUInt64, FrameSize, ((ulong)(uint)width << 32) | (uint)height), "MF_MT_FRAME_SIZE");
			Check(Call(type, SetUInt64, FrameRate, ((ulong)(uint)fps << 32) | 1), "MF_MT_FRAME_RATE");
			Check(Call(type, SetUInt64, PixelAspectRatio, (1UL << 32) | 1), "MF_MT_PIXEL_ASPECT_RATIO");
			return type;
		}
		catch
		{
			Let(type);
			throw;
		}
	}

	/// <summary>
	/// The next frame, RGBA rows top first: made NV12, put in a sample of its own with its time and duration, and written.
	/// </summary>
	public void Write(ReadOnlySpan<byte> rgba)
	{
		CNv12.FromRgba(rgba, _width, _height, _nv12);
		Check(MFCreateMemoryBuffer((uint)_nv12.Length, out IntPtr buffer), "MFCreateMemoryBuffer");
		IntPtr sample = IntPtr.Zero;
		try
		{
			byte* data;
			uint most, current;
			Check(((delegate* unmanaged[Stdcall]<IntPtr, byte**, uint*, uint*, int>)Method(buffer, Lock))(buffer, &data, &most, &current), "Lock");
			try
			{
				_nv12.AsSpan().CopyTo(new Span<byte>(data, (int)Math.Min(most, (uint)_nv12.Length)));
			}
			finally
			{
				((delegate* unmanaged[Stdcall]<IntPtr, int>)Method(buffer, Unlock))(buffer);
			}
			Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, int>)Method(buffer, SetCurrentLength))(buffer, (uint)_nv12.Length), "SetCurrentLength");
			Check(MFCreateSample(out sample), "MFCreateSample");
			Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)Method(sample, AddBuffer))(sample, buffer), "AddBuffer");
			// Each frame's time from its number, in tenths of a microsecond, its length to the next's: no step rounded down
			// and added up, which at 3 frames a second lost a tick a frame.
			long time = _frames * 10_000_000L / _fps, next = (_frames + 1) * 10_000_000L / _fps;
			Check(((delegate* unmanaged[Stdcall]<IntPtr, long, int>)Method(sample, SetSampleTime))(sample, time), "SetSampleTime");
			Check(((delegate* unmanaged[Stdcall]<IntPtr, long, int>)Method(sample, SetSampleDuration))(sample, next - time), "SetSampleDuration");
			Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, int>)Method(_writer, WriteSample))(_writer, _stream, sample), "WriteSample");
			_frames++;
		}
		finally
		{
			Let(sample);
			Let(buffer);
		}
	}

	/// <summary>The film closed: the encoder emptied and the MP4's index written, without which it does not play.</summary>
	public void Finish()
	{
		if (_writer != IntPtr.Zero)
		{
			Check(((delegate* unmanaged[Stdcall]<IntPtr, int>)Method(_writer, FinalizeWriting))(_writer), "Finalize");
		}
	}

	public void Dispose()
	{
		Let(_writer);
		_writer = IntPtr.Zero;
		if (_started)
		{
			_started = false;
			MFShutdown();
		}
		if (_comHeld)
		{
			_comHeld = false;
			CoUninitialize();
		}
	}

	private static IntPtr Method(IntPtr instance, int slot) => (*(IntPtr**)instance)[slot];

	private static int Call(IntPtr instance, int slot, Guid key, uint value) =>
		((delegate* unmanaged[Stdcall]<IntPtr, Guid*, uint, int>)Method(instance, slot))(instance, &key, value);

	private static int Call(IntPtr instance, int slot, Guid key, ulong value) =>
		((delegate* unmanaged[Stdcall]<IntPtr, Guid*, ulong, int>)Method(instance, slot))(instance, &key, value);

	private static void Let(IntPtr instance)
	{
		if (instance != IntPtr.Zero)
		{
			((delegate* unmanaged[Stdcall]<IntPtr, uint>)Method(instance, Release))(instance);
		}
	}

	private static void Check(int hr, string what)
	{
		if (hr < 0)
		{
			throw new InvalidOperationException(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Windows' video encoder: {what} failed (0x{hr:X8})"));
		}
	}
}
