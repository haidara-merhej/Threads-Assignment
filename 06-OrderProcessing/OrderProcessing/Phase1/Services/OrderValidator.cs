using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase1.Services;

public class OrderValidator
{
    private OrderRepository _orderRepository;
    private CustomerRepository _customerRepository;
    private ProductRepository _productRepository;
    private CouponRepository _couponRepository;
    
    public OrderValidator(OrderRepository orderRepository, CustomerRepository customerRepository, 
        ProductRepository productRepository, CouponRepository couponRepository)
    {
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;    
        _productRepository = productRepository;
        _couponRepository = couponRepository;
    }

    public async Task ValidateOrderAsync(Order order, CancellationToken ct = default)
    {
        Customer? customer = await _customerRepository.GetByIdAsync(order.CustomerId, ct);

        // Chenck customer exists
        if(customer is null)
        {
            order.FailureReason = $"Customer #{order.CustomerId} not found";
            order.Status = OrderStatus.Rejected;
            await _orderRepository.SaveAsync(order, ct);
            return;
        }

        // Check customer is active
        if(!customer.IsActive)
        {            
            order.FailureReason = $"Customer is inactive";
            order.Status = OrderStatus.Rejected;
            await _orderRepository.SaveAsync(order, ct);
            return;
        }

        List<Product> products = new();
        // Check every product exists
        foreach(var item in order.OrderItems)
        {   
            Product? product = await _productRepository.GetByIdAsync(item.ProductId, ct);
            if(product is null)
            {
                order.FailureReason = $"Product #{item.ProductId} not found";
                order.Status = OrderStatus.Rejected;
                await _orderRepository.SaveAsync(order, ct);
                return;
            }

            products.Add(product);
        }
        
        // Check StockQuantity ≥ Quantity (checked, not reserved)
        for(int i = 0; i < order.OrderItems.Count; i++)
        {
            Product product = products[i];
            OrderItem item = order.OrderItems[i];
            if(product.StockQuantity < item.Quantity)
            {
                order.FailureReason = $"Insufficient stock for '{product?.Name}'";
                order.Status = OrderStatus.Rejected;
                await _orderRepository.SaveAsync(order, ct);
                return;

            }
        }
    
        // Check Coupon (if not null) exists
        if(order.CouponCode is not null)
        {
            Coupon? coupon = await _couponRepository.GetByCodeAsync(order.CouponCode!, ct);

            // Check coupon exists
            if(coupon is null)
            {
                order.FailureReason = $"Coupon '{order.CouponCode}' does not exist";
                order.Status = OrderStatus.Rejected;
                await _orderRepository.SaveAsync(order, ct);
                return;
            }

            // Check coupon expiry
            if(coupon.ExpiryDate < DateTime.Today)
            {
                order.FailureReason = $"Coupon '{coupon.Code}' has expired";
                order.Status = OrderStatus.Rejected;
                await _orderRepository.SaveAsync(order, ct);
                return;
            }
        }

        order.Status = OrderStatus.Validated;
        await _orderRepository.SaveAsync(order, ct);
    }

}