using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Handlers.Items2;
using Microsoft.Maui.Controls.Platform;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.Platform;
using Microsoft.UI.Xaml;
using Xunit;
using static Microsoft.Maui.DeviceTests.AssertHelpers;

namespace Microsoft.Maui.DeviceTests;

[Collection(ControlsHandlerTestBase.RunInNewWindowCollection)]
[Category(TestCategory.CollectionView)]
public class CollectionView2SupplementaryVisibilityTests : ControlsHandlerTestBase
{
	void SetupHandlers() => EnsureHandlerCreated(builder => builder.ConfigureMauiHandlers(handlers =>
	{
		handlers.AddHandler<CollectionView, CollectionViewHandler2>();
		handlers.AddHandler<Label, LabelHandler>();
	}));

	[Theory]
	[InlineData(true, false)]
	[InlineData(false, false)]
	[InlineData(true, true)]
	[InlineData(false, true)]
	public async Task HiddenHeaderOrFooterReleasesMargin(bool isHeader, bool isHorizontal)
	{
		SetupHandlers();

		var label = new Label
		{
			Text = "Supplementary view",
			Margin = new Microsoft.Maui.Thickness(20),
			IsVisible = false
		};
		var collectionView = new CollectionView
		{
			ItemsSource = new[] { "Item" },
			WidthRequest = 300,
			HeightRequest = 300,
			ItemsLayout = new LinearItemsLayout(isHorizontal ? ItemsLayoutOrientation.Horizontal : ItemsLayoutOrientation.Vertical)
		};
		SetSupplementary(label);

		await CreateHandlerAndAddToWindow<CollectionViewHandler2>(collectionView, async handler =>
		{
			var partName = isHeader ? "HeaderContentControl" : "FooterContentControl";
			UI.Xaml.Controls.ContentControl part = null;
			await AssertEventually(() =>
				(part = handler.PlatformView.GetDescendantByName<UI.Xaml.Controls.ContentControl>(partName))?.Content is UI.Xaml.Controls.Grid,
				timeout: 5000, message: "Supplementary host was not created");
			var host = Assert.IsType<UI.Xaml.Controls.Grid>(part.Content);

			double Extent() => isHorizontal ? part.ActualWidth : part.ActualHeight;
			Task AssertCollapsed() => AssertEventually(
				() => host.Visibility == UI.Xaml.Visibility.Collapsed && Extent() == 0,
				timeout: 5000, message: "Hidden supplementary view retained its margin");
			Task AssertVisible() => AssertEventually(
				() => host.Visibility == UI.Xaml.Visibility.Visible && Extent() > 40,
				timeout: 5000, message: "Visible supplementary view did not recover its margin");

			await AssertCollapsed();
			label.IsVisible = true;
			await AssertVisible();

			label.BackgroundColor = Colors.Red;
			var labelHandler = Assert.IsType<LabelHandler>(label.Handler);
			var wrapper = Assert.IsType<WrapperView>(labelHandler.ContainerView);
			await AssertEventually(() => wrapper.IsLoaded, timeout: 5000);
			label.IsVisible = false;
			await AssertCollapsed();

			label.BackgroundColor = null;
			Assert.Null(labelHandler.ContainerView);
			await AssertCollapsed();
			label.IsVisible = true;
			await AssertVisible();

			var replacement = new Label { Text = "Replacement", Margin = new Microsoft.Maui.Thickness(20) };
			SetSupplementary(replacement);
			await AssertVisible();
			replacement.IsVisible = false;
			await AssertCollapsed();
			label.IsVisible = false;
			label.IsVisible = true;
			await Task.Delay(100);
			Assert.Equal(UI.Xaml.Visibility.Collapsed, host.Visibility);

			SetSupplementary("Plain text");
			await AssertEventually(() => part.Content is UI.Xaml.Controls.TextBlock && Extent() > 0,
				timeout: 5000, message: "Replacing the hidden view with text did not restore its visibility");
		});

		void SetSupplementary(object value)
		{
			if (isHeader)
				collectionView.Header = value;
			else
				collectionView.Footer = value;
		}
	}

	[Fact]
	public async Task HiddenEmptyViewDoesNotHideItsTextReplacement()
	{
		SetupHandlers();

		var label = new Label { Text = "Empty", Margin = new Microsoft.Maui.Thickness(20), IsVisible = false };
		var collectionView = new CollectionView { ItemsSource = Array.Empty<string>(), EmptyView = label };

		await CreateHandlerAndAddToWindow<CollectionViewHandler2>(collectionView, async handler =>
		{
			UI.Xaml.Controls.ContentControl part = null;
			await AssertEventually(() =>
				(part = handler.PlatformView.GetDescendantByName<UI.Xaml.Controls.ContentControl>("EmptyViewContentControl"))?.Content
					is UI.Xaml.Controls.Grid { Visibility: UI.Xaml.Visibility.Collapsed },
				timeout: 5000, message: "Hidden empty view host did not collapse");

			collectionView.EmptyView = "No items";
			await AssertEventually(() => part.Content is UI.Xaml.Controls.TextBlock { Visibility: UI.Xaml.Visibility.Visible },
				timeout: 5000, message: "Replacing the hidden empty view with text did not restore its visibility");
		});
	}
}
