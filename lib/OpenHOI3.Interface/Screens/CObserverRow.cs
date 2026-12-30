using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Screens;

/// <summary>An event of an observer game's set-up window, and which of its options, from nought, it is to be answered with.</summary>
public sealed class CObserverRow
{
	public CObserverRow(CEvent asked, int first)
	{
		Event = asked;
		Default = first;
	}

	public CEvent Event { get; }

	/// <summary>The option the mod's set-up answers with.</summary>
	public int Default { get; }

	public int Chosen { get; set; }

	/// <summary>The option before or after, round the ends.</summary>
	public void Step(int by)
	{
		int count = Event.Options.Count;
		Chosen = ((Chosen + by) % count + count) % count;
	}
}
