using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;

/// <summary>
/// A save written back plain and compressed, and both loaded again:
///
///   OpenHOI3.SaveCheck compress &lt;install folder&gt; &lt;savegame&gt; [folder]
///
/// The save - plain or compressed - is loaded and its text made by the engine's writer; that text is written into the
/// folder (the system's temporary folder where none is named) as a plain save and as a compressed one at each of
/// .NET's three levels, each timed, sized and read back, its one entry's bytes set beside the plain file's. The plain
/// save and the compressed one at the level the engine writes (<see cref="CSaveArchive.Level"/>) are then each loaded
/// and written again, and the two texts set beside each other: a compressed save loads as the plain one does.
/// Nothing of the install or the save is changed. See <c>docs/mechanics/savegame.md</c>, section 30.
/// </summary>
internal static class CCompressCheck
{
	private static readonly (string Name, CompressionLevel Level)[] Levels =
	{
		("fastest", CompressionLevel.Fastest),
		("optimal", CompressionLevel.Optimal),
		("smallest", CompressionLevel.SmallestSize),
	};

	public static int Run(string[] args)
	{
		if (args.Length < 3)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck compress <install folder> <savegame> [folder]");
			return 2;
		}
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		string savePath = args[2];
		string folder = args.Length > 3 ? Path.GetFullPath(args[3]) : Path.GetTempPath();
		Directory.CreateDirectory(folder);
		string stem = Path.GetFileNameWithoutExtension(savePath);
		string plainPath = Path.Combine(folder, stem + "_plain.hoi3");

		Console.WriteLine($"{Path.GetFileName(savePath)}: {(CSaveArchive.IsCompressed(savePath) ? "compressed" : "plain")}, {new FileInfo(savePath).Length:N0} bytes");
		CGameState? state = Load(directories, map, localisation, savePath, warnings, out long loaded);
		Console.WriteLine($"loaded in {loaded:N0} ms");
		var clock = Stopwatch.StartNew();
		string text = CSaveWriter.Write(state, localisation.Localise);
		long made = clock.ElapsedMilliseconds;
		state = null;
		GC.Collect();
		Console.WriteLine($"text made by the writer in {made:N0} ms, {text.Length:N0} characters");

		clock.Restart();
		CSaveArchive.Write(text, plainPath, compress: false);
		long plainWrite = clock.ElapsedMilliseconds;
		long plainSize = new FileInfo(plainPath).Length;
		byte[] plainHash = SHA256.HashData(File.ReadAllBytes(plainPath));
		Console.WriteLine($"{"plain",-9} {plainSize,15:N0} bytes          written in {plainWrite,6:N0} ms, a save {made + plainWrite:N0} ms in all");
		bool allSame = true;
		foreach ((string name, CompressionLevel level) in Levels)
		{
			string path = Path.Combine(folder, $"{stem}_{name}.hoi3");
			clock.Restart();
			CSaveArchive.Write(text, path, compress: true, level);
			long write = clock.ElapsedMilliseconds;
			long size = new FileInfo(path).Length;
			clock.Restart();
			byte[] read = CSaveArchive.ReadBytes(path);
			long unzip = clock.ElapsedMilliseconds;
			bool same = CSaveArchive.IsCompressed(path) && SHA256.HashData(read).AsSpan().SequenceEqual(plainHash);
			allSame &= same;
			Console.WriteLine($"{name,-9} {size,15:N0} bytes ({100.0 * size / plainSize,5:0.0}%) written in {write,6:N0} ms, a save "
				+ $"{made + write:N0} ms in all; read back in {unzip:N0} ms, {(same ? "the plain file's bytes" : "NOT the plain file's bytes")}");
		}
		text = "";
		GC.Collect();

		string chosen = Path.Combine(folder, $"{stem}_{Levels.First(level => level.Level == CSaveArchive.Level).Name}.hoi3");
		(string fromPlain, long plainLoad) = LoadAndWrite(directories, map, localisation, plainPath, warnings);
		byte[] plainBack = SHA256.HashData(System.Text.Encoding.Latin1.GetBytes(fromPlain));
		fromPlain = "";
		GC.Collect();
		(string fromCompressed, long compressedLoad) = LoadAndWrite(directories, map, localisation, chosen, warnings);
		byte[] compressedBack = SHA256.HashData(System.Text.Encoding.Latin1.GetBytes(fromCompressed));
		fromCompressed = "";
		GC.Collect();
		bool loadsSame = plainBack.AsSpan().SequenceEqual(compressedBack);
		Console.WriteLine($"loaded plain in {plainLoad:N0} ms, compressed ({Path.GetFileName(chosen)}) in {compressedLoad:N0} ms; "
			+ $"each written again: {(loadsSame ? "the same text" : "TEXTS DIFFER")}");
		return allSame && loadsSame ? 0 : 1;
	}

	/// <summary>A save loaded and its game written again as text; answers the text and the load's milliseconds.</summary>
	private static (string Text, long Milliseconds) LoadAndWrite(CDirectorySettings directories, CMap map,
		CLocalisation localisation, string path, List<string> warnings)
	{
		CGameState state = Load(directories, map, localisation, path, warnings, out long milliseconds);
		return (CSaveWriter.Write(state, localisation.Localise), milliseconds);
	}

	private static CGameState Load(CDirectorySettings directories, CMap map, CLocalisation localisation, string path,
		List<string> warnings, out long milliseconds)
	{
		var clock = Stopwatch.StartNew();
		(CGameState state, CSaveReport _) = CSaveLoader.Load(directories, map, localisation,
			CCountries.Load(directories, localisation, warnings.Add), path, warn: warnings.Add);
		milliseconds = clock.ElapsedMilliseconds;
		return state;
	}
}
