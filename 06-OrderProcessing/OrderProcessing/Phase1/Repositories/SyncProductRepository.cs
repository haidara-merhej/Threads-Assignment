using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class SyncProductRepository
{
    private readonly JsonFileStore _jsonFileStore;

    public SyncProductRepository(JsonFileStore jsonFileStore)
    {
        _jsonFileStore = jsonFileStore;
    }

    public List<Product> GetAll()
    {
        Log.Info("Opening database connection...");
        Thread.Sleep(200);

        Log.Info("Executing product query...");
        Thread.Sleep(Random.Shared.Next(300, 601));

        return GetProducts();
    }

    public Product? GetById(int id)
    {
        var products = GetAll();

        return products.FirstOrDefault(product => product.Id == id);
    }

    public bool ReserveStock(int productId, int qty)
    {
        Log.Info("Opening database connection...");
        Thread.Sleep(200);

        Log.Info("Begining transaction...");
        Thread.Sleep(100);

        var products = GetProducts();

        if(products.Count == 0)
            return false;

        Product? product = products.FirstOrDefault(product => product.Id == productId);

        if(product is null || product.StockQuantity < qty)
            return false;

        product.StockQuantity -= qty;
        
        Log.Info("Updating product stock...");
        Thread.Sleep(400);

        _jsonFileStore.Write<Product>(DataFiles.ProductsFile, products);

        Log.Info("Committing transaction...");
        Thread.Sleep(200);

        return true;
    }

    private List<Product> GetProducts()
    {
        return _jsonFileStore.Read<Product>(DataFiles.ProductsFile).ToList();
    }

    public bool ReleaseStock(int productId, int qty)
    {
        Log.Info("Opening database connection...");
        Thread.Sleep(200);

        Log.Info("Begining transaction...");
        Thread.Sleep(100);

        var products = GetProducts();

        if(products.Count == 0)
            return false;

        Product? product = products.FirstOrDefault(product => product.Id == productId);

        if(product is null)
            return false;

        product.StockQuantity += qty;
        
        Log.Info("Updating product stock...");
        Thread.Sleep(400);

        _jsonFileStore.Write(DataFiles.ProductsFile, products);

        Log.Info("Committing transaction...");
        Thread.Sleep(200);

        return true;
    }
}