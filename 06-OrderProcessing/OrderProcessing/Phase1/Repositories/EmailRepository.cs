using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class EmailRepository
{
    private readonly JsonFileStore _jsonFileStore;
    private readonly OrderRepository _orderRepository;
    private readonly SemaphoreSlim semaphoreSlim = new(1, 1);

    public EmailRepository(JsonFileStore jsonFileStore, OrderRepository orderRepository)
    {
        _jsonFileStore = jsonFileStore;
        _orderRepository = orderRepository;
    }

    public async Task SaveAsync(EmailMessage emailMessage, CancellationToken ct = default)
    {
        await semaphoreSlim.WaitAsync(ct);
        try
        {
            var emails = await GetAllAsync();

            emails.Add(emailMessage);
            await _jsonFileStore.WriteAsync(DataFiles.EmailsFile, emails, ct);
        }
        finally
        {
            semaphoreSlim.Release();
        }
    }

    public async Task<List<EmailMessage>> GetByCustomerIdAsync(int customerId, CancellationToken ct = default)
    {
        var orders = await _orderRepository.GetByCustomerIdAsync(customerId, ct);
        
        var orderIds = orders.Select(order => order.Id).ToHashSet();
        var emails = await GetAllAsync();

        return emails.Where(email => orderIds.Contains(email.OrderId)).ToList();
    }

    public async Task<List<EmailMessage>> GetAllAsync(CancellationToken ct = default)
    {
        return (await _jsonFileStore.ReadAsync<EmailMessage>(DataFiles.EmailsFile, ct)).ToList();
    }
}