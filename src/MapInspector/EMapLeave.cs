namespace OpenHOI3.MapInspector;

/// <summary>What was asked for while something is not saved, which is asked about first.</summary>
public enum EMapLeave
{
	/// <summary>The map files read again.</summary>
	Reload,

	/// <summary>The program ended.</summary>
	Quit,
}
