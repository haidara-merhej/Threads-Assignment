using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase4.Carriers;

public interface IShippingCarrier
{
    Task<decimal> GetQuoteAsync(Order order, CancellationToken ct);
}