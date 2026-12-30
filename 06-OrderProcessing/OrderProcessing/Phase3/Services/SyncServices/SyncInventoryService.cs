using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase3.Services.SyncServices;

public class SyncInventoryService
{
    private readonly SyncProductRepository _productRepository;

    public SyncInventoryService(SyncProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public bool ReserveStock(Order order)
    {
        List<OrderItem> reservedItems = new();

        foreach(var item in order.OrderItems)
        {
            bool reserved = _productRepository.ReserveStock(item.ProductId, item.Quantity);

            if(!reserved)
            { 
                foreach(var reservedItem in reservedItems)
                {
                    _productRepository.ReleaseStock(reservedItem.ProductId, reservedItem.Quantity);
                } 
                return false;
            }

            reservedItems.Add(item);
        }

        return true;
    }

    public void ReleaseStock(Order order)
    {
        foreach(var item in order.OrderItems)
        {
            _productRepository.ReleaseStock(item.ProductId, item.Quantity);
        }   
    }

}