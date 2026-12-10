using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// A record's chunks in a file of its game's own, mapped (<c>docs/mechanics/playthrough.md</c>, section 4.3): on disk, so
/// that the record's millions of rows are the system's file pages - written out and let go when memory is wanted - and
/// not the process's own. Made at the first chunk asked for, so a game that records nothing makes none; grown a piece of
/// <see cref="PieceBytes"/> at a time, each piece's room on the disk taken as it is added and the piece mapped once and
/// never moved, so a chunk's address holds however the file grows; a chunk given back handed out again before the file
/// grows. Named for the process and at random, so two games, of one process or of two, never share one. On Linux and
/// macOS its name is removed at once - the file lives on, unnamed, while the game holds it, and goes with the process
/// however that ends; on Windows it is held unshared and deleted as it is closed, by the system should the process die.
/// Where the file cannot be made or grown - no room on the disk - the chunks from there on are taken from memory.
/// </summary>
public sealed class CPlaythroughFileStore : CPlaythroughStore
{
	/// <summary>A piece of the file, mapped at once: 1,024 chunks.</summary>
	public const int PieceBytes = 64 << 20;

	/// <summary>The beginning of a store's file's name; the sweep looks for these.</summary>
	public const string Prefix = "record-";

	/// <summary>The end of a store's file's name.</summary>
	public const string Suffix = ".store";

	private const int ChunkBytes = CPlaythroughColumn.ChunkRows * sizeof(int);

	private readonly string _folder;
	private string? _path;
	private FileStream? _file;
	private readonly List<(MemoryMappedFile Map, MemoryMappedViewAccessor View)> _pieces = new();
	private readonly Stack<nint> _free = new();
	private nint _next, _end;
	private bool _disposed;

	/// <summary>The chunks taken from memory once the file could not be grown, which the store keeps.</summary>
	private readonly List<int[]> _inMemory = new();

	public CPlaythroughFileStore(string folder)
	{
		_folder = folder;
	}

	public override bool SmallChunks => false;

	public override string? FilePath => _path;

	public override long FileBytes => (long)_pieces.Count * PieceBytes;

	/// <summary>Why the file could not be made or grown, where it could not; the chunks since are in memory.</summary>
	public string? Failure { get; private set; }

	internal override unsafe nint Take(int rows, out int[]? array)
	{
		array = null;
		if (_disposed)
		{
			throw new ObjectDisposedException(nameof(CPlaythroughFileStore));
		}
		if (_free.Count > 0)
		{
			return _free.Pop();
		}
		if (_next == _end && Failure is null)
		{
			try
			{
				Grow();
			}
			catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
			{
				Failure = failed.Message;
			}
		}
		if (_next == _end)
		{
			int[] chunk = GC.AllocateUninitializedArray<int>(CPlaythroughColumn.ChunkRows, pinned: true);
			_inMemory.Add(chunk);
			return (nint)Unsafe.AsPointer(ref chunk[0]);
		}
		nint taken = _next;
		_next += ChunkBytes;
		return taken;
	}

	internal override void Give(nint chunk)
	{
		if (!_disposed)
		{
			_free.Push(chunk);
		}
	}

	/// <summary>The file made, at the first chunk, or grown by a piece, its room on the disk taken, and the piece mapped by itself.</summary>
	private void Grow()
	{
		if (_file is null)
		{
			Directory.CreateDirectory(_folder);
			string path = Path.Combine(_folder, $"{Prefix}{Environment.ProcessId}-{Path.GetRandomFileName().Replace(".", "")}{Suffix}");
			// Unshared - on Unix, an exclusive lock on the file - and deleted as it is closed.
			_file = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
			_path = path;
			if (!OperatingSystem.IsWindows())
			{
				// Unnamed from here on: nothing is left behind however the process ends.
				File.Delete(path);
			}
		}
		long offset = (long)_pieces.Count * PieceBytes;
		Reserve(_file, offset, PieceBytes);
		MemoryMappedFile map = MemoryMappedFile.CreateFromFile(_file, null, offset + PieceBytes, MemoryMappedFileAccess.ReadWrite,
			HandleInheritability.None, leaveOpen: true);
		MemoryMappedViewAccessor view;
		try
		{
			view = map.CreateViewAccessor(offset, PieceBytes, MemoryMappedFileAccess.ReadWrite);
		}
		catch
		{
			map.Dispose();
			throw;
		}
		_pieces.Add((map, view));
		// The view's address taken without holding its handle, so that a store dropped unclosed is still unmapped when it is
		// collected.
		_next = view.SafeMemoryMappedViewHandle.DangerousGetHandle() + (nint)view.PointerOffset;
		_end = _next + PieceBytes;
	}

	/// <summary>
	/// The file made so long, the disk's room for the new piece taken now: on Linux by asking for it, where a file grown
	/// with holes would fail only as a page is written - the process killed - should the disk be full; elsewhere the file
	/// is grown to it.
	/// </summary>
	private static void Reserve(FileStream file, long offset, long bytes)
	{
		if (OperatingSystem.IsLinux())
		{
			int failed = PosixFallocate((int)file.SafeFileHandle.DangerousGetHandle(), offset, bytes);
			if (failed != 0)
			{
				throw new IOException($"no room on the disk for the playthrough record's file (error {failed})");
			}
			return;
		}
		file.SetLength(offset + bytes);
	}

	[DllImport("libc", EntryPoint = "posix_fallocate")]
	private static extern int PosixFallocate(int descriptor, long offset, long length);

	/// <summary>The file unmapped, closed and deleted: every column of the record must have let go of its chunks first.</summary>
	public override void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		foreach ((MemoryMappedFile map, MemoryMappedViewAccessor view) in _pieces)
		{
			view.Dispose();
			map.Dispose();
		}
		_pieces.Clear();
		_free.Clear();
		_inMemory.Clear();
		_next = _end = 0;
		_file?.Dispose();
		_file = null;
		Delete(_path);
		base.Dispose();
	}

	/// <summary>A store collected unclosed: its file deleted where it still has a name, the mapping and the handle let go by their own.</summary>
	~CPlaythroughFileStore()
	{
		Delete(_path);
	}

	private static void Delete(string? path)
	{
		if (path is null)
		{
			return;
		}
		try
		{
			File.Delete(path);
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
		{
			// Still open on Windows: deleted as the last handle closes (DeleteOnClose).
		}
	}
}
