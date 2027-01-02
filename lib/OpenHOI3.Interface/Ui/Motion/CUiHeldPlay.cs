using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// A node's own animation that has <c>back = yes</c> (<c>docs/mechanics/uilanguage.md</c>, section 14), with where it is: played
/// out while what it is <c>on</c> holds - a fact that is <c>yes</c>, a state - and back as that holds no longer, turned round from
/// where it stands. It is played beside whatever else the node plays, so neither cuts the other off.
/// </summary>
public sealed class CUiHeldPlay
{
	public CUiHeldPlay(string on, CUiAnimationPlay.Spec spec, bool holds)
	{
		(On, Spec) = (on, spec);
		Clock = new CUiToAndFro(CUiAnimationPlay.Length(spec), holds);
	}

	/// <summary>The fact or the state it is on.</summary>
	public string On { get; }

	public CUiAnimationPlay.Spec Spec { get; }

	public CUiToAndFro Clock { get; private set; }

	/// <summary>The same under another look: its new figures, where the old one had got to.</summary>
	public void GoOnFrom(CUiHeldPlay was)
	{
		if (was.Clock.Length == Clock.Length)
		{
			Clock = was.Clock;
			return;
		}
		Clock.Rest(was.Clock.Out);
	}

	/// <summary>What it does to the node now, over what else does something to it; that alone where it rests at its beginning.</summary>
	public CUiAnimFrame? Over(CUiAnimFrame? other, double now, CUiRect place, CUiLook look) =>
		IsPosed(now) ? CUiAnimationPlay.Sample(Spec, Clock.At(now), place, look, over: other) : other;

	/// <summary>Whether it does something to the node now: under way, or at its end - one that takes no time, as soon as it is out.</summary>
	public bool IsPosed(double now) => Clock.At(now) > 0 || (Clock.Out && Clock.Length <= 0);
}
