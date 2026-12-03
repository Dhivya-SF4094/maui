#nullable enable
using System;
using Microsoft.Maui.Graphics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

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

			if (oldParentChildren is not null && VirtualView is { } view &&
				(view.TranslationX != 0 || view.TranslationY != 0 ||
				 view.Rotation % 360 != 0 || view.RotationX % 360 != 0 || view.RotationY % 360 != 0 ||
				 view.Scale * view.ScaleX != 1 || view.Scale * view.ScaleY != 1))
			{
				// Transform mappers target the outermost view; avoid applying the existing transform twice.
				PlatformView.RenderTransform = null;
				PlatformView.Projection = null;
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
			if (PlatformView is null || ContainerView is null || PlatformView.Parent != ContainerView)
			{
				CleanupContainerView(ContainerView);
				ContainerView = null;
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

			bool hadTransform = ContainerView.ReadLocalValue(UIElement.RenderTransformProperty) != DependencyProperty.UnsetValue ||
				ContainerView.ReadLocalValue(UIElement.ProjectionProperty) != DependencyProperty.UnsetValue;
			CleanupContainerView(ContainerView);
			ContainerView = null;

			if (oldParentChildren is not null && hadTransform)
				UpdateValue(nameof(IView.TranslationX));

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
		}
	}
}