using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BackSync.Core;

/// <summary>Why a copy of the settings cannot be loaded.</summary>
public enum SettingsProblem
{
    /// <summary>It cannot be read, or says something that no BackSync writes.</summary>
    Damaged,

    /// <summary>A newer BackSync wrote it.</summary>
    Newer,
}

internal sealed record CopiedRules(bool Temporary, IReadOnlyList<string> Names);

internal sealed record CopiedDrive(Guid Id, string Name, string Serial, bool OffSite);

internal sealed record CopiedPlace(Guid Id, string Name, PlaceKind Kind, string Location, Guid? DriveId);

internal sealed record CopiedLink(Guid Id, Guid PlaceId, int RemindDays);

internal sealed record CopiedTask(
    Guid Id, string Name, TaskPurpose Purpose, TaskMode Mode, RepeatEvery? Repeat, int KeepDays, Guid SourceId,
    IReadOnlyList<CopiedLink> Destinations);

/// <summary>
/// The tasks and places of one computer, as they are written to its backup drives (R-DAT-001.C4). It says nothing about
/// files, runs or sign-ins. What is read is not trusted: whoever has the drive can have changed it, so
/// <see cref="Read"/> returns only a copy in which everything makes sense.
/// </summary>
internal sealed record CopiedSettings(
    int Format, Guid ComputerId, string Computer, DateTime WrittenUtc, int KeepDays, CopiedRules LeaveOut,
    IReadOnlyList<CopiedDrive> Drives, IReadOnlyList<CopiedPlace> Places, IReadOnlyList<CopiedTask> Tasks)
{
    /// <summary>No copy is larger, by far.</summary>
    public const int Largest = 5 * 1024 * 1024;

    private const int CurrentFormat = 1;
    private const int MostTasks = 1000;
    private const int MostPlaces = 5000;
    private const int MostLinks = 100;
    private const int MostDays = 3650;
    private const int LongestName = 255;
    private const int LongestPath = 4096;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        // It is a file and no web page, and names are easier to read as they are.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public static CopiedSettings Of(IStore store, Guid computerId, string computer, DateTime nowUtc)
    {
        var settings = store.GetSettings();
        var tasks = store.GetTasks();
        var used = tasks.SelectMany(t => t.Links.Select(l => l.DestinationId).Prepend(t.SourceId)).ToHashSet();
        var places = store.GetPlaces().Where(p => used.Contains(p.Id)).OrderBy(p => p.Id).ToList();
        var drives = places.Select(p => p.DriveId).ToHashSet();
        return new CopiedSettings(
            CurrentFormat, computerId, computer, nowUtc, settings.KeepDays,
            new CopiedRules(settings.LeaveOut.Temporary, settings.LeaveOut.Names),
            [.. store.GetDrives().Where(d => drives.Contains(d.Id)).OrderBy(d => d.Id)
                .Select(d => new CopiedDrive(d.Id, d.Name, d.PartitionSerial, d.OffSite))],
            [.. places.Select(p => new CopiedPlace(p.Id, p.Name, p.Kind, p.Location, p.DriveId))],
            [.. tasks.OrderBy(t => t.Id).Select(t => new CopiedTask(
                t.Id, t.Name, t.Purpose, t.Mode, t.Repeat, t.KeepDays, t.SourceId,
                [.. t.Links.Select(l => new CopiedLink(l.Id, l.DestinationId, l.RemindDays))]))]);
    }

    public string Write() => JsonSerializer.Serialize(this, Json);

    /// <summary>What it says apart from when it was written.</summary>
    public string Content() => (this with { WrittenUtc = default }).Write();

    /// <summary>Reads a copy, or says why it cannot be used. Nothing of a copy with one mistake is used.</summary>
    public static (CopiedSettings? Copy, SettingsProblem? Problem) Read(string text)
    {
        try
        {
            using (var document = JsonDocument.Parse(text))
            {
                // Of a newer one nothing but this can be expected to be as it is here.
                if (document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("format", out var format)
                    && format.ValueKind == JsonValueKind.Number && format.TryGetInt32(out var number) && number > CurrentFormat)
                {
                    return (null, SettingsProblem.Newer);
                }
            }

            return JsonSerializer.Deserialize<CopiedSettings>(text, Json) is { } copy && copy.MakesSense()
                ? (copy with { WrittenUtc = DateTime.SpecifyKind(copy.WrittenUtc.ToUniversalTime(), DateTimeKind.Utc) }, null)
                : (null, SettingsProblem.Damaged);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or NotSupportedException or ArgumentException)
        {
            return (null, SettingsProblem.Damaged);
        }
    }

    private bool MakesSense()
    {
        if (Format != CurrentFormat || ComputerId == Guid.Empty || !IsName(Computer) || KeepDays is < 0 or > MostDays
            || LeaveOut.Names.Count > LeaveOutRules.MostNames || LeaveOut.Names.Any(n => n is null || LeaveOutRules.ProblemOf(n) is not null)
            || Drives.Count > MostPlaces || Places.Count > MostPlaces || Tasks.Count > MostTasks
            || Drives.Any(d => d is null) || Places.Any(p => p is null) || Tasks.Any(t => t is null || t.Destinations.Any(d => d is null)))
        {
            return false;
        }

        var drives = Drives.Select(d => d.Id).ToHashSet();
        var places = Places.Select(p => p.Id).ToHashSet();
        var links = Tasks.SelectMany(t => t.Destinations).ToList();
        return drives.Count == Drives.Count && places.Count == Places.Count
            && Tasks.Select(t => t.Id).Distinct().Count() == Tasks.Count && links.Select(l => l.Id).Distinct().Count() == links.Count
            && !drives.Contains(Guid.Empty) && !places.Contains(Guid.Empty) && links.TrueForAll(l => l.Id != Guid.Empty)
            && Drives.All(d => IsName(d.Name) && d.Serial.Length is > 0 and <= 64 && !HasControl(d.Serial))
            && Places.All(p => IsName(p.Name) && (p.Kind == PlaceKind.Drive) == p.DriveId.HasValue
                && (p.DriveId is not { } drive || drives.Contains(drive)) && IsLocation(p.Kind, p.Location))
            && Tasks.All(t => MakesSense(t, places));
    }

    private static bool MakesSense(CopiedTask task, HashSet<Guid> places) =>
        task.Id != Guid.Empty && IsName(task.Name) && task.KeepDays is >= 0 and <= MostDays && places.Contains(task.SourceId)
        && (task.Purpose == TaskPurpose.Checkpoint
            ? (task.Mode == TaskMode.Automatic) == task.Repeat.HasValue
            : task.Repeat is null)
        && task.Destinations.Count is > 0 and <= MostLinks
        && task.Destinations.All(l => places.Contains(l.PlaceId) && l.PlaceId != task.SourceId && l.RemindDays is >= 0 and <= MostDays)
        && task.Destinations.Select(l => l.PlaceId).Distinct().Count() == task.Destinations.Count;

    /// <summary>Whether the location has the form that places of the kind have, and leads nowhere else than it says.</summary>
    private static bool IsLocation(PlaceKind kind, string location)
    {
        if (location.Length > LongestPath || HasControl(location))
        {
            return false;
        }

        var below = kind switch
        {
            PlaceKind.Drive => location,
            PlaceKind.Network => NetworkPath.ShareOf(location) is not null ? location[2..] : null,
            _ => location switch
            {
                [>= 'A' and <= 'Z' or >= 'a' and <= 'z', ':', '\\', ..] => location[3..],
                ['/', not '/', ..] => location[1..],
                _ => null,
            },
        };
        return below is not null && (below.Length == 0
            ? kind != PlaceKind.Network
            : below.Split('\\', '/').All(name => name is not ("" or "." or "..") && !name.Contains(':', StringComparison.Ordinal))
                && !LeaveOutRules.IsAlways(below.Replace('\\', '/')));
    }

    private static bool IsName(string name) => !string.IsNullOrWhiteSpace(name) && name.Length <= LongestName && !HasControl(name);

    private static bool HasControl(string text) => text.EnumerateRunes().Any(r => Rune.IsControl(r) || r == Rune.ReplacementChar
        // They turn the text around, so that a path reads like another one.
        || r.Value is (>= 0x202A and <= 0x202E) or (>= 0x2066 and <= 0x2069));
}
