using System.Buffers.Binary;
using System.Text;
using BackSync.Windows;

namespace BackSync.Core.Tests;

/// <summary>Reads made-up answers in the layout that Windows documents for STORAGE_DEVICE_DESCRIPTOR.</summary>
public class StorageDescriptorTests
{
    [Fact]
    public void ModelSerialNumberAndBusAreRead() =>
        Assert.Equal(
            new StorageDescriptor("WD Elements 25A3", "WX12A345", 7),
            StorageDescriptor.Read(Answer("WD      ", "Elements 25A3   ", "  WX12A345 ", 7)));

    /// <summary>A number that is not one must not confirm a drive (R-PLC-002.C6).</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    [InlineData("000000000000")]
    [InlineData("\u0001\u0002")]
    public void ASerialNumberThatIsNoneIsNotReported(string? serial) =>
        Assert.Null(StorageDescriptor.Read(Answer(null, "Disk", serial, 7))!.SerialNumber);

    [Fact]
    public void AnAnswerThatIsTooShortIsNoAnswer()
    {
        Assert.Null(StorageDescriptor.Read(new byte[20]));

        var cut = Answer("V", "P", "S", 7);
        BinaryPrimitives.WriteUInt32LittleEndian(cut.AsSpan(24), 5000);
        Assert.Equal(new StorageDescriptor("V P", null, 7), StorageDescriptor.Read(cut));
        Assert.Null(StorageDescriptor.Read(Answer(null, null, null, 7))!.Model);
    }

    private static byte[] Answer(string? vendor, string? product, string? serial, int bus)
    {
        var answer = new byte[256];
        BinaryPrimitives.WriteInt32LittleEndian(answer.AsSpan(28), bus);
        var end = 40;
        foreach (var (field, text) in new[] { (12, vendor), (16, product), (24, serial) })
        {
            if (text is not null)
            {
                BinaryPrimitives.WriteInt32LittleEndian(answer.AsSpan(field), end);
                end += Encoding.ASCII.GetBytes(text, answer.AsSpan(end)) + 1;
            }
        }

        return answer;
    }
}
