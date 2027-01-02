namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// What a piece of code costs along its dearest path: the turns of its loops - nested loops multiplying, loops one
/// after another adding - and its reads of a picture or the screen (section 15.4's budgets).
/// </summary>
public readonly record struct CShadeCost(int Turns, int Reads)
{
	public static CShadeCost operator +(CShadeCost a, CShadeCost b) => new(Saturate((long)a.Turns + b.Turns), Saturate((long)a.Reads + b.Reads));

	public static CShadeCost Max(CShadeCost a, CShadeCost b) =>
		new(System.Math.Max(a.Turns, b.Turns), System.Math.Max(a.Reads, b.Reads));

	/// <summary>A loop of <paramref name="turns"/> around a body of this cost.</summary>
	public CShadeCost Looped(int turns) =>
		new(Saturate((long)turns * System.Math.Max(1, Turns)), Saturate((long)turns * Reads));

	private static int Saturate(long value) => value > int.MaxValue ? int.MaxValue : (int)value;
}
