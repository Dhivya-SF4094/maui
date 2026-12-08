#nullable enable
using System;
using Microsoft.Maui.Graphics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.Maui.Handlers
{
	public abstract partial class ViewHandler<TVirtualView, TPlatformView> : IPlatformViewHandler
	{
		WeakReference<ContentControl>? _contentControlParent;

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
			var oldContentControl = GetContentControlParent(PlatformView);

			if (oldIndex is int oldIdx && oldIdx >= 0)
			{
				oldParentChildren?.RemoveAt(oldIdx);
			}
			else if (oldContentControl is not null)
			{
				oldContentControl.Content = null;
			}

			ContainerView ??= new WrapperView();
			((WrapperView)ContainerView).Child = PlatformView;
			UI.Xaml.Automation.AutomationProperties.SetAccessibilityView(
				(WrapperView)ContainerView,
				UI.Xaml.Automation.AutomationProperties.GetAccessibilityView(PlatformView));

			MoveContainerTransforms(PlatformView, ContainerView);

			if (oldContentControl is not null)
			{
				SwapContentLayout(PlatformView, ContainerView);
				oldContentControl.Content = ContainerView;
			}
			else if (oldIndex is int idx && idx >= 0)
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
			if (PlatformView is not null && ContainerView is not null)
			{
				MoveContainerTransforms(ContainerView, PlatformView);
			}

			if (PlatformView is null || ContainerView is null ||
				(PlatformView.Parent != ContainerView &&
				(ContainerView is not WrapperView wrapper || !wrapper.CachedChildren.Contains(PlatformView))))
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
			var oldContentControl = GetContentControlParent(ContainerView);

			if (oldIndex is int oldIdx && oldIdx >= 0)
			{
				oldParentChildren?.RemoveAt(oldIdx);
			}
			else if (oldContentControl is not null)
			{
				oldContentControl.Content = null;
				SwapContentLayout(ContainerView, PlatformView);
			}

			CleanupContainerView(ContainerView);
			ContainerView = null;

			if (oldContentControl is not null)
			{
				oldContentControl.Content = PlatformView;
			}
			else if (oldIndex is int idx && idx >= 0)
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

		ContentControl? GetContentControlParent(FrameworkElement child)
		{
			var parent = child.Parent as ContentControl;
			if (parent is null)
				_contentControlParent?.TryGetTarget(out parent);

			if (parent is null || !ReferenceEquals(parent.Content, child))
				return null;

			// ContentControl reparents its content during layout, so Parent can temporarily be null.
			if (_contentControlParent is null)
				_contentControlParent = new(parent);
			else
				_contentControlParent.SetTarget(parent);

			return parent;
		}

		// A ContentControl lays out its content using the content's own margin and alignment, so they belong to the hosted root.
		static void SwapContentLayout(FrameworkElement oldRoot, FrameworkElement newRoot)
		{
			(oldRoot.Margin, newRoot.Margin) = (newRoot.Margin, oldRoot.Margin);
			(oldRoot.HorizontalAlignment, newRoot.HorizontalAlignment) = (newRoot.HorizontalAlignment, oldRoot.HorizontalAlignment);
			(oldRoot.VerticalAlignment, newRoot.VerticalAlignment) = (newRoot.VerticalAlignment, oldRoot.VerticalAlignment);
		}

		void MoveContainerTransforms(FrameworkElement source, FrameworkElement destination)
		{
			if (base.VirtualView is not { } view ||
				(view.TranslationX == 0 && view.TranslationY == 0 &&
				view.Rotation % 360 == 0 && view.RotationX % 360 == 0 && view.RotationY % 360 == 0 &&
				view.Scale * view.ScaleX == 1 && view.Scale * view.ScaleY == 1))
			{
				return;
			}

			destination.RenderTransform = source.RenderTransform;
			destination.RenderTransformOrigin = source.RenderTransformOrigin;
			source.RenderTransform = null;
			if (Math.Abs(view.RotationX) != 0 || Math.Abs(view.RotationY) != 0)
			{
				destination.Projection = source.Projection;
				source.Projection = null;
			}
		}
	}
}