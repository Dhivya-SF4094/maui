using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Microsoft.Maui.Controls.SourceGen.UnitTests;

public class Maui41391Tests : SourceGenXamlInitializeComponentTestBase
{
	[Theory]
	[InlineData("")]
	[InlineData("x:DataType=\"local:ViewModel\"")]
	[InlineData("x:DataType=\"local:NamedRootPage\"")]
	public void NamedRootExpressionsUseRootSource(string dataType)
	{
		var xaml =
$$"""
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:local="clr-namespace:TestApp"
             x:Class="TestApp.NamedRootPage"
             x:Name="Root" {{dataType}}>
    <VerticalStackLayout>
        <Label IsVisible="{Root.ShowDetails}" />
        <Label IsVisible="{!Root.ShowDetails}" />
    </VerticalStackLayout>
</ContentPage>
""";
		const string code =
"""
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
namespace TestApp;
public class ViewModel { }
[XamlProcessing(XamlInflator.SourceGen)]
public partial class NamedRootPage : ContentPage
{
	public bool ShowDetails { get; set; }
	public NamedRootPage() => InitializeComponent();
}
""";
		var (result, generated) = RunGenerator(xaml, code);
		var codeBehind = result.Results.Single().GeneratedSources.Single(s => s.HintName.EndsWith(".sg.cs", StringComparison.Ordinal)).SourceText.ToString();

		Assert.DoesNotContain(result.Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
		Assert.Contains("global::TestApp.NamedRootPage Root;", codeBehind, StringComparison.Ordinal);
		Assert.Contains("TypedBinding<global::TestApp.NamedRootPage, bool>", generated, StringComparison.Ordinal);
		Assert.Contains("__source.ShowDetails", generated, StringComparison.Ordinal);
		Assert.Contains("!__source.ShowDetails", generated, StringComparison.Ordinal);
		Assert.Contains("new(static __source => __source, \"ShowDetails\")", generated, StringComparison.Ordinal);
		Assert.Contains("Source = this", generated, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("")]
	[InlineData("x:DataType=\"local:ViewModel\"")]
	public void NamedRootBindingContextPathKeepsRootReceiver(string dataType)
	{
		var xaml =
$$"""
<local:ViewModelPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:local="clr-namespace:TestApp"
             x:Class="TestApp.NamedRootPage"
             x:Name="Root" {{dataType}}>
    <Label Text="{Root.BindingContext.Message}" />
</local:ViewModelPage>
""";
		const string code =
"""
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
namespace TestApp;
public class ViewModel { public string Message { get; set; } = ""; }
public class ViewModelPage : ContentPage
{
	public new ViewModel BindingContext => (ViewModel)base.BindingContext;
}
[XamlProcessing(XamlInflator.SourceGen)]
public partial class NamedRootPage : ViewModelPage
{
	public NamedRootPage() => InitializeComponent();
}
""";
		var (result, generated) = RunGenerator(xaml, code);

		Assert.DoesNotContain(result.Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
		Assert.Contains("Root.BindingContext.Message", generated, StringComparison.Ordinal);
		Assert.DoesNotContain("Source = this", generated, StringComparison.Ordinal);
	}
}
