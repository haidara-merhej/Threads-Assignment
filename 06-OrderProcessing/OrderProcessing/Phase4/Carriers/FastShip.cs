using OrderProcessing.Phase2.Services;
using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase4.Carriers;

public class FastShip : IShippingCarrier
{
    private readonly decimal _priceFactor =  1.00m;
    private readonly int _minResponseTime = 500;
    private readonly int _maxResponseTime = 1500;
    private readonly HashSet<int> _failForOrderIds;

    private readonly PricingService _pricingService;

    public FastShip(HashSet<int>? failForOrderIds, PricingService pricingService)
    {
        _failForOrderIds = failForOrderIds ?? [];
        _pricingService = pricingService;
    }
    public async Task<decimal> GetQuoteAsync(Order order, CancellationToken ct)
    {
        await Task.Delay(150, ct);
        
        if(_failForOrderIds.Contains(order.Id))
            throw new ShippingProviderUnavailableException($"Order #{order.Id}, FastShip is Unavailable");

        var randomDelay = Random.Shared.Next(_minResponseTime, _maxResponseTime + 1);
        await Task.Delay(randomDelay, ct);

        decimal basePrice = await _pricingService.CalculateShippingCostAsync(order, ct);

        return Math.Round(basePrice * _priceFactor, 2, MidpointRounding.AwayFromZero);
    }
}