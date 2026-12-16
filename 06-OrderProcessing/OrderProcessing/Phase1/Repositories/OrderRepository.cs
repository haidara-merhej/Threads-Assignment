using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class OrderRepository
{
    private readonly JsonFileStore _jsonFileStore;

    private readonly SemaphoreSlim _saveSemaphore = new SemaphoreSlim(1, 1);

    public OrderRepository(JsonFileStore jsonFileStore)
    {
        _jsonFileStore = jsonFileStore;
    }

    private async Task<List<Order>> GetOrdersAsync(CancellationToken ct = default)
    {
        var orders = (await _jsonFileStore.ReadAsync<Order>(DataFiles.OrdersFile, ct)).ToList();

        
        Log.Info($"Order query completed {orders.Count}...");
        return orders;
    }

    public async Task<List<Order>> GetAllAsync(CancellationToken ct = default)
    {
        Log.Info("Opening database connection...");
        await Task.Delay(200, ct);

        Log.Info("Executing order query...");
        await Task.Delay(Random.Shared.Next(300, 601), ct);

        return await GetOrdersAsync(); 
    }

    public async Task<List<Order>> GetByStatusAsync(OrderStatus s, CancellationToken ct = default)
    {
        List<Order> orders = await GetAllAsync(ct);

        return orders.Where(order => order.Status == s).ToList();
    }

    public async Task SaveAsync(Order order, CancellationToken ct = default)
    {
        Log.Info("Opening database connection...");
        await Task.Delay(200, ct);

        Log.Info("Begining transaction...");
        await Task.Delay(100, ct);

        await _saveSemaphore.WaitAsync(ct);
        try
        {
            List<Order> orders = await GetOrdersAsync(ct);

            int index = orders.FindIndex(existingOrder => existingOrder.Id == order.Id);

            if(index < 0)
                orders.Add(order);
            else
            {
                orders[index] = order;
            }

            Log.Info("Insering/Updating order...");
            await Task.Delay(400, ct);

            await _jsonFileStore.WriteAsync<Order>(DataFiles.OrdersFile, orders, ct);
        }
        finally
        {
            _saveSemaphore.Release();
        }



        Log.Info("Committing transaction...");
        await Task.Delay(200, ct);
    }

}