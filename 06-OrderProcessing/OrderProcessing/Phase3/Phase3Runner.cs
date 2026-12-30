using System.Diagnostics;
using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Phase3.Services;
using OrderProcessing.Phase3.Services.SyncServices;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase3;

public class Phase3Runner
{
    private readonly OrderProcessor _normalOrderProcessor;
    private readonly OrderProcessor _comparisonOrderProcessor;
    private readonly SyncOrderProcessor _syncOrderProcessor;
    private readonly DataSeeder _dataSeeder;
    private readonly IncomingOrderRepository _incomingOrderRepository;
    private readonly OrderRepository _orderRepository;
    private readonly CustomerRepository _customerRepository;
    public Phase3Runner(DataSeeder dataSeeder, OrderProcessor normalOrderProcessor, 
        SyncOrderProcessor syncOrderProcessor, OrderProcessor comparisonOrderProcessor,
        IncomingOrderRepository incomingOrders, OrderRepository orderRepository, CustomerRepository customerRepository)
    {
        _dataSeeder = dataSeeder;
        _normalOrderProcessor = normalOrderProcessor;
        _comparisonOrderProcessor = comparisonOrderProcessor;
        _syncOrderProcessor = syncOrderProcessor;
        _incomingOrderRepository = incomingOrders;
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;
    }
    
    public async Task RunAsync(CancellationToken ct = default)
    {
        try
        {
            await _dataSeeder.ResetAsync(ct);

            await ProcessAllOrdersAsync(ct);

            await _dataSeeder.ResetAsync(ct);

            await RunComparisonAsync(ct);

            await _dataSeeder.ResetAsync(ct);

            await ProcessAllOrdersAsync(ct);

            var order = (await _orderRepository.GetAllAsync(ct)).FirstOrDefault(order => order.Id == 1);
            var customer = await _customerRepository.GetByIdAsync(1, ct);

            await _normalOrderProcessor.ProcessOrderWithoutAwaitAsync(order!, customer!, ct);
        }
        catch(OperationCanceledException)
        {
            Console.WriteLine("phase 3 cancelled.");
        }

    }


    private async Task ProcessAllOrdersAsync(CancellationToken ct = default)
    {
        try
        {
            List<Order> orders = await _incomingOrderRepository.GetAllAsync(ct);

            List<Task<bool>> tasks = new List<Task<bool>>();

            Stopwatch processingStopwatch = Stopwatch.StartNew();
            foreach(var order in orders)
            {
                ct.ThrowIfCancellationRequested();
                tasks.Add(_normalOrderProcessor.ProcessOrderAsync(order, ct));
            }

            bool[] results = new bool[tasks.Count];
            try
            {
                results = await Task.WhenAll(tasks);
            }
            catch(OperationCanceledException)
            {
                throw;
            }
            

            processingStopwatch.Stop();

            var completedOrders = results.Count(result => result);
            var failedOrders = results.Count(result => !result);

            Console.WriteLine("\n===== Processing All Orders =====");
            Console.WriteLine("-----------------------------------");
            Console.WriteLine($"Total Orders: {orders.Count}");
            Console.WriteLine($"Completed Orders: {completedOrders}");
            Console.WriteLine($"Failed Orders: {failedOrders}");
            Console.WriteLine($"Total Duration: {processingStopwatch.ElapsedMilliseconds} ms");
        }
        catch(OperationCanceledException)
        {
            throw;
        }

    }
   
    private async Task RunComparisonAsync(CancellationToken ct = default)
    {
        List<Order> syncOrders = _incomingOrderRepository.GetAll().Take(10).ToList();
        Console.WriteLine("\nSync Orders: " + syncOrders.Count);
        RunSyncComparison(syncOrders);

        await _dataSeeder.ResetAsync(ct);
 
        List<Order> asyncOrders = (await _incomingOrderRepository.GetAllAsync(ct)).Take(10).ToList();

        await RunAsyncComparison(asyncOrders, ct);
    }
    
    private void RunSyncComparison(List<Order> comparisonOrders)
    {
        List<Thread> threads = new List<Thread>();
        List<bool> results = new List<bool>();

        Stopwatch processingStopwatch = Stopwatch.StartNew();

        for(int i = 0; i < comparisonOrders.Count; i++)
        {
            threads.Add(new Thread(() =>
            {
               results.Add(_syncOrderProcessor.ProcessOrder(comparisonOrders[i])); 
            }));

            threads[i].Start();
        }

        foreach(Thread thread in threads)
            thread.Join();

        processingStopwatch.Stop();

        var completedOrders = results.Count(result => result);
        var failedOrders = results.Count(result => !result);

        Console.WriteLine("\n===== Sync Comparison =====");
        Console.WriteLine("-----------------------------");
        Console.WriteLine($"Execution Time: {processingStopwatch.ElapsedMilliseconds} ms");
        Console.WriteLine($"Threads Used: {threads.Count()}");
        Console.WriteLine($"ThreadPool.ThreadCount: {ThreadPool.ThreadCount}");
        Console.WriteLine($"Completed Orders: {completedOrders}");
        Console.WriteLine($"Failed Orders: {failedOrders}\n");
    }

    private async Task RunAsyncComparison(List<Order> comparisonOrders, CancellationToken ct = default)
    {
        List<Task<bool>> tasks = new List<Task<bool>>();

        Stopwatch processingStopwatch = Stopwatch.StartNew();

        foreach(var order in comparisonOrders)
        {
           tasks.Add(_comparisonOrderProcessor.ProcessOrderAsync(order, ct));
        }

        var results = new List<bool>();

        foreach(var task in tasks)
        {
            results.Add(await task);
        }

        processingStopwatch.Stop();

        var completedOrders = results.Count(result => result);
        var failedOrders = results.Count(result => !result);

        Console.WriteLine("\n===== Async Comparison =====");
        Console.WriteLine("-----------------------------");
        Console.WriteLine($"Execution Time: {processingStopwatch.ElapsedMilliseconds} ms");
        Console.WriteLine($"ThreadPool.ThreadCount: {ThreadPool.ThreadCount}");
        Console.WriteLine($"Completed Orders: {completedOrders}");
        Console.WriteLine($"Failed Orders: {failedOrders}\n");
    }
}