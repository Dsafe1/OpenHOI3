using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Screens;

/// <summary>
/// Where a video of the war's frames go (<c>docs/mechanics/video.md</c>, section 1): a film made by ffmpeg from the frames
/// piped to it raw for a name ending in a film's extension (<see cref="CWikiVideoPlan.IsFilm"/>) - H.264 for <c>.mp4</c>,
/// <c>.mkv</c> and <c>.mov</c>, MJPEG for <c>.avi</c>, VP9 for <c>.webm</c>, never a sound track, and never over a film
/// already there (<see cref="CWikiVideoPlan.FfmpegArguments"/>) - or else a folder of PNGs, a frame a file.
/// The frames are handed over on the main thread and written on others, a few held at most.
/// </summary>
public sealed class CWikiVideoWriter
{
	private readonly string _output;
	private readonly int _fps;
	private readonly string _ffmpeg;
	private readonly bool _folder;
	private readonly BlockingCollection<(int Number, Image Picture)> _queue = new(boundedCapacity: 6);
	private readonly Task[] _workers;
	private Process? _process;
	private Stream? _pipe;
	private string? _failure;
	private readonly object _start = new();

	public CWikiVideoWriter(string output, int fps, string ffmpeg)
	{
		_output = output;
		_fps = fps;
		_ffmpeg = ffmpeg;
		// A film only by a film's extension, as the dialog and CWikiVideoPlan.Free take it: any other name is a folder.
		_folder = !CWikiVideoPlan.IsFilm(output);
		if (_folder)
		{
			Directory.CreateDirectory(output);
		}
		else if (Path.GetDirectoryName(Path.GetFullPath(output)) is { } directory)
		{
			Directory.CreateDirectory(directory);
		}
		// PNGs are slow to pack, so several at once; a pipe takes the frames one after another.
		_workers = new Task[_folder ? 4 : 1];
		for (int i = 0; i < _workers.Length; i++)
		{
			_workers[i] = Task.Run(Work);
		}
	}

	/// <summary>Why the writing stopped, or null while it goes on.</summary>
	public string? Failure => _failure;

	/// <summary>
	/// Hands a frame over, waiting while too many are still to be written; the writer owns it from then, and disposes of it
	/// once written - or at once where it takes no more.
	/// </summary>
	public void Write(int number, Image picture)
	{
		if (_failure is null && !_queue.IsAddingCompleted)
		{
			_queue.Add((number, picture));
		}
		else
		{
			picture.Dispose();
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
			_pipe?.Close();
			// ffmpeg goes on closing the film; only this side's handles on it are let go.
			_process?.Dispose();
		});
	}

	/// <summary>Writes what is left, and for a film waits for ffmpeg to finish it.</summary>
	public async Task<bool> Finish()
	{
		_queue.CompleteAdding();
		await Task.WhenAll(_workers);
		if (_pipe is not null)
		{
			_pipe.Close();
		}
		if (_process is { } process)
		{
			await process.WaitForExitAsync();
			if (process.ExitCode != 0)
			{
				_failure ??= $"ffmpeg ended with {process.ExitCode}";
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
				if (_folder)
				{
					Error error = picture.SavePng(Path.Combine(_output, $"frame-{number:D5}.png"));
					if (error != Error.Ok)
					{
						_failure = $"could not save frame {number}: {error}";
					}
				}
				else
				{
					if (picture.GetFormat() != Image.Format.Rgba8)
					{
						picture.Convert(Image.Format.Rgba8);
					}
					Stream pipe = Pipe(picture.GetWidth(), picture.GetHeight());
					byte[] bytes = picture.GetData();
					pipe.Write(bytes, 0, bytes.Length);
				}
			}
			catch (Exception e)
			{
				_failure = $"frame {number}: {e.Message}";
			}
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
			var start = new ProcessStartInfo(_ffmpeg)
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
