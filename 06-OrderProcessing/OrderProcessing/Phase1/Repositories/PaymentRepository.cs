using System.Transactions;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class PaymentRepository
{
    private readonly JsonFileStore _jsonFileStore;
    private readonly OrderRepository _orderRepository;

    public PaymentRepository(JsonFileStore jsonFileStore, OrderRepository orderRepository)
    {
        _jsonFileStore = jsonFileStore;
        _orderRepository = orderRepository;
    }

    public async Task<List<PaymentTransaction>> GetAllAsync(CancellationToken ct = default)
    {
        return (await _jsonFileStore.ReadAsync<PaymentTransaction>(DataFiles.PaymentsFile, ct)).ToList();
    }

    public async Task<List<PaymentTransaction>> GetByCustomerIdAsync(int customerId, HashSet<int> failPaymentsForCustomerIds, CancellationToken ct = default)
    {
        if(failPaymentsForCustomerIds.Contains(customerId))
            throw new TimeoutException("Payments store timeout");
            
        var orders = await _orderRepository.GetByCustomerIdAsync(customerId, ct);
        
        var orderIds = orders.Select(order => order.Id).ToHashSet();

        var payments = await GetAllAsync(ct);

        return payments.Where(payment => orderIds.Contains(payment.OrderId)).ToList();
    }

    public async Task SaveAsync(PaymentTransaction transaction, CancellationToken ct = default)
    {
        var paymets = (await _jsonFileStore.ReadAsync<PaymentTransaction>(DataFiles.PaymentsFile, ct)).ToList();

        paymets.Add(transaction);

        await _jsonFileStore.WriteAsync(DataFiles.PaymentsFile, paymets, ct);
    }
}