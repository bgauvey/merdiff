using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace MerDiff.Web.Components.Layout;

/// <summary>
/// A classic Windows-style toolbar button: a 16-pixel icon with a text label, flat until hovered.
/// Renders a link when <see cref="Href"/> is set, otherwise a button. Toggle buttons pass <see cref="Pressed"/>.
/// </summary>
public partial class ToolbarButton
{
    /// <summary>
    /// Icon artwork, drawn in a 16×16 box with the button's text colour. Kept inline so the app
    /// works offline and needs no icon font.
    /// </summary>
    private static readonly Dictionary<string, string> IconPaths = new(StringComparer.Ordinal)
    {
        ["files"] = """<path d="M4 1.5h5l3.5 3.5v9.5h-8.5z" fill="#fff" stroke="currentColor"/><path d="M9 1.5V5h3.5" fill="none" stroke="currentColor"/><path d="M6 8h4.5M6 10h4.5M6 12h3" stroke="currentColor"/>""",
        ["repository"] = """<circle cx="4.5" cy="3.5" r="1.8" fill="#fff" stroke="currentColor"/><circle cx="4.5" cy="12.5" r="1.8" fill="#fff" stroke="currentColor"/><circle cx="11.5" cy="5.5" r="1.8" fill="#fff" stroke="currentColor"/><path d="M4.5 5.3v5.4M11.5 7.3c0 3-7 2-7 3.4" fill="none" stroke="currentColor"/>""",
        ["remote"] = """<path d="M4.5 12.5h7.5a3 3 0 0 0 .4-6 4 4 0 0 0-7.7-.9 3.5 3.5 0 0 0-.2 6.9z" fill="#fff" stroke="currentColor"/>""",
        ["sideBySide"] = """<rect x="1.5" y="2.5" width="5.5" height="11" fill="#fff" stroke="currentColor"/><rect x="9" y="2.5" width="5.5" height="11" fill="#fff" stroke="currentColor"/>""",
        ["overlay"] = """<rect x="1.5" y="1.5" width="9" height="9" fill="#fff" stroke="currentColor" stroke-dasharray="2 1.5"/><rect x="5.5" y="5.5" width="9" height="9" fill="#fff" fill-opacity="0.85" stroke="currentColor"/>""",
        ["zoomIn"] = """<circle cx="6.5" cy="6.5" r="4.5" fill="#fff" stroke="currentColor"/><path d="M10 10l4.5 4.5M4.5 6.5h4M6.5 4.5v4" stroke="currentColor" stroke-width="1.4"/>""",
        ["zoomOut"] = """<circle cx="6.5" cy="6.5" r="4.5" fill="#fff" stroke="currentColor"/><path d="M10 10l4.5 4.5M4.5 6.5h4" stroke="currentColor" stroke-width="1.4"/>""",
        ["fit"] = """<path d="M1.5 5V1.5H5M11 1.5h3.5V5M14.5 11v3.5H11M5 14.5H1.5V11" fill="none" stroke="currentColor" stroke-width="1.4"/><rect x="5" y="5" width="6" height="6" fill="#fff" stroke="currentColor"/>""",
        ["sync"] = """<path d="M6.5 9.5l3-3M5 7.5l-1.8 1.8a2.1 2.1 0 0 0 3 3L8 10.5M8 5.5l1.8-1.8a2.1 2.1 0 0 1 3 3L11 8.5" fill="none" stroke="currentColor" stroke-width="1.4"/>""",
        ["legend"] = """<rect x="1.5" y="2.5" width="3" height="3" fill="#16a34a55" stroke="#15803d"/><rect x="1.5" y="6.5" width="3" height="3" fill="#dc262655" stroke="#b91c1c"/><rect x="1.5" y="10.5" width="3" height="3" fill="#f59e0b55" stroke="#b45309"/><path d="M7 4h7.5M7 8h7.5M7 12h7.5" stroke="currentColor"/>""",
        ["exportSvg"] = """<rect x="1.5" y="2.5" width="13" height="11" fill="#fff" stroke="currentColor"/><path d="M3.5 11.5l3-3.5 2 2 1.5-1.5 2.5 3" fill="none" stroke="currentColor"/><circle cx="11" cy="5.5" r="1.2" fill="currentColor"/>""",
        ["exportPng"] = """<rect x="1.5" y="2.5" width="13" height="11" fill="#fff" stroke="currentColor"/><path d="M2 13l4.5-5 3 3 2-2 3 3.5" fill="#cfe3f7" stroke="currentColor"/><circle cx="11" cy="5.5" r="1.2" fill="currentColor"/>""",
        ["exportMarkdown"] = """<rect x="0.5" y="3.5" width="15" height="9" rx="1" fill="#fff" stroke="currentColor"/><path d="M2.5 10.5v-5l2 2.5 2-2.5v5M10.5 5.5v4.5M8.8 8.3l1.7 2 1.7-2" fill="none" stroke="currentColor" stroke-width="1.2"/>""",
    };

    /// <summary>The icon name, such as <c>zoomIn</c>.</summary>
    [Parameter, EditorRequired]
    public string Icon { get; set; } = "";

    /// <summary>The label shown beside the icon.</summary>
    [Parameter, EditorRequired]
    public string Text { get; set; } = "";

    /// <summary>The tooltip; defaults to <see cref="Text"/>.</summary>
    [Parameter]
    public string? Title { get; set; }

    /// <summary>For navigation buttons: the page to go to. Renders a link instead of a button.</summary>
    [Parameter]
    public string? Href { get; set; }

    /// <summary>For toggle buttons: true when on, false when off. Null for plain command buttons.</summary>
    [Parameter]
    public bool? Pressed { get; set; }

    /// <summary>Whether the command is unavailable.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Raised when the button is clicked.</summary>
    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }
}
