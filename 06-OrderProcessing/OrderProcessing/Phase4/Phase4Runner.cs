using System.Collections.Concurrent;
using System.Diagnostics;
using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Phase3.Interfaces;
using OrderProcessing.Phase3.Services;
using OrderProcessing.Phase4.Services;
using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase4;

public class Phase4Runner
{
    private readonly OrderProcessor _orderProcessor;
    private readonly DataSeeder _dataSeeder;
    private readonly IncomingOrderRepository _incomingOrderRepository;
    private readonly CustomerDashboardService _customerDashboardService;
    private readonly OrderRepository _orderRepository;
    private readonly ShippingQuoteService _shippingQuoteService;
    private readonly IEmailService _emailService;
    private readonly EmailRepository _emailRepository;
    private readonly Lock _sync = new();
    public Phase4Runner(DataSeeder dataSeeder, IncomingOrderRepository incomingOrderRepository, 
        OrderProcessor orderProcessor, CustomerDashboardService customerDashboardService,
        OrderRepository orderRepository, ShippingQuoteService shippingQuoteService, IEmailService emailService,
        EmailRepository emailRepository)
    {
        _dataSeeder = dataSeeder;
        _incomingOrderRepository = incomingOrderRepository;
        _orderProcessor = orderProcessor;
        _customerDashboardService = customerDashboardService;
        _orderRepository = orderRepository;
        _shippingQuoteService = shippingQuoteService;
        _emailService = emailService;
        _emailRepository = emailRepository;
    }

    public async Task RunAsync(CancellationToken ct = default)
    {
        try
        {
            await _dataSeeder.ResetAsync(ct);

            await ProcessAllOrdersAsync(ct);

            await TestCustomerDashboardAsyn(customerId: 3, ct);
            await TestCustomerDashboardAsyn(customerId: 99, ct);


            await TestShippingQuotesAsync(ct);

            
            await RunFraudScoringAsync(ct);

            await TestEmailConcurrencyAsync(ct);
        }
        catch(OperationCanceledException)
        {
            Console.WriteLine("Phase 4 cancelled.");
        }
    }

    private async Task TestEmailConcurrencyAsync(CancellationToken ct = default)
    {
        var orders = ConfirmationTestData.Orders;
        var customers = ConfirmationTestData.Customers;
        
        int activeSends = 0;
        int maxSimutaneousSends = 0;
        int totalEmailsSent = 0;

        Stopwatch stopwatch = Stopwatch.StartNew();

        await Parallel.ForEachAsync(orders, 
        new ParallelOptions()
            {
                MaxDegreeOfParallelism = 4, CancellationToken = ct
            },
            async (order, ct) =>
            {

                var customer = customers.Single(customer => customer.Id == order.CustomerId);

                Interlocked.Increment(ref activeSends);
                
                maxSimutaneousSends = Math.Max(activeSends, maxSimutaneousSends);
                try
                {
                    await _emailService.SendConfirmationAsync(order, customer!, ct);
                    
                    lock(_sync)
                    {
                        maxSimutaneousSends = Math.Max(maxSimutaneousSends, activeSends);
                    }

                    Interlocked.Increment(ref totalEmailsSent);
                }
                catch(SmtpUnavailableException ex)
                {
                    Console.WriteLine($"Order #{order.Id} -> {ex.Message}");
                }
                finally
                {
                    Interlocked.Decrement(ref activeSends);
                }
            }
        );
        stopwatch.Stop();

        
        var emails = (await _emailRepository.GetAllAsync(ct)).ToHashSet();
        var emailsSaved = emails.Count(email => email.OrderId >= 1001 && email.OrderId <= 1030);

        Console.WriteLine($"\nTotal emails sent: {totalEmailsSent}");
        Console.WriteLine($"Highest simultaneous sends: {maxSimutaneousSends}");
        Console.WriteLine($"Total execution time: {stopwatch.Elapsed.TotalSeconds} s");
        Console.WriteLine($"Emails saved in emails.json: {emailsSaved}\na");
        
    }

    private async Task RunFraudScoringAsync(CancellationToken ct = default)
    {
        HashSet<int> flaggedOrders = new();
        Stopwatch stopwatch = Stopwatch.StartNew();
        for(int orderId = 1; orderId <= 10_000; orderId ++)
        {
            int score = Score(orderId);

            if(score >= 90)
                flaggedOrders.Add(orderId);
        }

        stopwatch.Stop();

        var sequentialTime = stopwatch.ElapsedMilliseconds;


        ConcurrentDictionary<int, int> parallelFlaggedOrders = new();
        ConcurrentDictionary<int, byte> threadsUsed = new(); 
        var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromMilliseconds(2500));
        
        stopwatch.Restart();
        try
        {
            await Parallel.ForAsync(1, 10_001,  new ParallelOptions()
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = ct
            }, (orderId, token) =>
            {
                int score = Score(orderId);

                if(score >= 90)
                    parallelFlaggedOrders.TryAdd(orderId, score);

                threadsUsed.TryAdd(Environment.CurrentManagedThreadId, 0);

                return ValueTask.CompletedTask;
            });
            
            stopwatch.Stop();
        }
        catch(OperationCanceledException)
        {
            stopwatch.Stop();
            Console.WriteLine("Parallel execution cancelled.");
        }

        var parallelTime = stopwatch.ElapsedMilliseconds;
        var parallelset = parallelFlaggedOrders.Select(order => order.Key).ToHashSet();


        var speedUp =(double)sequentialTime/ parallelTime;

        Console.WriteLine("=========== Fraud Scoring Results ===========\n");
        Console.WriteLine($"Sequential Flagged Orders: {flaggedOrders.Count}");
        Console.WriteLine($"Parallel Flagged Orders: {parallelset.Count}");
        Console.WriteLine($"Sequential Time: {sequentialTime} ms");
        Console.WriteLine($"Parallel Time: {parallelTime} ms");
        Console.WriteLine($"Speed-Up: {speedUp:F2}x");
        Console.WriteLine($"Same flagged order IDs: {parallelset.SetEquals(flaggedOrders)}");
        Console.WriteLine($"Threads Used: {threadsUsed.Count}");
        Console.WriteLine($"Processor Count: {Environment.ProcessorCount}\n");
        Console.WriteLine("=============================================\n");
    } 

    static int Score(int orderId)
    {
        long h = orderId;
        for (int i = 0; i < 100_000; i++)
            h = (h * 31 + i) % 1_000_000_007;
        return (int)(h % 100);
    }

    private async Task TestShippingQuotesAsync(CancellationToken ct = default)
    {
        var orders = await _orderRepository.GetAllAsync(ct);

        var testingOrders = orders.Where(order => order.Id >= 1 && order.Id <= 5);

        foreach(var order in testingOrders)
        {
            try
            {
                ShippingQuote shippingQuote = await _shippingQuoteService.GetFastestQuoteAsync(order, ct);

                Console.WriteLine($"\nOrder #{order.Id} -> {shippingQuote.Carrier} | Price: {shippingQuote.Price} | " +
                    $"Time: {shippingQuote.ElapsedMs} ms");
            }
            catch(ShippingProviderUnavailableException ex)
            {
                Console.WriteLine($"\nOrder #{order.Id} -> {ex.Message}");
            }
            catch(OperationCanceledException)
            {
                Console.WriteLine($"Order #{order.Id} cancelled by issuer");
            }
        }

        var order6 = orders.FirstOrDefault(order => order.Id == 6);

        try
        {
            ShippingQuote shippingQuote = await _shippingQuoteService.GetFastestQuoteAsync(order6!, CancellationToken.None);

        }
        catch(ShippingProviderUnavailableException ex)
        {
            Console.WriteLine($"\nOrder #{order6?.Id} -> {ex.Message}");
        }
        catch(OperationCanceledException)
        {
            Console.WriteLine($"Order #{order6?.Id} cancelled by issuer");
        }
    }

    private async Task ProcessAllOrdersAsync(CancellationToken ct = default)
    {
        var orders = await _incomingOrderRepository.GetAllAsync(ct);

        Task<bool>[] tasks = new Task<bool>[orders.Count];
        Dictionary<Task<bool>, (Order Order, long StartTime)> orderTasks = new();

        Stopwatch processingStopwatch = Stopwatch.StartNew();
        for(int i = 0; i < orders.Count; i++)
        {
            tasks[i] = _orderProcessor.ProcessOrderAsync(orders[i], ct);
            orderTasks.Add(tasks[i], (orders[i], Stopwatch.GetTimestamp()));
        }

        IAsyncEnumerable<Task<bool>> completedTasks =  Task.WhenEach(tasks);
        int count = 0; 
        await foreach (var completedTask in completedTasks)
        {
            count++;
            (Order order, long startTime )= orderTasks[completedTask];

            if(order.Status == OrderStatus.Completed)
            {
                Console.WriteLine($"\n[{count}/{orders.Count}] Order #{order.Id} -> {order.Status} " + 
                    $"after {Stopwatch.GetElapsedTime(startTime)} s");
            }
            else 
            { 
                Console.WriteLine($"\n[{count}/{orders.Count}] Order #{order.Id} -> {order.Status} " + 
                    $"({order.FailureReason}) after {Stopwatch.GetElapsedTime(startTime)} s");
            }
        }
        processingStopwatch.Stop();
        
        Console.WriteLine("\n===== Final Summary =====");
        Console.WriteLine("-----------------------------------");
        Console.WriteLine($"Total Orders: {orders.Count}");
        Console.WriteLine($"Completed Orders: {orders.Count(order => order.Status == OrderStatus.Completed)}");
        Console.WriteLine($"Failed Orders: {orders.Count(order => order.Status == OrderStatus.Failed)}");
        Console.WriteLine($"Rejected Orders: {orders.Count(order => order.Status == OrderStatus.Rejected)}");
        Console.WriteLine($"Paymet Failed Orders: {orders.Count(order => order.Status == OrderStatus.PaymentFailed)}");
        Console.WriteLine($"Total Duration: {processingStopwatch.ElapsedMilliseconds} ms");
    }

    private async Task TestCustomerDashboardAsyn(int customerId, CancellationToken ct = default)
    {
        try
        {
            CustomerDashboard customerDashboard = await _customerDashboardService.LoadAsync(customerId, ct);
            
            Console.WriteLine($"\n{customerDashboard.Customer.Name}");
            

            var orders = customerDashboard.Orders;

            Console.Write($"{orders.Count} orders, (");
            foreach(var order in orders)
            {
                Console.Write($" #{order.Id} {order.Status} ");
            }
            Console.WriteLine(")");

            var payments = customerDashboard.PaymentTransactions;
            Console.Write($"{payments.Count} payments, (");
            foreach(var payment in payments)
            {
                Console.Write($" #{payment.OrderId} {payment.Status} ");
            }
            Console.WriteLine(")");

            var emails = customerDashboard.Emails;
            Console.Write($"{emails.Count} emails (");
            foreach(var email in emails)
            {
                Console.Write($" #{email.OrderId} ");
            }
            Console.WriteLine(")\n");
        }
        catch(AggregateException ex)
        {
            foreach(var exception in ex.Flatten().InnerExceptions)
            {
                Console.WriteLine(exception.Message);
            }
            Console.WriteLine();
        }
        

        
    }
}