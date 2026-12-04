using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// Which caption a video shows at each frame (<c>docs/mechanics/video.md</c>, section 5): one at a time, held
/// <see cref="Hold"/> frames, the weightiest of those waiting next and the earliest of as weighty; one waiting longer than
/// <see cref="Stale"/> frames dropped, as the war has moved on; one held at least <see cref="Least"/> frames given way to one
/// half again as weighty.
/// </summary>
public sealed class CWikiVideoCaptioner
{
	private readonly List<(CWikiVideoCaption Caption, int Frame)> _waiting = new();
	private CWikiVideoCaption? _shown;
	private int _shownAt;

	public int Hold { get; }
	public int Least { get; }
	public int Stale { get; }

	public CWikiVideoCaptioner(int hold, int least, int stale)
	{
		Hold = hold;
		Least = least;
		Stale = stale;
	}

	/// <summary>A caption told at a frame, to wait its turn.</summary>
	public void Add(CWikiVideoCaption caption, int frame) => _waiting.Add((caption, frame));

	/// <summary>The caption shown at a frame, null for none; frames asked in order.</summary>
	public CWikiVideoCaption? At(int frame)
	{
		_waiting.RemoveAll(w => frame - w.Frame > Stale);
		if (_shown is not null && frame - _shownAt < Least)
		{
			return _shown;
		}
		(CWikiVideoCaption Caption, int Frame)? best = _waiting.Count == 0 ? null
			: _waiting.OrderByDescending(w => w.Caption.Weight).ThenBy(w => w.Caption.Hour).First();
		if (_shown is not null && frame - _shownAt < Hold && (best is null || best.Value.Caption.Weight < _shown.Weight * 1.5))
		{
			return _shown;
		}
		if (best is { } next)
		{
			_waiting.Remove(next);
			_shown = next.Caption;
			_shownAt = frame;
		}
		else if (_shown is not null && frame - _shownAt >= Hold)
		{
			_shown = null;
		}
		return _shown;
	}
}
