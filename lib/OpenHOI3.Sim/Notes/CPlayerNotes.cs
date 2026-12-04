using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Sim.Notes;

/// <summary>
/// The player's own notes on the Wiki's pages, and the articles the player writes (<c>docs/mechanics/wiki.md</c>,
/// section 8): kept in the save beside the record, but not game state - no command writes them, the state's hash, a
/// recording and a game between machines know nothing of them, as the camera is not the game's. Each machine has its own.
/// Asked from the window's thread and from a page being made beside the frame, so every call takes a lock and hands back
/// what it holds as it stands, never a list it goes on changing.
/// </summary>
public sealed class CPlayerNotes
{
	private readonly object _lock = new();

	/// <summary>The notes by the page they are kept under, case aside: an article's name is one whatever its case.</summary>
	private readonly Dictionary<string, CPlayerNote> _notes = new(StringComparer.OrdinalIgnoreCase);

	private long _written;
	private int _version;

	/// <summary>A count that goes up with every change, for what is made from the notes to know it is out of date.</summary>
	public int Version => System.Threading.Volatile.Read(ref _version);

	/// <summary>How many notes there are, articles and talk alike.</summary>
	public int Count
	{
		get
		{
			lock (_lock)
			{
				return _notes.Count;
			}
		}
	}

	/// <summary>The note kept under a page, or null.</summary>
	public CPlayerNote? Get(string page)
	{
		lock (_lock)
		{
			return _notes.TryGetValue(page, out CPlayerNote? note) ? note : null;
		}
	}

	/// <summary>Every note, the first written first.</summary>
	public IReadOnlyList<CPlayerNote> All()
	{
		lock (_lock)
		{
			return _notes.Values.OrderBy(n => n.Order).ToList();
		}
	}

	/// <summary>
	/// A note written: the talk of a page, or an article. Talk left empty is taken away - a page has notes or it has none -
	/// where an article stays until it is deleted. Nothing changes where the text is what it was. Answers whether it changed.
	/// </summary>
	public bool Write(string page, string title, string text, bool article, int day)
	{
		lock (_lock)
		{
			_notes.TryGetValue(page, out CPlayerNote? was);
			if (!article && text.Trim().Length == 0)
			{
				if (was is null)
				{
					return false;
				}
				_notes.Remove(page);
				_version++;
				return true;
			}
			if (was is not null && was.Text == text && was.Title == title)
			{
				return false;
			}
			_notes[page] = new CPlayerNote(was?.Page ?? page, title, text, article, day, ++_written);
			_version++;
			return true;
		}
	}

	/// <summary>An article given another name and the page it is kept under; false where none is under the first or another is under the second.</summary>
	public bool Rename(string page, string newPage, string newTitle, int day)
	{
		lock (_lock)
		{
			if (!_notes.TryGetValue(page, out CPlayerNote? was)
				|| (_notes.ContainsKey(newPage) && !string.Equals(page, newPage, StringComparison.OrdinalIgnoreCase)))
			{
				return false;
			}
			_notes.Remove(page);
			_notes[newPage] = was with { Page = newPage, Title = newTitle, Day = day, Order = ++_written };
			_version++;
			return true;
		}
	}

	/// <summary>A note taken away; false where there was none.</summary>
	public bool Remove(string page)
	{
		lock (_lock)
		{
			if (!_notes.Remove(page))
			{
				return false;
			}
			_version++;
			return true;
		}
	}

	/// <summary>A note as a save holds it, its count kept: the count of notes written goes on from the highest.</summary>
	public void Load(CPlayerNote note)
	{
		lock (_lock)
		{
			_notes[note.Page] = note;
			_written = Math.Max(_written, note.Order);
			_version++;
		}
	}
}
