using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace BackSync.Presentation.Tests;

/// <summary>What can be told about the screens from their XAML alone; the rest is R-UI-002.TC-M1.</summary>
public class ScreensTests
{
    private static readonly string[] Shown = ["Text", "Content", "Header", "Title", "ToolTip", "AutomationProperties.Name", "AutomationProperties.HelpText"];
    private static readonly string[] Controls = ["Button", "CheckBox", "RadioButton", "TextBox", "ProgressBar", "Expander"];

    public static TheoryData<string> Screens => [.. Directory.GetFiles(Folder(), "*.xaml").Select(f => Path.GetFileName(f))];

    /// <summary>R-UI-002.C1: a screen has no text of its own.</summary>
    [Theory]
    [MemberData(nameof(Screens))]
    public void EveryTextComesFromTheCatalogueOrFromABinding(string screen) =>
        Assert.All(
            Read(screen).Attributes().Where(a => Shown.Contains(a.Name.LocalName)),
            a => Assert.StartsWith("{", a.Value, StringComparison.Ordinal));

    /// <summary>R-UI-002.C5: a control has a name for screen readers, from its text, a name of its own or its label.</summary>
    [Theory]
    [MemberData(nameof(Screens))]
    public void EveryControlHasANameAndCanBeReachedWithTheKeyboard(string screen)
    {
        var all = Read(screen);
        var labelled = all.Where(e => e.Name.LocalName == "Label").Select(e => (string?)e.Attribute("Target") ?? "").ToList();
        Assert.All(all.Where(e => Controls.Contains(e.Name.LocalName)), e =>
        {
            var id = e.Attributes().FirstOrDefault(a => a.Name.LocalName == "Name")?.Value;
            Assert.True(
                e.Attributes().Any(a => a.Name.LocalName is "AutomationProperties.Name" or "Content" or "Header")
                || (id is not null && labelled.Contains($"{{Binding ElementName={id}}}")),
                e.ToString());
            Assert.DoesNotContain(e.Attributes(), a => a.Name.LocalName is "IsTabStop" or "Focusable" && a.Value == "False");
        });
    }

    /// <summary>UXR-GEN-002: text follows the text size of Windows, and what no longer fits can be scrolled to.</summary>
    [Theory]
    [MemberData(nameof(Screens))]
    public void TextCanGrow(string screen)
    {
        var all = Read(screen);
        Assert.All(all.Attributes("FontSize"), a => Assert.StartsWith("{DynamicResource", a.Value, StringComparison.Ordinal));
        if (all[0].Name.LocalName == "Window")
        {
            Assert.NotNull(all[0].Attribute("FontSize"));
            Assert.Contains(all, e => e.Name.LocalName == "ScrollViewer");
        }
    }

    /// <summary>A style that is missing, or that comes too late, is only noticed when the screen opens.</summary>
    [Theory]
    [MemberData(nameof(Screens))]
    public void EveryResourceIsThere(string screen)
    {
        HashSet<string> known = screen == "App.xaml" ? [] : [.. Read("App.xaml").Attributes().Where(IsKey).Select(a => a.Value)];
        foreach (var part in Read(screen).Attributes())
        {
            if (IsKey(part))
            {
                known.Add(part.Value);
            }
            else if (part.Value.StartsWith("{StaticResource ", StringComparison.Ordinal))
            {
                Assert.Contains(part.Value["{StaticResource ".Length..^1], known);
            }
        }

        static bool IsKey(XAttribute a) => a.Name.LocalName == "Key";
    }

    /// <summary>R-SAF-001.TC-3 (C8): both versions have one look, and no answer is the default or has the focus.</summary>
    [Fact]
    public void NoVersionIsRecommended()
    {
        var all = Read("FileQuestionsDialog.xaml");

        Assert.DoesNotContain(all.Attributes(), a => a.Name.LocalName == "IsDefault");
        Assert.Equal("{Binding ElementName=FileName}", (string?)all[0].Attribute("FocusManager.FocusedElement"));
        Assert.Equal("TextBlock", all.Single(e => e.Attributes().Any(a => a is { Name.LocalName: "Name", Value: "FileName" })).Name.LocalName);
        Assert.Equal(
            ["{Binding First}", "{Binding Second}"],
            all.Where(e => (string?)e.Attribute("ContentTemplate") == "{StaticResource Version}").Select(e => (string?)e.Attribute("Content")));
    }

    private static List<XElement> Read(string screen) => [.. XDocument.Load(Path.Combine(Folder(), screen)).Root!.DescendantsAndSelf()];

    private static string Folder([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "BackSync"));
}
