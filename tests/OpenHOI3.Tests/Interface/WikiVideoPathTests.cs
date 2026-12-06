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
	public void A_film_chosen_in_the_save_dialog_over_one_there_is_written_in_its_place()
	{
		// The system's dialog asked before the player chose a file there: its path is kept, the old file taken away.
		string film = Path.Combine(_root, "war.webm");
		Assert.Equal(film, CWikiVideoPlan.Replacing(film));
		File.WriteAllBytes(film, new byte[] { 1 });
		Assert.Equal(film, CWikiVideoPlan.Replacing(film));
		Assert.False(File.Exists(film));
		Assert.False(File.Exists(Path.Combine(_root, "war (2).webm")));
		// A folder of that name is never taken away: the next free name, as a typed one gets.
		string folder = Path.Combine(_root, "odd.webm");
		Directory.CreateDirectory(folder);
		File.WriteAllBytes(Path.Combine(folder, "kept.txt"), new byte[] { 1 });
		Assert.Equal(CWikiVideoPlan.Free(folder), CWikiVideoPlan.Replacing(folder));
		Assert.NotEqual(folder, CWikiVideoPlan.Replacing(folder));
		Assert.True(File.Exists(Path.Combine(folder, "kept.txt")));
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
	public void A_dotted_folder_of_pictures_is_a_folder_and_a_webm_is_given_the_next_free_name()
	{
		// A folder of pictures is named with a slash after it, or is a folder there: a dot in its name is no extension.
		string run = Path.Combine(_root, "run.1939") + Path.DirectorySeparatorChar;
		Assert.Equal(EWikiVideoFormat.Frames, CWikiVideoPlan.FormatOf(run));
		Assert.Equal(run, CWikiVideoPlan.Free(run));
		Directory.CreateDirectory(run);
		File.WriteAllBytes(Path.Combine(run, "frame-00000.png"), new byte[] { 1 });
		Assert.Equal(Path.Combine(_root, "run.1939 (2)") + Path.DirectorySeparatorChar, CWikiVideoPlan.Free(run));
		Assert.Equal(Path.Combine(_root, "run.1939 (2)") + Path.DirectorySeparatorChar, CWikiVideoPlan.Free(Path.Combine(_root, "run.1939")));
		// A WebM there: " (2)" before its extension.
		string film = Path.Combine(_root, "war.webm");
		File.WriteAllBytes(film, new byte[] { 1 });
		Assert.Equal(Path.Combine(_root, "war (2).webm"), CWikiVideoPlan.Free(film));
	}

	[Fact]
	public void A_film_stopped_before_its_first_frame_leaves_no_empty_file_and_says_nothing_was_made()
	{
		// The WebM's file, made as the writer starts and empty where no frame came.
		string film = Path.Combine(_root, "war.webm");
		File.WriteAllBytes(film, Array.Empty<byte>());
		Assert.False(CWikiVideoPlan.Made(film));
		CWikiVideoPlan.DropEmpty(film);
		Assert.False(File.Exists(film));
		// So the next one takes the name, not " (2)".
		Assert.Equal(film, CWikiVideoPlan.Free(film));
		// A film with anything in it is kept and was made; nothing at all there was not.
		File.WriteAllBytes(film, new byte[] { 0x1A });
		CWikiVideoPlan.DropEmpty(film);
		Assert.True(File.Exists(film));
		Assert.True(CWikiVideoPlan.Made(film));
		Assert.False(CWikiVideoPlan.Made(Path.Combine(_root, "none.webm")));
		// A folder of frames: made once it holds a picture.
		string frames = Path.Combine(_root, "frames") + Path.DirectorySeparatorChar;
		Directory.CreateDirectory(frames);
		Assert.False(CWikiVideoPlan.Made(frames));
		File.WriteAllBytes(Path.Combine(frames, "frame-00000.png"), new byte[] { 1 });
		Assert.True(CWikiVideoPlan.Made(frames));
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
		Assert.Equal("19", arguments[arguments.IndexOf("-crf") + 1]);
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
