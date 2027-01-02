namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// The clock a mod's interface moves by (<c>docs/mechanics/uilanguage.md</c>, section 14.3): the wall's, going so many times as
/// fast. **Never back and never by a jump** when that changes, so what is under way goes on from where it is at the new speed.
/// </summary>
public sealed class CUiMotionClock
{
	private double _since, _stood;

	/// <summary>How many times as fast as the wall's it goes.</summary>
	public double Speed { get; private set; } = 1;

	/// <summary>What it stands at when the wall's stands at <paramref name="wall"/>, in seconds.</summary>
	public double At(double wall) => _stood + (wall - _since) * Speed;

	/// <summary>Another speed from <paramref name="wall"/> on.</summary>
	public void Take(double speed, double wall)
	{
		(_stood, _since) = (At(wall), wall);
		Speed = speed;
	}
}
