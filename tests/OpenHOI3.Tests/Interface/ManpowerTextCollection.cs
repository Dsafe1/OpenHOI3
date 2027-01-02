namespace OpenHOI3.Tests.Interface;

/// <summary>The tests that switch how manpower is written, which every other text test reads: run beside none of them.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ManpowerTextCollection
{
	public const string Name = "Manpower's writing";
}
