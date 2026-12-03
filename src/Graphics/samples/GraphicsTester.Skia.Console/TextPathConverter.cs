using System;
using SkiaSharp;

namespace GraphicsTester.Skia.ConsoleApp
{
	static class TextPathConverter
	{
		/// <summary>
		/// Creates unshaped, single-font outlines with the baseline at the origin.
		/// The caller owns the returned path; the font remains caller-owned.
		/// </summary>
		public static SKPath ConvertTextToPath(string text, SKFont font)
		{
			ArgumentNullException.ThrowIfNull(text);
			ArgumentNullException.ThrowIfNull(font);

			if (text.IndexOfAny(['\r', '\n']) >= 0)
				throw new ArgumentException("Only a single line of text is supported.", nameof(text));
			if (!font.ContainsGlyphs(text))
				throw new ArgumentException("The font does not contain all requested glyphs; font fallback is not supported.", nameof(text));

			return font.GetTextPath(text);
		}
	}
}
