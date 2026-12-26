using System.Reflection;

namespace BackSync.Presentation.Tests;

public class TextsTests
{
    [Fact]
    public void EveryTextExistsAndUsesNoForbiddenWord()
    {
        string[] forbidden = ["sync direction", "mirror", "incremental", "snapshot", "baseline", "UNC ", "volume", "GUID", "hash"];
        var texts = typeof(Texts).GetProperties(BindingFlags.Public | BindingFlags.Static)
            .ToDictionary(p => p.Name, p => (string)p.GetValue(null)!);

        Assert.NotEmpty(texts);
        Assert.All(texts, t => Assert.False(string.IsNullOrWhiteSpace(t.Value), t.Key));
        Assert.All(texts, t => Assert.DoesNotContain(forbidden, f => t.Value.Contains(f, StringComparison.OrdinalIgnoreCase)));
        Assert.All(texts, t => Assert.False(t.Value is "OK" or "Yes", t.Key));
        Assert.All(texts, t => Assert.DoesNotContain(@"\\", t.Value)); // a .resx file knows no escapes
    }
}
