using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class ProductRepository
{
    private readonly JsonFileStore _jsonFileStore;
    
    private readonly SemaphoreSlim _stockSemaphore = new(1, 1);

    public ProductRepository(JsonFileStore jsonFileStore)
    {
        _jsonFileStore = jsonFileStore;
    }

    public async Task<List<Product>> GetAllAsync(CancellationToken ct = default)
    {
        //Log.Info("Opening database connection...");
        //await Task.Delay(200, ct);

        //Log.Info("Executing product query...");
        //await Task.Delay(Random.Shared.Next(300, 601), ct);

        return await GetProductsAsync(ct);
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var products = await GetAllAsync(ct);

        return products.FirstOrDefault(product => product.Id == id);
    }

    public async Task<bool> ReserveStockUnsafeAsync(int productId, int qty, CancellationToken ct = default)
    {
        Log.Info("Opening database connection...");
        await Task.Delay(200, ct);

        Log.Info("Begining transaction...");
        await Task.Delay(100, ct);

        var products = await _jsonFileStore.UnsafeReadAsync<Product>(DataFiles.ProductsFile, ct);

        if(products.Count() == 0)
            return false;

        Product? product = products.FirstOrDefault(product => product.Id == productId);

        if(product is null || product.StockQuantity < qty)
            return false;

        product.StockQuantity -= qty;
        
        Log.Info($"Updating product #{productId} stock...");
        await Task.Delay(400, ct);

        await _jsonFileStore.UnsafeWriteAsync<Product>(DataFiles.ProductsFile, products, ct);

        return true;
    }

    public async Task<bool> UpdateStockAsync(int productId, int qty, CancellationToken ct = default)
    {
        var products = await GetProductsAsync(ct);

        if(products.Count == 0)
            return false;

        Product? product = products.FirstOrDefault(product => product.Id == productId);

        if(product is null)
            return false;

        product.StockQuantity = qty;

        await _jsonFileStore.WriteAsync(DataFiles.ProductsFile, products, ct);

        return true;
    }
    
    public async Task<bool> ReserveStockAsync(int productId, int qty, CancellationToken ct = default)
    {
        await _stockSemaphore.WaitAsync(ct);
        try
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

            await _jsonFileStore.WriteAsync(DataFiles.ProductsFile, products, ct);

            Log.Info("Committing transaction...");
            await Task.Delay(200, ct);

            return true;
        }
        finally
        {
            _stockSemaphore.Release();
        }
    }

    public async Task<bool> ReleaseStockAsync(int productId, int qty, CancellationToken ct = default)
    {
        await _stockSemaphore.WaitAsync(ct);
     
        try
        {
            Log.Info("Opening database connection...");
            await Task.Delay(200, ct);

            Log.Info("Begining transaction...");
            await Task.Delay(100, ct);

            var products = await GetProductsAsync(ct);

            if(products.Count == 0)
                return false;

            Product? product = products.FirstOrDefault(product => product.Id == productId);

            if(product is null)
                return false;

            product.StockQuantity += qty;
            
            Log.Info("Updating product stock...");
            await Task.Delay(400, ct);

            await _jsonFileStore.WriteAsync(DataFiles.ProductsFile, products, ct);

            Log.Info("Committing transaction...");
            await Task.Delay(200, ct);

            return true;
        }
        finally
        {
            _stockSemaphore.Release();
        }
        
    }

    private async Task<List<Product>> GetProductsAsync(CancellationToken ct)
    {
        return (await _jsonFileStore.ReadAsync<Product>(DataFiles.ProductsFile, ct)).ToList();
    }
}