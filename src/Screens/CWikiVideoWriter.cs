using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Screens;

/// <summary>
/// Where a video of the war's frames go (<c>docs/mechanics/video.md</c>, section 1), by its format (<see cref="EWikiVideoFormat"/>):
/// a WebM written by the engine itself - each frame packed as a lossy WebP by Godot's own encoder, its VP8 key frame lifted
/// out (<see cref="CWebpVp8"/>) and put in the film (<see cref="CWebmWriter"/>); an MP4 of H.264 by ffmpeg, the frames
/// piped to it raw (<see cref="CWikiVideoPlan.FfmpegArguments"/>), or by Windows' own encoder
/// (<see cref="CWikiVideoMediaFoundation"/>); or a folder of PNGs, a frame a file. The frames are handed over on the main
/// thread and written on others, a few held at most: four pack WebPs or PNGs at once, the WebM's frames put in the film in
/// their order; one hands them to ffmpeg or to Windows' encoder.
/// </summary>
public sealed class CWikiVideoWriter
{
	/// <summary>The quality the WebP frames are packed at: 0.8, some 100 KB a frame of 1920 by 1080 (<c>video.md</c>, section 1).</summary>
	public const float WebpQuality = 0.8f;

	private readonly string _output;
	private readonly int _fps;
	private readonly EWikiVideoFormat _format;
	private readonly string? _ffmpeg;
	private readonly BlockingCollection<(int Number, Image Picture)> _queue = new(boundedCapacity: 6);
	private readonly Task[] _workers;
	private Process? _process;
	private Stream? _pipe;
	private string? _failure;
	private int _written;
	private readonly object _start = new();

	/// <summary>The WebM's file and film, the film begun with the first frame; the frames packed out of turn, waiting for those before them.</summary>
	private FileStream? _file;
	private CWebmWriter? _webm;
	private readonly Dictionary<int, byte[]> _packed = new();
	private int _nextFrame;
	private readonly object _film = new();

	/// <summary>
	/// A writer to <paramref name="output"/> in <paramref name="format"/>, an MP4 by ffmpeg where <paramref name="ffmpeg"/> is
	/// its path, else by Windows' encoder.
	/// </summary>
	public CWikiVideoWriter(string output, int fps, EWikiVideoFormat format, string? ffmpeg)
	{
		_output = output;
		_fps = fps;
		_format = format;
		_ffmpeg = ffmpeg;
		if (format == EWikiVideoFormat.Frames)
		{
			Directory.CreateDirectory(output);
		}
		else if (Path.GetDirectoryName(Path.GetFullPath(output)) is { } directory)
		{
			Directory.CreateDirectory(directory);
		}
		if (format == EWikiVideoFormat.Webm)
		{
			// Never over a file there: the path was made free, and one appearing meanwhile stops the making here.
			_file = new FileStream(output, FileMode.CreateNew, System.IO.FileAccess.ReadWrite, FileShare.Read);
		}
		// WebPs and PNGs are slow to pack, so several at once; ffmpeg and Windows' encoder take the frames one after another,
		// Windows' on a thread of its own, which its COM apartment is held by.
		bool windows = format == EWikiVideoFormat.Mp4 && ffmpeg is null;
		_workers = new Task[format == EWikiVideoFormat.Mp4 ? 1 : 4];
		for (int i = 0; i < _workers.Length; i++)
		{
			_workers[i] = windows ? Task.Factory.StartNew(WorkWindows, TaskCreationOptions.LongRunning) : Task.Run(Work);
		}
	}

	/// <summary>Why the writing stopped, or null while it goes on.</summary>
	public string? Failure => _failure;

	/// <summary>The frames written so far: put in the film, handed to its encoder, or saved as pictures.</summary>
	public int Written => Volatile.Read(ref _written);

	/// <summary>
	/// Hands a frame over, waiting while too many are still to be written; the writer owns it from then, and disposes of it
	/// once written - or at once where it takes no more.
	/// </summary>
	public void Write(int number, Image picture)
	{
		// Waiting no longer than MostWaitSeconds for room: an encoder that takes no more - ffmpeg stuck - stops the making.
		if (_failure is not null || _queue.IsAddingCompleted)
		{
			picture.Dispose();
			return;
		}
		try
		{
			if (!_queue.TryAdd((number, picture), TimeSpan.FromSeconds(MostWaitSeconds)))
			{
				_failure ??= $"frame {number} was not taken within {MostWaitSeconds} seconds";
				picture.Dispose();
				Kill();
			}
		}
		catch (InvalidOperationException)
		{
			// Taking no more meanwhile: abandoned.
			picture.Dispose();
		}
	}

	/// <summary>
	/// The longest the writer waits, in seconds: for room for a frame, for the frames in hand to be written once the film
	/// is closed, and for ffmpeg to finish it. Past it the making stops - ffmpeg ended - rather than hanging.
	/// </summary>
	public const int MostWaitSeconds = 120;

	/// <summary>ffmpeg ended, where it still runs, so that a worker blocked on its pipe is let go; its film left as far as it got.</summary>
	private void Kill()
	{
		try
		{
			if (_process is { HasExited: false } process)
			{
				process.Kill(entireProcessTree: true);
			}
		}
		catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
		{
			// Ended meanwhile, or not to be ended from here.
		}
	}

	/// <summary>
	/// Takes no more frames, and closes the film once those in hand are written, ffmpeg left to finish it as far as it got:
	/// the making stopped with nobody to wait for it - the game left while a video was being made.
	/// </summary>
	public void Abandon()
	{
		_queue.CompleteAdding();
		_ = Task.WhenAll(_workers).ContinueWith(_ =>
		{
			CloseWebm();
			_pipe?.Close();
			// ffmpeg goes on closing the film; only this side's handles on it are let go.
			_process?.Dispose();
		});
	}

	/// <summary>
	/// Writes what is left and closes the film - for ffmpeg's, waits for it to finish - each wait at most
	/// <see cref="MostWaitSeconds"/>: past it ffmpeg is ended and the failure told, so that the making always ends.
	/// </summary>
	public async Task<bool> Finish()
	{
		_queue.CompleteAdding();
		Task workers = Task.WhenAll(_workers);
		if (await Task.WhenAny(workers, Task.Delay(TimeSpan.FromSeconds(MostWaitSeconds))) != workers)
		{
			_failure ??= $"the last frames were not written within {MostWaitSeconds} seconds";
			// ffmpeg ended, so that a worker blocked writing to it is let go; Windows' encoder or a frame being packed is left.
			Kill();
			await Task.WhenAny(workers, Task.Delay(TimeSpan.FromSeconds(10)));
		}
		CloseWebm();
		if (_pipe is not null)
		{
			try
			{
				_pipe.Close();
			}
			catch (IOException)
			{
				// ffmpeg gone: what it had is what the film has.
			}
		}
		if (_process is { } process)
		{
			using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(MostWaitSeconds));
			try
			{
				await process.WaitForExitAsync(limit.Token);
				if (process.ExitCode != 0)
				{
					_failure ??= $"ffmpeg ended with {process.ExitCode}";
				}
			}
			catch (OperationCanceledException)
			{
				_failure ??= $"ffmpeg did not finish the film within {MostWaitSeconds} seconds";
				Kill();
			}
			process.Dispose();
		}
		return _failure is null;
	}

	private void Work()
	{
		foreach ((int number, Image picture) in _queue.GetConsumingEnumerable())
		{
			// Each frame's pixels let go once written, not left to the collector: some 8 MB a frame at 1920 by 1080.
			using Image held = picture;
			if (_failure is not null)
			{
				continue;
			}
			try
			{
				switch (_format)
				{
					case EWikiVideoFormat.Frames:
						Error error = picture.SavePng(Path.Combine(_output, $"frame-{number:D5}.png"));
						if (error != Error.Ok)
						{
							_failure = $"could not save frame {number}: {error}";
						}
						else
						{
							Interlocked.Increment(ref _written);
						}
						break;
					case EWikiVideoFormat.Webm:
						// No alpha, so that Godot writes a plain lossy WebP - its one chunk the VP8 frame - not the extended kind.
						if (picture.GetFormat() != Image.Format.Rgb8)
						{
							picture.Convert(Image.Format.Rgb8);
						}
						Packed(number, picture.SaveWebpToBuffer(true, WebpQuality));
						break;
					default:
						if (picture.GetFormat() != Image.Format.Rgba8)
						{
							picture.Convert(Image.Format.Rgba8);
						}
						Stream pipe = Pipe(picture.GetWidth(), picture.GetHeight());
						byte[] bytes = picture.GetData();
						pipe.Write(bytes, 0, bytes.Length);
						Interlocked.Increment(ref _written);
						break;
				}
			}
			catch (Exception e)
			{
				_failure = $"frame {number}: {e.Message}";
			}
		}
	}

	/// <summary>
	/// A frame packed as a WebP: its VP8 key frame put in the film once every frame before it is, those packed out of turn
	/// waiting here - a few at most, as many as pack at once.
	/// </summary>
	private void Packed(int number, byte[] webp)
	{
		if (CWebpVp8.Chunk(webp) is null)
		{
			throw new InvalidDataException("Godot's WebP holds no VP8 frame");
		}
		lock (_film)
		{
			if (_file is null)
			{
				return;
			}
			_packed[number] = webp;
			while (_failure is null && _packed.Remove(_nextFrame, out byte[]? next))
			{
				(int offset, int length) = CWebpVp8.Chunk(next)!.Value;
				ReadOnlySpan<byte> vp8 = next.AsSpan(offset, length);
				if (_webm is null)
				{
					if (CWebpVp8.KeyFrameSize(vp8) is not { } size)
					{
						throw new InvalidDataException("Godot's WebP holds no VP8 key frame");
					}
					_webm = new CWebmWriter(_file, size.Width, size.Height, _fps, "OpenHOI3");
				}
				_webm.Add(vp8);
				_nextFrame++;
				Interlocked.Increment(ref _written);
			}
		}
	}

	/// <summary>The WebM closed - its last second, its cues and its length written - and its file let go, once.</summary>
	private void CloseWebm()
	{
		lock (_film)
		{
			if (_file is null)
			{
				return;
			}
			try
			{
				_webm?.Finish();
			}
			catch (Exception e) when (e is IOException or ObjectDisposedException)
			{
				_failure ??= $"could not close the film: {e.Message}";
			}
			_file.Dispose();
			_file = null;
			_packed.Clear();
			// Stopped before its first frame: no film began, and the empty file is let go.
			if (_webm is null)
			{
				CWikiVideoPlan.DropEmpty(_output);
			}
		}
	}

	/// <summary>Windows' encoder's thread: opened with the first frame, every frame handed to it in turn, and closed on this same thread.</summary>
	private void WorkWindows()
	{
		CWikiVideoMediaFoundation? encoder = null;
		try
		{
			foreach ((int number, Image picture) in _queue.GetConsumingEnumerable())
			{
				using Image held = picture;
				if (_failure is not null)
				{
					continue;
				}
				try
				{
					if (picture.GetFormat() != Image.Format.Rgba8)
					{
						picture.Convert(Image.Format.Rgba8);
					}
					encoder ??= new CWikiVideoMediaFoundation(_output, picture.GetWidth(), picture.GetHeight(), _fps);
					encoder.Write(picture.GetData());
					Interlocked.Increment(ref _written);
				}
				catch (Exception e)
				{
					_failure = $"frame {number}: {e.Message}";
				}
			}
			// Closed as far as it got, failed or not: an MP4 plays only once its index is written.
			encoder?.Finish();
		}
		catch (Exception e)
		{
			_failure ??= e.Message;
		}
		finally
		{
			encoder?.Dispose();
		}
	}

	/// <summary>ffmpeg, started as the first frame comes, its size known then.</summary>
	private Stream Pipe(int width, int height)
	{
		lock (_start)
		{
			if (_pipe is not null)
			{
				return _pipe;
			}
			// An argument each, never a line to be split again: a path with quotes or spaces in it stays one. Never over a file
			// already there (-n): ffmpeg stops instead, and the failure is told.
			var start = new ProcessStartInfo(_ffmpeg ?? "ffmpeg")
			{
				RedirectStandardInput = true,
				UseShellExecute = false,
			};
			foreach (string argument in CWikiVideoPlan.FfmpegArguments(_output, width, height, _fps))
			{
				start.ArgumentList.Add(argument);
			}
			_process = Process.Start(start) ?? throw new InvalidOperationException($"could not start {_ffmpeg}");
			_pipe = _process.StandardInput.BaseStream;
			return _pipe;
		}
	}
}
