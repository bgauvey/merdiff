using System.Text;
using MerDiff.Core.Diffing;

namespace MerDiff.Sources.Tests;

/// <summary>Tests for reading, decoding and parsing files.</summary>
public class DiagramDocumentLoaderTests
{
    private static Task<DiagramDocument> Load(byte[] bytes, string fileName, long maxBytes = DiagramDocumentLoader.DefaultMaxBytes) =>
        DiagramDocumentLoader.LoadAsync(new MemoryStream(bytes), fileName, maxBytes);

    [Theory]
    [InlineData("chart.mmd", DocumentFormat.Mermaid)]
    [InlineData("chart.MERMAID", DocumentFormat.Mermaid)]
    [InlineData("README.md", DocumentFormat.Markdown)]
    [InlineData("docs/guide.markdown", DocumentFormat.Markdown)]
    public void Picks_format_from_extension(string fileName, DocumentFormat format)
    {
        Assert.True(DiagramDocumentLoader.IsSupported(fileName));
        Assert.Equal(format, DiagramDocumentLoader.Parse(fileName, "flowchart LR").Format);
    }

    [Theory]
    [InlineData("chart.txt")]
    [InlineData("chart")]
    [InlineData("chart.mmd.bak")]
    public void Rejects_unsupported_extensions(string fileName)
    {
        Assert.False(DiagramDocumentLoader.IsSupported(fileName));
        var ex = Assert.Throws<DocumentLoadException>(() => DiagramDocumentLoader.Parse(fileName, "flowchart"));
        Assert.Equal(DocumentLoadError.UnsupportedExtension, ex.Error);
        Assert.Equal(fileName, ex.FileName);
        Assert.Contains(".mmd", ex.Message);
    }

    [Fact]
    public void Mermaid_file_is_one_block_with_normalized_line_endings()
    {
        var doc = DiagramDocumentLoader.Parse("a.mmd", "flowchart LR\r\nA --> B\r\n");
        var block = Assert.Single(doc.Blocks);
        Assert.Equal("flowchart LR\nA --> B\n", block.Text);
        Assert.Equal(1, block.StartLine);
        Assert.Null(block.Heading);
        Assert.Equal(DiagramType.Flowchart, block.Type);
        Assert.Equal("flowchart LR\r\nA --> B\r\n", doc.Content); // original text is kept
    }

    [Fact]
    public void Markdown_without_diagrams_has_no_blocks()
    {
        Assert.Empty(DiagramDocumentLoader.Parse("notes.md", "# Notes\nNothing here.").Blocks);
    }

    [Fact]
    public async Task Loads_utf8_with_and_without_bom()
    {
        var text = "flowchart LR\nA[Café] --> B";
        var plain = await Load(Encoding.UTF8.GetBytes(text), "a.mmd");
        var bom = await Load([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(text)], "a.mmd");

        Assert.Equal(text, plain.Content);
        Assert.Equal(text, bom.Content);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Loads_utf16_with_bom(bool bigEndian)
    {
        var encoding = new UnicodeEncoding(bigEndian, byteOrderMark: true);
        var doc = await Load([.. encoding.GetPreamble(), .. encoding.GetBytes("flowchart LR")], "a.mmd");
        Assert.Equal("flowchart LR", doc.Content);
    }

    [Fact]
    public async Task Rejects_invalid_utf8()
    {
        var ex = await Assert.ThrowsAsync<DocumentLoadException>(() => Load([0x66, 0xC3, 0x28], "a.mmd"));
        Assert.Equal(DocumentLoadError.NotText, ex.Error);
    }

    [Fact]
    public async Task Rejects_binary_content()
    {
        var ex = await Assert.ThrowsAsync<DocumentLoadException>(() => Load([0x66, 0x00, 0x6C], "a.md"));
        Assert.Equal(DocumentLoadError.NotText, ex.Error);
    }

    [Fact]
    public async Task Enforces_the_size_limit()
    {
        var ok = await Load(new byte[1024].Select(_ => (byte)'a').ToArray(), "a.mmd", maxBytes: 1024);
        Assert.Equal(1024, ok.Content.Length);

        var ex = await Assert.ThrowsAsync<DocumentLoadException>(
            () => Load(new byte[1025].Select(_ => (byte)'a').ToArray(), "a.mmd", maxBytes: 1024));
        Assert.Equal(DocumentLoadError.TooLarge, ex.Error);
        Assert.Contains("1 KB", ex.Message);
    }

    [Fact]
    public async Task Rejects_unsupported_extension_before_reading()
    {
        var ex = await Assert.ThrowsAsync<DocumentLoadException>(() => Load([], "a.png"));
        Assert.Equal(DocumentLoadError.UnsupportedExtension, ex.Error);
    }

    [Fact]
    public void Accept_attribute_lists_every_extension()
    {
        Assert.Equal(".mmd,.mermaid,.md,.markdown", DiagramDocumentLoader.AcceptAttribute);
    }
}
