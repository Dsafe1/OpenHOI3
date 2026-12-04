using System;
using System.Collections.Generic;
using System.Globalization;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A saved page's galleries (<c>docs/mechanics/wiki.md</c>, section 5, <i>Galleries</i>): an encyclopedia's gallery, a list
/// of boxes standing inline - so that they flow beside the floating infobox line by line and take the page's width below
/// it, as the window's do - each row of them centred. Each portrait is given once in the style, as a flag is, however
/// many boxes show it.
/// </summary>
public sealed partial class CWikiHtml
{
	/// <summary>Whether a table with a gallery is written as its gallery, as the window shows it; else as its table.</summary>
	public bool Galleries { get; init; } = true;

	/// <summary>Each picture a gallery's box draws, by its path, and the class it is given once in the style; null where it has none.</summary>
	private readonly Dictionary<string, (string Class, int Width, int Height)?> _galleryPictures = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>A gallery's boxes, in its order: the band, the picture or the pips, the lines; a line's longer text its hover text.</summary>
	private void Gallery(CWikiTable table, CWikiGallery gallery)
	{
		_out.Append("<ul class=\"gallery\">\n");
		foreach (int row in gallery.Shown(table))
		{
			List<List<CWikiRun>> cells = table.Rows[row].Cells;
			CWikiGalleryBox box = gallery.Boxes[row];
			_out.Append("<li class=\"gallerybox\"><div class=\"gallery-band\">");
			if (gallery.Band >= 0 && gallery.Band < cells.Count)
			{
				Runs(cells[gallery.Band], prose: false);
			}
			_out.Append("</div>");
			if (((box.Picture is { } own ? GalleryPicture(own) : null) ?? (gallery.Placeholder is { } placeholder ? GalleryPicture(placeholder) : null)) is { } picture)
			{
				// As high as the window draws it, as wide as the picture's own shape makes it.
				int high = (int)CWikiGallery.PictureHeight, wide = picture.Height > 0 ? (int)Math.Round(high * (double)picture.Width / picture.Height) : high;
				_out.Append(string.Create(CultureInfo.InvariantCulture,
					$"<div class=\"gallery-picture\"><span class=\"portrait {picture.Class}\" style=\"width:{wide}px;height:{high}px\"></span></div>"));
			}
			else if (box.Pips > 0)
			{
				_out.Append("<div class=\"gallery-pips\"");
				if (box.PipsTip is { } tip)
				{
					_out.Append(" title=\"").Append(Escape(tip)).Append('"');
				}
				_out.Append('>');
				for (int i = 0; i < box.Pips; i++)
				{
					_out.Append(i == box.Filled ? "<span class=\"pip on\"></span>" : "<span class=\"pip\"></span>");
				}
				_out.Append("</div>");
			}
			foreach (CWikiGalleryLine line in box.Lines)
			{
				List<CWikiRun> runs = line.RunsOf(cells);
				if (runs.Count == 0 && line.Swatch is null)
				{
					continue;
				}
				_out.Append(line.Muted ? "<div class=\"gallery-line muted\"" : "<div class=\"gallery-line\"");
				if (line.Hover is { } hover)
				{
					_out.Append(" title=\"").Append(Escape(hover)).Append('"');
				}
				_out.Append('>');
				if (line.Swatch is { } colour)
				{
					int Byte(float f) => (int)Math.Round(Math.Clamp(f, 0f, 1f) * 255);
					_out.Append(string.Create(CultureInfo.InvariantCulture,
						$"<span class=\"swatch\" style=\"background:#{Byte(colour.R):x2}{Byte(colour.G):x2}{Byte(colour.B):x2}\"></span>"));
				}
				Runs(runs, prose: false);
				_out.Append("</div>");
			}
			_out.Append("</li>\n");
		}
		_out.Append("</ul>\n");
	}

	/// <summary>A gallery's picture as a class given its picture once in the style, and its size in pixels; null where there is none.</summary>
	private (string Class, int Width, int Height)? GalleryPicture(string path)
	{
		if (_galleryPictures.TryGetValue(path, out var kept))
		{
			return kept;
		}
		(string, int, int)? made = null;
		if (Picture(path) is { } picture)
		{
			string @class = "g" + _flagStyles.Count.ToString(CultureInfo.InvariantCulture);
			_flagStyles.Add((@class, picture.Uri));
			made = (@class, picture.Width, picture.Height);
		}
		_galleryPictures[path] = made;
		return made;
	}

	/// <summary>
	/// An encyclopedia's gallery: boxes of one width standing inline, centred in each line - beside a floating infobox in
	/// the width it leaves - the post or group in the infobox's tan band, a portrait at twice its size.
	/// </summary>
	private const string GalleryStyle = """
		ul.gallery{list-style:none;margin:.5em 0 1em;padding:0;text-align:center}
		li.gallerybox{display:inline-block;vertical-align:top;width:12em;margin:0 .3em .6em;border:1px solid #a2a9b1;background:#f8f9fa;font-size:88%;line-height:1.45;text-align:center;box-sizing:border-box;break-inside:avoid;padding-bottom:.3em}
		.gallery-band{background:#e6dcc0;font-weight:bold;padding:.2em .3em}
		.gallery-picture{padding:.4em 0 .2em}
		.portrait{display:inline-block;background-size:100% 100%;border:1px solid #c8ccd1;vertical-align:top}
		.gallery-pips{padding:.6em 0 .3em}
		.pip{display:inline-block;width:9px;height:9px;border:1px solid #72777d;border-radius:50%;margin:0 2px}
		.pip.on{background:#202122;border-color:#202122}
		.gallery-line{padding:0 .4em}
		.gallery .swatch{margin:0 .3em 0 0}

		""";
}
