using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase3.Services.SyncServices;

public class SyncPricingService
{
    private readonly SyncProductRepository _productRepository;
    private readonly SyncCustomerRepository _customerRepository;
    private readonly SyncCouponRepository _couponRepository;
    private HashSet<int> _failShippingForOrderIds;


    public SyncPricingService(SyncProductRepository productRepository, SyncCustomerRepository customerRepository, 
        SyncCouponRepository couponRepository,  IEnumerable<int> failShippingForOrderIds)
    {
        _productRepository = productRepository;
        _customerRepository = customerRepository;
        _couponRepository = couponRepository;
        _failShippingForOrderIds = failShippingForOrderIds.ToHashSet();
    }
    
    public decimal CalculateTotal(Order order)
    {
        order.SubTotal = CalculateSubTotal(order);

        order.Discount = GetDiscount(order);

        order.ShippingCost = CalculateShippingCost(order);

        order.TotalAmount = Math.Round(order.SubTotal - order.Discount + order.ShippingCost, 2, MidpointRounding.AwayFromZero);

        return order.TotalAmount;
    }
    
    public decimal CalculateSubTotal(Order order)
    {
        //Σ (UnitPrice × Quantity)
        decimal subTotal = 0;
        foreach(var item in order.OrderItems)
        {
            Product? product = _productRepository.GetById(item.ProductId);

            if(product is not null)
            {
                item.UnitPrice = product.Price;
                subTotal += item.Quantity * product.Price;
            }
        }

        return Math.Round(subTotal, 2, MidpointRounding.AwayFromZero);
    }

    public decimal GetDiscount(Order order)
    {
        // Discount: SubTotal × Discount % / 100
        decimal discountPercentage = CalculateDiscountPercentage(order);

        decimal discount = order.SubTotal *  discountPercentage / 100m;

        return Math.Round(discount, 2, MidpointRounding.AwayFromZero);
    }

    public decimal CalculateShippingCost(Order order)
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
            var product = _productRepository.GetById(item.ProductId);

            totalWeights += product!.WeightKg * item.Quantity;
            totalQuantity += item.Quantity;
        }

        decimal shippingCost = 5.00m + (1.50m * totalQuantity) + (2.00m * totalWeights);

        return Math.Round(shippingCost, 2, MidpointRounding.AwayFromZero); 
    }

    private decimal CalculateDiscountPercentage(Order order)
    {
        // DiscountPercentage: loyalty (Bronze 0, Silver 5, Gold 10) + coupon % (0 if none); capped at 30

        var customer = _customerRepository.GetById(order.CustomerId);
        decimal loyaltyPercentage = GetLoyaltyDiscountPercentage(customer!);

        decimal couponPercentage = 0;
        Coupon? coupon = null;

        if(!string.IsNullOrEmpty(order.CouponCode))
        {
            coupon = _couponRepository.GetByCode(order.CouponCode);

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