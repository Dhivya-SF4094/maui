#if ANDROID || IOS || WINDOWS
#nullable enable
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;
#if IOS
using CoreText;
#endif

namespace Microsoft.Maui
{
	sealed class FontManagerTextPathService(IFontManager fontManager) : ITextPathService
	{
		public PathF GetTextPath(string? text, IFont? font, float fontSize, TextPathOrigin origin)
		{
			var line = TextPathText.Prepare(text, fontSize, origin);
			if (line.Length == 0)
				return new PathF();

			var weight = font is { Weight: > 0 } ? (FontWeight)font.Weight : FontWeight.Regular;
			var slant = font?.StyleType switch
			{
				FontStyleType.Italic => FontSlant.Italic,
				FontStyleType.Oblique => FontSlant.Oblique,
				_ => FontSlant.Default,
			};
			var mauiFont = Font.OfSize(font?.Name, fontSize, weight, slant, enableScaling: false);

#if ANDROID
			return PlatformTextPathService.GetTextPath(line, fontManager.GetTypeface(mauiFont), fontSize, origin);
#elif IOS
			var uiFont = fontManager.GetFont(mauiFont);
			using var descriptor = new CTFontDescriptor(new CTFontDescriptorAttributes(uiFont.FontDescriptor.FontAttributes.Dictionary));
			using var ctFont = new CTFont(descriptor, uiFont.PointSize);
			return PlatformTextPathService.GetTextPath(line, ctFont, origin);
#elif WINDOWS
			var family = fontManager.GetFontFamily(mauiFont).Source;
			var separator = family.IndexOf(',');
			if (separator >= 0)
				family = family[..separator].Trim();

			if (!ApplicationModel.AppInfoUtils.IsPackagedApp)
				family = FontUriHelper.GetUnpackagedFontSource(family);

			var resolvedFont = new Graphics.Font(family, (int)weight, font?.StyleType ?? FontStyleType.Normal);
			return PlatformTextPathService.GetPlatformTextPath(line, resolvedFont, fontSize, origin);
#endif
		}
	}
}
#endif
