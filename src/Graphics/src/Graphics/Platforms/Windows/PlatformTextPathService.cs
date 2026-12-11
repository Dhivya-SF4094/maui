#if !MAUI_GRAPHICS_WIN2D
#nullable enable
using System;
using System.Numerics;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Microsoft.Graphics.Canvas.Text;

namespace Microsoft.Maui.Graphics.Platform
{
	public sealed partial class PlatformTextPathService
	{
		internal static PathF GetPlatformTextPath(string text, IFont? font, float fontSize, TextPathOrigin origin)
		{
			using var format = font.ToCanvasTextFormat(fontSize);
			if (font is { Weight: <= 0 })
				format.FontWeight = new global::Windows.UI.Text.FontWeight { Weight = FontWeights.Regular };

			format.WordWrapping = CanvasWordWrapping.NoWrap;
			using var layout = new CanvasTextLayout(CanvasDevice.GetSharedDevice(), text, format, 0, 0);
			using var geometry = CanvasGeometry.CreateText(layout);

			var result = new PathF();
			var dy = origin == TextPathOrigin.Baseline ? -layout.LineMetrics[0].Baseline : 0;
			geometry.SendPathTo(new PathReceiver(result, dy));
			return result;
		}

		sealed partial class PathReceiver(PathF path, float dy) : ICanvasPathReceiver
		{
			PointF Offset(Vector2 p) => new(p.X, p.Y + dy);

			public void BeginFigure(Vector2 startPoint, CanvasFigureFill figureFill)
				=> path.MoveTo(Offset(startPoint));

			public void AddLine(Vector2 endPoint)
				=> path.LineTo(Offset(endPoint));

			public void AddQuadraticBezier(Vector2 controlPoint, Vector2 endPoint)
				=> path.QuadTo(Offset(controlPoint), Offset(endPoint));

			public void AddCubicBezier(Vector2 controlPoint1, Vector2 controlPoint2, Vector2 endPoint)
				=> path.CurveTo(Offset(controlPoint1), Offset(controlPoint2), Offset(endPoint));

			// Win2D simplifies non-path geometries to lines and Beziers before streaming them.
			public void AddArc(Vector2 endPoint, float radiusX, float radiusY, float rotationAngle, CanvasSweepDirection sweepDirection, CanvasArcSize arcSize)
				=> throw new NotSupportedException("Text outlines cannot contain arc segments.");

			public void EndFigure(CanvasFigureLoop figureLoop)
			{
				if (figureLoop == CanvasFigureLoop.Closed)
					path.Close();
			}

			public void SetFilledRegionDetermination(CanvasFilledRegionDetermination filledRegionDetermination) { }
			public void SetSegmentOptions(CanvasFigureSegmentOptions segmentOptions) { }
		}
	}
}
#endif
