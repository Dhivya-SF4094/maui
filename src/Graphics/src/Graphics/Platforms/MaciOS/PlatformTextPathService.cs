#nullable enable
using CoreGraphics;
using CoreText;
using Foundation;

namespace Microsoft.Maui.Graphics.Platform
{
	public sealed partial class PlatformTextPathService
	{
		static PathF GetPlatformTextPath(string text, IFont? font, float fontSize, TextPathOrigin origin)
		{
			using var baseFont = font.ToCTFont(fontSize);
			var traits = CTFontSymbolicTraits.None;
			if (font?.Weight >= FontWeights.Bold)
				traits |= CTFontSymbolicTraits.Bold;
			if (font?.StyleType is FontStyleType.Italic or FontStyleType.Oblique)
				traits |= CTFontSymbolicTraits.Italic;

			using var styledFont = traits == CTFontSymbolicTraits.None
				? null
				: baseFont.WithSymbolicTraits(fontSize, traits, traits);
			return GetTextPath(text, styledFont ?? baseFont, origin);
		}

		internal static PathF GetTextPath(string text, CTFont font, TextPathOrigin origin)
		{
			var attributes = new CTStringAttributes { Font = font };
			using var attributeDictionary = attributes.Dictionary;
			using var attributedText = new NSAttributedString(text, attributes);
			using var line = new CTLine(attributedText);
			line.GetTypographicBounds(out var ascent, out _, out _);
			var baseline = origin == TextPathOrigin.TopLeft ? ascent : 0;

			var result = new PathF();
			CGPath.ApplierFunction append = new GraphicsExtensions.PathConverter(result).ApplyCGPathFunction;
			var runs = line.GetGlyphRuns();
			try
			{
				foreach (var run in runs)
				{
					using var runFont = run.GetAttributes()?.Font;
					var glyphFont = runFont ?? font;
					var glyphs = run.GetGlyphs();
					var positions = run.GetPositions();
					var matrix = run.TextMatrix;
					for (int i = 0; i < glyphs.Length; i++)
					{
						// Apply the run transform and flip CoreText's baseline-relative Y axis.
						var position = positions[i];
						var transform = new CGAffineTransform(
							matrix.A, -matrix.B, matrix.C, -matrix.D,
							position.X, baseline - position.Y);
						using var glyphPath = glyphFont.GetPathForGlyph(glyphs[i], ref transform);
						glyphPath?.Apply(append);
					}
				}
			}
			finally
			{
				foreach (var run in runs)
					run.Dispose();
			}

			return result;
		}
	}
}
