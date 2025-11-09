namespace MexcTradingBot.Integration;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using MexcTradingBot.Services;
using MexcTradingBot.Models;

public class NodeSdkWrapper
{
    private readonly Logger _logger;
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly ProxyValidator _proxyValidator;

    public NodeSdkWrapper(Logger logger, ProxyValidator proxyValidator, int serverPort = 3000)
    {
        _logger = logger;
        _proxyValidator = proxyValidator;
        _baseUrl = $"http://localhost:{serverPort}";
        _httpClient = new HttpClient(proxyValidator.GetProxyHandler())
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    public async Task<bool> WaitForServerAsync(int maxSeconds = 30)
    {
        _logger.Info("⏳ Waiting for Node.js server to be ready...");
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        while (stopwatch.ElapsedMilliseconds < maxSeconds * 1000)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/health");
                if (response.IsSuccessStatusCode)
                {
                    _logger.Success("✅ Node.js server is ready!");
                    return true;
                }
            }
            catch
            {
                // Server not ready yet
            }

            await Task.Delay(500);
        }

        _logger.Critical($"🚨 Node.js server did not respond within {maxSeconds} seconds");
        return false;
    }

    public async Task<CommandResult> SubmitOrderAsync(SubmitOrderRequest request)
    {
        try
        {
            await _proxyValidator.EnsureProxyConnectionAsync();

            _logger.Debug($"Submitting order to Node.js server: {request.Symbol}");

            var json = Newtonsoft.Json.JsonConvert.SerializeObject(request);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync($"{_baseUrl}/order/submit", content);
            var responseJson = await response.Content.ReadAsStringAsync();

            _logger.Debug($"Server response: {responseJson}");

            if (response.IsSuccessStatusCode)
            {
                dynamic data = JObject.Parse(responseJson);

                return new CommandResult
                {
                    Success = data["success"] ?? false,
                    Message = $"Order submitted for {request.Symbol}",
                    Data = new { orderId = data["data"] }
                };
            }
            else
            {
                dynamic errorData = JObject.Parse(responseJson);
                return new CommandResult
                {
                    Success = false,
                    Message = "Order submission failed",
                    ErrorDetails = errorData["error"]?.ToString() ?? "Unknown error"
                };
            }
        }
        catch (Exception ex)
        {
            _logger.Error($"Order submission error: {ex.Message}");
            return new CommandResult
            {
                Success = false,
                Message = "Order submission failed",
                ErrorDetails = ex.Message
            };
        }
    }

    public async Task<CommandResult> CancelOrderAsync(long orderId)
    {
        try
        {
            await _proxyValidator.EnsureProxyConnectionAsync();

            _logger.Debug($"Canceling order {orderId}");

            var payload = new { orderIds = new[] { orderId } };
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync($"{_baseUrl}/order/cancel", content);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                dynamic data = JObject.Parse(responseJson);
                return new CommandResult
                {
                    Success = true,
                    Message = $"Order {orderId} cancelled",
                    Data = data
                };
            }
            else
            {
                return new CommandResult
                {
                    Success = false,
                    Message = "Cancel order failed",
                    ErrorDetails = responseJson
                };
            }
        }
        catch (Exception ex)
        {
            _logger.Error($"Cancel order error: {ex.Message}");
            return new CommandResult
            {
                Success = false,
                Message = "Cancel order failed",
                ErrorDetails = ex.Message
            };
        }
    }

    public async Task<TickerData?> GetTickerAsync(string symbol)
    {
        try
        {
            _logger.Debug($"Getting ticker for {symbol}");

            var response = await _httpClient.GetAsync($"{_baseUrl}/market/ticker/{symbol}");
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                dynamic data = JObject.Parse(responseJson);
                return new TickerData
                {
                    Symbol = (string)data["data"]["symbol"],
                    LastPrice = (decimal)data["data"]["lastPrice"],
                    Bid1 = (decimal)data["data"]["bid1"],
                    Ask1 = (decimal)data["data"]["ask1"],
                    Volume24 = (decimal)data["data"]["volume24"],
                    IndexPrice = (decimal)data["data"]["indexPrice"],
                    FairPrice = (decimal)data["data"]["fairPrice"],
                    FundingRate = (decimal)data["data"]["fundingRate"]
                };
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.Error($"Get ticker error: {ex.Message}");
            return null;
        }
    }

    public async Task<ContractDetail?> GetContractDetailAsync(string symbol)
    {
        try
        {
            _logger.Debug($"Getting contract details for {symbol}");

            var response = await _httpClient.GetAsync($"{_baseUrl}/market/contract-detail?symbol={symbol}");
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                dynamic data = JObject.Parse(responseJson);
                var contractData = data["data"];

                // Handle both single object and array responses
                if (contractData is JArray)
                {
                    contractData = contractData[0];
                }

                return new ContractDetail
                {
                    Symbol = (string)contractData["symbol"],
                    MaxLeverage = (int)contractData["maxLeverage"],
                    MinVol = (decimal)contractData["minVol"],
                    MaxVol = (decimal)contractData["maxVol"],
                    ContractSize = (decimal)contractData["contractSize"],
                    TakerFeeRate = (decimal)contractData["takerFeeRate"],
                    MakerFeeRate = (decimal)contractData["makerFeeRate"],
                    MaintenanceMarginRate = (decimal)contractData["maintenanceMarginRate"],
                    InitialMarginRate = (decimal)contractData["initialMarginRate"]
                };
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.Error($"Get contract detail error: {ex.Message}");
            return null;
        }
    }

    public async Task<AccountBalance?> GetAccountAssetAsync(string currency)
    {
        try
        {
            _logger.Debug($"Getting account asset for {currency}");

            var response = await _httpClient.GetAsync($"{_baseUrl}/account/asset/{currency}");
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                dynamic data = JObject.Parse(responseJson);
                return new AccountBalance
                {
                    Currency = (string)data["data"]["currency"],
                    AvailableBalance = (decimal)data["data"]["availableBalance"],
                    CashBalance = (decimal)data["data"]["cashBalance"],
                    FrozenBalance = (decimal)data["data"]["frozenBalance"],
                    Equity = (decimal)data["data"]["equity"],
                    Unrealized = (decimal)data["data"]["unrealized"]
                };
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.Error($"Get account asset error: {ex.Message}");
            return null;
        }
    }

    public async Task<List<Position>> GetOpenPositionsAsync(string? symbol = null)
    {
        try
        {
            _logger.Debug($"Getting open positions {(symbol != null ? $"for {symbol}" : "")}");

            var url = $"{_baseUrl}/account/positions";
            if (symbol != null)
            {
                url += $"?symbol={symbol}";
            }

            var response = await _httpClient.GetAsync(url);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                dynamic data = JObject.Parse(responseJson);
                var positions = new List<Position>();

                if (data["data"] is JArray positionsArray)
                {
                    foreach (var pos in positionsArray)
                    {
                        positions.Add(new Position
                        {
                            PositionId = (long)pos["positionId"],
                            Symbol = (string)pos["symbol"],
                            PositionType = (int)pos["positionType"],
                            HoldVol = (decimal)pos["holdVol"],
                            HoldAvgPrice = (decimal)pos["holdAvgPrice"],
                            LiquidatePrice = (decimal)pos["liquidatePrice"],
                            Leverage = (decimal)pos["leverage"],
                            Realised = (decimal)pos["realised"]
                        });
                    }
                }

                return positions;
            }

            return new List<Position>();
        }
        catch (Exception ex)
        {
            _logger.Error($"Get positions error: {ex.Message}");
            return new List<Position>();
        }
    }

    public async Task<RiskLimitData?> GetRiskLimitAsync()
    {
        try
        {
            _logger.Debug("Getting risk limits");

            var response = await _httpClient.GetAsync($"{_baseUrl}/account/risk-limit");
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                dynamic data = JObject.Parse(responseJson);
                return new RiskLimitData { RawData = data["data"] };
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.Error($"Get risk limit error: {ex.Message}");
            return null;
        }
    }

    public async Task<DepthData?> GetContractDepthAsync(string symbol, int? limit = null)
    {
        try
        {
            _logger.Debug($"Getting depth for {symbol}");

            var url = $"{_baseUrl}/market/depth/{symbol}";
            if (limit.HasValue)
            {
                url += $"?limit={limit}";
            }

            var response = await _httpClient.GetAsync(url);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                dynamic data = JObject.Parse(responseJson);

                return new DepthData
                {
                    Bids = data["data"]?["bids"] ?? data["bids"],
                    Asks = data["data"]?["asks"] ?? data["asks"]
                };
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.Error($"Get depth error: {ex.Message}");
            return null;
        }
    }
}

// Helper classes for responses
public class SubmitOrderRequest
{
    public string Symbol { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Vol { get; set; }
    public int Side { get; set; }
    public int Type { get; set; }
    public int OpenType { get; set; }
    public decimal Leverage { get; set; }
}

public class TickerData
{
    public string Symbol { get; set; } = string.Empty;
    public decimal LastPrice { get; set; }
    public decimal Bid1 { get; set; }
    public decimal Ask1 { get; set; }
    public decimal Volume24 { get; set; }
    public decimal IndexPrice { get; set; }
    public decimal FairPrice { get; set; }
    public decimal FundingRate { get; set; }
}

public class ContractDetail
{
    public string Symbol { get; set; } = string.Empty;
    public int MaxLeverage { get; set; }
    public decimal MinVol { get; set; }
    public decimal MaxVol { get; set; }
    public decimal ContractSize { get; set; }
    public decimal TakerFeeRate { get; set; }
    public decimal MakerFeeRate { get; set; }
    public decimal MaintenanceMarginRate { get; set; }
    public decimal InitialMarginRate { get; set; }
}

public class AccountBalance
{
    public string Currency { get; set; } = string.Empty;
    public decimal AvailableBalance { get; set; }
    public decimal CashBalance { get; set; }
    public decimal FrozenBalance { get; set; }
    public decimal Equity { get; set; }
    public decimal Unrealized { get; set; }
}

public class RiskLimitData
{
    public dynamic? RawData { get; set; }
}

public class DepthData
{
    public dynamic? Bids { get; set; }
    public dynamic? Asks { get; set; }
}
