using OrderProcessing.Shared.Logging;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase1.Repositories;

public class SyncCouponRepository
{
    private readonly JsonFileStore _jsonFileStore;

    public SyncCouponRepository(JsonFileStore jsonFileStore)
    {
        _jsonFileStore = jsonFileStore;
    }

    private List<Coupon> GetAll()
    {
        Log.Info("Opening database connection...");
        Thread.Sleep(200);

        Log.Info("Executing coupon query...");
        Thread.Sleep(Random.Shared.Next(300, 601));

        return _jsonFileStore.Read<Coupon>(DataFiles.CouponsFile).ToList();
    }

    public Coupon? GetByCode(string code)
    {
        List<Coupon> coupons = GetAll();

        if(coupons.Count() == 0)
            return null;

        return coupons.FirstOrDefault(coupon => string.Equals(coupon.Code, code, 
            StringComparison.OrdinalIgnoreCase));      
    }
}