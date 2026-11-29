using MerDiff.Web.Hosting;

namespace MerDiff.Tests;

/// <summary>Tests for the <c>merdiff</c> command line.</summary>
public class LaunchOptionsTests
{
    [Fact]
    public void Defaults_to_a_free_port_and_opening_the_browser()
    {
        var options = LaunchOptions.Parse([]);
        Assert.Equal((null, 0, false, true, false, false, null), (options.RepositoryPath, options.Port, options.PortSpecified, options.OpenBrowser, options.ShowHelp, options.ShowVersion, options.Error));
        Assert.Empty(options.HostArgs);
    }

    [Fact]
    public void Reads_a_path_port_and_no_browser()
    {
        var options = LaunchOptions.Parse(["docs", "--port", "5050", "--no-browser"]);
        Assert.Equal(Path.GetFullPath("docs"), options.RepositoryPath);
        Assert.Equal((5050, true, false), (options.Port, options.PortSpecified, options.OpenBrowser));
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    [InlineData("-?")]
    public void Recognizes_help(string arg) => Assert.True(LaunchOptions.Parse([arg]).ShowHelp);

    [Fact]
    public void Recognizes_version_and_port_with_equals()
    {
        var options = LaunchOptions.Parse(["--version", "--port=0"]);
        Assert.True(options.ShowVersion);
        Assert.True(options.PortSpecified);
    }

    [Fact]
    public void Passes_aspnet_options_through()
    {
        var options = LaunchOptions.Parse(["--environment", "Development", "--urls=http://127.0.0.1:6000", "repo"]);
        Assert.Equal(["--environment", "Development", "--urls=http://127.0.0.1:6000"], options.HostArgs);
        Assert.Equal(Path.GetFullPath("repo"), options.RepositoryPath);
    }

    [Theory]
    [InlineData(new[] { "--port", "nope" }, "isn't a valid port")]
    [InlineData(new[] { "--port", "70000" }, "isn't a valid port")]
    [InlineData(new[] { "--port" }, "isn't a valid port")]
    [InlineData(new[] { "-x" }, "Unknown option")]
    [InlineData(new[] { "one", "two" }, "Only one path")]
    public void Reports_invalid_command_lines(string[] args, string fragment)
    {
        Assert.Contains(fragment, LaunchOptions.Parse(args).Error);
    }
}
