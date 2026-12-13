using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// A save's file, plain or compressed: the original's text as it is, or - this engine's own, where the player's
/// <c>compress_saves</c> asks for it - a zip archive holding one entry, that text deflated. A file that begins with a
/// zip's local header, <c>PK 03 04</c>, is read through its one entry; any other is read as the text, as the original
/// reads it. Both give the same bytes, so a save loads the same either way. The extension is <c>.hoi3</c> for both.
/// See <c>docs/mechanics/savegame.md</c>, section 30; <c>docs/compatibility.md</c>, entry 49.
/// </summary>
public static class CSaveArchive
{
	/// <summary>The first four bytes of a zip archive whose first entry follows: a local file header's signature.</summary>
	public static ReadOnlySpan<byte> Signature => "PK\x03\x04"u8;

	/// <summary>
	/// The level a save is compressed at: <c>Optimal</c>, measured on 2026-12-09 on the client's runtime, .NET 9, whose
	/// zlib-ng makes <c>Fastest</c> keep two thirds of a large save where this keeps under half, for 1.5 seconds more on
	/// a 344 MB save; <c>SmallestSize</c> is slower and no smaller (savegame.md, section 30).
	/// </summary>
	public const CompressionLevel Level = CompressionLevel.Optimal;

	/// <summary>Whether bytes a file begins with are a compressed save's.</summary>
	public static bool IsCompressed(ReadOnlySpan<byte> head)
	{
		return head.StartsWith(Signature);
	}

	/// <summary>Whether the file is a compressed save; a file too short to say is not.</summary>
	public static bool IsCompressed(string path)
	{
		Span<byte> head = stackalloc byte[4];
		using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		return file.ReadAtLeast(head, head.Length, throwOnEndOfStream: false) == head.Length && IsCompressed(head);
	}

	/// <summary>The save's text, Windows-1252 held as Latin-1, as every reader of the original's files takes it.</summary>
	public static string ReadText(string path)
	{
		return Encoding.Latin1.GetString(ReadBytes(path));
	}

	/// <summary>The save's text as its bytes: the file's own, or its one entry's where it is compressed.</summary>
	public static byte[] ReadBytes(string path)
	{
		if (!IsCompressed(path))
		{
			return File.ReadAllBytes(path);
		}
		using ZipArchive zip = ZipFile.OpenRead(path);
		ZipArchiveEntry entry = Entry(zip, path);
		if (entry.Length > Array.MaxLength)
		{
			throw new InvalidDataException($"'{path}' holds a save of {entry.Length} bytes, more than can be read");
		}
		var bytes = new byte[entry.Length];
		using Stream from = entry.Open();
		from.ReadExactly(bytes);
		return bytes;
	}

	/// <summary>
	/// The first bytes of the save's text, at most <paramref name="most"/>: what the lobby's list and a recording's
	/// place read of a save, without the rest of it.
	/// </summary>
	public static byte[] ReadHead(string path, int most)
	{
		using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		var head = new byte[most];
		int read = file.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
		if (!IsCompressed(head.AsSpan(0, read)))
		{
			return head[..read];
		}
		file.Position = 0;
		using var zip = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: true);
		using Stream from = Entry(zip, path).Open();
		read = from.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
		return head[..read];
	}

	/// <summary>
	/// The save read as the format's tree, its source the file's path: streamed from the file, or from its one entry where
	/// it is compressed, and never held whole as bytes or text (<c>docs/performance.md</c>, section 10).
	/// </summary>
	public static ClausewitzNode Parse(string path)
	{
		// The stream's own buffer serves the zip's small reads; the reader's chunks of a plain save pass by it.
		using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
		Span<byte> head = stackalloc byte[4];
		bool compressed = file.ReadAtLeast(head, head.Length, throwOnEndOfStream: false) == head.Length && IsCompressed(head);
		file.Position = 0;
		if (!compressed)
		{
			return ClausewitzParser.Parse(file, path, file.Length);
		}
		using var zip = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: true);
		ZipArchiveEntry entry = Entry(zip, path);
		using Stream from = entry.Open();
		return ClausewitzParser.Parse(from, path, entry.Length);
	}

	/// <summary>
	/// What a save's file is called while it is written, after the file's own name: no list of saves shows it, its name
	/// not ending in <c>hoi3</c> (<see cref="CSaveFiles.List"/>), the original's neither. Left behind only where the
	/// program ended in the writing, and written over by the next save of that name.
	/// </summary>
	public const string WritingSuffix = ".writing";

	/// <summary>
	/// The text written to the file, replacing one there: as its Latin-1 bytes, or - <paramref name="compress"/> - as
	/// a zip archive holding them as one entry named as the file is, deflated at <see cref="Level"/>. The compressed
	/// text is encoded and deflated as it goes, with no copy of the whole in bytes. Written whole beside it first
	/// (<see cref="WriteWhole"/>).
	/// </summary>
	public static void Write(string text, string path, bool compress)
	{
		Write(text, path, compress, Level);
	}

	/// <summary>The same at another level: what the save check measures the levels with.</summary>
	public static void Write(string text, string path, bool compress, CompressionLevel level)
	{
		WriteWhole(path, file =>
		{
			if (!compress)
			{
				file.Write(Encoding.Latin1.GetBytes(text));
				return;
			}
			using var zip = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true);
			using Stream to = zip.CreateEntry(Path.GetFileName(path), level).Open();
			using var writer = new StreamWriter(to, Encoding.Latin1, 1 << 16);
			writer.Write(text);
		});
	}

	/// <summary>
	/// The same from the writer's text as it is held, never made one string or one array of bytes: the stream's encoder
	/// takes its pieces as one text, so the file's bytes are the whole string's (<c>docs/performance.md</c>, section 23).
	/// A save of 1960 held its text three times over for the writing - 600 MB as a string, 300 MB as bytes.
	/// <paramref name="beforePlacing"/> is done once the file is whole and before it is put in place: an autosave's
	/// files shifted along (<see cref="CAutosave"/>).
	/// </summary>
	public static void Write(CSaveTextWriter text, string path, bool compress, Action? beforePlacing = null)
	{
		WriteWhole(path, file =>
		{
			if (!compress)
			{
				using var plain = new StreamWriter(file, Encoding.Latin1, 1 << 16, leaveOpen: true);
				text.CopyTo(plain);
				return;
			}
			using var zip = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true);
			using Stream to = zip.CreateEntry(Path.GetFileName(path), Level).Open();
			using var writer = new StreamWriter(to, Encoding.Latin1, 1 << 16);
			text.CopyTo(writer);
		}, beforePlacing);
	}

	/// <summary>
	/// A save's file written beside where it goes, under its name and <see cref="WritingSuffix"/>, closed, and only then
	/// moved over the file of its name - so a program ended in the writing, a save taking seconds on a thread of its own,
	/// leaves the file there as it was, never a part of one, and no list of saves shows a file half written. Where the
	/// writing fails the part written is deleted and the failure goes on.
	/// </summary>
	private static void WriteWhole(string path, Action<FileStream> write, Action? beforePlacing = null)
	{
		string writing = path + WritingSuffix;
		try
		{
			using (FileStream file = File.Create(writing))
			{
				write(file);
			}
			beforePlacing?.Invoke();
			File.Move(writing, path, overwrite: true);
		}
		catch
		{
			try
			{
				File.Delete(writing);
			}
			catch (Exception gone) when (gone is IOException or UnauthorizedAccessException)
			{
				// What could not be written is reported; a part that cannot be deleted is written over by the next.
			}
			throw;
		}
	}

	/// <summary>The one entry a compressed save holds; an archive of none or of several is no save of this engine's.</summary>
	private static ZipArchiveEntry Entry(ZipArchive zip, string path)
	{
		if (zip.Entries.Count != 1)
		{
			throw new InvalidDataException($"'{path}' is a zip archive of {zip.Entries.Count} entries; a compressed save holds one");
		}
		return zip.Entries[0];
	}
}
