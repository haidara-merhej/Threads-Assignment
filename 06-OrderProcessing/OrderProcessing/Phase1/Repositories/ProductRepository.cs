using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class ProductRepository
{
    private readonly JsonFileStore _jsonFileStore;

    public ProductRepository(JsonFileStore jsonFileStore)
    {
        _jsonFileStore = jsonFileStore;
    }

    public async Task<List<Product>> GetAllAsync(CancellationToken ct = default)
    {
        Log.Info("Opening database connection...");
        await Task.Delay(200, ct);

        Log.Info("Executing product query...");
        await Task.Delay(Random.Shared.Next(300, 601), ct);

        return await GetProductsAsync(ct);
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var products = await GetAllAsync(ct);

        return products.FirstOrDefault(product => product.Id == id);
    }

    public async Task<bool> ReserveStockAsync(int productId, int qty, CancellationToken ct)
    {
        Log.Info("Opening database connection...");
        await Task.Delay(200, ct);

        Log.Info("Begining transaction...");
        await Task.Delay(100, ct);

        var products = await GetProductsAsync(ct);

        if(products.Count == 0)
            return false;

        Product? product = products.FirstOrDefault(product => product.Id == productId);

        if(product is null || product.StockQuantity < qty)
            return false;

        product.StockQuantity -= qty;
        
        Log.Info("Updating product stock...");
        await Task.Delay(400, ct);

        await _jsonFileStore.WriteAsync<Product>(DataFiles.ProductsFile, products, ct);

        Log.Info("Committing transaction...");
        await Task.Delay(200, ct);

        return true;
    }

    private async Task<List<Product>> GetProductsAsync(CancellationToken ct)
    {
        return (await _jsonFileStore.ReadAsync<Product>(DataFiles.ProductsFile, ct)).ToList();
    }

}