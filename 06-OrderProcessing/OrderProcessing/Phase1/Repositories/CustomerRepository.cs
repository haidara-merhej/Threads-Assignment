namespace OrderProcessing.Phase1.Repositories;

using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

public class CustomerRepository
{
    private readonly JsonFileStore _jsonFileStore;

    public CustomerRepository(JsonFileStore jsonFileStore)
    {
        _jsonFileStore = jsonFileStore;
    }

    private async Task<List<Customer>> GetAllAsync(CancellationToken ct = default)
    {   
        //Log.Info("Opening database connection...");
        await Task.Delay(200, ct);

        //Log.Info("Executing customer query...");
        await Task.Delay(Random.Shared.Next(300, 601), ct);

        return (await _jsonFileStore.ReadAsync<Customer>(DataFiles.CustomersFile, ct)).ToList();
    }

    public async Task<Customer> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var customers = await GetAllAsync(ct); 

        var customer = customers.FirstOrDefault(customer => customer.Id == id);

        if(customer is null)
            throw new CustomerNotFoundException($"Customer #{id} not found");

        return customer;
    }
}