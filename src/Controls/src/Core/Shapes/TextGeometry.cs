#nullable enable
using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Graphics;

namespace Microsoft.Maui.Controls.Shapes
{
	/// <summary>Represents the vector outlines of a single line of text.</summary>
	/// <remarks>
	/// Use this geometry in <see cref="Path.Data"/> or <see cref="VisualElement.Clip"/>.
	/// Outline generation uses the running MAUI application's <see cref="ITextPathService"/>.
	/// The geometry uses nonzero winding and does not participate in accessibility text scaling.
	/// </remarks>
	public sealed class TextGeometry : Geometry
	{
		/// <summary>Bindable property for <see cref="Text"/>.</summary>
		public static readonly BindableProperty TextProperty =
			BindableProperty.Create(nameof(Text), typeof(string), typeof(TextGeometry), propertyChanged: OnGlyphsChanged);

		/// <summary>Bindable property for <see cref="FontFamily"/>.</summary>
		public static readonly BindableProperty FontFamilyProperty =
			BindableProperty.Create(nameof(FontFamily), typeof(string), typeof(TextGeometry), propertyChanged: OnGlyphsChanged);

		/// <summary>Bindable property for <see cref="FontSize"/>.</summary>
		public static readonly BindableProperty FontSizeProperty =
			BindableProperty.Create(nameof(FontSize), typeof(double), typeof(TextGeometry), 14d,
				validateValue: static (_, value) => (double)value <= float.MaxValue && (float)(double)value > 0,
				propertyChanged: OnGlyphsChanged);

		/// <summary>Bindable property for <see cref="FontAttributes"/>.</summary>
		public static readonly BindableProperty FontAttributesProperty =
			BindableProperty.Create(nameof(FontAttributes), typeof(FontAttributes), typeof(TextGeometry), FontAttributes.None,
				propertyChanged: OnGlyphsChanged);

		/// <summary>Bindable property for <see cref="Origin"/>.</summary>
		public static readonly BindableProperty OriginProperty =
			BindableProperty.Create(nameof(Origin), typeof(Point), typeof(TextGeometry), default(Point));

		PathF? _glyphs;

		/// <summary>Gets or sets the text to convert. Line breaks are treated as spaces.</summary>
		public string? Text
		{
			get => (string?)GetValue(TextProperty);
			set => SetValue(TextProperty, value);
		}

		/// <summary>Gets or sets the font family or registered alias. The default is the system font.</summary>
		public string? FontFamily
		{
			get => (string?)GetValue(FontFamilyProperty);
			set => SetValue(FontFamilyProperty, value);
		}

		/// <summary>Gets or sets the positive font size, in device-independent units.</summary>
		public double FontSize
		{
			get => (double)GetValue(FontSizeProperty);
			set => SetValue(FontSizeProperty, value);
		}

		/// <summary>Gets or sets whether bold or italic glyphs are requested.</summary>
		public FontAttributes FontAttributes
		{
			get => (FontAttributes)GetValue(FontAttributesProperty);
			set => SetValue(FontAttributesProperty, value);
		}

		/// <summary>Gets or sets the position of the top-left origin of the line box.</summary>
		public Point Origin
		{
			get => (Point)GetValue(OriginProperty);
			set => SetValue(OriginProperty, value);
		}

		static void OnGlyphsChanged(BindableObject bindable, object oldValue, object newValue)
		{
			var geometry = (TextGeometry)bindable;
			geometry._glyphs?.Dispose();
			geometry._glyphs = null;
		}

		/// <inheritdoc/>
		public override void AppendPath(PathF path)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return;

			if (_glyphs is null)
			{
				var services = Application.Current?.FindMauiContext()?.Services
					?? throw new InvalidOperationException("TextGeometry requires an initialized .NET MAUI application.");
				var service = services.GetRequiredService<ITextPathService>();
				var attributes = FontAttributes;
				var font = new Graphics.Font(FontFamily,
					(attributes & FontAttributes.Bold) != 0 ? FontWeights.Bold : FontWeights.Regular,
					(attributes & FontAttributes.Italic) != 0 ? FontStyleType.Italic : FontStyleType.Normal);
				_glyphs = service.GetTextPath(Text, font, (float)FontSize);
			}

			var origin = Origin;
			path.AppendPath(_glyphs, (float)origin.X, (float)origin.Y);
		}
	}
}
