using System.ComponentModel;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.UnitTests;
using Xunit;

namespace Microsoft.Maui.Controls.Xaml.UnitTests;

public class Maui41391ViewModel : INotifyPropertyChanged
{
	string message = "View model";
	public string Message
	{
		get => message;
		set
		{
			message = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Message)));
		}
	}

	public event PropertyChangedEventHandler PropertyChanged;
}

public partial class Maui41391 : ContentPage
{
	public static readonly BindableProperty ShowDetailsProperty =
		BindableProperty.Create(nameof(ShowDetails), typeof(bool), typeof(Maui41391));

	public bool ShowDetails
	{
		get => (bool)GetValue(ShowDetailsProperty);
		set => SetValue(ShowDetailsProperty, value);
	}

	public Maui41391() => InitializeComponent();

	[Collection("Xaml Inflation")]
	public class Tests
	{
		[Fact]
		public void NamedRootExpressionsFollowPageProperty()
		{
			DispatcherProvider.SetCurrent(new DispatcherProviderStub());
			try
			{
				var viewModel = new Maui41391ViewModel();
				var page = new Maui41391();
				Assert.Null(page.contextButton.CommandParameter);
				page.BindingContext = viewModel;
				Assert.Same(viewModel, page.contextButton.CommandParameter);
				Assert.Same(page, page.Root);
				Assert.False(page.shown.IsVisible);
				Assert.True(page.hidden.IsVisible);
				Assert.Equal("View model", page.viewModelLabel.Text);
				viewModel.Message = "Updated";
				Assert.Equal("Updated", page.viewModelLabel.Text);

				page.ShowDetails = true;
				Assert.True(page.shown.IsVisible);
				Assert.False(page.hidden.IsVisible);

				var replacement = new Maui41391ViewModel();
				page.BindingContext = replacement;
				Assert.Same(replacement, page.contextButton.CommandParameter);

				page.BindingContext = null;
				Assert.Null(page.contextButton.CommandParameter);
				page.ShowDetails = false;
				Assert.False(page.shown.IsVisible);
				Assert.True(page.hidden.IsVisible);
			}
			finally
			{
				DispatcherProvider.SetCurrent(null);
			}
		}
	}
}
