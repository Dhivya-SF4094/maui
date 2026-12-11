#nullable enable
using System;
using System.Runtime.Versioning;
using Android.Graphics;
using NativePaint = Android.Graphics.Paint;
using NativePath = Android.Graphics.Path;

namespace Microsoft.Maui.Graphics.Platform
{
	public sealed partial class PlatformTextPathService
	{
		static PathF GetPlatformTextPath(string text, IFont? font, float fontSize, TextPathOrigin origin)
			=> GetTextPath(text, font.ToTypeface(), fontSize, origin);

		// The typeface may be shared or owned by the app's font manager.
		internal static PathF GetTextPath(string text, Typeface? typeface, float fontSize, TextPathOrigin origin)
		{
			using var paint = new NativePaint(PaintFlags.LinearText | PaintFlags.SubpixelText);
			paint.SetTypeface(typeface);
			paint.TextSize = fontSize;

			using var path = new NativePath();
			var baseline = origin == TextPathOrigin.TopLeft ? -paint.Ascent() : 0;
			paint.GetTextPath(text, 0, text.Length, 0, baseline, path);

			return OperatingSystem.IsAndroidVersionAtLeast(34)
				? CopySegments(path)
				: CopyContours(path);
		}

		[SupportedOSPlatform("android34.0")]
		static PathF CopySegments(NativePath path)
		{
			var result = new PathF();
			using var iterator = path.PathIterator;
			var points = new float[8];
			while (iterator.HasNext)
			{
				switch ((PathVerb)iterator.Next(points, 0))
				{
					case PathVerb.Move:
						result.MoveTo(points[0], points[1]);
						break;
					case PathVerb.Line:
						result.LineTo(points[2], points[3]);
						break;
					case PathVerb.Conic when points[6] != 1:
						// PathF does not support rational quadratics.
						return CopyContours(path);
					case PathVerb.Conic:
					case PathVerb.Quad:
						result.QuadTo(points[2], points[3], points[4], points[5]);
						break;
					case PathVerb.Cubic:
						result.CurveTo(points[2], points[3], points[4], points[5], points[6], points[7]);
						break;
					case PathVerb.Close:
						result.Close();
						break;
				}
			}

			return result;
		}

		static PathF CopyContours(NativePath path)
		{
			var result = new PathF();
			using var measure = new PathMeasure(path, false);
			var point = new float[2];
			do
			{
				var length = measure.Length;
				if (!(length > 0) || !measure.GetPosTan(0, point, null))
					continue;

				// Sample each contour separately to preserve its direction and closure.
				var steps = (int)Math.Clamp(MathF.Ceiling(length / 0.25f), 4, 4096);
				result.MoveTo(point[0], point[1]);
				var isClosed = measure.IsClosed;
				var lastStep = isClosed ? steps - 1 : steps;
				for (int step = 1; step <= lastStep; step++)
				{
					if (measure.GetPosTan(length * (step / (float)steps), point, null))
						result.LineTo(point[0], point[1]);
				}

				if (isClosed)
					result.Close();
			}
			while (measure.NextContour());

			return result;
		}
	}
}
