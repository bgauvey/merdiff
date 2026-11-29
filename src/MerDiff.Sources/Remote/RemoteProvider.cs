namespace MerDiff.Sources.Remote;

/// <summary>A hosted Git provider MerDiff can read from.</summary>
public enum RemoteProvider
{
    /// <summary>GitHub (<c>github.com</c>).</summary>
    GitHub,

    /// <summary>Azure DevOps (<c>dev.azure.com</c> or <c>*.visualstudio.com</c>).</summary>
    AzureDevOps,
}
