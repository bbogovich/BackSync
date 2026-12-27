using System.Reflection;
using System.Text.RegularExpressions;

namespace BackSync.Presentation.Tests;

/// <summary>R-UI-002.TC-1 (C1, C2, V1): the one catalogue of texts.</summary>
public partial class TextsTests
{
    private static readonly PropertyInfo[] Catalogue = typeof(Texts).GetProperties(BindingFlags.Public | BindingFlags.Static);

    private static readonly Dictionary<string, ProblemText> Problems =
        Catalogue.Where(p => p.PropertyType == typeof(ProblemText)).ToDictionary(p => p.Name, p => (ProblemText)p.GetValue(null)!);

    private static readonly Dictionary<string, string> All =
        Catalogue.Where(p => p.PropertyType == typeof(string)).Select(p => (p.Name, Text: (string)p.GetValue(null)!))
            .Concat(Problems.Select(p => (Name: p.Key, p.Value.Text))).ToDictionary(t => t.Name, t => t.Text);

    /// <summary>UXR-GEN-001.C1, C3.</summary>
    [Fact]
    public void EveryTextExistsAndUsesNoForbiddenWord()
    {
        Assert.Equal(Catalogue.Length, All.Count);
        Assert.All(All, t => Assert.False(string.IsNullOrWhiteSpace(t.Value), t.Key));
        Assert.All(All, t => Assert.False(ForbiddenWord().IsMatch(t.Value), $"{t.Key}: {t.Value}"));
        Assert.All(All, t => Assert.False(t.Value is "OK" or "Yes", t.Key));
        // A .resx file knows no escapes; only the example of a network path has two.
        Assert.All(All.Where(t => t.Key != nameof(Texts.SetupPathHint)), t => Assert.DoesNotContain(@"\\", t.Value));
    }

    /// <summary>UXR-GEN-003.C1: what happened, to what, and what to do.</summary>
    [Fact]
    public void EveryProblemHasItsThreeParts()
    {
        Assert.NotEmpty(Problems);
        Assert.All(Problems, p =>
        {
            Assert.Contains("{about}", p.Value.What, StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(p.Value.About), p.Key);
            Assert.EndsWith(".", p.Value.What, StringComparison.Ordinal);
            Assert.EndsWith(".", p.Value.Do, StringComparison.Ordinal);
            Assert.DoesNotContain("{about}", p.Value.Text, StringComparison.Ordinal);
        });
    }

    /// <summary>A message cannot be added as one plain text, because its parts could not be checked then.</summary>
    [Fact]
    public void EveryMessageIsAProblemWithParts() =>
        Assert.All(
            Catalogue.Where(p => p.Name.StartsWith("Message", StringComparison.Ordinal) || p.Name.StartsWith("Notice", StringComparison.Ordinal)
                || (p.Name.EndsWith("Problem", StringComparison.Ordinal) && p.Name != nameof(Texts.StatusProblem))),
            p => Assert.True(p.PropertyType == typeof(ProblemText), p.Name));

    [GeneratedRegex(@"sync direction|mirror|incremental|snapshot|baseline|\bUNC\b|volume|\bGUID\b|\bhash", RegexOptions.IgnoreCase)]
    private static partial Regex ForbiddenWord();
}
