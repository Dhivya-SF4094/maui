using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CoreGraphics;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.Platform;
using UIKit;
using Xunit;

namespace Microsoft.Maui.DeviceTests
{
	public partial class ScrollViewTests
	{
		[Theory]
		[InlineData(20, 0, true)]
		[InlineData(0, 30, true)]
		[InlineData(20, 30, true)]
		[InlineData(20, 0, false)]
		[InlineData(0, 30, false)]
		[InlineData(20, 30, false)]
		public async Task NativeInsetChangesWhileScrolledRespectCompatibilitySwitch(int top, int left, bool useLegacyInsetBehavior)
		{
			SetupBuilder();

			var scrollView = new ScrollView
			{
				SafeAreaEdges = SafeAreaEdges.None,
				Orientation = ScrollOrientation.Both,
				WidthRequest = 200,
				HeightRequest = 200,
				Content = new Label
				{
					Text = "Scrollable content",
					WidthRequest = 10000,
					HeightRequest = 10000
				}
			};

			await AttachAndRun<ScrollViewHandler>(scrollView, async handler =>
			{
				var platformView = handler.PlatformView;
				Assert.Equal(UIScrollViewContentInsetAdjustmentBehavior.Never, platformView.ContentInsetAdjustmentBehavior);
				Assert.Equal(UIEdgeInsets.Zero, platformView.AdjustedContentInset);
				Assert.True(platformView.ContentSize.Width > platformView.Bounds.Width + 100);
				Assert.True(platformView.ContentSize.Height > platformView.Bounds.Height + 150);

				var nativeScrolledCount = 0;
				var scrolledCount = 0;
				void OnNativeScrolled(object sender, EventArgs e) => nativeScrolledCount++;
				void OnScrolled(object sender, ScrolledEventArgs e) => scrolledCount++;

				platformView.Scrolled += OnNativeScrolled;
				scrollView.Scrolled += OnScrolled;
				var wasConfigured = AppContext.TryGetSwitch(MauiScrollView.UseLegacyScrollViewInsetBehaviorSwitch, out var previousValue);
				try
				{
					AppContext.SetSwitch(MauiScrollView.UseLegacyScrollViewInsetBehaviorSwitch, useLegacyInsetBehavior);
					platformView.SetContentOffset(new CGPoint(100, 150), false);
					await WaitAssert(() => scrollView.ScrollX == 100 && scrollView.ScrollY == 150
						&& nativeScrolledCount > 0 && scrolledCount > 0,
						message: "The initial native scroll must update managed offsets and raise Scrolled.");

					foreach (var inset in new[] { new UIEdgeInsets(top, left, 0, 0), UIEdgeInsets.Zero })
					{
						nativeScrolledCount = 0;
						scrolledCount = 0;
						// Let UIKit invoke AdjustedContentInsetDidChange; do not scroll again or call the managed receiver.
						platformView.ContentInset = inset;
						platformView.LayoutIfNeeded();
						await Task.Yield();

						Assert.Equal(inset, platformView.AdjustedContentInset);
						Assert.Equal(useLegacyInsetBehavior ? 100d : 100 - (double)inset.Left, (double)platformView.ContentOffset.X, 3);
						Assert.Equal(useLegacyInsetBehavior ? 150d : 150 - (double)inset.Top, (double)platformView.ContentOffset.Y, 3);
						Assert.Equal(useLegacyInsetBehavior ? 100 + (double)inset.Left : 100d, scrollView.ScrollX, 3);
						Assert.Equal(useLegacyInsetBehavior ? 150 + (double)inset.Top : 150d, scrollView.ScrollY, 3);
						if (useLegacyInsetBehavior)
							Assert.Equal(0, nativeScrolledCount);
						else
							Assert.True(nativeScrolledCount > 0, "Rebasing must notify native scroll observers.");
						Assert.Equal(0, scrolledCount);
					}
				}
				finally
				{
					platformView.Scrolled -= OnNativeScrolled;
					scrollView.Scrolled -= OnScrolled;
					AppContext.SetSwitch(MauiScrollView.UseLegacyScrollViewInsetBehaviorSwitch, wasConfigured && previousValue);
				}
			});
		}

		[Fact]
		public async Task ScrollViewContentSizeSet()
		{
			EnsureHandlerCreated(builder => { builder.ConfigureMauiHandlers(handlers => { handlers.AddHandler<Entry, EntryHandler>(); }); });

			// we set this to none because if it's set to automatic it should become scrollable
			// so the bottom content doesn't go off the screen
			var scrollView = new ScrollView() { SafeAreaEdges = SafeAreaEdges.None };
			var entry = new Entry() { Text = "In a ScrollView", HeightRequest = 10000 };
			scrollView.Content = entry;
			await AttachAndRun<ScrollViewHandler>(scrollView, handler =>
			{
				Assert.Equal(10000, handler.PlatformView.ContentSize.Height);
			});
		}

		[Fact]
		public async Task ContentSizeExpandsToViewport()
		{
			EnsureHandlerCreated(builder => { builder.ConfigureMauiHandlers(handlers => { handlers.AddHandler<Entry, EntryHandler>(); }); });

			var scrollView = new ScrollView()
			{
				SafeAreaEdges = SafeAreaEdges.Container
			};

			var entry = new Entry() { Text = "In a ScrollView", HeightRequest = 10 };

			var scrollViewHandler = await InvokeOnMainThreadAsync(() =>
			{
				return CreateHandlerAsync<ScrollViewHandler>(scrollView);
			});

			await InvokeOnMainThreadAsync(async () =>
			{
				await scrollViewHandler.PlatformView.AttachAndRun(async () =>
				{
					var uiScrollView = scrollViewHandler.PlatformView;

					var parent = uiScrollView.Superview;
					uiScrollView.Bounds = parent.Bounds;
					uiScrollView.Center = parent.Center;

					scrollView.Content = entry;

					parent.SetNeedsLayout();
					parent.LayoutIfNeeded();

					await Task.Yield();

					// When the ScrollView is set to SafeAreaEdges.Container, the
					// ContentInsetAdjustmentBehavior is set to Always.
					// UIKit applies the safe-area insets through AdjustedContentInset,
					// ensuring the content remains clear of the top and bottom system bars
					// and the device notch/home indicator.
					var contentSize = uiScrollView.ContentSize;
					var viewportSize = uiScrollView.AdjustedContentInset.InsetRect(uiScrollView.Bounds).Size;

					Assert.Equal(viewportSize.Height, contentSize.Height);
					Assert.Equal(viewportSize.Width, contentSize.Width);
				});
			});
		}

		internal class TestStackLayout : VerticalStackLayout
		{
			public Rect LastArrangeBounds { get; set; }

			protected override Size ArrangeOverride(Rect bounds)
			{
				LastArrangeBounds = bounds;
				return base.ArrangeOverride(bounds);
			}
		}

		[Fact]
		public async Task ContentChangeDoesNotResetScrollPosition()
		{
			var topLabel = new Label
			{
				WidthRequest = 100,
				HeightRequest = 5000,
				Text = "Hello",
				BackgroundColor = Colors.LightBlue
			};

			var bottomLabel = new Label { Text = "Howdy" };

			var layout = new TestStackLayout
			{
				topLabel,
				bottomLabel
			};

			var scroll = new ScrollView
			{
				Content = layout,
				HeightRequest = 400
			};

			var topLabelHandler = await CreateHandlerAsync<LabelHandler>(topLabel);
			var bottomLabelHandler = await CreateHandlerAsync<LabelHandler>(bottomLabel);
			var layoutHandler = await CreateHandlerAsync<LayoutHandler>(layout);
			var scrollHandler = await CreateHandlerAsync<ScrollViewHandler>(scroll);

			await AttachAndRun(scroll, async (handler) =>
			{
				var platformView = scrollHandler.PlatformView;

				// Scroll down by 5000
				scrollHandler.VirtualView.RequestScrollTo(0, 5000, true);

				// Give it time to update
				await Task.Delay(100);

				// Verify that the content layout didn't pick up any incorrect offsets
				// The arrangement for the actual _content_ should always start at Y=0 because
				// of the ContentView shim. If we ever stop using the ContentView shim for 
				// the iOS ScrollView implementation, this test will likely become invalid.
				Assert.Equal(0, layout.LastArrangeBounds.Top);

				// Change the text of the bottom label; this _should_ have no effect on scrolling
				bottomLabel.Text = "Changed";
				await Task.Delay(100);

				// The content should still be arranged at Y=0
				Assert.Equal(0, layout.LastArrangeBounds.Top);
			});
		}
	}
}
