using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Phase3.Interfaces;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase3.Services;

public class PaymentGateway : IPaymentGateway
{
    private readonly PaymentRepository _paymentRepository;
    private readonly HashSet<int> _timeoutOrderIds;
    private readonly HashSet<int> _declineOrderIds;

    public PaymentGateway(PaymentRepository paymentRepository, IEnumerable<int> timeoutOrderIds, 
        IEnumerable<int> declineOrderIds)
    {
        _paymentRepository = paymentRepository;
        _timeoutOrderIds = timeoutOrderIds.ToHashSet() ?? [];
        _declineOrderIds = declineOrderIds.ToHashSet() ?? [];
    }

    public async Task<PaymentResult> ProcessPaymentAsync(int orderId, decimal amount, CancellationToken ct = default)
    {
        var delay = 700;

        if(_timeoutOrderIds.Contains(orderId))
            delay = 5000;

        await Task.Delay(delay, ct);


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

        await _paymentRepository.SaveAsync(transaction, ct);

        var isDeclined = transaction.Status == PaymentStatus.Declined;


        return new PaymentResult{ TransactionId = transaction.TransactionId, 
                                  Status = transaction.Status,
                                  Success = !isDeclined,
                                  Message = isDeclined ? "Card declined by issuer" :
                                    "Payment Captured successfully."
                                };
    }   

    public async Task RefundAsync(string transactionId, CancellationToken ct = default)
    {
        var payments = await _paymentRepository.GetAllAsync(ct);

        var transaction = payments.FirstOrDefault(p => p.TransactionId == transactionId);

        if(transaction is null)
            return;

        transaction.Status = PaymentStatus.Refunded;

        await _paymentRepository.SaveAsync(transaction);
    }

}