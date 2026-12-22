using System.Net.NetworkInformation;

namespace BlazingStory.E2E.Test.Shared;

/// <summary>
/// Provides methods to work with TCP network operations.
/// </summary>
public static class TcpNetwork
{
    /// <summary>
    /// Gets a free TCP port number.
    /// </summary>
    /// <returns>A free TCP port number.</returns>
    public static int GetAvailableTCPv4Port()
    {
        var usedPorts = GetUsedTcpPorts();
        return EnumCandidatePorts().First(port => !usedPorts.Contains(port));
    }

    /// <summary>
    /// Gets the TCP ports that are used by connections or listeners.
    /// </summary>
    /// <returns>A set of used TCP port numbers.</returns>
    private static HashSet<int> GetUsedTcpPorts()
    {
        var properties = IPGlobalProperties.GetIPGlobalProperties();
        return [
            .. properties.GetActiveTcpConnections().Select(tcp => tcp.LocalEndPoint.Port),
            .. properties.GetActiveTcpListeners().Select(endPoint => endPoint.Port)];
    }

    private static int _portNumber = 6000;

    /// <summary>
    /// Enumerates candidate TCP port numbers.
    /// </summary>
    /// <returns>An enumerable of candidate TCP port numbers.</returns>
    private static IEnumerable<int> EnumCandidatePorts()
    {
        for (; ; ) { yield return Interlocked.Increment(ref _portNumber); }
    }
}
