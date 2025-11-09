namespace MexcTradingBot.Models;

public class Position
{
    public long PositionId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public int PositionType { get; set; } // 1 = long, 2 = short
    public decimal HoldVol { get; set; }
    public decimal HoldAvgPrice { get; set; }
    public decimal LiquidatePrice { get; set; }
    public decimal Leverage { get; set; }
    public decimal Realised { get; set; }
    public decimal Unrealised { get; set; }
    public int State { get; set; } // 1 = holding, 2 = auto-holding, 3 = closed
    public long CreateTime { get; set; }
    public long UpdateTime { get; set; }
}
