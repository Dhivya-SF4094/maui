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
	public void NamedRootBindingContextPropertyUsesRootSource(string dataType)
	{
		var xaml =
$$"""
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:local="clr-namespace:TestApp"
             x:Class="TestApp.NamedRootPage"
             x:Name="Root" {{dataType}}>
    <Button CommandParameter="{Root.BindingContext}" />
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
	public NamedRootPage()
	{
		InitializeComponent();
		BindingContext = new ViewModel();
	}
}
""";
		var (result, generated) = RunGenerator(xaml, code);

		Assert.DoesNotContain(result.Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
		Assert.Contains("__source.BindingContext", generated, StringComparison.Ordinal);
		Assert.Contains("new(static __source => __source, \"BindingContext\")", generated, StringComparison.Ordinal);
		Assert.Contains("Source = this", generated, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("Root.BindingContext")]
	[InlineData("Root!.BindingContext")]
	public void PageTypedBindingContextBindsDirectRootBindingContext(string expression)
	{
		var xaml =
$$"""
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:local="clr-namespace:TestApp"
             x:Class="TestApp.NamedRootPage"
             x:Name="Root" x:DataType="local:NamedRootPage">
    <Button CommandParameter="{ {{expression}} }" />
</ContentPage>
""";
		const string code =
"""
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
namespace TestApp;
public class NamedRootPageBase : ContentPage
{
	public NamedRootPage Root { get; set; }
}
[XamlProcessing(XamlInflator.SourceGen)]
public partial class NamedRootPage : NamedRootPageBase
{
	public NamedRootPage() { Root = this; InitializeComponent(); }
	public void UseOtherPage() => BindingContext = new NamedRootPage();
}
""";
		var (result, generated) = RunGenerator(xaml, code);

		Assert.DoesNotContain(result.Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
		Assert.Contains("__source.BindingContext", generated, StringComparison.Ordinal);
		Assert.Contains("new(static __source => __source, \"BindingContext\")", generated, StringComparison.Ordinal);
		Assert.Contains("Source = this", generated, StringComparison.Ordinal);
	}

	[Fact]
	public void PageTypedBindingContextKeepsExistingRootNameAmbiguity()
	{
		const string xaml =
"""
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:local="clr-namespace:TestApp"
             x:Class="TestApp.NamedRootPage"
             x:Name="Root" x:DataType="local:NamedRootPage">
    <Button CommandParameter="{Root.IsEnabled}" />
</ContentPage>
""";
		const string code =
"""
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
namespace TestApp;
public class NamedRootPageBase : ContentPage
{
	public NamedRootPage Root { get; set; }
}
[XamlProcessing(XamlInflator.SourceGen)]
public partial class NamedRootPage : NamedRootPageBase
{
	public NamedRootPage() { Root = this; InitializeComponent(); }
}
""";
		var (result, _) = RunGenerator(xaml, code);

		Assert.Contains(result.Diagnostics, d => d.Id == "MAUIX2008");
	}

	[Fact]
	public void PageTypedBindingContextKeepsNegatedRootBindingContextResolution()
	{
		const string xaml =
"""
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:local="clr-namespace:TestApp"
             x:Class="TestApp.NamedRootPage"
             x:Name="Root" x:DataType="local:NamedRootPage">
    <Button CommandParameter="{!Root.IsEnabled}" />
</ContentPage>
""";
		const string code =
"""
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
namespace TestApp;
public class NamedRootPageBase : ContentPage
{
	public NamedRootPage Root { get; set; }
}
[XamlProcessing(XamlInflator.SourceGen)]
public partial class NamedRootPage : NamedRootPageBase
{
	public NamedRootPage() { Root = this; InitializeComponent(); }
	public void UseOtherPage() => BindingContext = new NamedRootPage();
}
""";
		var (result, generated) = RunGenerator(xaml, code);

		Assert.DoesNotContain(result.Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
		Assert.Contains("!__source.Root.IsEnabled", generated, StringComparison.Ordinal);
		Assert.Contains("new(static __source => __source.Root, \"IsEnabled\")", generated, StringComparison.Ordinal);
		Assert.DoesNotContain("Source = this", generated, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("", "Root.BindingContext.Message")]
	[InlineData("x:DataType=\"local:ViewModel\"", "Root.BindingContext.Message")]
	[InlineData("x:DataType=\"local:NamedRootPage\"", "Root.BindingContext.Message")]
	[InlineData("x:DataType=\"local:NamedRootPage\"", "Root.BindingContext?.Message")]
	[InlineData("x:DataType=\"local:NamedRootPage\"", "Root!.BindingContext?.Message")]
	public void NamedRootBindingContextPathKeepsRootReceiver(string dataType, string expression)
	{
		var xaml =
$$"""
<local:ViewModelPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:local="clr-namespace:TestApp"
             x:Class="TestApp.NamedRootPage"
             x:Name="Root" {{dataType}}>
    <Label Text="{ {{expression}} }" />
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
	public NamedRootPage Root { get; set; }
}
[XamlProcessing(XamlInflator.SourceGen)]
public partial class NamedRootPage : ViewModelPage
{
	public NamedRootPage() { Root = this; InitializeComponent(); }
}
""";
		var (result, generated) = RunGenerator(xaml, code);

		Assert.DoesNotContain(result.Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
		Assert.Contains(expression, generated, StringComparison.Ordinal);
		Assert.DoesNotContain("Source = this", generated, StringComparison.Ordinal);
	}
}
