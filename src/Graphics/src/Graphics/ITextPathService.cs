#nullable enable
using System;

namespace Microsoft.Maui.Graphics
{
	/// <summary>Converts text to vector outlines, independently of a drawing canvas.</summary>
	public interface ITextPathService
	{
		/// <summary>Gets the glyph outlines of a single line of text in device-independent units.</summary>
		/// <param name="text">The text to convert. Line breaks are treated as spaces.</param>
		/// <param name="font">The font to use, or <see langword="null"/> for the default font.</param>
		/// <param name="fontSize">The font size, without system text scaling.</param>
		/// <param name="origin">The origin of the resulting path.</param>
		/// <returns>A new path suitable for filling with <see cref="WindingMode.NonZero"/>.</returns>
		/// <remarks>
		/// Empty or whitespace-only text produces an empty path. Glyphs without vector outlines
		/// do not add contours. Shaping and font fallback depend on the backend.
		/// </remarks>
		/// <exception cref="ArgumentOutOfRangeException"><paramref name="fontSize"/> is not finite and positive,
		/// or <paramref name="origin"/> is not a defined value.</exception>
		PathF GetTextPath(string? text, IFont? font, float fontSize, TextPathOrigin origin = TextPathOrigin.TopLeft);
	}

	/// <summary>Specifies the coordinate origin of a text outline.</summary>
	public enum TextPathOrigin
	{
		/// <summary>The start of the line box, above the baseline. Ink may extend beyond the line box.</summary>
		TopLeft,
		/// <summary>The start of the baseline. Ink above the baseline has negative Y coordinates.</summary>
		Baseline
	}

	internal static class TextPathText
	{
		static readonly char[] s_lineBreaks = { '\r', '\n', '\v', '\f', '\u0085', '\u2028', '\u2029' };

		internal static string Prepare(string? text, float fontSize, TextPathOrigin origin)
		{
			if (!(fontSize > 0) || float.IsInfinity(fontSize))
				throw new ArgumentOutOfRangeException(nameof(fontSize));

			if (origin is not (TextPathOrigin.TopLeft or TextPathOrigin.Baseline))
				throw new ArgumentOutOfRangeException(nameof(origin));

			if (string.IsNullOrWhiteSpace(text))
				return string.Empty;

			if (text!.IndexOfAny(s_lineBreaks) < 0)
				return text;

#if NETSTANDARD2_0
			text = text.Replace("\r\n", " ");
#else
			text = text.Replace("\r\n", " ", StringComparison.Ordinal);
#endif
			foreach (var lineBreak in s_lineBreaks)
				text = text.Replace(lineBreak, ' ');

			return text;
		}
	}
}
