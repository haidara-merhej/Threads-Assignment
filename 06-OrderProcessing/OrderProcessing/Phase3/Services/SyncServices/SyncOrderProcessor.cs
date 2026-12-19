using System.Diagnostics;
using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase3.Services.SyncServices;

public class SyncOrderProcessor
{
    private readonly SyncCustomerService _customerService;
    private readonly SyncInventoryService _inventoryService;
    private readonly SyncEmailService _emailService;
    private readonly SyncPaymentGateway _paymentGateway;
    private readonly SyncPricingService _pricingService;
    private readonly SyncOrderRepository _orderRepository;

    public SyncOrderProcessor(SyncCustomerService customerService, SyncInventoryService inventoryService, 
        SyncEmailService emailService, SyncPaymentGateway paymentGateway, SyncPricingService pricingService, 
        SyncOrderRepository orderRepository)
    {
        _customerService = customerService;
        _inventoryService = inventoryService;
        _emailService = emailService;
        _paymentGateway = paymentGateway;
        _pricingService = pricingService;
        _orderRepository = orderRepository;
    }
    
    public bool ProcessOrder(Order order)
    {
        var stopwatch = Stopwatch.StartNew();
        Customer? customer;
        try
        {
            customer = _customerService.GetCustomer(order.CustomerId);
            stopwatch.Stop();

            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 1/6 Get Customer ... OK in {stopwatch.ElapsedMilliseconds} ms");

        }
        catch(CustomerNotFoundException ex)
        {
            stopwatch.Stop();
         
            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 1/6 Get Customer ... NOT FOUND Customer, Rejected " + 
                $"in {stopwatch.ElapsedMilliseconds} ms");

            RejectOrder(order, ex.Message);
            return false;
        }

        if(!customer.IsActive)
        {
            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 1/6 Get Customer ... INACTIVE Customer, Rejected " +
                $"in {stopwatch.ElapsedMilliseconds} ms");

            RejectOrder(order, "Customer is inactive");
            return false;
        }

        stopwatch.Restart();
        
        bool reserved = _inventoryService.ReserveStock(order);

        stopwatch.Stop();

        if(!reserved)
        {
            
            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 2/6 Reserve Stock ... INSUFFICIENT Stock, Rejected " + 
                $"in {stopwatch.ElapsedMilliseconds} ms");

            RejectOrder(order, $"Insufficient stock");
            return false;
        }

        Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
            $"Order #{order.Id} -> step 2/6 Reserve Stock ... OK " + 
            $"in {stopwatch.ElapsedMilliseconds} ms");

        stopwatch.Restart();

        try
        {
            _pricingService.CalculateTotal(order);

            stopwatch.Stop();

            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 3/6 Calculate Price ... OK " + 
                $"in {stopwatch.ElapsedMilliseconds} ms");
        }
        catch(InvalidCouponException ex)
        {
            stopwatch.Stop();
            
            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 3/6 Calculate Price ... INVALID COUPON, Rejected " + 
                $"in {stopwatch.ElapsedMilliseconds} ms");

            RejectOrder(order, ex.Message);
            return false;
        }
        
        stopwatch.Restart();

        PaymentResult? paymentResult = null;

        paymentResult = _paymentGateway.ProcessPayment(order.Id, order.TotalAmount);

        stopwatch.Stop();

        if(!paymentResult.Success)
        {
            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 4/6 Payment ... DECLINED " + 
                $"in {stopwatch.ElapsedMilliseconds} ms");

            HandlePaymentFailure(order, "Card declined by issuer");
            return false;
        }

        Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
            $"Order #{order.Id} -> step 4/6 Payment ... OK " + 
            $"in {stopwatch.ElapsedMilliseconds} ms");

        order.TransactionId = paymentResult.TransactionId;

        order.Status = OrderStatus.Completed;

        stopwatch.Restart();
        try
        {
            _orderRepository.Save(order);

            stopwatch.Stop();
            
            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 5/6 Save Order ... OK " + 
                $"in {stopwatch.ElapsedMilliseconds} ms");
        }
        catch (DatabaseWriteException)
        {
            stopwatch.Stop();

            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 5/6 Save Order ... FAILED " + 
                $"in {stopwatch.ElapsedMilliseconds} ms; payment refunded, stock released");

            HandleOrderFailure(order, "Database save failed after payment");
            return false;
        }

        stopwatch.Restart();
        try
        {
            _emailService.SendConfirmation(order, customer);

            stopwatch.Stop();

            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 6/6 Send Email ... OK " + 
                $"in {stopwatch.ElapsedMilliseconds} ms");
        }
        catch (SmtpUnavailableException)
        {
            stopwatch.Stop();

            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 6/6 Save Order ... FAILED " + 
                $"in {stopwatch.ElapsedMilliseconds} ms");

            stopwatch.Restart();

            bool emailSent =  _emailService.SendConfirmationWithRetry(order, customer, maxRetries: 3);

            stopwatch.Stop();

            if(emailSent)
            {
                Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                    $"Order #{order.Id} -> step 6/6 Email confirmation sent successfully " + 
                    $"in {stopwatch.ElapsedMilliseconds} ms");
            }
            else
            {
                Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                    $"Order #{order.Id} -> step 6/6 Email confirmation failed: queued for retry later " + 
                    $"in {stopwatch.ElapsedMilliseconds} ms");
            }
        }
        
        return order.Status == OrderStatus.Completed;
    }

    private void RejectOrder(Order order, string failureReason)
    {
        order.Status = OrderStatus.Rejected;
        order.FailureReason = failureReason;
        _orderRepository.Save(order);
    }
    
    private void HandleOrderFailure(Order order, string failureReason)
    {
        _paymentGateway.Refund(order.TransactionId!);
        _inventoryService.ReleaseStock(order);
        order.Status = OrderStatus.Failed;
        order.FailureReason = failureReason;
        _orderRepository.Save(order);
    }

    private void HandlePaymentFailure(Order order, string failureReason)
    {
        _inventoryService.ReleaseStock(order);
        order.Status = OrderStatus.PaymentFailed;
        order.FailureReason = failureReason;
        _orderRepository.Save(order);
    }

}