using System.Diagnostics;
using System.Net.Http.Headers;
using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Phase1.Services;
using OrderProcessing.Phase2.Services;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase2;

public class Phase2Runner
{
    private readonly OrderPricer _orderPricer;
    private readonly OrderRepository _orderRepository;
    private readonly IncomingOrderRepository _incomingOrderRepository;
    private readonly RaceConditionDemo _raceConditionDemo;
    private readonly DataSeeder _dataSeeder;
    private readonly OrderValidator _orderValidator;
    private readonly OrderProcessorV2 _orderProcessorV2;
    private readonly ProductRepository _productRepository;
    private readonly ReportGenerator _reportGenerator;
    public Phase2Runner(OrderRepository orderRepository, OrderPricer orderPricer, 
        RaceConditionDemo raceConditionDemo, DataSeeder dataSeeder, OrderValidator orderValidator, 
        OrderProcessorV2 orderProcessorV2, ProductRepository productRepository, 
        IncomingOrderRepository incomingOrderRepository, ReportGenerator reportGenerator)
    {
        _orderRepository = orderRepository;
        _incomingOrderRepository = incomingOrderRepository;
        _orderPricer = orderPricer;
        _raceConditionDemo = raceConditionDemo;
        _dataSeeder = dataSeeder;
        _orderValidator = orderValidator;
        _orderProcessorV2 = orderProcessorV2;
        _productRepository = productRepository;
        _reportGenerator = reportGenerator;
    }

    public async Task RunAsync(CancellationToken ct = default)
    {
        try
        {
            await _dataSeeder.ResetAsync(ct);

            // Race Condition Demo
            await _raceConditionDemo.RunAsync(ct);

            await _dataSeeder.ResetAsync(ct);

            // Sequential vs Concurrent Comparison
            await ComparePricingPerformanceAsync(ct);

            // Process all validated orders concurrently
            await ProcessAllValidatedOrdersAsync(ct);

            // Report generation
            Task<Report> reportTask = _reportGenerator.GenerateAsync(ct);
            Console.WriteLine("Generating report...");
            Report report = await reportTask;
        }
        catch(OperationCanceledException)
        {
            Console.WriteLine("Phase 2 cancelled.");
        }

    }
    
    private async Task ProcessAllValidatedOrdersAsync(CancellationToken ct = default)
    {
        List<Order> orders = await _incomingOrderRepository.GetAllAsync(ct);

        await ValidateAllOrdersAsync(orders, ct);

        var validatedOrders = orders.Where(order => order.Status == OrderStatus.Validated).ToList();
        Console.WriteLine($"Validated Orders: {validatedOrders.Count}");

        Task<bool>[] tasks = new Task<bool>[validatedOrders.Count];

        Stopwatch processingStopwatch = Stopwatch.StartNew();

        List<List<OrderItem>> reservedItemsLists = validatedOrders.Select(_ => new List<OrderItem>()).ToList();

        for(int i = 0; i < validatedOrders.Count; i++)
        {
            tasks[i] = _orderProcessorV2.ProcessValidatedOrderAsync(validatedOrders[i], reservedItemsLists[i], ct);
        }
        

        Console.WriteLine($"First task status: {tasks[0].Status}");

        await Task.Delay(1000);

        foreach(var task in tasks)
            Console.WriteLine($"Task status: {task.Status}");


        for(int i = 0; i < tasks.Count(); i++)
        {
            try
            {
               bool result = await tasks[i];
            }
            catch(Exception ex)
            {
                Console.WriteLine($"Task Status: {tasks[i].Status}");
            

                Order failedOrder = validatedOrders[i];
                failedOrder.Status = OrderStatus.Failed;
                failedOrder.FailureReason = ex.Message;
                Console.WriteLine($"Order #{failedOrder.Id}: {failedOrder.FailureReason}");
                List<OrderItem> reservedItems = reservedItemsLists[i];
                foreach(var item in reservedItems)
                {
                    await _productRepository.ReleaseStockAsync(item.ProductId, item.Quantity, ct);
                }
                
                await _orderRepository.SaveAsync(failedOrder);
            }
        }

        processingStopwatch.Stop();
        
        Console.WriteLine("\nFinal Task Statuses:");
        for(int i = 0; i < validatedOrders.Count; i++)
        {
            Console.WriteLine($"Order #{validatedOrders[i].Id}: {tasks[i].Status}");
        }

        Console.WriteLine($"Total Processing Time: {processingStopwatch.ElapsedMilliseconds} ms");
    }
    
    private async Task ValidateAllOrdersAsync(List<Order>orders, CancellationToken ct = default)
    {
        Task[] tasks = new Task[orders.Count];
        for(int i = 0; i < orders.Count; i++)
        {
            tasks[i] = _orderValidator.ValidateOrderAsync(orders[i], ct);
        }

        await Task.WhenAll(tasks);
    }

    private async Task ComparePricingPerformanceAsync(CancellationToken ct = default)
    {
        var orders = await _orderRepository.GetAllAsync(ct);

        var order = orders.FirstOrDefault(order => order.Id == 1);

        // Concurrently
        var concurrentOrder = order!.Clone();

        Stopwatch concurrentStopwatch = Stopwatch.StartNew();

        await _orderPricer.PriceOrderAsync(concurrentOrder, ct);

        concurrentStopwatch.Stop();
        var concurrentTime = concurrentStopwatch.ElapsedMilliseconds;

        // Sequentially
        var sequentialOrder = order!.Clone();

        Stopwatch sequentialStopwatch = Stopwatch.StartNew();

        await _orderPricer.PriceOrderSequentialAsync(sequentialOrder, ct);

        sequentialStopwatch.Stop();
        var sequentialTime = sequentialStopwatch.ElapsedMilliseconds;

        Console.WriteLine($"Concurrent: {concurrentTime} ms");        
        Console.WriteLine($"Sequential: {sequentialTime} ms");
    }
}