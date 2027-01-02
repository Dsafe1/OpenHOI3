namespace OpenHOI3.Content.Ui;

/// <summary>The four things a patch may do, and no others (<c>docs/mechanics/uilanguage.md</c>, section 12.2).</summary>
public enum EUiPatchOp
{
	/// <summary>A named block replaced with a new one.</summary>
	Replace,

	/// <summary>Nodes added to a named block without restating it.</summary>
	Add,

	/// <summary>Keys set on a named node.</summary>
	Set,

	/// <summary>Named nodes hidden.</summary>
	Hide,
}
