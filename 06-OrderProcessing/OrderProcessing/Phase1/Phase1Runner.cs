using System.Diagnostics;
using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Phase1.Services;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1;

public class Phase1Runner
{
    private readonly DataSeeder _dataSeeder;
    private readonly IncomingOrderRepository _incomingOrderRepository;
    private readonly SyncOrderValidator _syncOrderValidator;
    private readonly OrderValidator _orderValidator;
    private readonly OrderRepository _orderRepository;

    public Phase1Runner(DataSeeder dataSeeder, IncomingOrderRepository incomingOrderRepository,
        SyncOrderValidator syncOrderValidator, OrderValidator orderValidator, OrderRepository orderRepository)
    {
        _dataSeeder = dataSeeder;
        _incomingOrderRepository = incomingOrderRepository;
        _syncOrderValidator = syncOrderValidator;
        _orderValidator = orderValidator;
        _orderRepository = orderRepository;
    }

    public async Task RunAsync(CancellationToken ct = default)
    {
        try
        {

            await _dataSeeder.ResetAsync(ct);

            var incomingOrders = _incomingOrderRepository.GetAll();

            // Sync Run
            Stopwatch stopwatch = Stopwatch.StartNew();

            foreach(var incomingOrder in incomingOrders)
            {
                _syncOrderValidator.ValidateOrder(incomingOrder);
            }

            stopwatch.Stop();

            var syncElapsedTime = stopwatch.Elapsed.TotalSeconds;

            // Reset before async run
            await _dataSeeder.ResetAsync(ct);

            incomingOrders = await _incomingOrderRepository.GetAllAsync(ct);

            Stopwatch asyncStopWatch = Stopwatch.StartNew();

            foreach(var incomingOrder in incomingOrders)
            {
                await _orderValidator.ValidateOrderAsync(incomingOrder, ct);
            }

            asyncStopWatch.Stop();

            var asyncElapsedTime = asyncStopWatch.Elapsed.TotalSeconds;

            await PrintSummary(syncElapsedTime, asyncElapsedTime, ct);
        }
        catch(OperationCanceledException)
        {
            Console.WriteLine("Phase 1 cancelled.");
        }
    }

    private async Task PrintSummary(double syncTime, double asyncTime, CancellationToken ct = default)
    {
        var orders = await _orderRepository.GetAllAsync(ct);

        var validatedOrders = await _orderRepository.GetByStatusAsync(OrderStatus.Validated, ct);

        var rejectedOrders = await _orderRepository.GetByStatusAsync(OrderStatus.Rejected, ct);

        Console.WriteLine("===== Validation Summary =====");
        Console.WriteLine($"Total Orders: {orders.Count}");
        Console.WriteLine($"Validated:     {validatedOrders.Count}");
        Console.WriteLine($"Rejected:      {rejectedOrders.Count}");
        foreach(var order in rejectedOrders)
        {
            Console.WriteLine($"  - Order #{order.Id}:  {order.FailureReason}");
        }
        Console.WriteLine($"Sync Time:  {syncTime:F1} seconds");
        Console.WriteLine($"Async Time: {asyncTime:F1} seconds");
        Console.WriteLine($"orders.json now contains {orders.Count} records.");

    }
}