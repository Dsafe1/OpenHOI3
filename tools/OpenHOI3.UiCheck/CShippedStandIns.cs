using System;
using System.Collections.Generic;

namespace OpenHOI3.UiCheck;

/// <summary>
/// Which file of <c>fonts/</c> stands for each typeface a font descriptor names: the client's table
/// (<c>src/Gfx/CShippedTypefaces</c>; <c>interface.md</c>, section 6), copied here because that one is Godot's and the
/// tool may not reference it. The two are kept in step by hand: a row added there is added here.
/// </summary>
internal static class CShippedStandIns
{
	public sealed record Faces(string Regular, string? Bold = null, string? Italic = null, string? BoldItalic = null, bool Fetched = false);

	/// <summary>What stands for a typeface no row names, and for the engine's own typeface: Liberation Sans.</summary>
	public static readonly Faces Default = new("LiberationSans-Regular.ttf", "LiberationSans-Bold.ttf", "LiberationSans-Italic.ttf",
		"LiberationSans-BoldItalic.ttf");

	/// <summary>Every Chinese typeface's, and a Chinese descriptor's whatever it names: Noto Sans SC, every weight in one file.</summary>
	public static readonly Faces Chinese = new("NotoSansSC-Variable.ttf");

	private static readonly Faces Mono = new("LiberationMono-Regular.ttf", "LiberationMono-Bold.ttf");

	private static readonly Dictionary<string, Faces> Stands = new(StringComparer.OrdinalIgnoreCase)
	{
		["Arial"] = Default,
		["Tahoma"] = Default,
		["Courier"] = Mono,
		["Courier New"] = Mono,
		["Another Typewriter"] = Mono,
		["Trebuchet MS"] = new("FiraSans-Regular.ttf", "FiraSans-Bold.ttf"),
		["Franklin Gothic Demi Cond"] = new("BarlowCondensed-SemiBold.ttf"),
		["Garamond"] = new("EBGaramond-Variable.ttf"),
		["Adobe Garamond Pro"] = new("EBGaramond-Variable.ttf"),
		["Impact"] = new("Anton-Regular.ttf"),
		["Olde English"] = new("BreitkopfFraktur.ttf", Fetched: true),
		["KyrillaSansSerif"] = new("CodeRedOctober.ttf"),
		["SimSun"] = Chinese, ["NSimSun"] = Chinese, ["宋体"] = Chinese, ["新宋体"] = Chinese,
		["KaiTi"] = Chinese, ["KaiTi_GB2312"] = Chinese, ["楷体"] = Chinese, ["楷体_GB2312"] = Chinese,
		["LiSu"] = Chinese, ["隶书"] = Chinese, ["YouYuan"] = Chinese, ["YoYuan"] = Chinese, ["幼圆"] = Chinese,
		["SimHei"] = Chinese, ["黑体"] = Chinese, ["FangSong"] = Chinese, ["FangSong_GB2312"] = Chinese,
		["仿宋"] = Chinese, ["仿宋_GB2312"] = Chinese, ["Microsoft YaHei"] = Chinese, ["微软雅黑"] = Chinese,
	};

	/// <summary>The file for a typeface's name and weight; false where no row names it and the default was taken.</summary>
	public static bool For(string face, bool bold, bool italic, out string file, out bool fetched)
	{
		bool known = Stands.TryGetValue(face, out Faces? faces);
		faces ??= Default;
		fetched = faces.Fetched;
		file = (bold, italic) switch
		{
			(true, true) => faces.BoldItalic ?? faces.Bold ?? faces.Regular,
			(true, false) => faces.Bold ?? faces.Regular,
			(false, true) => faces.Italic ?? faces.Regular,
			_ => faces.Regular,
		};
		return known;
	}
}
