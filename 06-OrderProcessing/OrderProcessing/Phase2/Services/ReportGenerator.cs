using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase2.Services;

public class ReportGenerator
{
    private readonly OrderRepository _orderRepository;
    private readonly ProductRepository _productRepository;
    private readonly JsonFileStore _jsonFileStore;

    public ReportGenerator(OrderRepository orderRepository, ProductRepository productRepository,
        JsonFileStore jsonFileStore)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;    
        _jsonFileStore = jsonFileStore;
    }

    public async Task<Report> GenerateAsync(CancellationToken ct = default)
    {
        Report report = await BuildReportAsync(ct);

        string fileName = $"report_{DateTime.Now:yyyyMMdd_HHmmss}.json";
        string filePath = Path.Combine(DataFiles.ReportsFolder, fileName);

        await _jsonFileStore.WriteSingelAsync(filePath, report, ct);
        return report;
    }

    private async Task<Report> BuildReportAsync(CancellationToken ct = default)
    {
        Report report = new Report();

        var orders = await _orderRepository.GetAllAsync(ct);

        report.TotalOrders = orders.Count;
        report.CompletedCount = orders.Count(order => order.Status == OrderStatus.Completed);
        report.RejectedCount = orders.Count(order => order.Status == OrderStatus.Rejected);
        report.FailedCount = orders.Count(order => order.Status == OrderStatus.Failed);
        report.PaymentFailedCount = orders.Count(order => order.Status == OrderStatus.PaymentFailed);
        report.TotalRevenue = orders.Where(order => order.Status == OrderStatus.Completed)
                                    .Sum(order => order.TotalAmount);
        report.AverageOrderValue = Math.Round(report.TotalRevenue / report.CompletedCount, 2, MidpointRounding.AwayFromZero);
        report.GeneratedAt = DateTime.Now;

        var topSellingProductQuantity = orders.Where(order => order.Status == OrderStatus.Completed)
                                        .SelectMany(order => order.OrderItems)
                                        .AggregateBy(item => item.ProductId,
                                                    0,
                                                    (total, item) => 
                                                    total + item.Quantity)
                                        .Select(item => new {ProductId = item.Key, Quantity = item.Value})
                                        .OrderByDescending(item => item.Quantity)
                                        .ThenBy(item => item.ProductId)
                                        .FirstOrDefault();


        var topSellingProduct = await _productRepository.GetByIdAsync(topSellingProductQuantity!.ProductId, ct);

        report.TopSellingProduct = topSellingProduct!.Name;
        report.TopSellingQuantity = topSellingProductQuantity.Quantity;

        return report;
    }
}