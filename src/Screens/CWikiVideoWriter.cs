using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace OpenHOI3.Screens;

/// <summary>
/// Where a video of the war's frames go (<c>docs/mechanics/video.md</c>, section 7): a folder of PNGs, a frame a file -
/// for a path ending in a slash, a folder already there, or a name with no extension - or else a film made by ffmpeg from
/// the frames piped to it raw: H.264 for <c>.mp4</c>, <c>.mkv</c> and <c>.mov</c>, MJPEG for <c>.avi</c>, VP9 for
/// <c>.webm</c>, and never a sound track. The frames are handed over on the main thread and written on others, a few
/// held at most.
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
		_folder = output.EndsWith('/') || output.EndsWith('\\') || Directory.Exists(output) || Path.GetExtension(output).Length == 0;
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

	/// <summary>Hands a frame over, waiting while too many are still to be written.</summary>
	public void Write(int number, Image picture)
	{
		if (_failure is null && !_queue.IsAddingCompleted)
		{
			_queue.Add((number, picture));
		}
	}

	/// <summary>
	/// Takes no more frames, and closes the film once those in hand are written, ffmpeg left to finish it as far as it got:
	/// the making stopped with nobody to wait for it - the game left while a video was being made.
	/// </summary>
	public void Abandon()
	{
		_queue.CompleteAdding();
		_ = Task.WhenAll(_workers).ContinueWith(_ => _pipe?.Close());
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
		if (_process is not null)
		{
			await _process.WaitForExitAsync();
			if (_process.ExitCode != 0)
			{
				_failure ??= $"ffmpeg ended with {_process.ExitCode}";
			}
		}
		return _failure is null;
	}

	private void Work()
	{
		foreach ((int number, Image picture) in _queue.GetConsumingEnumerable())
		{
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
			string codec = Path.GetExtension(_output).ToLowerInvariant() switch
			{
				".avi" => "-c:v mjpeg -q:v 2 -pix_fmt yuvj420p",
				".webm" => "-c:v libvpx-vp9 -b:v 0 -crf 32 -pix_fmt yuv420p",
				_ => "-c:v libx264 -preset medium -crf 19 -pix_fmt yuv420p -movflags +faststart",
			};
			var start = new ProcessStartInfo(_ffmpeg)
			{
				Arguments = $"-hide_banner -loglevel error -y -f rawvideo -pix_fmt rgba -s {width}x{height} -r {_fps} -i - -an {codec} \"{_output}\"",
				RedirectStandardInput = true,
				UseShellExecute = false,
			};
			_process = Process.Start(start) ?? throw new InvalidOperationException($"could not start {_ffmpeg}");
			_pipe = _process.StandardInput.BaseStream;
			return _pipe;
		}
	}
}
