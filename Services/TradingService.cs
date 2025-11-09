namespace MexcTradingBot.Services;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MexcTradingBot.Core;
using MexcTradingBot.Integration;
using MexcTradingBot.Models;

public class TradingService
{
    private readonly Logger _logger;
    private readonly NodeSdkWrapper _sdk;
    private readonly ValidationService _validation;
    private readonly Dictionary<string, Position> _openPositions;

    public TradingService(Logger logger, NodeSdkWrapper sdk, ValidationService validation)
    {
        _logger = logger;
        _sdk = sdk;
        _validation = validation;
        _openPositions = new();
    }

    public async Task InitializeAsync()
    {
        _logger.Info("📊 Loading current open positions...");
        var positions = await _sdk.GetOpenPositionsAsync();
        foreach (var pos in positions)
        {
            _openPositions[pos.Symbol] = pos;
        }
        _logger.Info($"✅ Loaded {positions.Count} open positions");
    }

    public async Task<CommandResult> OpenLongAsync(string symbol, decimal size, decimal leverage)
    {
        _logger.Info($"📈 Opening LONG position: {symbol} {size} @ {leverage}x leverage");

        // Validate parameters
        var validation = await _validation.ValidateOrderParametersAsync(symbol, size, leverage);
        if (!validation.IsValid)
        {
            _logger.Error("❌ Validation failed:");
            _logger.Error(validation.GetErrorMessage());

            return new CommandResult
            {
                Success = false,
                Message = "Position validation failed",
                ErrorDetails = validation.GetErrorMessage()
            };
        }

        // Log validation details
        _logger.Info($"✅ Validation passed:");
        _logger.Info($"   Contract: {symbol}");
        _logger.Info($"   Size: {size} (min: {validation.ContractDetail!.MinVol}, max: {validation.ContractDetail.MaxVol})");
        _logger.Info($"   Leverage: {leverage}x (max: {validation.ContractDetail.MaxLeverage}x)");
        _logger.Info($"   Current Price: ${validation.CurrentPrice}");
        _logger.Info($"   Required Margin: {validation.RequiredMargin:F8} USDT");
        _logger.Info($"   Available Balance: {validation.AccountBalance!.AvailableBalance:F8} USDT");

        // Submit order
        var orderRequest = new SubmitOrderRequest
        {
            Symbol = symbol,
            Price = (decimal)validation.CurrentPrice,
            Vol = size,
            Side = 1, // Open long
            Type = 5, // Market order
            OpenType = 1, // Isolated margin
            Leverage = leverage
        };

        var result = await _sdk.SubmitOrderAsync(orderRequest);

        if (result.Success)
        {
            _logger.Success($"🎉 LONG position opened successfully!");
            _logger.Info($"   Order ID: {result.Data}");
        }
        else
        {
            _logger.Error($"❌ Failed to open LONG position: {result.ErrorDetails}");
        }

        return result;
    }

    public async Task<CommandResult> OpenShortAsync(string symbol, decimal size, decimal leverage)
    {
        _logger.Info($"📉 Opening SHORT position: {symbol} {size} @ {leverage}x leverage");

        // Validate parameters
        var validation = await _validation.ValidateOrderParametersAsync(symbol, size, leverage);
        if (!validation.IsValid)
        {
            _logger.Error("❌ Validation failed:");
            _logger.Error(validation.GetErrorMessage());

            return new CommandResult
            {
                Success = false,
                Message = "Position validation failed",
                ErrorDetails = validation.GetErrorMessage()
            };
        }

        // Log validation details
        _logger.Info($"✅ Validation passed:");
        _logger.Info($"   Contract: {symbol}");
        _logger.Info($"   Size: {size} (min: {validation.ContractDetail!.MinVol}, max: {validation.ContractDetail.MaxVol})");
        _logger.Info($"   Leverage: {leverage}x (max: {validation.ContractDetail.MaxLeverage}x)");
        _logger.Info($"   Current Price: ${validation.CurrentPrice}");
        _logger.Info($"   Required Margin: {validation.RequiredMargin:F8} USDT");
        _logger.Info($"   Available Balance: {validation.AccountBalance!.AvailableBalance:F8} USDT");

        // Submit order
        var orderRequest = new SubmitOrderRequest
        {
            Symbol = symbol,
            Price = (decimal)validation.CurrentPrice,
            Vol = size,
            Side = 3, // Open short
            Type = 5, // Market order
            OpenType = 1, // Isolated margin
            Leverage = leverage
        };

        var result = await _sdk.SubmitOrderAsync(orderRequest);

        if (result.Success)
        {
            _logger.Success($"🎉 SHORT position opened successfully!");
            _logger.Info($"   Order ID: {result.Data}");
        }
        else
        {
            _logger.Error($"❌ Failed to open SHORT position: {result.ErrorDetails}");
        }

        return result;
    }

    public async Task<CommandResult> ClosePositionAsync(string symbol)
    {
        _logger.Info($"🔒 Closing position for: {symbol}");

        // Validate that position exists
        var validation = await _validation.ValidateClosingOrderAsync(symbol);
        if (!validation.IsValid)
        {
            _logger.Error("❌ Validation failed:");
            _logger.Error(validation.GetErrorMessage());

            return new CommandResult
            {
                Success = false,
                Message = "Close position validation failed",
                ErrorDetails = validation.GetErrorMessage()
            };
        }

        var position = validation.ExistingPosition!;
        var side = position.PositionType == 1 ? 4 : 2; // 4 = close long, 2 = close short

        _logger.Info($"✅ Position found:");
        _logger.Info($"   Type: {(position.PositionType == 1 ? "LONG" : "SHORT")}");
        _logger.Info($"   Size: {position.HoldVol}");
        _logger.Info($"   Entry Price: ${position.HoldAvgPrice}");
        _logger.Info($"   Current Price: ${validation.CurrentPrice}");
        _logger.Info($"   PnL: {position.Realised}");
        _logger.Info($"   Liquidation Price: ${position.LiquidatePrice}");

        // Submit close order
        var orderRequest = new SubmitOrderRequest
        {
            Symbol = symbol,
            Price = (decimal)validation.CurrentPrice,
            Vol = position.HoldVol,
            Side = side,
            Type = 5, // Market order
            OpenType = 1, // Isolated margin
            Leverage = position.Leverage
        };

        var result = await _sdk.SubmitOrderAsync(orderRequest);

        if (result.Success)
        {
            _logger.Success($"🎉 Position closed successfully!");
            _logger.Info($"   Order ID: {result.Data}");

            if (_openPositions.ContainsKey(symbol))
            {
                _openPositions.Remove(symbol);
            }
        }
        else
        {
            _logger.Error($"❌ Failed to close position: {result.ErrorDetails}");
        }

        return result;
    }

    public async Task<CommandResult> GetBalanceAsync()
    {
        _logger.Info("💰 Fetching account balance...");

        try
        {
            var balance = await _sdk.GetAccountAssetAsync("USDT");
            if (balance == null)
            {
                return new CommandResult
                {
                    Success = false,
                    Message = "Failed to fetch balance"
                };
            }

            _logger.Success("✅ Account Balance:");
            _logger.Info($"   Available: {balance.AvailableBalance:F8} USDT");
            _logger.Info($"   Cash Balance: {balance.CashBalance:F8} USDT");
            _logger.Info($"   Frozen: {balance.FrozenBalance:F8} USDT");
            _logger.Info($"   Equity: {balance.Equity:F8} USDT");
            _logger.Info($"   Unrealized PnL: {balance.Unrealized:F8} USDT");

            return new CommandResult
            {
                Success = true,
                Message = "Balance fetched successfully",
                Data = balance
            };
        }
        catch (Exception ex)
        {
            _logger.Error($"Failed to get balance: {ex.Message}");
            return new CommandResult
            {
                Success = false,
                Message = "Failed to fetch balance",
                ErrorDetails = ex.Message
            };
        }
    }

    public async Task<CommandResult> GetPositionsAsync()
    {
        _logger.Info("📊 Fetching open positions...");

        try
        {
            var positions = await _sdk.GetOpenPositionsAsync();

            if (positions.Count == 0)
            {
                _logger.Info("ℹ️ No open positions");
                return new CommandResult
                {
                    Success = true,
                    Message = "No open positions",
                    Data = new List<Position>()
                };
            }

            _logger.Success($"✅ Open Positions ({positions.Count}):");
            foreach (var pos in positions)
            {
                var type = pos.PositionType == 1 ? "LONG" : "SHORT";
                _logger.Info($"   {pos.Symbol} ({type}): {pos.HoldVol} @ ${pos.HoldAvgPrice}");
                _logger.Info($"      Leverage: {pos.Leverage}x, PnL: {pos.Realised}, Liq: ${pos.LiquidatePrice}");
            }

            return new CommandResult
            {
                Success = true,
                Message = $"Found {positions.Count} open positions",
                Data = positions
            };
        }
        catch (Exception ex)
        {
            _logger.Error($"Failed to get positions: {ex.Message}");
            return new CommandResult
            {
                Success = false,
                Message = "Failed to fetch positions",
                ErrorDetails = ex.Message
            };
        }
    }
}
