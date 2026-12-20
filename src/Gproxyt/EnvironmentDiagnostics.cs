using System.Net.Sockets;
using Gproxyt.Core;
using Microsoft.Win32;

namespace Gproxyt;

internal sealed record DiagnosticSnapshot(
    bool SystemProxyEnabled,
    bool ProxyReachable,
    ChatGptInstallation? Installation,
    string? Error);

internal sealed class EnvironmentDiagnostics(IChatGptInstallationLocator installationLocator, IApplicationLog log)
{
    public async Task<DiagnosticSnapshot> InspectAsync(ProxyEndpoint proxy)
    {
        ChatGptInstallation? installation = null;
        string? error = null;
        try
        {
            installation = installationLocator.Locate();
        }
        catch (Exception exception)
        {
            log.Error(exception, "installation_diagnostics_failed");
            error = exception.Message;
        }

        try
        {
            await EnsureProxyReachableAsync(proxy);
            return new DiagnosticSnapshot(IsSystemProxyEnabled(), true, installation, error);
        }
        catch (ProxyUnavailableException exception)
        {
            log.Error(exception, "proxy_diagnostics_failed");
            return new DiagnosticSnapshot(IsSystemProxyEnabled(), false, installation, error);
        }
    }

    public async Task EnsureProxyReachableAsync(ProxyEndpoint proxy)
    {
        var uri = new Uri(proxy.Value);
        using var client = new TcpClient();
        try
        {
            await client.ConnectAsync(uri.Host, uri.Port).WaitAsync(TimeSpan.FromSeconds(2));
        }
        catch (Exception exception)
        {
            throw new ProxyUnavailableException(proxy, exception);
        }
    }

    private static bool IsSystemProxyEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings");
        return key?.GetValue("ProxyEnable") is int value && value != 0;
    }
}
