using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A saved page's galleries (<c>docs/mechanics/wiki.md</c>, section 5, <i>Galleries</i>): an encyclopedia's gallery, a list
/// of boxes standing inline - so that they flow beside the floating infobox line by line and take the page's width below
/// it, as the window's do - each row of them centred. Each portrait is given once in the style, as a flag is, however
/// many boxes show it. The page's writer (<see cref="CWikiHtml"/>) holds one and lends it its pictures, its style and its
/// way of writing runs, so a gallery's words are written as the rest of the page's.
/// </summary>
internal sealed class CWikiHtmlGallery
{
	private readonly Func<string, (string Uri, int Width, int Height)?> _picture;
	private readonly Func<string, string, string> _pictureClass;
	private readonly Action<IReadOnlyList<CWikiRun>> _runs;

	/// <summary>Each picture a gallery's box draws, by its path, and the class it is given once in the style; null where it has none.</summary>
	private readonly Dictionary<string, (string Class, int Width, int Height)?> _galleryPictures = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// <paramref name="picture"/> a picture as a <c>data:</c> address and its size, null where there is none;
	/// <paramref name="pictureClass"/> a class of a prefix and a number, its picture given once in the page's style;
	/// <paramref name="runs"/> runs written as the page writes them outside running text, into the text being written.
	/// </summary>
	public CWikiHtmlGallery(Func<string, (string Uri, int Width, int Height)?> picture, Func<string, string, string> pictureClass,
		Action<IReadOnlyList<CWikiRun>> runs)
	{
		_picture = picture;
		_pictureClass = pictureClass;
		_runs = runs;
	}

	/// <summary>Forgets the pictures given a class: each page has a style of its own.</summary>
	public void Clear() => _galleryPictures.Clear();

	/// <summary>A gallery's boxes, in its order: the band, the picture or the pips, the lines; a line's longer text its hover text.</summary>
	public void Write(StringBuilder into, CWikiTable table, CWikiGallery gallery)
	{
		into.Append("<ul class=\"gallery\">\n");
		foreach (int row in gallery.Shown(table))
		{
			List<List<CWikiRun>> cells = table.Rows[row].Cells;
			CWikiGalleryBox box = gallery.Boxes[row];
			into.Append("<li class=\"gallerybox\"><div class=\"gallery-band\">");
			if (gallery.Band >= 0 && gallery.Band < cells.Count)
			{
				_runs(cells[gallery.Band]);
			}
			into.Append("</div>");
			if (((box.Picture is { } own ? GalleryPicture(own) : null) ?? (gallery.Placeholder is { } placeholder ? GalleryPicture(placeholder) : null)) is { } picture)
			{
				// As high as the window draws it, as wide as the picture's own shape makes it.
				int high = (int)CWikiGallery.PictureHeight, wide = picture.Height > 0 ? (int)Math.Round(high * (double)picture.Width / picture.Height) : high;
				into.Append(string.Create(CultureInfo.InvariantCulture,
					$"<div class=\"gallery-picture\"><span class=\"portrait {picture.Class}\" style=\"width:{wide}px;height:{high}px\"></span></div>"));
			}
			else if (box.Pips > 0)
			{
				into.Append("<div class=\"gallery-pips\"");
				if (box.PipsTip is { } tip)
				{
					into.Append(" title=\"").Append(CWikiHtml.Escape(tip)).Append('"');
				}
				into.Append('>');
				for (int i = 0; i < box.Pips; i++)
				{
					into.Append(i == box.Filled ? "<span class=\"pip on\"></span>" : "<span class=\"pip\"></span>");
				}
				into.Append("</div>");
			}
			foreach (CWikiGalleryLine line in box.Lines)
			{
				List<CWikiRun> runs = line.RunsOf(cells);
				if (runs.Count == 0 && line.Swatch is null)
				{
					continue;
				}
				into.Append(line.Muted ? "<div class=\"gallery-line muted\"" : "<div class=\"gallery-line\"");
				if (line.Hover is { } hover)
				{
					into.Append(" title=\"").Append(CWikiHtml.Escape(hover)).Append('"');
				}
				into.Append('>');
				if (line.Swatch is { } colour)
				{
					int Byte(float f) => (int)Math.Round(Math.Clamp(f, 0f, 1f) * 255);
					into.Append(string.Create(CultureInfo.InvariantCulture,
						$"<span class=\"swatch\" style=\"background:#{Byte(colour.R):x2}{Byte(colour.G):x2}{Byte(colour.B):x2}\"></span>"));
				}
				_runs(runs);
				into.Append("</div>");
			}
			into.Append("</li>\n");
		}
		into.Append("</ul>\n");
	}

	/// <summary>A gallery's picture as a class given its picture once in the style, and its size in pixels; null where there is none.</summary>
	private (string Class, int Width, int Height)? GalleryPicture(string path)
	{
		if (_galleryPictures.TryGetValue(path, out var kept))
		{
			return kept;
		}
		(string, int, int)? made = null;
		if (_picture(path) is { } picture)
		{
			string @class = _pictureClass("g", picture.Uri);
			made = (@class, picture.Width, picture.Height);
		}
		_galleryPictures[path] = made;
		return made;
	}

	/// <summary>
	/// An encyclopedia's gallery: boxes of one width standing inline, centred in each line - beside a floating infobox in
	/// the width it leaves - the post or group in the infobox's band, a portrait at twice its size.
	/// </summary>
	public const string Style = """
		ul.gallery{list-style:none;margin:.5em 0 1em;padding:0;text-align:center}
		li.gallerybox{display:inline-block;vertical-align:top;width:12em;margin:0 .3em .6em;border:1px solid var(--border);background:var(--box);font-size:88%;line-height:1.45;text-align:center;box-sizing:border-box;break-inside:avoid;padding-bottom:.3em}
		.gallery-band{background:var(--band);color:var(--heading);font-weight:bold;padding:.2em .3em}
		.gallery-picture{padding:.4em 0 .2em}
		.portrait{display:inline-block;background-size:100% 100%;border:1px solid var(--flag-edge);vertical-align:top}
		.gallery-pips{padding:.6em 0 .3em}
		.pip{display:inline-block;width:9px;height:9px;border:1px solid var(--quiet);border-radius:50%;margin:0 2px}
		.pip.on{background:var(--text);border-color:var(--text)}
		.gallery-line{padding:0 .4em}
		.gallery .swatch{margin:0 .3em 0 0}

		""";
}
