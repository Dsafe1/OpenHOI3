namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>What a shape of a laid-out chart is.</summary>
public enum EWikiShapeKind
{
	/// <summary>A line through its points, in order.</summary>
	Line,

	/// <summary>A filled shape bounded by its points, closed.</summary>
	Polygon,

	/// <summary>A filled rectangle: its points are its left, top, width and height.</summary>
	Rect,

	/// <summary>Words at a point: its points are the point, its baseline's middle, start or end by its anchor.</summary>
	Text,

	/// <summary>Nothing drawn: a region bounded by its points that answers the mouse with its tip and link.</summary>
	Hit,
}
