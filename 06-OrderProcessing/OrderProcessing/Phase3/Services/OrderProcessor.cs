using System.Diagnostics;
using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Phase2.Services;
using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase3.Services;

public class OrderProcessor
{
    private readonly CustomerService _customerService;
    private readonly InventoryService _inventoryService;
    private readonly EmailService _emailService;
    private readonly PaymentGateway _paymentGateway;
    private readonly PricingService _pricingService;
    private readonly OrderRepository _orderRepository;

    public OrderProcessor(CustomerService customerService, InventoryService inventoryService, EmailService emailService,
        PaymentGateway paymentGateway, PricingService pricingService, OrderRepository orderRepository)
    {
        _customerService = customerService;
        _inventoryService = inventoryService;
        _emailService = emailService;
        _paymentGateway = paymentGateway;
        _pricingService = pricingService;
        _orderRepository = orderRepository;
    }
    public async Task<bool> ProcessOrderAsync(Order order, CancellationToken ct = default)
    {
        try
        {
            var stopwatch = Stopwatch.StartNew();
            Customer? customer;
            try
            {
                customer = await _customerService.GetCustomerAsync(order.CustomerId, ct);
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

                await RejectOrderAsync(order, ex.Message);
                return false;
            }

            if(!customer.IsActive)
            {
                Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                    $"Order #{order.Id} -> step 1/6 Get Customer ... INACTIVE Customer, Rejected " +
                    $"in {stopwatch.ElapsedMilliseconds} ms");

                await RejectOrderAsync(order, "Customer is inactive");
                return false;
            }

            stopwatch.Restart();
            
            bool reserved = await _inventoryService.ReserveStockAsync(order, ct);

            stopwatch.Stop();

            if(!reserved)
            {
                
                Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                    $"Order #{order.Id} -> step 2/6 Reserve Stock ... INSUFFICIENT Stock, Rejected " + 
                    $"in {stopwatch.ElapsedMilliseconds} ms");

                await RejectOrderAsync(order, $"Insufficient stock");
                return false;
            }

            Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                $"Order #{order.Id} -> step 2/6 Reserve Stock ... OK " + 
                $"in {stopwatch.ElapsedMilliseconds} ms");

            stopwatch.Restart();

            try
            {
                await _pricingService.CalculateTotalAsync(order, ct);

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

                await RejectOrderAsync(order, ex.Message, ct);
                return false;
            }
            
            stopwatch.Restart();

            PaymentResult? paymentResult = null;
            CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(3));
            try
            {
                paymentResult = await _paymentGateway.ProcessPaymentAsync(order.Id, order.TotalAmount, cts.Token);

                stopwatch.Stop();

                if(!paymentResult.Success)
                {
                    Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                        $"Order #{order.Id} -> step 4/6 Payment ... DECLINED " + 
                        $"in {stopwatch.ElapsedMilliseconds} ms");

                    await HandlePaymentFailureAsync(order, "Card declined by issuer", ct);
                    return false;
                }

                Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                    $"Order #{order.Id} -> step 4/6 Payment ... OK " + 
                    $"in {stopwatch.ElapsedMilliseconds} ms");

                order.TransactionId = paymentResult.TransactionId;
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();
                

                if(ct.IsCancellationRequested)
                {
                    await _inventoryService.ReleaseStockAsync(order, ct);
                    throw;
                }
                else if(cts.IsCancellationRequested)
                {
                    Log.Info($"[{DateTime.Now:HH:mm:ss.fff}] [{Environment.CurrentManagedThreadId}] " + 
                        $"Order #{order.Id} -> step 4/6 Payment ...  TIMEOUT after {stopwatch.ElapsedMilliseconds} ms, released");
                    
                    await HandlePaymentFailureAsync(order, "Payment gateway timeout (3s)", ct);
                    return false;
                }
            }

            order.Status = OrderStatus.Completed;

            stopwatch.Restart();
            try
            {
                await _orderRepository.SaveAsync(order, ct);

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

                await HandleOrderFailureAsync(order, "Database save failed after payment", ct);
                return false;
            }

            stopwatch.Restart();
            try
            {
                await _emailService.SendConfirmationAsync(order, customer, ct);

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

                bool emailSent =  await _emailService.SendConfirmationWithRetryAsync(order, customer, maxRetries: 3);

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
            
        }
        catch(OperationCanceledException)
        {
            await HandleOrderCancellationAsync(order, "Cancelled");
            throw;
        }

        return order.Status == OrderStatus.Completed;
    }

    public async Task ProcessOrderWithoutAwaitAsync(Order order, Customer customer, CancellationToken ct = default)
    {
        await _orderRepository.SaveAsync(order);

#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
        await _emailService.SendConfirmationAsync(order, customer);   // not awaited
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed

        Console.WriteLine("Order processing finished");
    }

    private async Task RejectOrderAsync(Order order, string failureReason, CancellationToken ct = default)
    {
        order.Status = OrderStatus.Rejected;
        order.FailureReason = failureReason;
        await _orderRepository.SaveAsync(order, ct);
    }
    
    private async Task HandleOrderFailureAsync(Order order, string failureReason, CancellationToken ct = default)
    {
        await _paymentGateway.RefundAsync(order.TransactionId!, ct);
        await _inventoryService.ReleaseStockAsync(order, ct);
        order.Status = OrderStatus.Failed;
        order.FailureReason = failureReason;
        await _orderRepository.SaveAsync(order, ct);
    }

    private async Task HandlePaymentFailureAsync(Order order, string failureReason, CancellationToken ct = default)
    {
        await _inventoryService.ReleaseStockAsync(order, ct);
        order.Status = OrderStatus.PaymentFailed;
        order.FailureReason = failureReason;
        await _orderRepository.SaveAsync(order, ct);
    }

    private async Task HandleOrderCancellationAsync(Order order, string failureReason, CancellationToken ct = default)
    {
        await _paymentGateway.RefundAsync(order.TransactionId!, ct);
        await _inventoryService.ReleaseStockAsync(order, ct);
        order.Status = OrderStatus.Pending;
        order.FailureReason = failureReason;
        await _orderRepository.SaveAsync(order, ct);
    }
}