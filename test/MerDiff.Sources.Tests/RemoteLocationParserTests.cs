using MerDiff.Sources.Remote;

namespace MerDiff.Sources.Tests;

/// <summary>Tests for reading GitHub and Azure DevOps links.</summary>
public class RemoteLocationParserTests
{
    private static RemoteLocation Parse(string input)
    {
        Assert.True(RemoteLocationParser.TryParse(input, out var location, out var error), error);
        return location;
    }

    [Theory]
    [InlineData("octo/hello-world")]
    [InlineData("https://github.com/octo/hello-world")]
    [InlineData("https://github.com/octo/hello-world.git")]
    [InlineData("https://github.com/octo/hello-world/tree/main/docs")]
    public void Reads_github_repository_links(string input)
    {
        Assert.Equal(new RemoteLocation(RemoteProvider.GitHub, "octo", null, "hello-world"), Parse(input));
    }

    [Fact]
    public void Reads_github_pull_request_and_file_links()
    {
        Assert.Equal(12, Parse("https://github.com/octo/repo/pull/12/files").PullRequest);
        var file = Parse("https://github.com/octo/repo/blob/main/docs/a%20b.md");
        Assert.Equal(("main", "docs/a b.md"), (file.Ref, file.Path));
    }

    [Theory]
    [InlineData("https://dev.azure.com/contoso/Web%20Team/_git/portal")]
    [InlineData("https://contoso.visualstudio.com/Web%20Team/_git/portal")]
    [InlineData("https://contoso.visualstudio.com/DefaultCollection/Web%20Team/_git/portal")]
    public void Reads_azure_devops_repository_links(string input)
    {
        var location = Parse(input);
        Assert.Equal(new RemoteLocation(RemoteProvider.AzureDevOps, "contoso", "Web Team", "portal"), location);
        Assert.Equal("contoso/Web Team/portal", location.DisplayName);
        Assert.Equal("https://dev.azure.com/contoso/Web%20Team/_git/portal", location.WebUrl);
    }

    [Fact]
    public void Reads_azure_devops_pull_request_and_file_links()
    {
        Assert.Equal(42, Parse("https://dev.azure.com/contoso/web/_git/portal/pullrequest/42").PullRequest);
        var file = Parse("https://dev.azure.com/contoso/web/_git/portal?path=/docs/flow.mmd&version=GBfeature");
        Assert.Equal(("docs/flow.mmd", "feature"), (file.Path, file.Ref));
    }

    [Theory]
    [InlineData("http://github.com/octo/repo", "https link")]
    [InlineData("https://gitlab.com/octo/repo", "isn't supported")]
    [InlineData("https://github.example.com/octo/repo", "isn't supported")]
    [InlineData("https://github.com/octo", "owner and a repository")]
    [InlineData("https://github.com/octo/repo/pull/abc", "isn't a pull request number")]
    [InlineData("https://dev.azure.com/contoso/web", "organization, project and repository")]
    [InlineData("not a link", "https link")]
    public void Rejects_unsupported_input(string input, string fragment)
    {
        Assert.False(RemoteLocationParser.TryParse(input, out _, out var error));
        Assert.Contains(fragment, error);
    }
}
