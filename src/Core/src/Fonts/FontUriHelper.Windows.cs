#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Maui.Storage;

namespace Microsoft.Maui
{
	static class FontUriHelper
	{
		internal static string GetUnpackagedFontSource(string fontSource)
		{
			var fragmentIndex = fontSource.IndexOf('#', StringComparison.Ordinal);
			// Without a fragment, Win2D treats the source as an installed font family.
			if (fragmentIndex < 0)
				return fontSource;

			var fontUri = new Uri(fontSource[..fragmentIndex], UriKind.RelativeOrAbsolute);
			return TryGetAppFontFileUri(fontUri, out var uri)
				? uri + fontSource[fragmentIndex..]
				: fontSource;
		}

		internal static bool TryGetAppFontFileUri(Uri fontUri, [NotNullWhen(true)] out string? uri)
		{
			var path = fontUri.IsAbsoluteUri
				? fontUri.LocalPath.TrimStart('/')
				: Uri.UnescapeDataString(fontUri.OriginalString);

			return FileSystemUtils.TryGetAppPackageFileUri(path, out uri);
		}
	}
}
