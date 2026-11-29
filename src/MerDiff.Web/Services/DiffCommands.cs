namespace MerDiff.Web.Services;

/// <summary>
/// Connects the app toolbar to the comparison on screen. The result view registers itself as the
/// <see cref="Target"/>; the toolbar runs commands against it and redraws when <see cref="Changed"/> fires.
/// One instance per browser session (Blazor circuit).
/// </summary>
public sealed class DiffCommands
{
    /// <summary>Raised when the target changes or its state (view mode, sync, legend) changes.</summary>
    public event Action? Changed;

    /// <summary>The comparison the toolbar acts on, or null when none is shown.</summary>
    public IDiffCommandTarget? Target { get; private set; }

    /// <summary>Makes <paramref name="target"/> the comparison the toolbar acts on.</summary>
    /// <param name="target">The result view now on screen.</param>
    public void Attach(IDiffCommandTarget target)
    {
        Target = target;
        Changed?.Invoke();
    }

    /// <summary>Stops acting on <paramref name="target"/>, if it is still the current target.</summary>
    /// <param name="target">The result view leaving the screen.</param>
    public void Detach(IDiffCommandTarget target)
    {
        if (ReferenceEquals(Target, target))
        {
            Target = null;
            Changed?.Invoke();
        }
    }

    /// <summary>Tells the toolbar the target's state changed, so it redraws its buttons.</summary>
    public void NotifyChanged() => Changed?.Invoke();
}
