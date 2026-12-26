using System.Net;
using System.Net.Sockets;

namespace BackSync.Core.Tests;

/// <summary>R-PLC-003.C3 and C6: the connection attempt, and what the errors of Windows mean.</summary>
public sealed class NetworkTests
{
    [Fact]
    public void AComputerThatAcceptsAConnectionAnswers()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Assert.True(new NetworkProbe(port).Answers("127.0.0.1"));

        listener.Stop();
        Assert.False(new NetworkProbe(port).Answers("127.0.0.1"));
    }

    [Theory]
    [InlineData(@"\\nas\backup", "nas")]
    [InlineData(@"\\192.168.1.20\a\b", "192.168.1.20")]
    [InlineData(@"\\nas", "nas")]
    [InlineData(@"\\nas@SSL\dav", null)]
    [InlineData(@"\\?\C:\a", null)]
    [InlineData(@"\\.\E:", null)]
    [InlineData(@"\\", null)]
    [InlineData(@"N:\a", null)]
    public void TheComputerIsReadFromTheAddress(string path, string? host) => Assert.Equal(host, NetworkPath.HostOf(path));

    [Theory]
    [InlineData(@"\\nas\backup\a\b", @"\\nas\backup")]
    [InlineData(@"\\nas\backup", @"\\nas\backup")]
    [InlineData(@"N:\a", null)]
    [InlineData(@"\\nas", null)]
    public void TheShareIsReadFromTheAddress(string path, string? share) => Assert.Equal(share, NetworkPath.ShareOf(path));

    [Theory]
    [InlineData(1326, PlaceState.SignInNeeded)] // ERROR_LOGON_FAILURE
    [InlineData(86, PlaceState.SignInNeeded)] // ERROR_INVALID_PASSWORD
    [InlineData(5, PlaceState.SignInNeeded)] // ERROR_ACCESS_DENIED
    [InlineData(1272, PlaceState.Blocked)] // ERROR_SMB_GUEST_LOGON_BLOCKED
    [InlineData(384, PlaceState.Blocked)] // ERROR_SMB1_NOT_AVAILABLE
    [InlineData(53, PlaceState.Away)] // ERROR_BAD_NETPATH
    [InlineData(67, PlaceState.Away)] // ERROR_BAD_NET_NAME
    public void TheErrorTellsWhyTheNasRefuses(int error, PlaceState state)
    {
        var raised = new IOException("", unchecked((int)0x80070000) | error);
        Assert.Equal(state, AccessErrors.StateOf(raised, isNetwork: true));
        Assert.Equal(PlaceState.Away, AccessErrors.StateOf(raised, isNetwork: false));
    }

    [Fact]
    public void AccessDeniedOnTheNasIsARefusedSignIn() =>
        Assert.Equal(PlaceState.SignInNeeded, AccessErrors.StateOf(new UnauthorizedAccessException(), isNetwork: true));
}
