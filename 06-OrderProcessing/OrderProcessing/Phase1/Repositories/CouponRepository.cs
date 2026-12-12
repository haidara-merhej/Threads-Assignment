using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class CouponRepository
{
    private readonly JsonFileStore _jsonFileStore;

    public CouponRepository(JsonFileStore jsonFileStore)
    {
        _jsonFileStore = jsonFileStore;
    }

    private async Task<List<Coupon>> GetAllAsync(CancellationToken ct = default)
    {
        Log.Info("Opening database connection...");
        await Task.Delay(200, ct);

        Log.Info("Executing coupon query...");
        await Task.Delay(Random.Shared.Next(300, 601));

        return (await _jsonFileStore.ReadAsync<Coupon>(DataFiles.CouponsFile, ct)).ToList();
    }

    public async Task<Coupon?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        List<Coupon> coupons = await GetAllAsync(ct);

        if(coupons.Count() == 0)
            return null;

        return coupons.FirstOrDefault(coupon => string.Equals(coupon.Code, code, 
            StringComparison.OrdinalIgnoreCase));      
    }
} 