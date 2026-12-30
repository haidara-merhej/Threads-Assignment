using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class IncomingOrderRepository
{
    private readonly JsonFileStore _jsonFileStore;

    public IncomingOrderRepository(JsonFileStore jsonFileStore)
    {
        _jsonFileStore = jsonFileStore;
    }

    public async Task<List<Order>> GetAllAsync(CancellationToken ct = default)
    {
        Log.Info("Opening database connection async...");
        await Task.Delay(200, ct);

        Log.Info("Executing incoming-order query async...");
        await Task.Delay(Random.Shared.Next(300, 601), ct);

        return (await _jsonFileStore.ReadAsync<Order>(DataFiles.IncomingOrdersFile, ct)).ToList();
    }

    public List<Order> GetAll()
    {
        Log.Info("Opening database connection sync...");
        Thread.Sleep(200);

        Log.Info("Executing incoming-order query sync...");
        Thread.Sleep(Random.Shared.Next(300, 601));

        return _jsonFileStore.Read<Order>(DataFiles.IncomingOrdersFile).ToList();
    }
}