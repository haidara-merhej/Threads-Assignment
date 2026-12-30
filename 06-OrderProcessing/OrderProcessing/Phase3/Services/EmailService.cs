using System.Collections.Concurrent;
using System.Reflection;
using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Phase3.Interfaces;
using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase3.Services;

public class EmailService : IEmailService
{
    private readonly JsonFileStore _jsonFileStore;
    private readonly EmailRepository _emailRepository;
    private readonly Dictionary<int, int> _failAttempts;
    private readonly ConcurrentDictionary<int, int> _attemptCounters = new();

    public EmailService(JsonFileStore jsonFileStore, EmailRepository emailRepository, Dictionary<int, int> failAttempts)
    {   
        _jsonFileStore = jsonFileStore;
        _emailRepository = emailRepository;
        _failAttempts = failAttempts;
    }

    public async Task SendConfirmationAsync(Order order, Customer customer, CancellationToken ct = default)
    {
        var attemptCount = _attemptCounters.AddOrUpdate(order.Id, 1, (_, old) => old + 1);

        if(_failAttempts.TryGetValue(order.Id, out int failCount) && failCount >= attemptCount)
        {
            throw new SmtpUnavailableException($"Email service unavailable for Order #{order.Id}");
        }
        
        EmailMessage emailMessage = new EmailMessage()
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            To = customer.Name,
            Subject = $"Order Confirmation - Order #{order.Id}",
            Body = $"Your order #{order.Id} has been confirmed successfully.",
            SentAt = DateTime.Now,
            Attempts = attemptCount
        };
    

        await _emailRepository.SaveAsync(emailMessage, ct);

        Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
            $"Order #{order.Id} -> Email sent successfuly");
    }

    public async Task<bool> SendConfirmationWithRetryAsync(Order order, Customer customer, int maxRetries,
        CancellationToken ct = default)
    {
       var attemptCount = _attemptCounters.GetValueOrDefault(order.Id);
       string? lastError = null;

        while((1 + maxRetries) > attemptCount)
        {
            try
            {   
                var delay = 500 * (int)Math.Pow(2, attemptCount - 1);
                await Task.Delay(delay, ct);

                await SendConfirmationAsync(order, customer, ct);

                return true;
            }
            catch(SmtpUnavailableException ex)
            {
                Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                    $"Order #{order.Id} -> Email attempt {attemptCount} ... FAILED " + 
                    $"{ex.Message}");

                attemptCount = _attemptCounters.GetValueOrDefault(order.Id);
                lastError = ex.Message;


            }
            
        }   
        
        EmailMessage emailMessage = new EmailMessage()
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            To = customer.Name,
            Subject = $"Order Confirmation - Order #{order.Id}",
            Body = $"Your order #{order.Id} has been confirmed successfully.",
            SentAt = DateTime.Now,
            Attempts = attemptCount,
            LastError = lastError
        };
    
        var emails = (await _jsonFileStore.ReadAsync<EmailMessage>(DataFiles.EmailRetryFile, ct)).ToList();

        emails.Add(emailMessage);

        await _jsonFileStore.WriteAsync(DataFiles.EmailRetryFile, emails, ct);  

        return false; 
    }
}