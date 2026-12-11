#nullable enable
using System;

namespace Microsoft.Maui.Graphics.Platform
{
	/// <summary>Uses the current platform's graphics backend to extract glyph outlines.</summary>
	/// <remarks>
	/// In a .NET MAUI app, resolve <see cref="ITextPathService"/> from app services to use registered fonts.
	/// On Android versions before API 34, outlines are approximated with line segments.
	/// </remarks>
	public sealed partial class PlatformTextPathService : ITextPathService
	{
		/// <inheritdoc/>
		/// <exception cref="PlatformNotSupportedException">The current platform has no native outline backend.</exception>
		public PathF GetTextPath(string? text, IFont? font, float fontSize, TextPathOrigin origin = TextPathOrigin.TopLeft)
		{
			var line = TextPathText.Prepare(text, fontSize, origin);
			return line.Length == 0 ? new PathF() : GetPlatformTextPath(line, font, fontSize, origin);
		}

#if !(ANDROID || IOS || MACCATALYST || MACOS || WINDOWS)
		static PathF GetPlatformTextPath(string text, IFont? font, float fontSize, TextPathOrigin origin)
			=> throw new PlatformNotSupportedException("No native text outline backend is available on this platform.");
#endif
	}
}
