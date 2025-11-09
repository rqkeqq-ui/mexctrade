namespace MexcTradingBot.Integration;

using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using MexcTradingBot.Services;

public class ProxyValidator
{
    private readonly Logger _logger;
    private readonly string _proxyUrl;
    private readonly int _retrySeconds = 10;
    private WebProxy? _proxy;

    public ProxyValidator(Logger logger, string proxyUrl)
    {
        _logger = logger;
        _proxyUrl = proxyUrl;
    }

    public async Task<bool> ValidateProxyAsync()
    {
        _logger.Info("🔐 Kill Switch: Validating proxy connection...");

        // Try to connect for 10 seconds with retries
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        int retryCount = 0;

        while (stopwatch.ElapsedMilliseconds < _retrySeconds * 1000)
        {
            try
            {
                retryCount++;
                _logger.Debug($"Proxy validation attempt {retryCount}...");

                // Parse proxy URL
                _proxy = ParseProxyUrl(_proxyUrl);

                // Test proxy connectivity
                if (await TestProxyConnectionAsync())
                {
                    _logger.Success("✅ Kill Switch: Proxy connection validated successfully!");
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.Debug($"Proxy validation failed (attempt {retryCount}): {ex.Message}");
            }

            // Wait before retry
            await Task.Delay(500);
        }

        _logger.Critical("🚨 Kill Switch: Proxy connection failed after 10 seconds! Application cannot proceed.");
        throw new Exception("Proxy validation failed - Kill Switch activated");
    }

    public HttpClientHandler GetProxyHandler()
    {
        if (_proxy == null)
        {
            _logger.Critical("🚨 Kill Switch: Proxy not initialized!");
            throw new InvalidOperationException("Proxy not validated");
        }

        var handler = new HttpClientHandler
        {
            Proxy = _proxy,
            UseProxy = true
        };

        // Bypass proxy for localhost (Node.js server)
        _proxy.BypassProxyOnLocal = true;

        return handler;
    }

    private WebProxy ParseProxyUrl(string proxyUrl)
    {
        try
        {
            // Format: http://user:password@proxy.com:port
            var uri = new Uri(proxyUrl);

            var proxy = new WebProxy(new Uri($"{uri.Scheme}://{uri.Host}:{uri.Port}"))
            {
                BypassProxyOnLocal = false,
                UseDefaultCredentials = false
            };

            // Add credentials if provided
            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                var credentials = uri.UserInfo.Split(':');
                if (credentials.Length == 2)
                {
                    proxy.Credentials = new NetworkCredential(credentials[0], credentials[1]);
                    _logger.Debug($"Proxy credentials set for user: {credentials[0]}");
                }
            }

            return proxy;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Invalid proxy URL format: {proxyUrl}", ex);
        }
    }

    private async Task<bool> TestProxyConnectionAsync()
    {
        try
        {
            using (var handler = new HttpClientHandler { Proxy = _proxy, UseProxy = true })
            using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(5) })
            {
                // Test with a lightweight request to MEXC API
                var response = await client.GetAsync("https://futures.mexc.com/api/v1/contract/detail?symbol=BTC_USDT");

                if (response.IsSuccessStatusCode)
                {
                    _logger.Debug("✅ Proxy connection test successful");
                    return true;
                }
                else
                {
                    _logger.Debug($"⚠️ Proxy returned status code: {response.StatusCode}");
                    return false;
                }
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.Debug($"Proxy connection test failed: {ex.Message}");
            return false;
        }
        catch (TaskCanceledException)
        {
            _logger.Debug("Proxy connection test timed out");
            return false;
        }
        catch (Exception ex)
        {
            _logger.Debug($"Proxy connection test error: {ex.GetType().Name} - {ex.Message}");
            return false;
        }
    }

    public async Task EnsureProxyConnectionAsync()
    {
        _logger.Debug("Checking proxy connection before command execution...");

        try
        {
            if (!await TestProxyConnectionAsync())
            {
                _logger.Critical("🚨 Kill Switch: Lost proxy connection! Direct connection is blocked.");
                throw new Exception("Proxy connection lost - Kill Switch activated");
            }
        }
        catch (Exception ex)
        {
            _logger.Critical($"🚨 Kill Switch: {ex.Message}");
            throw;
        }
    }
}
