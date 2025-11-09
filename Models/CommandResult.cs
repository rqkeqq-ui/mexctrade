namespace MexcTradingBot.Models;

public class CommandResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public object? Data { get; set; }
    public string? ErrorDetails { get; set; }
}
