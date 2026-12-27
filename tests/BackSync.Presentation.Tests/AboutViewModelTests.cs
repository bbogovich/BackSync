using System.Text.Json;
using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>DLG-SET-02: the version, the licences and the report for someone who helps.</summary>
public sealed class AboutViewModelTests : IDisposable
{
    private static readonly DateTime Ran = new(2026, 9, 28, 9, 0, 0, DateTimeKind.Utc);

    private static readonly string[] Names = ["Private", "C:\\", "E:\\", "secret"];

    private readonly MemoryStore _store = new();
    private readonly List<string> _saved = [];

    public void Dispose() => _store.Dispose();

    /// <summary>Everything that is packed with the app is named with its version, also after an update of a package.</summary>
    [Fact]
    public void EveryPackageIsAmongTheLicences()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "src", "BackSync", "packages.lock.json")))
        {
            folder = folder.Parent;
        }

        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder.FullName, "src", "BackSync", "packages.lock.json")));
        var packages = file.RootElement.GetProperty("dependencies").EnumerateObject().SelectMany(f => f.Value.EnumerateObject())
            .Where(p => p.Value.TryGetProperty("resolved", out _)).Select(p => $"{p.Name} {p.Value.GetProperty("resolved")}").Distinct().ToList();

        Assert.NotEmpty(packages);
        Assert.All(packages, p => Assert.Contains(p, AboutViewModel.Licences, StringComparison.Ordinal));
    }

    /// <summary>What the licences ask to pass on is there in full, also for the parts no package file names.</summary>
    [Theory]
    [InlineData("Permission is hereby granted, free of charge")]
    [InlineData("END OF TERMS AND CONDITIONS")]
    [InlineData("Copyright 2014-2024 SourceGear, LLC")]
    [InlineData("SQLite")]
    [InlineData("Microsoft.Windows.SDK.NET.dll")]
    [InlineData("WinRT.Runtime.dll")]
    public void TheLicencesAreComplete(string part) => Assert.Contains(part, AboutViewModel.Licences, StringComparison.Ordinal);

    [Fact]
    public void TheVersionIsShown() => Assert.Contains("0.4.0", Make().VersionText, StringComparison.Ordinal);

    /// <summary>The report tells how the tasks are set up and went, and no name of anything.</summary>
    [Fact]
    public void TheReportHasNoNames()
    {
        AddTask();
        _store.ChangeSettings(s => s with { LeaveOut = s.LeaveOut.With("*.secret") });
        var about = Make();
        Assert.Null(about.Report);
        Assert.False(about.SaveCommand.CanExecute(null));

        about.ReportCommand.Execute(null);

        Assert.All(Names, name =>
            Assert.DoesNotContain(name, about.Report, StringComparison.OrdinalIgnoreCase));
        Assert.Contains("Windows 11 (made up)", about.Report, StringComparison.Ordinal);
        Assert.Contains(Texts.PurposeBackup, about.Report, StringComparison.Ordinal);
        Assert.Contains("28 September 2026", about.Report, StringComparison.Ordinal);
        Assert.Contains("copied 12, replaced 3, skipped 2", about.Report, StringComparison.Ordinal);
    }

    /// <summary>What is saved is what was shown, and only when the user asks for it.</summary>
    [Fact]
    public void WhatWasShownIsSaved()
    {
        var about = Make();
        about.ReportCommand.Execute(null);
        Assert.Empty(_saved);

        about.SaveCommand.Execute(null);

        Assert.Equal(about.Report, Assert.Single(_saved));
        Assert.Null(about.Problem);
    }

    [Fact]
    public void AReportThatCannotBeSavedIsSaid()
    {
        var about = Make(_ => throw new IOException("made up"));
        about.ReportCommand.Execute(null);
        about.SaveCommand.Execute(null);
        Assert.Equal(Texts.ReportNotSaved.Text, about.Problem);
    }

    private AboutViewModel Make(Action<string>? save = null) =>
        new(_store, "0.4.0", "Windows 11 (made up)", save ?? _saved.Add, new FakeTime(TaskCardTests.Now));

    private void AddTask()
    {
        var original = new Place(Guid.NewGuid(), "Private", PlaceKind.Computer, @"C:\Private");
        var backup = new Place(Guid.NewGuid(), "Private copy", PlaceKind.Drive, @"E:\Private");
        _store.SavePlace(original);
        _store.SavePlace(backup);
        var link = new Link(Guid.NewGuid(), backup.Id, 14, Ran);
        _store.SaveTask(new SyncTask(
            Guid.NewGuid(), "Private things", TaskPurpose.Backup, TaskMode.Automatic, null, 30, [], false, original.Id, [link]));
        var run = Guid.NewGuid();
        _store.StartRun(run, link.Id, Ran);
        _store.FinishRun(run, Ran.AddMinutes(1), new RunResult(
            RunOutcome.CompleteWithSkips, 12, 3, [new("private a", SkipReason.Unreadable), new("private b", SkipReason.Unreadable)]));
    }
}
