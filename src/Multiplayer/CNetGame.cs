using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Multiplayer;

/// <summary>
/// This machine's part in a game between several machines, which outlives the sessions that play it
/// (<c>docs/multiplayer.md</c>, section 6): the connections, and the host's or the client's session of the game now
/// played. A game is sent and loaded again whenever a machine joins or has parted, and every load is a new session
/// around a new simulation; the boot scene keeps this, hands it to each of them, and loads the game it says to.
/// </summary>
public abstract class CNetGame : System.IDisposable
{
	/// <summary>Whether this machine hosts the game.</summary>
	public abstract bool IsHost { get; }

	/// <summary>The country this machine's player plays; none while a client has not been told.</summary>
	public CCountryTag? Country { get; protected set; }

	/// <summary>
	/// Whether this machine's player is the primary player of the country: the only one, or of several who share it the
	/// first to have chosen it, who alone is shown its events (docs/multiplayer.md, section 8).
	/// </summary>
	public virtual bool Primary => true;

	/// <summary>
	/// A game to load in place of the one played, on this machine as on every other: the save's bytes, and the countries
	/// played in it, the host's first.
	/// </summary>
	public event System.Action<byte[], IReadOnlyList<CCountryTag>>? GameToLoad;

	/// <summary>
	/// Whether the next game to load is a new one whose opening events are still owed (<see cref="Sim.Multiplayer.CWire.Opening"/>):
	/// the host's first frame of it sent before they were posted.
	/// </summary>
	protected bool OpeningForLoad { get; set; }

	/// <summary>Whether the game about to be loaded is a new one whose opening is owed; asked once, by the load.</summary>
	public bool TakeOpening()
	{
		bool owed = OpeningForLoad;
		OpeningForLoad = false;
		return owed;
	}

	/// <summary>Why the game is over for this machine - the host gone, or this machine not let in; null while it is not.</summary>
	public string? Ended { get; protected set; }

	/// <summary>The line of the original's connect log that says why (<c>frontend.md</c>, section 8), by its key; with <see cref="Ended"/>.</summary>
	public string? EndedKey { get; protected set; }

	/// <summary>What a player is to be told of the others just now - who is waited for, a game being sent; empty for nothing.</summary>
	public abstract string Status { get; }

	/// <summary>
	/// How far the game being sent to another machine has come, in whole percent, the one furthest behind where it goes
	/// to several; null while none is being sent. Said over the loading screen of a machine that has the game already
	/// (docs/multiplayer.md, section 13).
	/// </summary>
	public abstract int? OthersProgress { get; }

	/// <summary>
	/// The chat in play as this machine holds it (<c>docs/mechanics/chat.md</c>): kept here, so that it outlives the
	/// loads that bring the machines into step.
	/// </summary>
	public Interface.Chat.CChatLog Chat { get; } = new();

	/// <summary>The players in the game, the host first: each one's name and country. The chat's list of users.</summary>
	public IReadOnlyList<(string Name, CCountryTag? Country)> PlayUsers { get; protected set; } = System.Array.Empty<(string, CCountryTag?)>();

	/// <summary>Raised each time <see cref="PlayUsers"/> changes.</summary>
	public int PlayUsersVersion { get; protected set; }

	/// <summary>
	/// The faction channel of a country as the game now stands, asked by the session that plays it: a host sends a
	/// faction channel's line to the players in that channel alone.
	/// </summary>
	public System.Func<CCountryTag, int>? ChannelOf { get; set; }

	/// <summary>A line this machine's player typed, to a channel he is in: every machine in that channel is shown it, this one too.</summary>
	/// <summary>This machine's player's name, as the chat's users have it.</summary>
	public abstract string PlayerName { get; }

	public abstract void SayInPlay(int channel, string text);

	/// <summary>A line this machine's player typed to one other player, by name.</summary>
	public abstract void Whisper(string to, string text);

	/// <summary>
	/// A line of this machine's battle plans (<see cref="Interface.BattlePlans.CBattlePlanWire"/>) sent to every other
	/// machine in play (<c>CWire.BattlePlan</c>).
	/// </summary>
	public abstract void SendPlan(string line);

	/// <summary>The battle plan lines other machines sent, in the order they came, for the session to apply.</summary>
	public System.Collections.Generic.Queue<string> ReceivedPlans { get; } = new();

	/// <summary>Whether each line of the chat that comes is also said in the log: the developer's <c>--netlog</c>.</summary>
	public bool LogChat { get; set; }

	/// <summary>A line of the chat taken into this machine's own, stamped with its clock as it comes.</summary>
	protected void TakeChat(Interface.Chat.EChatLineKind kind, int channel, string name, string text)
	{
		Chat.Add(new Interface.Chat.CChatLine(kind, channel, name, text, System.DateTime.Now.ToString("HH:mm")));
		if (LogChat)
		{
			Note($"chat, channel {channel}, {kind}, {name}: {text}");
		}
	}

	/// <summary>The players written as a line's rest: <c>name=TAG</c> with <c>&amp;</c> between, the names escaped as a URL's are.</summary>
	protected static string UsersText(IEnumerable<(string Name, CCountryTag? Country)> users)
	{
		return string.Join("&", System.Linq.Enumerable.Select(users,
			user => System.Uri.EscapeDataString(user.Name) + "=" + (user.Country?.Value ?? "")));
	}

	/// <summary>Such a line read back.</summary>
	protected static List<(string Name, CCountryTag? Country)> ReadUsers(string rest)
	{
		var users = new List<(string, CCountryTag?)>();
		foreach (string user in rest.Split('&', System.StringSplitOptions.RemoveEmptyEntries))
		{
			int equals = user.LastIndexOf('=');
			string tag = equals < 0 ? "" : user[(equals + 1)..];
			users.Add((System.Uri.UnescapeDataString(equals < 0 ? user : user[..equals]), tag.Length > 0 ? new CCountryTag(tag) : null));
		}
		return users;
	}

	/// <summary>
	/// Once a frame, whatever is on screen - a game, a loading screen: the connections looked after, and what of the
	/// lines that came is no part of play taken. Never reads the game.
	/// </summary>
	public abstract void Pump();

	/// <summary>A game loaded and its simulation made: the session of it made around that, and the others told.</summary>
	public abstract void Bind(CSimulation simulation);

	/// <summary>
	/// Once a frame while the game is this thread's to read: the lines of play taken, and on a client what came of the
	/// orders given between hours run. Answers the hours run here - none: a host's are run by its clock, a client's
	/// beside its frames (<see cref="StartHours"/>).
	/// </summary>
	public abstract int Frame();

	/// <summary>
	/// After a frame is drawn, the game being this thread's: on a client, the hours that have come started beside the
	/// frames that follow, as a game of one's are. A host's are started by its clock.
	/// </summary>
	public virtual void StartHours()
	{
	}

	public abstract void Dispose();

	/// <summary>
	/// The folder a game that has parted is written into, each machine's own figures at the hour it parted, so that what
	/// differed can be named afterwards (docs/multiplayer.md, section 9): the logs' folder; null writes nothing.
	/// </summary>
	public string? DumpFolder { get; set; }

	/// <summary>
	/// The player's folder of saved games: where a client looks for a save the host offers in its lobby before it is
	/// sent it, and keeps one it was sent (docs/multiplayer.md, section 14); null looks nowhere and keeps nothing.
	/// </summary>
	public string? SaveFolder { get; set; }

	/// <summary>
	/// The game on screen written as a save's bytes, as a host writes the one it sends; set by the session that plays
	/// it. A client in step with the host makes with it the very game the host offers, and is sent nothing.
	/// </summary>
	public System.Func<byte[]>? SaveNow { get; set; }

	private readonly List<string> _notes = new();

	/// <summary>What there is to say in the log since it was last taken.</summary>
	public List<string> TakeNotes()
	{
		var taken = new List<string>(_notes);
		_notes.Clear();
		return taken;
	}

	protected void Note(string text)
	{
		_notes.Add(text);
	}

	/// <summary>Every figure's hash written to a file of the dump folder, a figure a line; answers the path, or null.</summary>
	protected string? Dump(string name, IEnumerable<KeyValuePair<string, ulong>> fields)
	{
		if (DumpFolder is null)
		{
			return null;
		}
		try
		{
			System.IO.Directory.CreateDirectory(DumpFolder);
			string path = System.IO.Path.Combine(DumpFolder, name);
			System.IO.File.WriteAllLines(path, System.Linq.Enumerable.Select(fields, field => field.Key + "\t" + field.Value.ToString("X16")));
			return path;
		}
		catch (System.Exception failed) when (failed is System.IO.IOException or System.UnauthorizedAccessException)
		{
			return null;
		}
	}

	/// <summary>
	/// Whether a game has been said to be loaded and its simulation is not yet made: the game on screen is over, and its
	/// session runs nothing more of it.
	/// </summary>
	public bool Loading { get; private set; }

	/// <summary>The simulation of the game loaded is made: for <see cref="Bind"/>.</summary>
	protected void Loaded()
	{
		Loading = false;
	}

	protected void SayGameToLoad(byte[] game, IReadOnlyList<CCountryTag> played)
	{
		Loading = true;
		GameToLoad?.Invoke(game, played);
	}
}
