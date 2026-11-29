namespace MerDiff.Core.Diffing;

/// <summary>One property that differs between the two versions of an element or diagram.</summary>
/// <param name="Property">Property name, such as <c>label</c>, <c>shape</c> or <c>classDef:hot</c>.</param>
/// <param name="OldValue">The value in the old version, or null if the property didn't exist there.</param>
/// <param name="NewValue">The value in the new version, or null if the property doesn't exist there.</param>
/// <param name="IsStyling">True for styling-only properties, which are reported separately from structural changes.</param>
public sealed record PropertyChange(string Property, string? OldValue, string? NewValue, bool IsStyling);
