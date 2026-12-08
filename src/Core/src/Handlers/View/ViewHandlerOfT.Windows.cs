#nullable enable
using System;
using Microsoft.Maui.Graphics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.Maui.Handlers
{
	public abstract partial class ViewHandler<TVirtualView, TPlatformView> : IPlatformViewHandler
	{
		public override void PlatformArrange(Rect rect) =>
			this.PlatformArrangeHandler(rect);

		public override Size GetDesiredSize(double widthConstraint, double heightConstraint) =>
			this.GetDesiredSizeFromHandler(widthConstraint, heightConstraint);

		protected override void SetupContainer()
		{
			if (PlatformView is null || ContainerView is not null)
			{
				return;
			}

#pragma warning disable RS0030 // Do not use banned APIs; Panel.Children is banned for performance reasons. MauiPanel might not be used everywhere though.
			var oldParentChildren = PlatformView.Parent is MauiPanel mauiPanel
				? mauiPanel.CachedChildren
				: (PlatformView.Parent as Panel)?.Children;
#pragma warning restore RS0030 // Do not use banned APIs

			var oldIndex = oldParentChildren?.IndexOf(PlatformView);

			if (oldIndex is int oldIdx && oldIdx >= 0)
			{
				oldParentChildren?.RemoveAt(oldIdx);
			}

			ContainerView ??= new WrapperView();
			((WrapperView)ContainerView).Child = PlatformView;
			UI.Xaml.Automation.AutomationProperties.SetAccessibilityView(
				(WrapperView)ContainerView,
				UI.Xaml.Automation.AutomationProperties.GetAccessibilityView(PlatformView));

			if (VirtualView is { } view && HasMauiTransform(view))
			{
				if (IsMauiRenderTransform(PlatformView, view))
				{
					PlatformView.RenderTransform = null;
				}

				if (IsMauiProjection(PlatformView.Projection, view))
				{
					PlatformView.Projection = null;
				}

				UpdateValue(nameof(IView.TranslationX));
			}

			if (oldIndex is int idx && idx >= 0)
			{
				oldParentChildren?.Insert(idx, ContainerView);
			}
			else
			{
				oldParentChildren?.Add(ContainerView);
			}
		}

		protected override void RemoveContainer()
		{
			var containerView = ContainerView;
			var virtualView = VirtualView;
			var platformProjection = PlatformView?.Projection;
			bool reapplyMauiTransform =
				PlatformView is not null &&
				containerView is not null &&
				virtualView is not null &&
				HasMauiTransform(virtualView) &&
				(IsMauiRenderTransform(containerView, virtualView) || IsMauiProjection(containerView.Projection, virtualView));

			if (PlatformView is null || ContainerView is null || PlatformView.Parent != ContainerView)
			{
				CleanupContainerView(ContainerView);
				ContainerView = null;
				if (reapplyMauiTransform)
				{
					UpdateValue(nameof(IView.TranslationX));
					RestoreNativeProjection();
				}

				return;
			}

#pragma warning disable RS0030 // Do not use banned APIs; Panel.Children is banned for performance reasons. MauiPanel might not be used everywhere though.
			var oldParentChildren = ContainerView.Parent is MauiPanel mauiPanel
				? mauiPanel.CachedChildren
				: (ContainerView.Parent as Panel)?.Children;
#pragma warning restore RS0030 // Do not use banned APIs

			var oldIndex = oldParentChildren?.IndexOf(ContainerView);
			if (oldIndex is int oldIdx && oldIdx >= 0)
			{
				oldParentChildren?.RemoveAt(oldIdx);
			}

			CleanupContainerView(ContainerView);
			ContainerView = null;

			if (reapplyMauiTransform)
			{
				UpdateValue(nameof(IView.TranslationX));
				RestoreNativeProjection();
			}

			if (oldIndex is int idx && idx >= 0)
			{
				oldParentChildren?.Insert(idx, PlatformView);
			}
			else
			{
				oldParentChildren?.Add(PlatformView);
			}

			static void CleanupContainerView(FrameworkElement? containerView)
			{
				if (containerView is WrapperView wrapperView)
				{
					wrapperView.Child = null;
					wrapperView.Dispose();
				}
			}

			void RestoreNativeProjection()
			{
				if (PlatformView is not null && virtualView is not null && platformProjection is not null &&
					Math.Abs(virtualView.RotationX) == 0 && Math.Abs(virtualView.RotationY) == 0)
				{
					PlatformView.Projection = platformProjection;
				}
			}
		}

		static bool HasMauiTransform(IView view) =>
			view.TranslationX != 0 || view.TranslationY != 0 ||
			view.Rotation % 360 != 0 || Math.Abs(view.RotationX) != 0 || Math.Abs(view.RotationY) != 0 ||
			view.Scale * view.ScaleX != 1 || view.Scale * view.ScaleY != 1;

		static bool IsMauiRenderTransform(FrameworkElement platformView, IView view)
		{
			if (platformView.RenderTransformOrigin.X != view.AnchorX ||
				platformView.RenderTransformOrigin.Y != view.AnchorY)
			{
				return false;
			}

			GeneralTransform expectedTransform;
			if (Math.Abs(view.RotationX) != 0 || Math.Abs(view.RotationY) != 0)
			{
				expectedTransform = new ScaleTransform
				{
					ScaleX = view.Scale * view.ScaleX,
					ScaleY = view.Scale * view.ScaleY
				};
			}
			else
			{
				expectedTransform = new CompositeTransform
				{
					Rotation = view.Rotation,
					ScaleX = view.Scale * view.ScaleX,
					ScaleY = view.Scale * view.ScaleY,
					TranslateX = view.TranslationX,
					TranslateY = view.TranslationY
				};
			}

			return AreEquivalentTransforms(platformView.RenderTransform, expectedTransform);
		}

		static bool AreEquivalentTransforms(GeneralTransform? actualTransform, GeneralTransform expectedTransform)
		{
			if (actualTransform is null)
			{
				return false;
			}

			var origin = new global::Windows.Foundation.Point(0, 0);
			var xAxis = new global::Windows.Foundation.Point(1, 0);
			var yAxis = new global::Windows.Foundation.Point(0, 1);
			return AreClose(actualTransform.TransformPoint(origin), expectedTransform.TransformPoint(origin)) &&
				AreClose(actualTransform.TransformPoint(xAxis), expectedTransform.TransformPoint(xAxis)) &&
				AreClose(actualTransform.TransformPoint(yAxis), expectedTransform.TransformPoint(yAxis));

			static bool AreClose(global::Windows.Foundation.Point actual, global::Windows.Foundation.Point expected) =>
				Math.Abs(actual.X - expected.X) < 0.001 &&
				Math.Abs(actual.Y - expected.Y) < 0.001;
		}

		static bool IsMauiProjection(Projection? projection, IView view)
		{
			if (Math.Abs(view.RotationX) == 0 && Math.Abs(view.RotationY) == 0)
			{
				return projection is null;
			}

			return projection is PlaneProjection planeProjection &&
				planeProjection.CenterOfRotationX == view.AnchorX &&
				planeProjection.CenterOfRotationY == view.AnchorY &&
				planeProjection.GlobalOffsetX == view.TranslationX &&
				planeProjection.GlobalOffsetY == view.TranslationY &&
				planeProjection.RotationX == -view.RotationX &&
				planeProjection.RotationY == -view.RotationY &&
				planeProjection.RotationZ == -view.Rotation;
		}
	}
}