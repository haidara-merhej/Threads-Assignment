using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase3.Services;

public class InventoryService
{
    private readonly ProductRepository _productRepository;

    public InventoryService(ProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<bool> ReserveStockAsync(Order order, CancellationToken ct = default)
    {
        List<OrderItem> reservedItems = new();

        foreach(var item in order.OrderItems)
        {
            bool reserved = await _productRepository.ReserveStockAsync(item.ProductId, item.Quantity, ct);

            if(!reserved)
            { 
                foreach(var reservedItem in reservedItems)
                {
                    await _productRepository.ReleaseStockAsync(reservedItem.ProductId, reservedItem.Quantity, ct);
                } 
                return false;
            }

            reservedItems.Add(item);
        }

        return true;
    }

    public async Task ReleaseStockAsync(Order order, CancellationToken ct = default)
    {
        foreach(var item in order.OrderItems)
        {
            await _productRepository.ReleaseStockAsync(item.ProductId, item.Quantity, ct);
        }   
    }

}