using System;
using System.IO;
using System.Linq;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Where a video made in the game is written (<c>docs/mechanics/video.md</c>, section 8): a path typed is never written over -
/// " (2)" and on, as the name offered is chosen - ffmpeg is told never to write over a film and is given each argument
/// apart, and the install is not reached through a link.
/// </summary>
public sealed class WikiVideoPathTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-wikivideopath-" + Guid.NewGuid().ToString("N"));

	public WikiVideoPathTests() => Directory.CreateDirectory(_root);

	public void Dispose() => Directory.Delete(_root, recursive: true);

	[Fact]
	public void A_film_typed_over_one_there_is_given_the_next_free_name()
	{
		string film = Path.Combine(_root, "war.mp4");
		Assert.Equal(film, CWikiVideoPlan.Free(film));
		File.WriteAllBytes(film, new byte[] { 1 });
		Assert.Equal(Path.Combine(_root, "war (2).mp4"), CWikiVideoPlan.Free(film));
		File.WriteAllBytes(Path.Combine(_root, "war (2).mp4"), new byte[] { 1 });
		Assert.Equal(Path.Combine(_root, "war (3).mp4"), CWikiVideoPlan.Free(film));
	}

	[Fact]
	public void A_folder_of_frames_is_used_only_while_empty()
	{
		string frames = Path.Combine(_root, "frames") + Path.DirectorySeparatorChar;
		Assert.Equal(frames, CWikiVideoPlan.Free(frames));
		Directory.CreateDirectory(frames);
		Assert.Equal(frames, CWikiVideoPlan.Free(frames));
		File.WriteAllBytes(Path.Combine(frames, "frame-00000.png"), new byte[] { 1 });
		Assert.Equal(Path.Combine(_root, "frames (2)") + Path.DirectorySeparatorChar, CWikiVideoPlan.Free(frames));
		// A name with no extension is a folder, as the writer takes it.
		Assert.Equal(Path.Combine(_root, "frames (2)") + Path.DirectorySeparatorChar, CWikiVideoPlan.Free(Path.Combine(_root, "frames")));
	}

	[Fact]
	public void A_name_with_no_films_extension_is_a_folder_of_frames_as_the_writer_takes_it()
	{
		// The writer, the dialog and Free all ask IsFilm: a .gif or a dotted folder's name is a folder of frames, never a
		// film ffmpeg would be sent H.264 for.
		Assert.False(CWikiVideoPlan.IsFilm(Path.Combine(_root, "war.gif")));
		Assert.False(CWikiVideoPlan.IsFilm(Path.Combine(_root, "run.1939")));
		Assert.True(CWikiVideoPlan.IsFilm(Path.Combine(_root, "war.webm")));
		string run = Path.Combine(_root, "run.1939");
		Assert.Equal(run, CWikiVideoPlan.Free(run));
		Directory.CreateDirectory(run);
		File.WriteAllBytes(Path.Combine(run, "frame-00000.png"), new byte[] { 1 });
		Assert.Equal(Path.Combine(_root, "run.1939 (2)") + Path.DirectorySeparatorChar, CWikiVideoPlan.Free(run));
		// A file of the name there: the folder beside it is given the next free name, its extension kept in the name.
		File.WriteAllBytes(Path.Combine(_root, "war.gif"), new byte[] { 1 });
		Assert.Equal(Path.Combine(_root, "war.gif (2)") + Path.DirectorySeparatorChar, CWikiVideoPlan.Free(Path.Combine(_root, "war.gif")));
	}

	[Fact]
	public void Ffmpeg_never_writes_over_a_film_and_takes_a_path_whole()
	{
		string film = Path.Combine(_root, "Fall \"Weiss\" -y 1939.mp4");
		var arguments = CWikiVideoPlan.FfmpegArguments(film, 1920, 1080, 8);
		Assert.Contains("-n", arguments);
		Assert.DoesNotContain("-y", arguments);
		Assert.Equal(film, arguments[^1]);
		Assert.Equal("1920x1080", arguments[arguments.IndexOf("-s") + 1]);
		Assert.Equal("8", arguments[arguments.IndexOf("-r") + 1]);
		Assert.Equal("libx264", arguments[arguments.IndexOf("-c:v") + 1]);
		Assert.Equal("libvpx-vp9", CWikiVideoPlan.FfmpegArguments("a.webm", 64, 64, 8).SkipWhile(a => a != "-c:v").ElementAt(1));
		Assert.Equal("mjpeg", CWikiVideoPlan.FfmpegArguments("a.avi", 64, 64, 8).SkipWhile(a => a != "-c:v").ElementAt(1));
	}

	[Fact]
	public void The_install_is_not_reached_through_a_link()
	{
		if (OperatingSystem.IsWindows())
		{
			return;
		}
		string install = Path.Combine(_root, "Hearts of Iron 3");
		Directory.CreateDirectory(Path.Combine(install, "tfh"));
		// A link to the install from outside it, once let through.
		string link = Path.Combine(_root, "videos");
		Directory.CreateSymbolicLink(link, install);
		Assert.True(CWikiVideoPlan.Inside(Path.Combine(link, "tfh", "war.mp4"), install, windows: false));
		Assert.True(CWikiVideoPlan.Inside(Path.Combine(link, "war.mp4"), install, windows: false));
		// The install named through a link of its own: a path under its real folder is in it too.
		string named = Path.Combine(_root, "hoi3");
		Directory.CreateSymbolicLink(named, install);
		Assert.True(CWikiVideoPlan.Inside(Path.Combine(install, "war.mp4"), named, windows: false));
		// Beside it, not.
		Assert.False(CWikiVideoPlan.Inside(Path.Combine(_root, "war.mp4"), named, windows: false));
		Assert.Equal(Path.Combine(install, "tfh", "new", "war.mp4"), CWikiVideoPlan.Real(Path.Combine(link, "tfh", "new", "war.mp4")));
	}

	[Fact]
	public void The_switch_keeps_the_dialogs_guards()
	{
		bool windows = OperatingSystem.IsWindows();
		string install = Path.Combine(_root, "Hearts of Iron 3");
		Directory.CreateDirectory(install);
		// Into the install: refused, there or below.
		Assert.Null(CWikiVideoPlan.Switched(Path.Combine(install, "war.mp4"), install, windows));
		Assert.Null(CWikiVideoPlan.Switched(Path.Combine(install, "tfh", "frames") + Path.DirectorySeparatorChar, install, windows));
		// Beside it: as typed while nothing is there, then " (2)" - never over the film, where ffmpeg's -n once failed it.
		string film = Path.Combine(_root, "war.mp4");
		Assert.Equal(film, CWikiVideoPlan.Switched(film, install, windows));
		File.WriteAllBytes(film, new byte[] { 1 });
		Assert.Equal(Path.Combine(_root, "war (2).mp4"), CWikiVideoPlan.Switched(film, install, windows));
		// A folder of frames holding one: " (2)/".
		string frames = Path.Combine(_root, "frames");
		Directory.CreateDirectory(frames);
		File.WriteAllBytes(Path.Combine(frames, "frame-00000.png"), new byte[] { 1 });
		Assert.Equal(Path.Combine(_root, "frames (2)") + Path.DirectorySeparatorChar, CWikiVideoPlan.Switched(frames, install, windows));
		// No install known: nothing refused.
		Assert.Equal(Path.Combine(_root, "war (2).mp4"), CWikiVideoPlan.Switched(film, "", windows));
	}
}
