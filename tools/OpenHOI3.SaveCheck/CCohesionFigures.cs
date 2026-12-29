/// <summary>How close together the commands' own stand (<see cref="CCohesionGrouping"/>).</summary>
/// <param name="Median">The mean distance to its sisters, in the game's kilometres, of the middle one.</param>
/// <param name="Worst">The same of the one that nine in ten do better than.</param>
/// <param name="Beside">Of as many nearest as it has sisters, the share that are sisters: 1 where every command stands apart.</param>
internal readonly record struct CCohesionFigures(double Median, double Worst, double Beside)
{
	public override string ToString() => $"{Median,5:0} {Worst,5:0} {100 * Beside,4:0}%";
}
