using System;

#nullable enable

namespace Microsoft.Maui.Graphics
{
#if NETSTANDARD
	// Keep ICanvas implementers compatible on targets without default interface members.
	internal interface IStrokePaintCanvas
	{
		Paint? Stroke { set; }
	}
#endif

	internal static class StrokePaintGeometry
	{
		internal static void SetStroke(ICanvas canvas, Paint? paint)
		{
#if NETSTANDARD
			if (canvas is IStrokePaintCanvas paintCanvas)
				paintCanvas.Stroke = paint;
			else if (paint is not null)
				throw new NotSupportedException("This canvas does not support stroke paints.");
#else
			canvas.Stroke = paint;
#endif
		}

		internal static void Validate(Paint? paint)
		{
			if (paint is not (null or SolidPaint or LinearGradientPaint or RadialGradientPaint))
				throw new NotSupportedException("Only solid, linear gradient, and radial gradient stroke paints are supported.");
		}

		internal static RectF LineBounds(float x1, float y1, float x2, float y2) =>
			new RectF(x1, y1, x2 - x1, y2 - y1);

		internal static RectF GradientBounds(RectF bounds, float strokeSize)
		{
			var width = Math.Abs(bounds.Width);
			var height = Math.Abs(bounds.Height);
			var x = Math.Min(bounds.X, bounds.X + bounds.Width);
			var y = Math.Min(bounds.Y, bounds.Y + bounds.Height);
			var thickness = strokeSize > 0 ? strokeSize : 1;

			// A horizontal or vertical centerline still has a visible stroked extent.
			return new RectF(width == 0 ? x - thickness / 2 : x, height == 0 ? y - thickness / 2 : y,
				width == 0 ? thickness : width, height == 0 ? thickness : height);
		}
	}
}
