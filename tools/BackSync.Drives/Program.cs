using System.Globalization;
using BackSync.Windows;

// Lists what Windows reports about each disk with a letter, to see what a USB case passes on (R-PLC-002, A-WIN-1.P1).
// It only reads, and needs no administrator rights.
Console.WriteLine($"BackSync drives, {DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}, {Environment.OSVersion}");
Console.WriteLine("This list holds the serial numbers of your drives. Shorten them before you show it to others.");
foreach (var letter in WindowsPartitions.Inspect())
{
    var partition = letter.Partition;
    Console.WriteLine();
    Print("Letter", letter.Root);
    Print("Partition name", partition?.Name);
    Print("Partition serial", partition?.Serial);
    Print("Hardware serial", partition is null ? null : partition.HardwareSerial ?? "not reported");
    Print("Model", partition is null ? null : partition.Model ?? "not reported");
    Print("Format", partition?.Format);
    Print("Size", partition is null ? null : partition.Size.ToString("N0", CultureInfo.InvariantCulture) + " bytes");
    Print("Bus", letter.Bus is { } bus ? $"{bus} ({BusName(bus)})" : "not reported");
    Print("Can be unplugged", letter.IsHotplug ? "yes" : "no");
    Print("External for BackSync", letter.IsExternal ? "yes" : "no");
    Print("Error", letter.Error);
}

static void Print(string label, string? value)
{
    if (value is not null)
    {
        Console.WriteLine($"  {label,-22} {(value.Length == 0 ? "(empty)" : value)}");
    }
}

static string BusName(int bus) => bus switch
{
    3 => "ATA",
    4 => "FireWire",
    7 => "USB",
    8 => "RAID",
    10 => "SAS",
    11 => "SATA",
    12 => "SD card",
    13 => "memory card",
    17 => "NVMe",
    _ => "other",
};
