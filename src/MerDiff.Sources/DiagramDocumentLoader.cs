using System.Text;
using MerDiff.Core;

namespace MerDiff.Sources;

/// <summary>
/// Turns file bytes or text into a <see cref="DiagramDocument"/>. Shared by every input mode:
/// File System uses <see cref="LoadAsync"/>; Git-based modes can call <see cref="Parse"/> directly.
/// </summary>
public static class DiagramDocumentLoader
{
    /// <summary>The default size limit: 1 MiB, far above any real diagram.</summary>
    public const long DefaultMaxBytes = 1024 * 1024;

    /// <summary>The file extensions MerDiff reads, and the format each one maps to.</summary>
    public static IReadOnlyDictionary<string, DocumentFormat> SupportedExtensions { get; } =
        new Dictionary<string, DocumentFormat>(StringComparer.OrdinalIgnoreCase)
        {
            [".mmd"] = DocumentFormat.Mermaid,
            [".mermaid"] = DocumentFormat.Mermaid,
            [".md"] = DocumentFormat.Markdown,
            [".markdown"] = DocumentFormat.Markdown,
        };

    /// <summary>A comma-separated extension list for a file picker's <c>accept</c> attribute.</summary>
    public static string AcceptAttribute { get; } = string.Join(",", SupportedExtensions.Keys);

    /// <summary>Checks whether a file name has a supported extension.</summary>
    /// <param name="fileName">The file name or path.</param>
    /// <returns>True when MerDiff can read the file.</returns>
    public static bool IsSupported(string fileName) => SupportedExtensions.ContainsKey(Path.GetExtension(fileName));

    /// <summary>Reads, decodes and parses a file.</summary>
    /// <param name="stream">The file contents. It is read to the end but not disposed.</param>
    /// <param name="fileName">The file name, used to pick the format and in messages.</param>
    /// <param name="maxBytes">The largest file accepted.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The loaded document.</returns>
    /// <exception cref="DocumentLoadException">
    /// The extension isn't supported, the file is larger than <paramref name="maxBytes"/>, or it isn't text.
    /// </exception>
    public static async Task<DiagramDocument> LoadAsync(
        Stream stream,
        string fileName,
        long maxBytes = DefaultMaxBytes,
        CancellationToken cancellationToken = default)
    {
        var format = FormatOf(fileName);

        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                throw new DocumentLoadException(
                    DocumentLoadError.TooLarge, fileName,
                    $"'{fileName}' is larger than the {FormatSize(maxBytes)} limit.");
            }

            buffer.Write(chunk, 0, read);
        }

        return ParseAs(fileName, Decode(buffer.ToArray(), fileName), format);
    }

    /// <summary>Parses already-decoded file text.</summary>
    /// <param name="fileName">The file name, used to pick the format.</param>
    /// <param name="content">The file text.</param>
    /// <returns>The loaded document.</returns>
    /// <exception cref="DocumentLoadException">The extension isn't supported.</exception>
    public static DiagramDocument Parse(string fileName, string content) => ParseAs(fileName, content, FormatOf(fileName));

    private static DiagramDocument ParseAs(string fileName, string content, DocumentFormat format)
    {
        if (format == DocumentFormat.Markdown)
        {
            return new DiagramDocument(fileName, format, content, MarkdownMermaidExtractor.Extract(content));
        }

        var text = content.Replace("\r\n", "\n").Replace('\r', '\n');
        var (type, _) = DiagramTypeDetector.Detect(text);
        var block = new MermaidBlock(0, text, 1, null, DiagramTypeDetector.FindHeaderLine(text), type);
        return new DiagramDocument(fileName, format, content, [block]);
    }

    private static DocumentFormat FormatOf(string fileName) =>
        SupportedExtensions.TryGetValue(Path.GetExtension(fileName), out var format)
            ? format
            : throw new DocumentLoadException(
                DocumentLoadError.UnsupportedExtension, fileName,
                $"'{fileName}' isn't a Mermaid or Markdown file. Supported types: {string.Join(", ", SupportedExtensions.Keys)}.");

    /// <summary>Decodes UTF-8 (with or without a BOM) or BOM-marked UTF-16. Anything else is rejected.</summary>
    private static string Decode(byte[] bytes, string fileName)
    {
        Encoding encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        var skip = 0;
        if (bytes.AsSpan().StartsWith((byte[])[0xEF, 0xBB, 0xBF]))
        {
            skip = 3;
        }
        else if (bytes.AsSpan().StartsWith((byte[])[0xFF, 0xFE]))
        {
            encoding = new UnicodeEncoding(bigEndian: false, byteOrderMark: false, throwOnInvalidBytes: true);
            skip = 2;
        }
        else if (bytes.AsSpan().StartsWith((byte[])[0xFE, 0xFF]))
        {
            encoding = new UnicodeEncoding(bigEndian: true, byteOrderMark: false, throwOnInvalidBytes: true);
            skip = 2;
        }

        string text;
        try
        {
            text = encoding.GetString(bytes, skip, bytes.Length - skip);
        }
        catch (DecoderFallbackException ex)
        {
            throw new DocumentLoadException(
                DocumentLoadError.NotText, fileName, $"'{fileName}' isn't valid UTF-8 text.", ex);
        }

        if (text.Contains('\0'))
        {
            throw new DocumentLoadException(
                DocumentLoadError.NotText, fileName, $"'{fileName}' contains binary data.");
        }

        return text;
    }

    /// <summary>Formats a byte count for messages, such as <c>1 MB</c> or <c>512 KB</c>.</summary>
    internal static string FormatSize(long bytes) =>
        bytes >= 1024 * 1024 && bytes % (1024 * 1024) == 0 ? $"{bytes / (1024 * 1024)} MB"
        : bytes >= 1024 && bytes % 1024 == 0 ? $"{bytes / 1024} KB"
        : $"{bytes} bytes";
}
