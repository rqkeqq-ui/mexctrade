namespace MexcTradingBot.Services;

using System;
using System.IO;

public class Logger
{
    private readonly bool _debugMode;
    private readonly string _logFile;

    public Logger(bool debugMode = false)
    {
        _debugMode = debugMode;
        _logFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", $"trading_{DateTime.Now:yyyy-MM-dd}.log");

        // Create logs directory if it doesn't exist
        var logsDir = Path.GetDirectoryName(_logFile);
        if (!Directory.Exists(logsDir))
        {
            Directory.CreateDirectory(logsDir!);
        }
    }

    public void Info(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        var formatted = $"[{timestamp}] ✅ INFO: {message}";
        Console.WriteLine(formatted);
        WriteToLog(formatted);
    }

    public void Error(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        var formatted = $"[{timestamp}] ❌ ERROR: {message}";
        Console.WriteLine(formatted);
        WriteToLog(formatted);
    }

    public void Warning(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        var formatted = $"[{timestamp}] ⚠️ WARNING: {message}";
        Console.WriteLine(formatted);
        WriteToLog(formatted);
    }

    public void Debug(string message)
    {
        if (!_debugMode) return;

        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        var formatted = $"[{timestamp}] 🔍 DEBUG: {message}";
        Console.WriteLine(formatted);
        WriteToLog(formatted);
    }

    public void Success(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        var formatted = $"[{timestamp}] 🎉 SUCCESS: {message}";
        Console.WriteLine(formatted);
        WriteToLog(formatted);
    }

    public void Critical(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        var formatted = $"[{timestamp}] 🚨 CRITICAL: {message}";
        Console.WriteLine(formatted);
        WriteToLog(formatted);
    }

    private void WriteToLog(string message)
    {
        try
        {
            File.AppendAllText(_logFile, message + Environment.NewLine);
        }
        catch
        {
            // Ignore logging errors
        }
    }
}
