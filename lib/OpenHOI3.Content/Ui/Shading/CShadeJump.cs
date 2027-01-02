namespace OpenHOI3.Content.Ui.Shading;

/// <summary><c>break;</c> or <c>continue;</c></summary>
public sealed class CShadeJump : CShadeStatement
{
	public CShadeJump(int line, int column, string keyword) : base(line, column)
	{
		Keyword = keyword;
	}

	public string Keyword { get; }
}
