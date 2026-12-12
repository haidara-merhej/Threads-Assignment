using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class SyncOrderRepository
{
    private readonly JsonFileStore _jsonFileStore;

    public SyncOrderRepository(JsonFileStore jsonFileStore)
    {
        _jsonFileStore = jsonFileStore;
    }

    private List<Order> GetOrders()
    {
        return _jsonFileStore.Read<Order>(DataFiles.OrdersFile).ToList();
    }

    public List<Order> GetAll()
    {
        Log.Info("Opening database connection...");
        Thread.Sleep(200);

        Log.Info("Executing order query...");
        Thread.Sleep(Random.Shared.Next(300, 601));

        return GetOrders(); 
    }

    public List<Order> GetByStatus(OrderStatus s)
    {
        List<Order> orders = GetAll();

        return orders.Where(order => order.Status == s).ToList();
    }

    public void Save(Order order)
    {
        Log.Info("Opening database connection...");
        Thread.Sleep(200);

        Log.Info("Begining transaction...");
        Thread.Sleep(100);

        List<Order> orders = GetOrders();

        int index = orders.FindIndex(existingOrder => existingOrder.Id == order.Id);

        if(index < 0)
            orders.Add(order);
        else
        {
            orders[index] = order;
        }

        Log.Info("Insering/Updating order...");
        Thread.Sleep(400);

        //_jsonFileStore.Write<Order>(DataFiles.OrdersFile, orders);

        Log.Info("Committing transaction...");
        Thread.Sleep(200);
    }

}