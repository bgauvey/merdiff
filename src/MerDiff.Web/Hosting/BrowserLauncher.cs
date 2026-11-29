using System.ComponentModel;
using System.Diagnostics;

namespace MerDiff.Web.Hosting;

/// <summary>Opens a link in the user's default browser.</summary>
public static class BrowserLauncher
{
    /// <summary>Opens <paramref name="url"/> in the default browser.</summary>
    /// <param name="url">The link to open. Must be an http(s) URL MerDiff built itself.</param>
    /// <returns>True when the browser was started; false when there's no way to start one (such as on a server without a desktop).</returns>
    public static bool TryOpen(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return false;
        }

        var start = OperatingSystem.IsWindows() ? new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }
            : OperatingSystem.IsMacOS() ? new ProcessStartInfo("open") { ArgumentList = { uri.AbsoluteUri } }
            : new ProcessStartInfo("xdg-open") { ArgumentList = { uri.AbsoluteUri } };

        try
        {
            using var process = Process.Start(start);
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            return false;
        }
    }
}
