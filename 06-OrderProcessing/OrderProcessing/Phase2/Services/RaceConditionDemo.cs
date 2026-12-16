using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase2.Services;

public class RaceConditionDemo
{
    private readonly ProductRepository _productRepository;
    public RaceConditionDemo(ProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task RunAsync(CancellationToken ct = default)
    {
        Console.WriteLine("================================");
        Console.WriteLine("       RACE CONDITION DEMO      ");
        Console.WriteLine("================================\n");

        await UnsafeDemo(ct);

        await SafeDemo(ct);
    }

    private async Task UnsafeDemo(CancellationToken ct = default)
    {
        await ResetProductStockAsync(ct);

        Task<bool> order10Task = _productRepository.ReserveStockUnsafeAsync(4, 1, ct);

        Task<bool> order11Task = _productRepository.ReserveStockUnsafeAsync(4, 1, ct);

        await Task.WhenAll(order10Task, order11Task);

        var order10Result = (await order10Task) ? "successful" : "failed";
        var order11Result = (await order11Task) ? "successful" : "failed";

        Console.WriteLine($"\nOrder #10 Stock reservation {order10Result}.");
        Console.WriteLine($"Order #11 Stock reservation {order11Result}.\n");
        
        var product = await _productRepository.GetByIdAsync(4, ct);
        Console.WriteLine($"Final stock for product #4: {product?.StockQuantity}\n");

        Console.WriteLine("Both orders reserved the same stock!");
        Console.WriteLine("Race Condition detected.\n");
    }
    
        private async Task SafeDemo(CancellationToken ct = default)
    {
        await ResetProductStockAsync(ct);

        Task<bool> order10Task = _productRepository.ReserveStockAsync(4, 1, ct);

        Task<bool> order11Task = _productRepository.ReserveStockAsync(4, 1, ct);

        await Task.WhenAll(order10Task, order11Task);

        var order10Result = (await order10Task) ? "successful" : "failed";
        var order11Result = (await order11Task) ? "successful" : "failed";

        Console.WriteLine($"\nOrder #10 Stock reservation {order10Result}.");
        Console.WriteLine($"Order #11 Stock reservation {order11Result}.\n");
        
        var product = await _productRepository.GetByIdAsync(4, ct);
        Console.WriteLine($"\nFinal stock for product #4: {product?.StockQuantity}\n");

        Console.WriteLine("\nOnly one order reserved the stock.");
        Console.WriteLine("Race Condition prevented.\n");
    }
    
    private async Task ResetProductStockAsync(CancellationToken ct = default)
    {
        await _productRepository.UpdateStockAsync(productId: 4, qty: 1, ct);
    }
    

}