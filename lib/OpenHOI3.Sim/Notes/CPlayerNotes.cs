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

	/// <summary>Each note's revisions kept, the oldest first, the last its text as it stands (section 8.1).</summary>
	private readonly Dictionary<string, List<CPlayerRevision>> _revisions = new(StringComparer.OrdinalIgnoreCase);

	private long _written;
	private int _version;

	/// <summary>How many revisions a note keeps: the oldest is dropped past them.</summary>
	public const int MostRevisions = 50;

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

	/// <summary>
	/// A note's revisions kept, the oldest first, the last its text as it stands; none where there is no note. A note loaded
	/// from a save written before revisions is its own first revision.
	/// </summary>
	public IReadOnlyList<CPlayerRevision> Revisions(string page)
	{
		lock (_lock)
		{
			if (!_notes.TryGetValue(page, out CPlayerNote? note))
			{
				return Array.Empty<CPlayerRevision>();
			}
			return RevisionsOf(note).ToList();
		}
	}

	/// <summary>A note's revisions, made where none were kept: the note as it stands its first.</summary>
	private List<CPlayerRevision> RevisionsOf(CPlayerNote note)
	{
		if (!_revisions.TryGetValue(note.Page, out var list) || list.Count == 0)
		{
			list = new List<CPlayerRevision> { new(1, note.Day, note.Text) };
			_revisions[note.Page] = list;
		}
		else if (list[^1].Text != note.Text)
		{
			// The earlier revisions a save held, and the note's own text its latest.
			list.Add(new CPlayerRevision(list[^1].Number + 1, note.Day, note.Text));
		}
		return list;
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
				_revisions.Remove(page);
				_version++;
				return true;
			}
			if (was is not null && was.Text == text && was.Title == title)
			{
				return false;
			}
			// A new revision where the text changed - an article made empty is its first - each kept with the day it was saved on.
			List<CPlayerRevision>? revisions = was is null ? null : RevisionsOf(was);
			var note = new CPlayerNote(was?.Page ?? page, title, text, article, was is not null && was.Text == text ? was.Day : day, ++_written);
			_notes[page] = note;
			if (revisions is null)
			{
				_revisions[note.Page] = new List<CPlayerRevision> { new(1, day, text) };
			}
			else if (revisions[^1].Text != text)
			{
				revisions.Add(new CPlayerRevision(revisions[^1].Number + 1, day, text));
				if (revisions.Count > MostRevisions)
				{
					revisions.RemoveRange(0, revisions.Count - MostRevisions);
				}
			}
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
			List<CPlayerRevision> revisions = RevisionsOf(was);
			_notes.Remove(page);
			_revisions.Remove(page);
			_notes[newPage] = was with { Page = newPage, Title = newTitle, Day = day, Order = ++_written };
			_revisions[newPage] = revisions;
			_version++;
			return true;
		}
	}

	/// <summary>
	/// A note kept under another page, its day, count and revisions with it - the notes on a page made no more, kept by
	/// the page that tells its story now. Where that page has a note already, the moved text follows its own after a blank
	/// line, a revision of it, and the moved note's earlier revisions go. False where none is under the first.
	/// </summary>
	public bool Move(string page, string newPage)
	{
		lock (_lock)
		{
			if (string.Equals(page, newPage, StringComparison.OrdinalIgnoreCase) || !_notes.TryGetValue(page, out CPlayerNote? moved))
			{
				return false;
			}
			_notes.Remove(page);
			_revisions.Remove(page, out List<CPlayerRevision>? revisions);
			if (_notes.TryGetValue(newPage, out CPlayerNote? there))
			{
				RevisionsOf(there);
				_notes[newPage] = there with { Text = there.Text + "\n\n" + moved.Text, Day = Math.Max(there.Day, moved.Day) };
			}
			else
			{
				_notes[newPage] = moved with { Page = newPage };
				if (revisions is not null)
				{
					_revisions[newPage] = revisions;
				}
			}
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
			_revisions.Remove(page);
			_version++;
			return true;
		}
	}

	/// <summary>
	/// An earlier revision as a save holds it (section 8.1), before or after its note: kept in the order of its number, the
	/// note's own text its latest. One whose number is already kept is put in its stead.
	/// </summary>
	public void LoadRevision(string page, CPlayerRevision revision)
	{
		lock (_lock)
		{
			if (!_revisions.TryGetValue(page, out var list))
			{
				_revisions[page] = list = new List<CPlayerRevision>();
			}
			list.RemoveAll(r => r.Number == revision.Number);
			int at = list.FindIndex(r => r.Number > revision.Number);
			list.Insert(at < 0 ? list.Count : at, revision);
			_version++;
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
