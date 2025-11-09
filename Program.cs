using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MexcTradingBot.Services;
using MexcTradingBot.Integration;
using MexcTradingBot.Core;
using MexcTradingBot.Models;

// ============================================
// MEXC Trading Bot - C# CLI Interface
// ============================================

try
{
    // Initialize logger
    var logger = new Logger(false); // Will be updated after config load
    logger.Info("🚀 MEXC Trading Bot Starting...");

    // Load configuration
    logger.Info("⚙️ Loading configuration from .env...");
    var config = new ConfigManager(logger);

    // Reinitialize logger with debug mode
    logger = new Logger(config.DebugMode);

    // Initialize proxy validator (Kill Switch)
    logger.Info("🔐 Initializing Kill Switch and proxy validation...");
    var proxyValidator = new ProxyValidator(logger, config.ProxyUrl);

    // Validate proxy connection (with 10-second retry)
    await proxyValidator.ValidateProxyAsync();

    // Initialize Node.js SDK wrapper
    logger.Info("🔌 Initializing Node.js SDK server wrapper...");
    var sdkWrapper = new NodeSdkWrapper(logger, proxyValidator, config.NodeServerPort);

    // Wait for Node.js server to be ready
    if (!await sdkWrapper.WaitForServerAsync())
    {
        logger.Critical("🚨 Failed to connect to Node.js SDK server. Make sure it's running:");
        logger.Critical("   cd node-server");
        logger.Critical("   npm install");
        logger.Critical("   npm start");
        return;
    }

    // Initialize validation service
    var validationService = new ValidationService(logger, sdkWrapper);

    // Initialize trading service
    var tradingService = new TradingService(logger, sdkWrapper, validationService);

    // Load current positions
    await tradingService.InitializeAsync();

    // Initialize command parser
    var commandParser = new CommandParser(logger);

    // Print welcome message
    PrintWelcome(logger);

    // Main CLI loop
    while (true)
    {
        Console.Write("\n> ");
        var input = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(input))
            continue;

        var command = commandParser.Parse(input);
        if (command == null)
        {
            logger.Warning("❓ Unknown command. Type 'help' for available commands");
            continue;
        }

        try
        {
            // Execute command
            var result = await ExecuteCommandAsync(command, tradingService, logger, proxyValidator);

            if (!result.Success)
            {
                logger.Error($"Command failed: {result.Message}");
                if (!string.IsNullOrEmpty(result.ErrorDetails))
                {
                    logger.Error($"Details: {result.ErrorDetails}");
                }
            }
        }
        catch (Exception ex)
        {
            logger.Critical($"Command execution error: {ex.Message}");
            if (logger.GetType().GetProperty("_debugMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(logger) is true)
            {
                logger.Debug(ex.StackTrace ?? "No stack trace");
            }
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine($"\n🚨 CRITICAL ERROR: {ex.Message}");
    Console.WriteLine($"Stack trace: {ex.StackTrace}");
    Environment.Exit(1);
}

// ============================================
// Helper Methods
// ============================================

void PrintWelcome(Logger logger)
{
    logger.Info("");
    logger.Info("╔═════════════════════════════════════════════════════════╗");
    logger.Info("║       MEXC Trading Bot - CLI Interface                  ║");
    logger.Info("║       Secured with Proxy & Kill Switch                  ║");
    logger.Info("╚═════════════════════════════════════════════════════════╝");
    logger.Info("");
    logger.Info("Type 'help' for available commands");
    logger.Info("");
}

async Task<CommandResult> ExecuteCommandAsync(
    ParsedCommand command,
    TradingService tradingService,
    Logger logger,
    ProxyValidator proxyValidator)
{
    try
    {
        // Ensure proxy connection before command execution
        await proxyValidator.EnsureProxyConnectionAsync();

        return command.Type switch
        {
            CommandType.OpenLong => await tradingService.OpenLongAsync(
                command.Ticker, command.Size, command.Leverage),

            CommandType.OpenShort => await tradingService.OpenShortAsync(
                command.Ticker, command.Size, command.Leverage),

            CommandType.ClosePosition => await tradingService.ClosePositionAsync(
                command.Ticker),

            CommandType.Balance => await tradingService.GetBalanceAsync(),

            CommandType.Positions => await tradingService.GetPositionsAsync(),

            CommandType.Help => PrintHelpAndReturn(logger),

            CommandType.Exit => ExitApplication(logger),

            CommandType.Debug => HandleDebugCommand(command, logger),

            _ => new CommandResult
            {
                Success = false,
                Message = "Unknown command"
            }
        };
    }
    catch (Exception ex)
    {
        logger.Error($"Command execution error: {ex.Message}");
        return new CommandResult
        {
            Success = false,
            Message = "Command execution failed",
            ErrorDetails = ex.Message
        };
    }
}

CommandResult PrintHelpAndReturn(Logger logger)
{
    logger.Info("");
    logger.Info("📖 Available Commands:");
    logger.Info("");
    logger.Info("TRADING COMMANDS:");
    logger.Info("  l <Ticker> <Size> <Leverage>  - Open LONG position");
    logger.Info("                                  Example: l DOGE 100 10");
    logger.Info("  s <Ticker> <Size> <Leverage>  - Open SHORT position");
    logger.Info("                                  Example: s BTC 0.001 20");
    logger.Info("  c <Ticker>                     - Close position");
    logger.Info("                                  Example: c ETH");
    logger.Info("");
    logger.Info("ACCOUNT COMMANDS:");
    logger.Info("  balance                        - Show USDT balance");
    logger.Info("  positions                      - Show open positions");
    logger.Info("");
    logger.Info("SYSTEM COMMANDS:");
    logger.Info("  debug <on/off>                 - Toggle debug mode");
    logger.Info("  help                           - Show this help");
    logger.Info("  exit                           - Exit application");
    logger.Info("");
    logger.Info("NOTES:");
    logger.Info("  • All commands use HTTP proxy (Kill Switch enabled)");
    logger.Info("  • Direct connections are blocked");
    logger.Info("  • Ticker symbols: BTC, ETH, DOGE, etc.");
    logger.Info("  • All positions use isolated margin");
    logger.Info("  • All orders are market orders (instant execution)");
    logger.Info("");

    return new CommandResult { Success = true, Message = "Help displayed" };
}

CommandResult ExitApplication(Logger logger)
{
    logger.Info("👋 Exiting MEXC Trading Bot...");
    logger.Info("Make sure to close your Node.js server: Ctrl+C in node-server terminal");
    Environment.Exit(0);
    return new CommandResult { Success = true };
}

CommandResult HandleDebugCommand(ParsedCommand command, Logger logger)
{
    logger.Info($"Debug mode toggled: {command.DebugMode}");
    return new CommandResult
    {
        Success = true,
        Message = $"Debug mode is now {(command.DebugMode ? "ON" : "OFF")}"
    };
}
