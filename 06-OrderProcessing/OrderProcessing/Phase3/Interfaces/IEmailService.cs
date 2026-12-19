using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase3.Interfaces;

public interface IEmailService
{
    Task SendConfirmationAsync(Order order, Customer customer, CancellationToken ct = default);
    Task<bool> SendConfirmationWithRetryAsync(Order order, Customer customer, int maxRetries, 
        CancellationToken ct = default);
}