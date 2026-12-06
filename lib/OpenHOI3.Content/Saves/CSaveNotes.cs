using System.Globalization;
using System.Linq;
using System.Text;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Notes;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The player's own notes in an enhanced save (<c>docs/mechanics/wiki.md</c>, section 8; <c>savegame.md</c>, section 27):
/// a block of ours at the top after the playthrough record, <c>openhoi_notes</c>, a line a note - when it was last
/// written, its place in the order written, whether it is an article, and its page, title and text each as a bare word of
/// letters, so that whatever the player typed - quotes, braces, line breaks, any alphabet - goes through the save's
/// Latin-1 untouched; after it a line for each earlier revision kept (section 8.1) - its number, its day, its page and its
/// text. Written only where there are notes, and never in a faithful game, whose save is the original's key for key. A
/// build without notes reports the block unread and loads the rest; a save without it loads with none; a save written
/// before revisions has each note its own first.
/// </summary>
public static class CSaveNotes
{
	public const string Key = "openhoi_notes";
	private const string NoteKey = "n";
	private const string RevisionKey = "r";

	/// <summary>What every text's letters begin with, so that an empty text is a word too.</summary>
	private const char Mark = 't';

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		var notes = state.Notes.All();
		if (!state.Rules.Enhanced || notes.Count == 0)
		{
			return;
		}
		writer.Begin(Key);
		foreach (CPlayerNote note in notes)
		{
			writer.Words(NoteKey, new[]
			{
				note.Day.ToString(CultureInfo.InvariantCulture), note.Order.ToString(CultureInfo.InvariantCulture), note.Article ? "1" : "0",
				Letters(note.Page), Letters(note.Title), Letters(note.Text),
			});
			// The earlier revisions: the latest is the note's own text, and its number the last of these and one.
			var revisions = state.Notes.Revisions(note.Page);
			for (int i = 0; i + 1 < revisions.Count; i++)
			{
				writer.Words(RevisionKey, new[]
				{
					revisions[i].Number.ToString(CultureInfo.InvariantCulture), revisions[i].Day.ToString(CultureInfo.InvariantCulture),
					Letters(note.Page), Letters(revisions[i].Text),
				});
			}
		}
		writer.End();
	}

	/// <summary>The block read back: a line that is no note is reported and left out.</summary>
	public static void Read(CGameState state, ClausewitzNode node, CSaveReport report)
	{
		foreach (ClausewitzNode child in node.Children)
		{
			if (child.Key == RevisionKey && child.IsBlock)
			{
				var r = child.Children.Select(c => c.Value ?? "").ToList();
				if (r.Count != 4 || !int.TryParse(r[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) || number < 1
					|| !int.TryParse(r[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int saved)
					|| Text(r[2]) is not { Length: > 0 } of || Text(r[3]) is not { } was)
				{
					report.Unread(Key, RevisionKey);
					continue;
				}
				state.Notes.LoadRevision(of, new CPlayerRevision(number, saved, was));
				continue;
			}
			var w = child.Key == NoteKey && child.IsBlock ? child.Children.Select(c => c.Value ?? "").ToList() : null;
			if (w is null || w.Count != 6
				|| !int.TryParse(w[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int day)
				|| !long.TryParse(w[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long order)
				|| w[2] is not ("0" or "1")
				|| Text(w[3]) is not { Length: > 0 } page || Text(w[4]) is not { } title || Text(w[5]) is not { } text)
			{
				report.Unread(Key, child.Key ?? "a line");
				continue;
			}
			state.Notes.Load(new CPlayerNote(page, title, text, w[2] == "1", day, order));
		}
		// The notes on a page the Wiki makes no more, kept by the page that tells its story now: a siege's by its pocket's.
		foreach (CPlayerNote note in state.Notes.All())
		{
			if (!note.Article && note.Page.StartsWith(FormerSiege, System.StringComparison.OrdinalIgnoreCase) && note.Page.Length > FormerSiege.Length)
			{
				state.Notes.Move(note.Page, Pocket + note.Page[FormerSiege.Length..]);
			}
		}
	}

	/// <summary>The address a siege's page had, <c>wiki://siege/12</c>, and that of its pocket's, which tells the siege now.</summary>
	private const string FormerSiege = "wiki://siege/", Pocket = "wiki://pocket/";

	internal static string Letters(string text) => Mark + CSaveStatistics.Letters(Encoding.UTF8.GetBytes(text));

	internal static string? Text(string word)
	{
		if (word.Length == 0 || word[0] != Mark)
		{
			return null;
		}
		if (word.Length == 1)
		{
			return "";
		}
		byte[]? bytes = CSaveStatistics.Bytes(word[1..]);
		if (bytes is null)
		{
			return null;
		}
		try
		{
			return new UTF8Encoding(false, true).GetString(bytes);
		}
		catch (DecoderFallbackException)
		{
			return null;
		}
	}
}
