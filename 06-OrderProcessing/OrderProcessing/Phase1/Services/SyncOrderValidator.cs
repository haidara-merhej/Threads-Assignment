using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Services;

public class SyncOrderValidator
{
    private SyncOrderRepository _orderRepository;
    private SyncCustomerRepository _customerRepository;
    private SyncProductRepository _productRepository;
    private SyncCouponRepository _couponRepository;
    
    public SyncOrderValidator(SyncOrderRepository orderRepository, SyncCustomerRepository customerRepository, 
        SyncProductRepository productRepository, SyncCouponRepository couponRepository)
    {
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;    
        _productRepository = productRepository;
        _couponRepository = couponRepository;
    }
    
    public void ValidateOrder(Order order)
    {
        Customer? customer = _customerRepository.GetById(order.CustomerId);

        // Chenck customer exists
        if(customer is null)
        {
            order.FailureReason = $"Customer #{order.CustomerId} not found";
            order.Status = OrderStatus.Rejected;
            _orderRepository.Save(order);
            return;
        }

        // Check customer is active
        if(!customer.IsActive)
        {            
            order.FailureReason = $"Customer is inactive";
            order.Status = OrderStatus.Rejected;
            _orderRepository.Save(order);
            return;
        }

        List<Product> products = new();
        // Check every product exists
        foreach(var item in order.OrderItems)
        {   
            Product? product = _productRepository.GetById(item.ProductId);
            if(product is null)
            {
                order.FailureReason = $"Product #{item.ProductId} not found";
                order.Status = OrderStatus.Rejected;
                _orderRepository.Save(order);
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
                _orderRepository.Save(order);
                return;
            }
        }
    
        // Check Coupon (if not null) exists
        Coupon? coupon = _couponRepository.GetByCode(order.CouponCode!);

        if(coupon is null)
        {
            order.FailureReason = $"Coupon '{order.CouponCode}' does not exist";
            order.Status = OrderStatus.Rejected;
            _orderRepository.Save(order);
            return;
        }

        // Check Coupon ExpiryDate ≥ DateTime.Today

        if(coupon.ExpiryDate < DateTime.Today)
        {
            order.FailureReason = $"Coupon '{coupon.Code}' has expired";
            order.Status = OrderStatus.Rejected;
            _orderRepository.Save(order);
            return;
        }

        order.Status = OrderStatus.Validated;
        _orderRepository.Save(order);
    }

}