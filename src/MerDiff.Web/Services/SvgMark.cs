namespace MerDiff.Web.Services;

/// <summary>One element to highlight in a rendered sequence diagram, passed to <c>merdiff.js</c>.</summary>
/// <param name="Kind">The element kind in lower case: <c>participant</c>, <c>message</c>, <c>note</c> or <c>block</c>.</param>
/// <param name="Id">Participants: the participant ID. Otherwise unused.</param>
/// <param name="Index">Messages, notes and blocks: the render index (<c>data-id="i{Index}"</c>).</param>
/// <param name="Change">The change in lower case: <c>added</c>, <c>removed</c>, <c>modified</c>, <c>renamed</c> or <c>stylechanged</c>.</param>
public sealed record SvgMark(string Kind, string? Id, int? Index, string Change);
