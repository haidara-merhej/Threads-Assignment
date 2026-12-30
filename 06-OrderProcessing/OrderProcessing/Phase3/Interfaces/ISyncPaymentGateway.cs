using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase3.Interfaces;

public interface ISyncPaymentGateway
{
    PaymentResult ProcessPayment(int orderId, decimal amount);
    void Refund(string transactionId);
}