namespace MexcTradingBot.Models;

public class Order
{
    public long OrderId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public int Side { get; set; } // 1=open long, 2=close short, 3=open short, 4=close long
    public decimal Price { get; set; }
    public decimal Vol { get; set; }
    public int Type { get; set; } // 1=limit, 2=post only, 3=IOC, 4=FOK, 5=market, 6=convert
    public decimal Leverage { get; set; }
    public int State { get; set; } // 1=new, 2=pending, 3=filled, 4=cancelled
    public decimal DealAvgPrice { get; set; }
    public decimal DealVol { get; set; }
    public long CreateTime { get; set; }
    public long UpdateTime { get; set; }
}
