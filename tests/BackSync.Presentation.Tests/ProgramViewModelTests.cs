using System.Globalization;
using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>DLG-SET-03 and DLG-SET-04: it is said before what happens, and afterwards what has happened (R-RUN-004).</summary>
public sealed class ProgramViewModelTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("backsync-program-").FullName;
    private readonly FakeHost _host = new();
    private readonly FakeStartEntry _start = new();
    private readonly List<Exception> _failed = [];
    private Action _deleteData = () => { };

    private string Folder => Path.Combine(_root, "Programs", "BackSync");

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public async Task TheFirstInstallationSaysWhereAndThatItStartsWithWindows()
    {
        var model = Model(Make("1.0.0"), "1.0.0");
        Assert.Equal((Texts.ProgramInstallTitle, Texts.ProgramInstall, Texts.DriveCancel), (model.Title, model.ActionText, model.CancelText));
        Assert.Equal([Filled(Texts.ProgramInstallWhere, "1.0.0", Folder), Texts.ProgramInstallStart], model.About);
        Assert.False(model.HasDataChoice);

        await Act(model);

        Assert.Equal((Filled(Texts.ProgramDoneTitle, "1.0.0"), null, Texts.LoadClose), (model.Title, model.ActionText, model.CancelText));
        Assert.Equal([Texts.ProgramDoneStarts], model.About);
        Assert.Equal((null, null, false), (model.Problem, model.Progress, model.ActionCommand.CanExecute(null)));
    }

    /// <summary>What starting with Windows is after an update is what Windows has, not what one would like.</summary>
    [Fact]
    public async Task AnUpdateSaysWhatStopsAndWhetherItStartsWithWindows()
    {
        await Act(Model(Make("1.0.0"), "1.0.0"));
        _start.Switch = [3];
        var model = Model(Make("1.1.0"), "1.1.0");
        Assert.Equal((Texts.ProgramUpdateTitle, Texts.ProgramUpdate), (model.Title, model.ActionText));
        Assert.Equal([Filled(Texts.ProgramUpdateKeeps, "1.0.0", "1.1.0"), Texts.ProgramUpdateStops, Texts.ProgramUpdateFails], model.About);

        await Act(model);

        Assert.Equal([Texts.ProgramDoneStartsNot], model.About);
    }

    [Fact]
    public async Task WhatCannotBeInstalledHasNoButton()
    {
        var other = Directory.CreateDirectory(Path.Combine(_root, "empty")).FullName;
        Assert.Equal((Texts.ProgramIncompleteTitle, null), (Model(other, "1.0.0").Title, Model(other, "1.0.0").ActionText));

        await Act(Model(Make("1.1.0"), "1.1.0"));
        var older = Model(Make("1.0.0"), "1.0.0");
        Assert.Equal((Texts.ProgramNewerTitle, null), (older.Title, older.ActionText));
        Assert.Equal([Filled(Texts.ProgramNewerAbout, "1.1.0", "1.0.0")], older.About);

        var same = Model(Make("1.1.0"), "1.1.0");
        Assert.Equal((Filled(Texts.ProgramAgainTitle, "1.1.0"), Texts.ProgramAgain), (same.Title, same.ActionText));
        var itself = Model(Folder, "1.1.0");
        Assert.Equal((null, false), (itself.ActionText, itself.ActionCommand.CanExecute(null)));
        Assert.Equal([Texts.ProgramAgainHere], itself.About);
    }

    [Fact]
    public async Task WhatDidNotWorkIsSaidAndCanBeTriedAgain()
    {
        _host.RegisterFails = new UnauthorizedAccessException();
        var model = Model(Make("1.0.0"), "1.0.0");

        await Act(model);
        Assert.Equal(Texts.ProgramFailedProblem.With("1.0.0", Folder), model.Problem);
        Assert.IsType<UnauthorizedAccessException>(Assert.Single(_failed));

        await Act(model);
        Assert.Equal((null, Filled(Texts.ProgramDoneTitle, "1.0.0")), (model.Problem, model.Title));

        _host.Ends = false;
        var update = Model(Make("1.1.0"), "1.1.0");
        await Act(update);
        Assert.Equal((Texts.ProgramBusyProblem.Text, Texts.ProgramUpdate), (update.Problem, update.ActionText));
    }

    /// <summary>Copying can be stopped; the exchange of the versions is not cut off.</summary>
    [Fact]
    public async Task CopyingCanBeCancelled()
    {
        var model = Model(Make("1.0.0"), "1.0.0");
        List<string?> progress = [];
        var isCancelled = false;
        model.PropertyChanged += (_, _) =>
        {
            progress.Add(model.Progress);
            if (model.Progress == Texts.ProgramCopying && !isCancelled)
            {
                isCancelled = true;
                model.CancelCommand.Execute(null);
            }
        };

        await Act(model);

        Assert.Equal([Texts.ProgramCancelled], model.About);
        Assert.Equal((null, Texts.LoadClose), (model.Problem, model.CancelText));
        Assert.False(Directory.Exists(Folder));
        Assert.Empty(_failed);
        Assert.Equal(Texts.ProgramCopying, progress[0]);
    }

    /// <summary>R-RUN-004.C6, C7: keeping the data is the default, and it is said that no backup runs any more.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ARemovalSaysWhatStaysAndThatNoBackupRuns(bool withData)
    {
        await Act(Model(Make("1.0.0"), "1.0.0"));
        var deleted = 0;
        _deleteData = () => deleted++;
        var model = Model(Folder, "1.0.0", isRemoval: true);
        Assert.Equal((Texts.RemoveTitle, Texts.RemoveNow, true, false), (model.Title, model.ActionText, model.HasDataChoice, model.DeletesData));
        Assert.Equal([Texts.RemoveNoBackups, Texts.RemoveKeeps, Texts.RemoveStops], model.About);
        Assert.Equal(Filled(Texts.RemoveDataAbout, "/data"), model.DataAbout);

        model.DeletesData = withData;
        await Act(model);

        Assert.Equal((Texts.RemovedTitle, null, false), (model.Title, model.ActionText, model.HasDataChoice));
        Assert.Equal(
            [Texts.RemovedNoBackups, withData ? Texts.RemovedDataDeleted : Filled(Texts.RemovedDataKept, "/data"), Filled(Texts.RemovedFolder, Folder)],
            model.About);
        Assert.Equal(withData ? 1 : 0, deleted);
    }

    [Fact]
    public async Task DataThatStayedAlthoughItWasToGoIsSaid()
    {
        await Act(Model(Make("1.0.0"), "1.0.0"));
        _deleteData = () => throw new IOException("in use");
        var model = Model(Folder, "1.0.0", isRemoval: true);

        model.DeletesData = true;
        await Act(model);

        Assert.Equal((Texts.RemovedTitle, Texts.RemoveDataProblem.With("/data")), (model.Title, model.Problem));
        Assert.Equal([Texts.RemovedNoBackups, Filled(Texts.RemovedFolder, Folder)], model.About);
        Assert.Single(_failed);
    }

    [Fact]
    public async Task ARemovalThatFailsSaysSo()
    {
        await Act(Model(Make("1.0.0"), "1.0.0"));
        _start.Fails = new UnauthorizedAccessException();
        var model = Model(Folder, "1.0.0", isRemoval: true);

        await Act(model);

        Assert.Equal((Texts.RemoveFailedProblem.Text, Texts.RemoveNow, true), (model.Problem, model.ActionText, model.HasDataChoice));
    }

    internal static string Filled(string text, params object[] values) => string.Format(CultureInfo.CurrentCulture, text, values);

    private static async Task Act(ProgramViewModel model)
    {
        model.ActionCommand.Execute(null);
        await model.Working;
    }

    private ProgramViewModel Model(string source, string version, bool isRemoval = false)
    {
        var installer = new Installer(_host, _start, source, Folder, () => _deleteData(), _ => { });
        var model = TaskCardTests.WithoutContext(() => new ProgramViewModel(
            installer, isRemoval, version, Folder, "/data", () => new StartWithWindows(_start, installer.Program, null).State));
        model.Failed += _failed.Add;
        return model;
    }

    private string Make(string version)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "from " + version)).FullName;
        File.WriteAllText(Path.Combine(folder, ProgramList.ProgramName), version);
        File.WriteAllLines(Path.Combine(folder, ProgramList.FileName), ["BackSync " + version, ProgramList.ProgramName, ProgramList.FileName]);
        return folder;
    }
}
