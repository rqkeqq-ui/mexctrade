namespace MexcTradingBot.Core;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MexcTradingBot.Services;
using MexcTradingBot.Integration;
using MexcTradingBot.Models;

public class ValidationService
{
    private readonly Logger _logger;
    private readonly NodeSdkWrapper _sdk;

    public ValidationService(Logger logger, NodeSdkWrapper sdk)
    {
        _logger = logger;
        _sdk = sdk;
    }

    public async Task<ValidationResult> ValidateOrderParametersAsync(
        string symbol,
        decimal size,
        decimal leverage,
        bool isClosing = false)
    {
        _logger.Debug($"Validating order parameters: symbol={symbol}, size={size}, leverage={leverage}");

        var validation = new ValidationResult();

        try
        {
            // 1. Get contract details
            _logger.Debug("Step 1: Getting contract details...");
            var contractDetail = await _sdk.GetContractDetailAsync(symbol);
            if (contractDetail == null)
            {
                validation.AddError("CONTRACT_NOT_FOUND", $"Contract '{symbol}' not found");
                return validation;
            }

            validation.ContractDetail = contractDetail;

            // 2. Check minimum volume
            _logger.Debug($"Step 2: Checking minimum volume (min: {contractDetail.MinVol}, requested: {size})...");
            if (size < contractDetail.MinVol)
            {
                validation.AddError("MIN_VOL_EXCEEDED",
                    $"Size {size} is below minimum {contractDetail.MinVol} for {symbol}");
            }

            // 3. Check maximum volume
            _logger.Debug($"Step 3: Checking maximum volume (max: {contractDetail.MaxVol}, requested: {size})...");
            if (size > contractDetail.MaxVol)
            {
                validation.AddError("MAX_VOL_EXCEEDED",
                    $"Size {size} exceeds maximum {contractDetail.MaxVol} for {symbol}");
            }

            // 4. Check maximum leverage
            _logger.Debug($"Step 4: Checking leverage (max: {contractDetail.MaxLeverage}x, requested: {leverage}x)...");
            if (leverage > contractDetail.MaxLeverage)
            {
                validation.AddError("LEVERAGE_EXCEEDED",
                    $"Leverage {leverage}x exceeds maximum {contractDetail.MaxLeverage}x for {symbol}");
            }

            // Skip balance check for closing positions
            if (!isClosing)
            {
                // 5. Get current balance
                _logger.Debug("Step 5: Getting USDT balance...");
                var balance = await _sdk.GetAccountAssetAsync("USDT");
                if (balance == null)
                {
                    validation.AddError("BALANCE_CHECK_FAILED", "Could not retrieve account balance");
                    return validation;
                }

                validation.AccountBalance = balance;

                // 6. Get current price
                _logger.Debug("Step 6: Getting current price...");
                var ticker = await _sdk.GetTickerAsync(symbol);
                if (ticker == null)
                {
                    validation.AddError("PRICE_FETCH_FAILED", $"Could not retrieve price for {symbol}");
                    return validation;
                }

                validation.CurrentPrice = ticker.LastPrice;

                // 7. Calculate required margin
                _logger.Debug("Step 7: Calculating required margin...");
                var requiredMargin = (size * ticker.LastPrice) / leverage;
                _logger.Debug($"  Required margin: {requiredMargin} USDT");
                _logger.Debug($"  Available balance: {balance.AvailableBalance} USDT");

                // 8. Check if balance is sufficient
                if (balance.AvailableBalance < requiredMargin)
                {
                    validation.AddError("INSUFFICIENT_BALANCE",
                        $"Insufficient balance. Need: {requiredMargin:F8} USDT, Available: {balance.AvailableBalance:F8} USDT");
                }

                validation.RequiredMargin = requiredMargin;
            }

            validation.IsValid = validation.Errors.Count == 0;
            return validation;
        }
        catch (Exception ex)
        {
            _logger.Error($"Validation error: {ex.Message}");
            validation.AddError("VALIDATION_EXCEPTION", ex.Message);
            return validation;
        }
    }

    public async Task<ValidationResult> ValidateClosingOrderAsync(string symbol)
    {
        _logger.Debug($"Validating closing order for {symbol}");

        var validation = new ValidationResult();

        try
        {
            // 1. Get open positions
            _logger.Debug("Step 1: Checking if position exists...");
            var positions = await _sdk.GetOpenPositionsAsync(symbol);
            if (positions == null || positions.Count == 0)
            {
                validation.AddError("NO_POSITION", $"No open position found for {symbol}");
                return validation;
            }

            var position = positions[0];
            validation.ExistingPosition = position;

            // 2. Get current price for slippage calculation
            _logger.Debug("Step 2: Getting current price...");
            var ticker = await _sdk.GetTickerAsync(symbol);
            if (ticker == null)
            {
                validation.AddError("PRICE_FETCH_FAILED", $"Could not retrieve price for {symbol}");
                return validation;
            }

            validation.CurrentPrice = ticker.LastPrice;

            // 3. Calculate potential loss
            var pnl = position.Realised;
            _logger.Debug($"Position PnL: {pnl}");

            validation.IsValid = true;
            return validation;
        }
        catch (Exception ex)
        {
            _logger.Error($"Closing validation error: {ex.Message}");
            validation.AddError("VALIDATION_EXCEPTION", ex.Message);
            return validation;
        }
    }
}

public class ValidationResult
{
    public bool IsValid { get; set; }
    public Dictionary<string, string> Errors { get; set; } = new();

    public ContractDetail? ContractDetail { get; set; }
    public AccountBalance? AccountBalance { get; set; }
    public Position? ExistingPosition { get; set; }
    public decimal CurrentPrice { get; set; }
    public decimal RequiredMargin { get; set; }

    public void AddError(string code, string message)
    {
        Errors[code] = message;
    }

    public string GetErrorMessage()
    {
        if (Errors.Count == 0)
            return "No errors";

        var messages = Errors.Select(e => $"  • {e.Key}: {e.Value}");
        return string.Join("\n", messages);
    }
}
