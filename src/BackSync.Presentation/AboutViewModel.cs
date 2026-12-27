using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>The version, the licences, and a report for someone who helps (DLG-SET-02).</summary>
public sealed class AboutViewModel : INotifyPropertyChanged
{
    private readonly IStore _store;
    private readonly string _version;
    private readonly string _system;
    private readonly Action<string> _save;
    private readonly TimeProvider _time;
    private readonly RelayCommand _saveReport;

    /// <param name="store">The tasks and settings.</param>
    /// <param name="system">The version of Windows.</param>
    /// <param name="save">Lets the user choose a file and writes the text to it; it throws when that fails.</param>
    public AboutViewModel(IStore store, string version, string system, Action<string> save, TimeProvider? time = null)
    {
        (_store, _version, _system, _save, _time) = (store, version, system, save, time ?? TimeProvider.System);
        VersionText = Texts.Format(Texts.AboutVersion, version);
        ReportCommand = new RelayCommand(
            () =>
            {
                Report = ReportText();
                Show();
            },
            () => true);
        _saveReport = new RelayCommand(Save, () => Report is not null);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The parts that others made, and the full text of their licences.</summary>
    public static string Licences { get; } = ReadLicences();

    public string VersionText { get; }

    public ICommand ReportCommand { get; }

    /// <summary>The report as it will be saved, once the user asked for it. It has no names in it.</summary>
    public string? Report { get; private set; }

    public bool HasReport => Report is not null;

    public ICommand SaveCommand => _saveReport;

    public string? Problem { get; private set; }

    private static string ReadLicences()
    {
        using var reader = new StreamReader(typeof(AboutViewModel).Assembly.GetManifestResourceStream("Licences.txt")!);
        return reader.ReadToEnd();
    }

    private static string YesNo(bool value) => value ? Texts.ReportOn : Texts.ReportOff;

    private static string OutcomeOf(RunOutcome outcome) => outcome switch
    {
        RunOutcome.Complete => Texts.ReportComplete,
        RunOutcome.CompleteWithSkips => Texts.ReportSkips,
        RunOutcome.Stopped => Texts.ReportStopped,
        RunOutcome.Held => Texts.ReportHeld,
        _ => Texts.ReportFailed,
    };

    private void Save()
    {
        Problem = null;
        try
        {
            _save(Report!);
        }
        catch (Exception)
        {
            Problem = Texts.ReportNotSaved.Text;
        }

        Show();
    }

    private string ReportText()
    {
        var lines = new List<string>
        {
            Texts.Format(Texts.ReportHead, At(_time.GetUtcNow().UtcDateTime)),
            Texts.Format(Texts.ReportSystem, _version, _system, Environment.Version),
        };
        try
        {
            lines.AddRange([.. TaskLines(_store)]);
        }
        catch (Exception)
        {
            lines.Add(Texts.ReportNoStore);
        }

        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    private IEnumerable<string> TaskLines(IStore store)
    {
        var settings = store.GetSettings();
        yield return Texts.Format(
            Texts.ReportSettings, settings.KeepDays, YesNo(settings.LeaveOut.Temporary), settings.LeaveOut.Names.Count,
            YesNo(settings.IsEasyOnBattery));
        var places = store.GetPlaces().ToDictionary(p => p.Id, p => p.Kind);
        yield return Texts.Format(Texts.ReportCounts, places.Count, store.GetDrives().Count, store.GetQuestions().Count);
        foreach (var (task, number) in store.GetTasks().Select((t, i) => (t, i + 1)))
        {
            yield return "";
            yield return Texts.Format(
                Texts.ReportTask, number, TaskTexts.PurposeOf(task.Purpose), TaskTimes.NameOf(task), task.KeepDays, YesNo(task.Paused));
            yield return Texts.Format(Texts.ReportFrom, KindOf(task.SourceId));
            foreach (var link in task.Links)
            {
                yield return Texts.Format(
                    Texts.ReportTo, KindOf(link.DestinationId), YesNo(link.Matched),
                    link.LastSuccessUtc is { } success ? At(success) : Texts.ReportNever);
                if (store.GetLastRun(link.Id) is { } run)
                {
                    yield return Texts.Format(
                        Texts.ReportRun, At(run.StartedUtc), OutcomeOf(run.Outcome), run.Copied, run.Replaced,
                        run.Skipped?.ToString(CultureInfo.CurrentCulture) ?? Texts.ReportGone);
                }
            }
        }

        string KindOf(Guid place) => !places.TryGetValue(place, out var kind) ? Texts.ReportGone : kind switch
        {
            PlaceKind.Network => Texts.ReportNetwork,
            PlaceKind.Drive => Texts.ReportDrive,
            _ => Texts.ReportComputer,
        };
    }

    private string At(DateTime utc) => Texts.Format(Texts.TaskOn, TimeZoneInfo.ConvertTimeFromUtc(utc, _time.LocalTimeZone));

    private void Show()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _saveReport.RaiseCanExecuteChanged();
    }
}
