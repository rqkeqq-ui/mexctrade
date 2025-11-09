namespace MexcTradingBot.Core;

using System;
using MexcTradingBot.Services;

public class CommandParser
{
    private readonly Logger _logger;

    public CommandParser(Logger logger)
    {
        _logger = logger;
    }

    public ParsedCommand? Parse(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var parts = input.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
        {
            return null;
        }

        var command = parts[0].ToLower();

        return command switch
        {
            "l" => ParseLongCommand(parts),
            "s" => ParseShortCommand(parts),
            "c" => ParseCloseCommand(parts),
            "help" => new ParsedCommand { Type = CommandType.Help },
            "balance" => new ParsedCommand { Type = CommandType.Balance },
            "positions" => new ParsedCommand { Type = CommandType.Positions },
            "exit" => new ParsedCommand { Type = CommandType.Exit },
            "debug" => ParseDebugCommand(parts),
            _ => null
        };
    }

    private ParsedCommand? ParseLongCommand(string[] parts)
    {
        if (parts.Length != 4)
        {
            _logger.Error("❌ Invalid syntax. Usage: l <Ticker> <Size> <Leverage>");
            return null;
        }

        return new ParsedCommand
        {
            Type = CommandType.OpenLong,
            Ticker = NormalizeTicker(parts[1]),
            Size = ParseDecimal(parts[2]),
            Leverage = ParseDecimal(parts[3])
        };
    }

    private ParsedCommand? ParseShortCommand(string[] parts)
    {
        if (parts.Length != 4)
        {
            _logger.Error("❌ Invalid syntax. Usage: s <Ticker> <Size> <Leverage>");
            return null;
        }

        return new ParsedCommand
        {
            Type = CommandType.OpenShort,
            Ticker = NormalizeTicker(parts[1]),
            Size = ParseDecimal(parts[2]),
            Leverage = ParseDecimal(parts[3])
        };
    }

    private ParsedCommand? ParseCloseCommand(string[] parts)
    {
        if (parts.Length != 2)
        {
            _logger.Error("❌ Invalid syntax. Usage: c <Ticker>");
            return null;
        }

        return new ParsedCommand
        {
            Type = CommandType.ClosePosition,
            Ticker = NormalizeTicker(parts[1])
        };
    }

    private ParsedCommand? ParseDebugCommand(string[] parts)
    {
        if (parts.Length != 2)
        {
            _logger.Error("❌ Invalid syntax. Usage: debug <on/off>");
            return null;
        }

        return new ParsedCommand
        {
            Type = CommandType.Debug,
            DebugMode = parts[1].ToLower() == "on"
        };
    }

    private string NormalizeTicker(string ticker)
    {
        // Convert "doge" to "DOGE_USDT", "BTC" to "BTC_USDT", etc.
        var normalized = ticker.ToUpper();

        if (!normalized.Contains("_"))
        {
            normalized += "_USDT";
        }

        return normalized;
    }

    private decimal ParseDecimal(string value)
    {
        if (decimal.TryParse(value, out var result))
        {
            return result;
        }

        throw new ArgumentException($"Invalid number: {value}");
    }
}

public enum CommandType
{
    OpenLong,
    OpenShort,
    ClosePosition,
    Balance,
    Positions,
    Help,
    Exit,
    Debug
}

public class ParsedCommand
{
    public CommandType Type { get; set; }
    public string Ticker { get; set; } = string.Empty;
    public decimal Size { get; set; }
    public decimal Leverage { get; set; }
    public bool DebugMode { get; set; }
}
