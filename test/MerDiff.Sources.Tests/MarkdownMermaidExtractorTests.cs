using MerDiff.Core.Diffing;

namespace MerDiff.Sources.Tests;

/// <summary>Tests for finding Mermaid blocks in Markdown.</summary>
public class MarkdownMermaidExtractorTests
{
    [Fact]
    public void Finds_backtick_and_tilde_fences_in_order_with_start_lines()
    {
        var blocks = MarkdownMermaidExtractor.Extract("""
            # Title

            ```mermaid
            flowchart LR
              A --> B
            ```

            ~~~mermaid
            sequenceDiagram
            ~~~
            """);

        Assert.Collection(
            blocks,
            b =>
            {
                Assert.Equal(0, b.Index);
                Assert.Equal("flowchart LR\n  A --> B", b.Text);
                Assert.Equal(4, b.StartLine);
                Assert.Equal(DiagramType.Flowchart, b.Type);
            },
            b =>
            {
                Assert.Equal(1, b.Index);
                Assert.Equal(9, b.StartLine);
                Assert.Equal(DiagramType.Sequence, b.Type);
            });
    }

    [Theory]
    [InlineData("```Mermaid\nflowchart\n```")]
    [InlineData("```  mermaid  \nflowchart\n```")]
    [InlineData("```mermaid {theme: dark}\nflowchart\n```")]
    [InlineData("```mermaid title=\"x\"\nflowchart\n```")]
    [InlineData("````mermaid\nflowchart\n````")]
    [InlineData("   ```mermaid\nflowchart\n   ```")]
    public void Recognizes_mermaid_info_strings(string markdown)
    {
        Assert.Equal("flowchart", Assert.Single(MarkdownMermaidExtractor.Extract(markdown)).Text);
    }

    [Theory]
    [InlineData("```mermaidjs\nflowchart\n```")]
    [InlineData("```js\nflowchart\n```")]
    [InlineData("    ```mermaid\n    flowchart\n    ```")] // four spaces: an indented code block, not a fence
    [InlineData("``` mer`maid\nflowchart\n```")]
    public void Ignores_non_mermaid_fences(string markdown)
    {
        Assert.Empty(MarkdownMermaidExtractor.Extract(markdown));
    }

    [Fact]
    public void Mermaid_examples_inside_other_code_blocks_are_not_extracted()
    {
        var blocks = MarkdownMermaidExtractor.Extract("""
            How to embed a diagram:

            ````markdown
            ```mermaid
            flowchart LR
            ```
            ````

            ~~~text
            ```mermaid
            graph TD
            ```
            ~~~

            ```mermaid
            flowchart TB
            ```
            """);

        Assert.Equal("flowchart TB", Assert.Single(blocks).Text);
    }

    [Fact]
    public void Closing_fence_must_match_character_and_be_at_least_as_long()
    {
        var block = Assert.Single(MarkdownMermaidExtractor.Extract("````mermaid\nflowchart\n```\n~~~~\n`````\nafter"));
        Assert.Equal("flowchart\n```\n~~~~", block.Text);
    }

    [Fact]
    public void Unclosed_fence_runs_to_the_end_of_the_document()
    {
        var block = Assert.Single(MarkdownMermaidExtractor.Extract("```mermaid\nflowchart LR\nA --> B"));
        Assert.Equal("flowchart LR\nA --> B", block.Text);
    }

    [Fact]
    public void Removes_fence_indentation_from_content()
    {
        var block = Assert.Single(MarkdownMermaidExtractor.Extract("  ```mermaid\n  flowchart LR\n    A --> B\n A\n  ```"));
        Assert.Equal("flowchart LR\n  A --> B\nA", block.Text);
    }

    [Fact]
    public void Reads_azure_devops_wiki_blocks()
    {
        var blocks = MarkdownMermaidExtractor.Extract("""
            ## Pipeline
            ::: mermaid
            graph LR
              Build --> Test
            :::

            :::mermaid
            sequenceDiagram
            :::
            """);

        Assert.Equal(2, blocks.Count);
        Assert.Equal("graph LR\n  Build --> Test", blocks[0].Text);
        Assert.Equal("Pipeline", blocks[0].Heading);
        Assert.Equal(DiagramType.Sequence, blocks[1].Type);
    }

    [Fact]
    public void Labels_use_the_nearest_preceding_heading()
    {
        var blocks = MarkdownMermaidExtractor.Extract("""
            ```mermaid
            flowchart LR
            ```

            # Architecture #

            Some text.

            ```mermaid
            %% comment first
            flowchart TB
            ```

            Data model
            ==========

            ```mermaid
            erDiagram
            ```

            Deploy
              steps
            ------

            ```mermaid
            graph TD
            ```
            """);

        Assert.Equal(
            ["flowchart LR", "Architecture — flowchart TB", "Data model — erDiagram", "Deploy steps — graph TD"],
            blocks.Select(b => b.Label));
    }

    [Fact]
    public void Headings_inside_code_blocks_do_not_count()
    {
        var blocks = MarkdownMermaidExtractor.Extract("# Real\n```bash\n# not a heading\n```\n```mermaid\nflowchart\n```");
        Assert.Equal("Real", Assert.Single(blocks).Heading);
    }

    [Fact]
    public void Skips_yaml_front_matter()
    {
        var blocks = MarkdownMermaidExtractor.Extract("---\ntitle: Doc\n---\nIntro\n```mermaid\nflowchart\n```");
        var block = Assert.Single(blocks);
        Assert.Null(block.Heading); // the closing '---' isn't a setext underline for "title: Doc"
    }

    [Fact]
    public void Long_and_empty_header_lines_are_labelled_sensibly()
    {
        var longHeader = "flowchart LR; " + new string('A', 80);
        var blocks = MarkdownMermaidExtractor.Extract($"```mermaid\n{longHeader}\n```\n```mermaid\n```");

        Assert.Equal(MermaidBlock.MaxHeaderLength, blocks[0].Label.Length);
        Assert.EndsWith("…", blocks[0].Label);
        Assert.Equal("(empty diagram)", blocks[1].Label);
        Assert.Equal(DiagramType.Unknown, blocks[1].Type);
    }

    [Fact]
    public void Handles_windows_line_endings()
    {
        var block = Assert.Single(MarkdownMermaidExtractor.Extract("# T\r\n```mermaid\r\nflowchart LR\r\nA-->B\r\n```\r\n"));
        Assert.Equal("flowchart LR\nA-->B", block.Text);
        Assert.Equal("T", block.Heading);
    }
}
