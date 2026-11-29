namespace MerDiff.Core;

/// <summary>
/// The result of comparing two versions: either a semantic diff (<see cref="Compared"/>), or a
/// <see cref="Fallback"/> that tells the UI to show both sides without highlights, plus a text
/// diff and a banner.
/// </summary>
/// <remarks>The nested result types are declared in <c>DiffOutcome.Compared.cs</c> and <c>DiffOutcome.Fallback.cs</c>.</remarks>
public abstract partial record DiffOutcome
{
    /// <summary>Restricts subtypes to the nested <see cref="Compared"/> and <see cref="Fallback"/> records.</summary>
    private protected DiffOutcome()
    {
    }
}
