using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase2.Services;

public class PricingService
{
    private readonly ProductRepository _productRepository;
    private readonly CustomerRepository _customerRepository;
    private readonly CouponRepository _couponRepository;
    private HashSet<int> _failShippingForOrderIds;


    public PricingService(ProductRepository productRepository, CustomerRepository customerRepository, 
        CouponRepository couponRepository,  IEnumerable<int> failShippingForOrderIds)
    {
        _productRepository = productRepository;
        _customerRepository = customerRepository;
        _couponRepository = couponRepository;
        _failShippingForOrderIds = failShippingForOrderIds.ToHashSet();
    }
    
    public async Task<decimal> CalculateTotalAsync(Order order, CancellationToken ct = default)
    {
        order.SubTotal = await CalculateSubTotalAsync(order, ct);

        Task<decimal> discountTask = GetDiscountAsync(order, ct);

        Task<decimal> shippingCostTask = CalculateShippingCostAsync(order, ct);

        await Task.WhenAll(discountTask, shippingCostTask);

        order.Discount = await discountTask;
        order.ShippingCost = await shippingCostTask;

        order.TotalAmount = Math.Round(order.SubTotal - order.Discount + order.ShippingCost, 2, MidpointRounding.AwayFromZero);

        return order.TotalAmount;
    }
    
    public async Task<decimal> CalculateSubTotalAsync(Order order, CancellationToken ct = default)
    {
        //Σ (UnitPrice × Quantity)
        decimal subTotal = 0;
        foreach(var item in order.OrderItems)
        {
            Product? product = await _productRepository.GetByIdAsync(item.ProductId, ct);

            if(product is not null)
            {
                item.UnitPrice = product.Price;
                subTotal += item.Quantity * product.Price;
            }
        }

        return Math.Round(subTotal, 2, MidpointRounding.AwayFromZero);
    }

    public async Task<decimal> GetDiscountAsync(Order order, CancellationToken ct = default)
    {
        // Discount: SubTotal × Discount % / 100
        decimal discountPercentage = await CalculateDiscountPercentageAsync(order, ct);

        decimal discount = order.SubTotal *  discountPercentage / 100m;

        return Math.Round(discount, 2, MidpointRounding.AwayFromZero);
    }

    public async Task<decimal> CalculateShippingCostAsync(Order order, CancellationToken ct = default)
    {
        // 5.00 + 1.50 × total quantity + 2.00 × total weight (kg); 
        // 0 when SubTotal ≥ 1000

        if(_failShippingForOrderIds.Contains(order.Id))
            throw new ShippingProviderUnavailableException("Shipping provider unavailable");

        if(order.SubTotal >= 1000)
            return 0m;

        int totalQuantity = 0;

        decimal totalWeights = 0;

        foreach(var item in order.OrderItems)
        {
            var product = await _productRepository.GetByIdAsync(item.ProductId, ct);

            totalWeights += product!.WeightKg * item.Quantity;
            totalQuantity += item.Quantity;
        }

        decimal shippingCost = 5.00m + (1.50m * totalQuantity) + (2.00m * totalWeights);

        return Math.Round(shippingCost, 2, MidpointRounding.AwayFromZero); 
    }

    private async Task<decimal> CalculateDiscountPercentageAsync(Order order, CancellationToken ct = default)
    {
        // DiscountPercentage: loyalty (Bronze 0, Silver 5, Gold 10) + coupon % (0 if none); capped at 30

        var customer = await _customerRepository.GetByIdAsync(order.CustomerId, ct);
        decimal loyaltyPercentage = GetLoyaltyDiscountPercentage(customer!);

        decimal couponPercentage = 0;
        Coupon? coupon = null;

        if(!string.IsNullOrEmpty(order.CouponCode))
        {
            coupon = await _couponRepository.GetByCodeAsync(order.CouponCode, ct);

            if(coupon is null || (coupon.ExpiryDate < DateTime.Today))
            {
                throw new InvalidCouponException($"Coupon for Order #{order.Id} is invalid or expired.");
            }
        }

        couponPercentage = coupon?.DiscountPercent ?? 0;

        return Math.Min(loyaltyPercentage + couponPercentage, 30);
    }

    private decimal GetLoyaltyDiscountPercentage(Customer customer)
    {
        return customer.LoyaltyTier switch
        {
            LoyaltyTier.Bronze => 0,
            LoyaltyTier.Silver => 5,
            LoyaltyTier.Gold => 10,
            _ => 0
        };
    }

}