using System.Security;
using BackSync.Core;
using Microsoft.Win32;

namespace BackSync.Windows;

/// <summary>What Windows starts for this user at sign-in, in the user's own part of the registry (A-WIN-1).</summary>
public sealed class RunEntry : IStartEntry
{
    private const string Name = "BackSync";
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";

    // Here the settings of Windows and the Task Manager note what the user has switched off. It is only read.
    private const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    public string? Command => Read(Run) as string;

    public byte[]? Switch => Read(Approved) as byte[];

    public void Write(string command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Run);
        key.SetValue(Name, command, RegistryValueKind.String);
    }

    public void Delete()
    {
        using var key = Registry.CurrentUser.OpenSubKey(Run, writable: true);
        key?.DeleteValue(Name, throwOnMissingValue: false);
    }

    private static object? Read(string path)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(path);
            return key?.GetValue(Name);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            return null; // what cannot be read starts nothing that BackSync knows of
        }
    }
}
