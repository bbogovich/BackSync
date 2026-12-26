using BackSync.Core;

namespace BackSync.Presentation.Tests;

/// <summary>DLG-PLACE-01 in its three states.</summary>
public class DriveDialogViewModelTests
{
    private static readonly Partition Found = new(@"F:\", "BACKUP", "77B1-0C3E", null, null, "NTFS", 4L << 40);

    private static readonly Drive Home = new(Guid.NewGuid(), "Home drive", "HOME", "5A2C-91F4", "H", null, "NTFS", 4L << 40, true);

    private static DriveQuestion Unsure(bool marker, bool partition, bool hardware, bool elsewhere = false, Guid? id = null) =>
        new(DriveQuestionKind.Unsure, Home, [Found], marker ? Home.Id : id, partition, hardware, elsewhere);

    /// <summary>S1: a new drive is named, and there is nothing to choose.</summary>
    [Fact]
    public void ANewDriveIsNamed()
    {
        var dialog = new DriveDialogViewModel(Found);

        Assert.False(dialog.ShowsChoices);
        Assert.True(dialog.ShowsDetails);
        Assert.Equal(("BACKUP", false, true), (dialog.Name, dialog.OffSite, dialog.CanConfirm));
        Assert.Equal(("BACKUP", "77B1-0C3E", "4 TB, NTFS", "F:"), (dialog.PartitionName, dialog.SerialNumber, dialog.SizeAndFormat, dialog.Letter));
        dialog.Name = "  ";
        Assert.False(dialog.CanConfirm);
    }

    /// <summary>S2 as in the mockup. Leaving the drive alone is the default (E4, I2).</summary>
    [Fact]
    public void AnUnsureMatchOffersThreeChoices()
    {
        var dialog = new DriveDialogViewModel(Unsure(true, false, false));

        Assert.Equal("Is this Home drive?", dialog.Title);
        Assert.Equal("It carries Home drive's mark, but its serial number is different. This happens after a drive was copied or formatted.", dialog.Reason);
        Assert.Equal("77B1-0C3E (Home drive had 5A2C-91F4)", dialog.SerialNumber);
        Assert.Equal("It is Home drive after a repair or a copy", dialog.KnownText);
        Assert.Equal("It is a new drive that replaces Home drive", dialog.ReplacementText);
        Assert.Equal((DriveAnswer.SomethingElse, true, false), (dialog.Answer, dialog.CanConfirm, dialog.ShowsDetails));

        dialog.IsKnown = true;
        Assert.Equal((DriveAnswer.Known, "Home drive", true, true), (dialog.Answer, dialog.Name, dialog.OffSite, dialog.ShowsDetails));
        dialog.IsReplacement = true;
        Assert.Equal((DriveAnswer.Replacement, false), (dialog.Answer, dialog.IsKnown));
    }

    /// <summary>S2: the reason says what matches and what does not, and is another one for each case.</summary>
    [Fact]
    public void EachCaseHasItsOwnReason()
    {
        string[] reasons =
        [
            .. new[]
            {
                Unsure(true, false, false), Unsure(false, true, false), Unsure(false, false, true), Unsure(false, true, true),
                Unsure(false, true, false, id: Guid.NewGuid()), Unsure(false, true, false, elsewhere: true),
            }.Select(q => new DriveDialogViewModel(q).Reason!),
        ];

        Assert.Equal(reasons.Length, reasons.Distinct().Count());
        Assert.All(reasons, r => Assert.Contains("Home drive", r, StringComparison.Ordinal));
    }

    [Fact]
    public void ADriveThatIsConnectedItselfCannotBeChosen()
    {
        Assert.False(new DriveDialogViewModel(Unsure(false, false, true, elsewhere: true)).CanBeKnown);
        Assert.True(new DriveDialogViewModel(Unsure(false, false, true)).CanBeKnown);
    }

    /// <summary>S3: one of the two has to be unplugged, so there is no choice and no name.</summary>
    [Fact]
    public void TwoAlikeAskToUnplugOne()
    {
        var question = new DriveQuestion(DriveQuestionKind.Twins, Home, [Found, Found with { Root = @"E:\" }], Home.Id, false, false, false);

        var dialog = new DriveDialogViewModel(question);

        Assert.Equal((false, false, true), (dialog.ShowsChoices, dialog.ShowsDetails, dialog.CanConfirm));
        Assert.Contains("Unplug", dialog.Reason, StringComparison.Ordinal);
        Assert.Equal("F:, E:", dialog.Letter);
        Assert.NotEqual(new DriveDialogViewModel(Found).ConfirmText, dialog.ConfirmText);
    }
}
