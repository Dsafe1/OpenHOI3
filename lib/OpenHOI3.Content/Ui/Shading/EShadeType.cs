namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// The types of the shading language (<c>docs/mechanics/uilanguage.md</c>, section 15.4). <see cref="Color"/> is a
/// <c>vec4</c> that is a colour as written, the same type to every rule but a parameter's; <see cref="Picture"/> is a
/// parameter's only. <see cref="Error"/> stands for a type the checker could not work out, so that one fault is reported
/// once and not again by everything around it.
/// </summary>
public enum EShadeType
{
	Error,
	Void,
	Bool,
	Int,
	Float,
	Vec2,
	Vec3,
	Vec4,
	Mat2,
	Mat3,
	Color,
	Picture,
}
