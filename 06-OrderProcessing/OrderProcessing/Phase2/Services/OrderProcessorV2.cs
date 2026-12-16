using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase2.Services;

public class OrderProcessorV2
{
    private readonly ProductRepository _productRepository;
    private readonly OrderRepository _orderRepository;
    private readonly OrderPricer _orderPricer;
    private readonly InvoiceGenerator _invoiceGenerator;

    public OrderProcessorV2(ProductRepository productRepository, OrderRepository orderRepository,
         OrderPricer orderPricer, InvoiceGenerator invoiceGenerator)
    {
        _productRepository = productRepository;
        _orderRepository = orderRepository;
        _orderPricer = orderPricer;
        _invoiceGenerator = invoiceGenerator;
    }

    public async Task<bool> ProcessValidatedOrderAsync(Order order, List<OrderItem> reservedItems,
        CancellationToken ct = default)
    {
        bool reserved = await TryReserveStockAsync(order, reservedItems, ct);

        if(!reserved)
        {
            order.Status = OrderStatus.Rejected;
            await _orderRepository.SaveAsync(order, ct);
            return false;
        }

        await _orderPricer.PriceOrderAsync(order, ct);

        await _invoiceGenerator.GenerateAsync(order, ct);

        order.Status = OrderStatus.Completed;
        
        await _orderRepository.SaveAsync(order, ct);
        return true;
    } 

    private async Task<bool> TryReserveStockAsync(Order order, List<OrderItem> reservedItems,
         CancellationToken ct = default)
    {
        foreach(var item in order.OrderItems)
        {
            bool success = await _productRepository.ReserveStockAsync(item.ProductId, item.Quantity, ct);

            if(!success)
            {
                foreach(var reservedItem in reservedItems)
                {
                    await _productRepository.ReleaseStockAsync(reservedItem.ProductId, reservedItem.Quantity, ct);
                }
                
                var product = await _productRepository.GetByIdAsync(item.ProductId, ct);

                order.FailureReason = $"Insufficient stock for '{product?.Name}'";
                return false;
            }

            reservedItems.Add(item);
        }

        return true;
    }
}