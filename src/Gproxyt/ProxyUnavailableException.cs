using Gproxyt.Core;

namespace Gproxyt;

internal sealed class ProxyUnavailableException(ProxyEndpoint proxy, Exception cause) : Exception("Proxy connection failed", cause)
{
    public ProxyEndpoint Proxy { get; } = proxy;
}
