using OrderProcessing.Phase3.Interfaces;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase3.Services.SyncServices;

public class SyncPaymentGateway : ISyncPaymentGateway
{
    private readonly JsonFileStore _jsonFileStore;
    private readonly HashSet<int> _timeoutOrderIds;
    private readonly HashSet<int> _declineOrderIds;

    public SyncPaymentGateway(JsonFileStore jsonFileStore, IEnumerable<int> timeoutOrderIds, 
        IEnumerable<int> declineOrderIds)
    {
        _jsonFileStore = jsonFileStore;
        _timeoutOrderIds = timeoutOrderIds.ToHashSet() ?? [];
        _declineOrderIds = declineOrderIds.ToHashSet() ?? [];
    }

    public PaymentResult ProcessPayment(int orderId, decimal amount)
    {
        var delay = 700;

        if(_timeoutOrderIds.Contains(orderId))
            delay = 5000;

        Thread.Sleep(delay);


        var transaction = new PaymentTransaction()
        {
            OrderId = orderId,
            Amount = amount,
            Status = PaymentStatus.Captured,
            CreatedAt = DateTime.Now,
            TransactionId =  "TXN-" + Guid.NewGuid().ToString("N")[..12].ToUpper()
        };

        if(_declineOrderIds.Contains(orderId))
            transaction.Status = PaymentStatus.Declined;

        var paymets = _jsonFileStore.Read<PaymentTransaction>(DataFiles.PaymentsFile).ToList();

        paymets.Add(transaction);

        _jsonFileStore.Write(DataFiles.PaymentsFile, paymets);



        var isDeclined = transaction.Status == PaymentStatus.Declined;


        return new PaymentResult{ TransactionId = transaction.TransactionId, 
                                  Status = transaction.Status,
                                  Success = !isDeclined,
                                  Message = isDeclined ? "Card declined by issuer" :
                                    "Payment Captured successfully."
                                };
    }   

    public void Refund(string transactionId)
    {
        var payments = _jsonFileStore.Read<PaymentTransaction>(DataFiles.PaymentsFile).ToList();

        var transaction = payments.FirstOrDefault(p => p.TransactionId == transactionId);

        if(transaction is null)
            return;

        transaction.Status = PaymentStatus.Refunded;

        _jsonFileStore.Write(DataFiles.PaymentsFile, payments);
    }

}