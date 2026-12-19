using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase3.Services.SyncServices;

public class SyncEmailService
{
    private readonly JsonFileStore _jsonFileStore;
    private readonly Dictionary<int, int> _failAttempts;
    private readonly Dictionary<int, int> _attemptCounters = new();

    public SyncEmailService(JsonFileStore jsonFileStore, Dictionary<int, int> failAttempts)
    {
        _jsonFileStore = jsonFileStore;    
        _failAttempts = failAttempts;
    }

    public void SendConfirmation(Order order, Customer customer)
    {
        int attemptCount = 1;

        if(_attemptCounters.ContainsKey(order.Id))
        {
            _attemptCounters[order.Id]++;
            attemptCount = _attemptCounters[order.Id];
        }
        else
            _attemptCounters.Add(order.Id, 1);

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
    
        var emails = _jsonFileStore.Read<EmailMessage>(DataFiles.EmailsFile).ToList();

        emails.Add(emailMessage);

        _jsonFileStore.Write(DataFiles.EmailsFile, emails);
    }

    public bool SendConfirmationWithRetry(Order order, Customer customer, int maxRetries)
    {
       var attemptCount = _attemptCounters.GetValueOrDefault(order.Id);
       string? lastError = null;

        while((1 + maxRetries) > attemptCount)
        {
            try
            {   
                var delay = 500 * (int)Math.Pow(2, attemptCount - 1);
                Thread.Sleep(delay);

                SendConfirmation(order, customer);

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
    
        var emails =  _jsonFileStore.Read<EmailMessage>(DataFiles.EmailRetryFile).ToList();

        emails.Add(emailMessage);

        _jsonFileStore.Write(DataFiles.EmailRetryFile, emails);  

        return false; 
    }
}