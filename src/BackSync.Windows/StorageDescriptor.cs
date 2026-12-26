using System.Buffers.Binary;
using System.Text;

namespace BackSync.Windows;

/// <summary>What a storage device says about itself: STORAGE_DEVICE_DESCRIPTOR of the Windows API.</summary>
/// <param name="SerialNumber">Null when the device or its USB case reports none.</param>
/// <param name="Bus">A STORAGE_BUS_TYPE.</param>
public sealed record StorageDescriptor(string? Model, string? SerialNumber, int Bus)
{
    private const int VendorField = 12;
    private const int ProductField = 16;
    private const int SerialField = 24;
    private const int BusField = 28;
    private const int HeaderSize = 36;

    /// <summary>Reads the answer of Windows, or returns null when it is too short to be one.</summary>
    public static StorageDescriptor? Read(ReadOnlySpan<byte> answer)
    {
        if (answer.Length < HeaderSize)
        {
            return null;
        }

        var model = $"{Text(answer, VendorField)} {Text(answer, ProductField)}".Trim();
        var serial = Text(answer, SerialField);
        return new StorageDescriptor(
            model.Length == 0 ? null : model,
            serial.All(c => c is '0' or ' ') || serial.Any(char.IsControl) ? null : serial,
            BinaryPrimitives.ReadInt32LittleEndian(answer[BusField..]));
    }

    /// <summary>The text whose distance from the start is in the field; empty when there is none.</summary>
    private static string Text(ReadOnlySpan<byte> answer, int field)
    {
        var start = BinaryPrimitives.ReadUInt32LittleEndian(answer[field..]);
        if (start < HeaderSize || start >= answer.Length)
        {
            return "";
        }

        var text = answer[(int)start..];
        var end = text.IndexOf((byte)0);
        return Encoding.ASCII.GetString(end < 0 ? text : text[..end]).Trim(' ');
    }
}
