using System;
using System.IO;
using System.Linq;
using GraphicsTester.Scenarios;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Skia;
using SkiaSharp;

namespace GraphicsTester.Skia.ConsoleApp
{
	class Program
	{
		static void Main(string[] args)
		{
			string outputFolder = System.IO.Path.GetFullPath("TestImages");
			if (!Directory.Exists(outputFolder))
				Directory.CreateDirectory(outputFolder);

			if (args.Length >= 1 && args.Length <= 3 && args[0] == "--text-to-path")
			{
				DrawTextPathComparison(outputFolder, args.Length > 1 ? args[1] : "Hellog, MAUI! 123", args.Length > 2 ? args[2] : null);
				return;
			}

			if (args.Length != 0)
				throw new ArgumentException("Usage: GraphicsTester.Skia.Console [--text-to-path [text [font-file]]]");

			foreach (AbstractScenario scenario in ScenarioList.Scenarios)
			{
				using BitmapExportContext bmp = new SkiaBitmapExportContext((int)scenario.Width, (int)scenario.Height, 1f);
				bmp.Canvas.FillColor = Colors.White;
				bmp.Canvas.FillRectangle(0, 0, scenario.Width, scenario.Height);

				scenario.Draw(bmp.Canvas);

				string fileName = GetSafeFilename(scenario.ToString()) + ".png";
				string filePath = Path.Combine(outputFolder, fileName);
				bmp.WriteToFile(filePath);
				Console.WriteLine(filePath);
			}
		}

		static void DrawTextPathComparison(string outputFolder, string text, string fontFile)
		{
			const float x = 25;
			using var typeface = fontFile == null ? null : (SKTypeface.FromFile(fontFile)
				?? throw new ArgumentException("Unable to load the specified font file.", nameof(fontFile)));
			using var font = new SKFont(typeface ?? SKTypeface.Default, 48);
			using var labelFont = new SKFont(SKTypeface.Default, 16);
			using var path = TextPathConverter.ConvertTextToPath(text, font);
			using var surface = SKSurface.Create(new SKImageInfo(760, 440))
				?? throw new InvalidOperationException("Unable to create a Skia surface.");
			var canvas = surface.Canvas;
			canvas.Clear(SKColors.White);

			using var guidePaint = new SKPaint { Color = SKColors.LightGray, StrokeWidth = 1 };
			using var textPaint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
			using var strokePaint = new SKPaint { Color = SKColors.DarkBlue, IsAntialias = true, IsStroke = true, StrokeWidth = 1.5f };
			foreach (var baseline in new[] { 85f, 185f, 285f, 385f })
				canvas.DrawLine(10, baseline, 750, baseline, guidePaint);

			canvas.DrawText("1. Original text (DrawText)", x, 25, SKTextAlign.Left, labelFont, textPaint);
			canvas.DrawText(text, x, 85, SKTextAlign.Left, font, textPaint);
			canvas.DrawText("2. Converted path, filled (DrawPath)", x, 125, SKTextAlign.Left, labelFont, textPaint);
			canvas.Save();
			canvas.Translate(x, 185);
			canvas.DrawPath(path, textPaint);
			canvas.Restore();
			canvas.DrawText("3. Same path, stroked (DrawPath)", x, 225, SKTextAlign.Left, labelFont, textPaint);
			canvas.Save();
			canvas.Translate(x, 285);
			canvas.DrawPath(path, strokePaint);
			canvas.Restore();
			canvas.DrawText("4. Overlay: original text with red path outlines", x, 325, SKTextAlign.Left, labelFont, textPaint);
			canvas.DrawText(text, x, 385, SKTextAlign.Left, font, textPaint);
			strokePaint.Color = SKColors.Red;
			canvas.Save();
			canvas.Translate(x, 385);
			canvas.DrawPath(path, strokePaint);
			canvas.Restore();

			using var image = surface.Snapshot();
			using var data = image.Encode(SKEncodedImageFormat.Png, 100)
				?? throw new InvalidOperationException("Unable to encode the comparison image.");
			string filePath = Path.Combine(outputFolder, "text-to-path.png");
			using var stream = File.Create(filePath);
			data.SaveTo(stream);
			Console.WriteLine($"Comparison image: {filePath}");
			Console.WriteLine($"Path is empty: {path.IsEmpty}");
			Console.WriteLine($"Path ink bounds: {path.TightBounds}");
			Console.WriteLine("Open the image and compare rows 1 and 2. In row 4, the red outlines should follow the black letters.");
		}

		static string GetSafeFilename(string text)
		{
			char[] allowedSpecialChars = { '_', '-' };
			char[] chars = text.ToCharArray();
			for (int i = 0; i < chars.Length; i++)
			{
				if (allowedSpecialChars.Contains(chars[i]))
					continue;
				else if (char.IsLetterOrDigit(chars[i]))
					chars[i] = char.ToLowerInvariant(chars[i]);
				else
					chars[i] = '-';
			}

			string safe = new string(chars);
			while (safe.Contains("--", StringComparison.OrdinalIgnoreCase))
				safe = safe.Replace("--", "-", StringComparison.OrdinalIgnoreCase);
			return safe.Trim('-');
		}
	}
}
