namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>What a press on the video dialog's map takes hold of (<see cref="CWikiVideoPicker"/>).</summary>
public enum EWikiVideoGrip
{
	None,

	/// <summary>A new rectangle, from where the button went down.</summary>
	Draw,

	/// <summary>The rectangle there is, moved whole.</summary>
	Move,

	/// <summary>Its north-western or south-eastern corner.</summary>
	CornerFalling,

	/// <summary>Its south-western or north-eastern corner.</summary>
	CornerRising,
}
