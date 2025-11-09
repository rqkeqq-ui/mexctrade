namespace MexcTradingBot.Services;

using System;
using System.IO;
using DotNetEnv;

public class ConfigManager
{
    private readonly Logger _logger;

    public string AuthToken { get; private set; } = string.Empty;
    public string ApiKey { get; private set; } = string.Empty;
    public string ApiSecret { get; private set; } = string.Empty;
    public string ProxyUrl { get; private set; } = string.Empty;
    public bool DebugMode { get; private set; }
    public int NodeServerPort { get; private set; } = 3000;

    public ConfigManager(Logger logger)
    {
        _logger = logger;
        LoadConfig();
    }

    private void LoadConfig()
    {
        try
        {
            // Load .env file
            var envPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".env");
            if (!File.Exists(envPath))
            {
                _logger.Critical("❌ .env file not found! Copy .env.example to .env and fill in your credentials");
                throw new FileNotFoundException("Missing .env file");
            }

            Env.Load(envPath);

            AuthToken = GetEnvVariable("AUTH_TOKEN", "");
            ApiKey = GetEnvVariable("API_KEY", "");
            ApiSecret = GetEnvVariable("API_SECRET", "");
            ProxyUrl = GetEnvVariable("PROXY_URL", "");
            DebugMode = GetEnvVariable("DEBUG", "false").ToLower() == "true";
            NodeServerPort = int.Parse(GetEnvVariable("NODE_SERVER_PORT", "3000"));

            // Validate required fields
            ValidateConfig();

            _logger.Info("✅ Configuration loaded successfully");
            if (DebugMode)
            {
                _logger.Debug($"Debug Mode: {DebugMode}");
                _logger.Debug($"Proxy URL: {ProxyUrl}");
                _logger.Debug($"Node Server Port: {NodeServerPort}");
            }
        }
        catch (Exception ex)
        {
            _logger.Critical($"Failed to load configuration: {ex.Message}");
            throw;
        }
    }

    private void ValidateConfig()
    {
        if (string.IsNullOrWhiteSpace(AuthToken) || AuthToken == "WEB_your_token_here")
        {
            throw new InvalidOperationException("AUTH_TOKEN is not configured in .env");
        }

        if (string.IsNullOrWhiteSpace(ApiKey) || ApiKey == "your_api_key_here")
        {
            throw new InvalidOperationException("API_KEY is not configured in .env");
        }

        if (string.IsNullOrWhiteSpace(ApiSecret) || ApiSecret == "your_api_secret_here")
        {
            throw new InvalidOperationException("API_SECRET is not configured in .env");
        }

        if (string.IsNullOrWhiteSpace(ProxyUrl) || ProxyUrl == "http://user:password@149.126.250.245:3005")
        {
            throw new InvalidOperationException("PROXY_URL is not configured in .env");
        }
    }

    private string GetEnvVariable(string key, string defaultValue)
    {
        return System.Environment.GetEnvironmentVariable(key) ?? defaultValue;
    }
}
