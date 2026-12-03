using System;
using GraphicsTester.Skia.ConsoleApp;
using SkiaSharp;
using Xunit;

namespace Microsoft.Maui.Graphics.Tests;

public class TextPathConverterTests
{
	[Fact]
	public void RejectsNullArguments()
	{
		using var font = new SKFont(SKTypeface.Default, 40);
		Assert.Throws<ArgumentNullException>(() => TextPathConverter.ConvertTextToPath(null, font));
		Assert.Throws<ArgumentNullException>(() => TextPathConverter.ConvertTextToPath("A", null));
	}

	[Theory]
	[InlineData("A\nB")]
	[InlineData("A\rB")]
	[InlineData("A\r\nB")]
	public void RejectsMultipleLines(string text)
	{
		using var font = new SKFont(SKTypeface.Default, 40);
		Assert.Throws<ArgumentException>(() => TextPathConverter.ConvertTextToPath(text, font));
	}

	[Fact]
	public void RejectsMissingGlyphInsteadOfFallingBack()
	{
		using var font = new SKFont(SKTypeface.Default, 40);
		const string missing = "\U0010FFFF";
		Assert.False(font.ContainsGlyphs(missing));
		Assert.Throws<ArgumentException>(() => TextPathConverter.ConvertTextToPath(missing, font));
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void TextWithoutVisibleGlyphsProducesEmptyPath(string text)
	{
		using var font = new SKFont(SKTypeface.Default, 40);
		using var path = TextPathConverter.ConvertTextToPath(text, font);
		Assert.True(path.IsEmpty);
	}

	[Fact]
	public void UnicodeGlyphRequiresSupportFromTheSelectedFont()
	{
		using var font = new SKFont(SKTypeface.Default, 40);
		const string text = "\u00e9";
		if (!font.ContainsGlyphs(text))
		{
			Assert.Throws<ArgumentException>(() => TextPathConverter.ConvertTextToPath(text, font));
			return;
		}

		using var path = TextPathConverter.ConvertTextToPath(text, font);
		Assert.False(path.IsEmpty);
	}

	[Theory]
	[InlineData("Hello, MAUI! 123")]
	[InlineData("AaZz 09!?")]
	[InlineData("A B")]
	public void OutlinesMatchIndividuallyPositionedGlyphs(string text)
	{
		using var font = new SKFont(SKTypeface.Default, 48);
		using var actual = TextPathConverter.ConvertTextToPath(text, font);
		var glyphs = font.GetGlyphs(text);
		var positions = font.GetGlyphPositions(glyphs);
		using var builder = new SKPathBuilder();
		for (int i = 0; i < glyphs.Length; i++)
		{
			using var glyphPath = font.GetGlyphPath(glyphs[i]);
			if (glyphPath != null)
				builder.AddPath(glyphPath, positions[i].X, positions[i].Y);
		}

		using var expected = builder.Detach();
		Assert.False(actual.IsEmpty);
		AssertBoundsClose(expected.TightBounds, actual.TightBounds);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void FontSizeAndTypefaceAreApplied(bool bold)
	{
		using var typeface = SKTypeface.FromFamilyName(null, bold ? SKFontStyle.Bold : SKFontStyle.Normal);
		Assert.NotNull(typeface);
		using var smallFont = new SKFont(typeface, 32);
		using var largeFont = new SKFont(typeface, 64);
		using var small = TextPathConverter.ConvertTextToPath("H", smallFont);
		using var large = TextPathConverter.ConvertTextToPath("H", largeFont);
		using var expected = largeFont.GetGlyphPath(largeFont.GetGlyphs("H")[0]);

		Assert.NotNull(expected);
		Assert.False(small.IsEmpty);
		Assert.False(large.IsEmpty);
		AssertBoundsClose(expected.TightBounds, large.TightBounds);
		Assert.InRange(large.TightBounds.Width / small.TightBounds.Width, 1.8f, 2.2f);
		Assert.InRange(large.TightBounds.Height / small.TightBounds.Height, 1.8f, 2.2f);
	}

	[Fact]
	public void BaselineTransformFillAndStrokeAreReusable()
	{
		using var font = new SKFont(SKTypeface.Default, 48);
		using var path = TextPathConverter.ConvertTextToPath("Ag", font);
		var original = path.TightBounds;
		Assert.True(original.Top < 0);
		Assert.True(original.Bottom > 0);

		var translation = SKMatrix.CreateTranslation(20, 70);
		path.Transform(in translation);
		var moved = path.TightBounds;
		Assert.InRange(Math.Abs(moved.Left - original.Left - 20), 0, 0.01f);
		Assert.InRange(Math.Abs(moved.Top - original.Top - 70), 0, 0.01f);

		using var bitmap = new SKBitmap(200, 120);
		using var canvas = new SKCanvas(bitmap);
		using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
		canvas.Clear(SKColors.Transparent);
		canvas.DrawPath(path, paint);
		Assert.Contains(bitmap.Bytes, value => value != 0);

		canvas.Clear(SKColors.Transparent);
		paint.IsStroke = true;
		paint.StrokeWidth = 2;
		canvas.DrawPath(path, paint);
		Assert.Contains(bitmap.Bytes, value => value != 0);
		AssertBoundsClose(moved, path.TightBounds);
	}

	static void AssertBoundsClose(SKRect expected, SKRect actual)
	{
		Assert.InRange(Math.Abs(expected.Left - actual.Left), 0, 0.01f);
		Assert.InRange(Math.Abs(expected.Top - actual.Top), 0, 0.01f);
		Assert.InRange(Math.Abs(expected.Right - actual.Right), 0, 0.01f);
		Assert.InRange(Math.Abs(expected.Bottom - actual.Bottom), 0, 0.01f);
	}
}
