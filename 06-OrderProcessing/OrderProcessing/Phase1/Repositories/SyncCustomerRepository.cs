using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class SyncCustomerRepository
{
    private readonly JsonFileStore _jsonFileStore;

    public SyncCustomerRepository(JsonFileStore jsonFileStore)
    {
        _jsonFileStore = jsonFileStore;
    }

    private List<Customer> GetAll()
    {   
        Log.Info("Opening database connection...");
        Thread.Sleep(200);

        Log.Info("Executing customer query...");
        Thread.Sleep(Random.Shared.Next(300, 601));

        return _jsonFileStore.Read<Customer>(DataFiles.CustomersFile).ToList();
    }

    public Customer? GetById(int id)
    {
        var customers = GetAll(); 

        return customers.FirstOrDefault(customer => customer.Id == id);
    }
}