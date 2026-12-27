namespace BackSync.Core.Tests;

/// <summary>Windows, as an installation sees it.</summary>
internal sealed class FakeHost : IProgramHost
{
    public List<string> Said { get; } = [];

    public bool IsRunning { get; set; }

    public bool IsRegistered { get; set; }

    /// <summary>False for a BackSync that is asked to end and does not.</summary>
    public bool Ends { get; set; } = true;

    /// <summary>What is looked at in the moment in which it is asked to end.</summary>
    public Action? WhenAsked { get; set; }

    public Exception? RegisterFails { get; set; }

    public void AskToEnd()
    {
        Said.Add("end");
        WhenAsked?.Invoke();
        IsRunning = !Ends;
    }

    public void Start(string program, bool inTray)
    {
        Said.Add($"start {Path.GetFileName(Path.GetDirectoryName(program))} {(inTray ? "tray" : "open")}, {File.ReadAllText(program)}");
        IsRunning = true;
    }

    public void Register(string program, Version version, long bytes)
    {
        if (RegisterFails is not null)
        {
            var error = RegisterFails;
            RegisterFails = null;
            throw error;
        }

        Said.Add($"register {version}");
        IsRegistered = true;
    }

    public void Unregister()
    {
        Said.Add("unregister");
        IsRegistered = false;
    }

    public void DeleteLater(string folder, ProgramList files) => Said.Add($"delete {Path.GetFileName(folder)}, {files.Files.Count}");
}
