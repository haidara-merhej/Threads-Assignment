using OrderProcessing.Shared.Models;

namespace OrderProcessing.Shared.Storage;

public class DataSeeder
{
    private IEnumerable<Customer> _customers = [
        new Customer{Id = 1, Name = "Ahmed Ali", Email = "ahmed.ali@example.com" , IsActive = true, LoyaltyTier = LoyaltyTier.Gold},
        new Customer{Id = 2, Name = "Sara Mohamed", Email = "sara.amohammed@example.com" , IsActive = true, LoyaltyTier = LoyaltyTier.Silver},
        new Customer{Id = 3, Name = "Omar Hassan", Email = "omar.hassan@example.com" , IsActive = true, LoyaltyTier = LoyaltyTier.Bronze},
        new Customer{Id = 4, Name = "Mona Ibrahim", Email = "mona.ibrahim@example.com" , IsActive = false, LoyaltyTier = LoyaltyTier.Silver},
        new Customer{Id = 5, Name = "Youssef Adel", Email = "youssef.adel@example.com" , IsActive = true, LoyaltyTier = LoyaltyTier.Gold},
        new Customer{Id = 6, Name = "Nour Khaled", Email = "nour.khaled@example.com" , IsActive = true, LoyaltyTier = LoyaltyTier.Bronze},
        new Customer{Id = 7, Name = "Karim Samir", Email = "karim.samir@example.com" , IsActive = true, LoyaltyTier = LoyaltyTier.Silver},
        new Customer{Id = 8, Name = "Laila Mahmoud", Email = "laila.mahmoud@example.com" , IsActive = true, LoyaltyTier = LoyaltyTier.Gold},
        new Customer{Id = 9, Name = "Hassan Tarek", Email = "hassan.tarek@example.com" , IsActive = true, LoyaltyTier = LoyaltyTier.Bronze},
        new Customer{Id = 10, Name = "Dina Fathy", Email = "dina.fathy@example.com" , IsActive = true, LoyaltyTier = LoyaltyTier.Silver}
    ];

    private IEnumerable<Product> _products = [
        new Product { Id = 1, Name = "Laptop", Price = 1200.00m, StockQuantity = 10, WeightKg = 2.2m},
        new Product { Id = 2, Name = "Smartphone", Price = 800.00m, StockQuantity = 15, WeightKg = 0.4m},
        new Product { Id = 3, Name = "Wireless Mouse", Price = 25.00m, StockQuantity = 2, WeightKg = 0.1m},
        new Product { Id = 4, Name = "Mechanical Keyboard", Price = 90.00m, StockQuantity = 1, WeightKg = 0.9m},
        new Product { Id = 5, Name = "USB-C Hub", Price = 45.00m, StockQuantity = 30, WeightKg = 0.2m},
        new Product { Id = 6, Name = "Headphones", Price = 150.00m, StockQuantity = 12, WeightKg = 0.3m},
        new Product { Id = 7, Name = "27\" Monitor", Price = 350.00m, StockQuantity = 6, WeightKg = 5.0m},
        new Product { Id = 8, Name = "Webcam", Price = 70.00m, StockQuantity = 20, WeightKg = 0.2m}
    ];

    private IEnumerable<Coupon> _coupons = [
        new Coupon { Code = "SAVE10", DiscountPercent = 10, ExpiryDate = DateTime.Today.AddDays(180)},
        new Coupon { Code = "WELCOME15", DiscountPercent = 15, ExpiryDate = DateTime.Today.AddDays(90)},
        new Coupon { Code = "FLASH20", DiscountPercent = 20, ExpiryDate = DateTime.Today.AddDays(7)},
        new Coupon { Code = "OLD20", DiscountPercent = 20, ExpiryDate = DateTime.Today.AddDays(30)}
    ];

    private IEnumerable<Order> _incomingOrders = [
        new()
        {
            Id = 1, CustomerId = 1, OrderItems = 
            [ 
                new() {ProductId = 1, Quantity = 1, UnitPrice = 0},
                new() {ProductId = 3, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = "SAVE10", SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now, FailureReason = null, TransactionId = null
        },
        new() 
        {
            Id = 2, CustomerId = 2, OrderItems = 
            [ 
                new() {ProductId = 2, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 3, CustomerId = 3, 
            OrderItems = 
            [ 
                new() {ProductId = 5, Quantity = 2, UnitPrice = 0},
                new() {ProductId = 8, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = "WELCOME15", SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 4, CustomerId = 4, 
            OrderItems = 
            [ 
                new() {ProductId = 6, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 5, CustomerId = 5, 
            OrderItems = 
            [ 
                new() {ProductId = 7, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 6, CustomerId = 6, 
            OrderItems = 
            [ 
                new() {ProductId = 5, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = "FLASH20", SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 7, CustomerId = 7, 
            OrderItems = 
            [ 
                new() {ProductId = 6, Quantity = 1, UnitPrice = 0},
                new() {ProductId = 8, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 8, CustomerId = 8, 
            OrderItems = 
            [ 
                new() {ProductId = 1, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = "SAVE10", SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 9, CustomerId = 9, 
            OrderItems = 
            [ 
                new() {ProductId = 3, Quantity = 5, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 10, CustomerId = 10, 
            OrderItems = 
            [ 
                new() {ProductId = 4, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 11, CustomerId = 1, 
            OrderItems = 
            [ 
                new() {ProductId = 4, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 12, CustomerId = 2, 
            OrderItems = 
            [ 
                new() {ProductId = 2, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = "OLD20", SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 12, CustomerId = 2, 
            OrderItems = 
            [ 
                new() {ProductId = 2, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = "OLD20", SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 13, CustomerId = 3, 
            OrderItems = 
            [ 
                new() {ProductId = 6, Quantity = 2, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 14, CustomerId = 5, 
            OrderItems = 
            [ 
                new() {ProductId = 8, Quantity = 2, UnitPrice = 0},
                new() {ProductId = 5, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = "WELCOME15", SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 15, CustomerId = 99, 
            OrderItems = 
            [ 
                new() {ProductId = 2, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 16, CustomerId = 6, 
            OrderItems = 
            [ 
                new() {ProductId = 7, Quantity = 1, UnitPrice = 0},
                new() {ProductId = 5, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 17, CustomerId = 7, 
            OrderItems = 
            [ 
                new() {ProductId = 2, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = "SAVE10", SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 18, CustomerId = 8, 
            OrderItems = 
            [ 
                new() {ProductId = 6, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = "FAKE50", SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 19, CustomerId = 9, 
            OrderItems = 
            [ 
                new() {ProductId = 8, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = null, SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        },
        new() 
        {
            Id = 20, CustomerId = 10, 
            OrderItems = 
            [ 
                new() {ProductId = 1, Quantity = 1, UnitPrice = 0},
                new() {ProductId = 6, Quantity = 1, UnitPrice = 0}
            ], 
            CouponCode = "FLASH20", SubTotal = 0, Discount = 0, ShippingCost = 0, TotalAmount = 0,
            Status = OrderStatus.Pending, CreatedAt = DateTime.Now
        }
    ];

    JsonFileStore _fileStore = new();

    public async Task ResetAsync(CancellationToken ct = default)
    {
        ReCreateFiles();
        
        Task task1 = WriteSeedFileAsync(DataFiles.CustomersFile, _customers, ct);
        Task task2 = WriteSeedFileAsync(DataFiles.ProductsFile, _products, ct);
        Task task3 = WriteSeedFileAsync(DataFiles.CouponsFile, _coupons, ct);
        Task task4 = WriteSeedFileAsync(DataFiles.IncomingOrdersFile, _incomingOrders, ct);
        Task task5 = WriteSeedFileAsync(DataFiles.EmailRetryFile, Enumerable.Empty<EmailMessage>(), ct);
        Task task6 = WriteSeedFileAsync(DataFiles.EmailsFile, Enumerable.Empty<EmailMessage>(), ct);
        Task task7 = WriteSeedFileAsync(DataFiles.OrdersFile, Enumerable.Empty<Order>(), ct);
        Task task8 = WriteSeedFileAsync(DataFiles.PaymentsFile, Enumerable.Empty<PaymentTransaction>(), ct);
        
        await Task.WhenAll(task1, task2, task3, task4, task5, task6, task7, task8);
    }

    private void ReCreateFiles()
    {
        string dataDirectory = DataFiles.DataDirectory;

        if (Directory.Exists(dataDirectory))
        {
            Directory.Delete(dataDirectory, recursive: true);
        }
        Directory.CreateDirectory(dataDirectory);

        Directory.CreateDirectory(Path.Combine(dataDirectory, DataFiles.InvoicesFolder));
        Directory.CreateDirectory(Path.Combine(dataDirectory, DataFiles.ReportsFolder));

        string[] jsonFiles = [
            Path.Combine(dataDirectory, DataFiles.CustomersFile),
            Path.Combine(dataDirectory, DataFiles.CouponsFile),
            Path.Combine(dataDirectory, DataFiles.EmailRetryFile),
            Path.Combine(dataDirectory, DataFiles.EmailsFile),
            Path.Combine(dataDirectory, DataFiles.IncomingOrdersFile),
            Path.Combine(dataDirectory, DataFiles.OrdersFile),
            Path.Combine(dataDirectory, DataFiles.PaymentsFile),
            Path.Combine(dataDirectory, DataFiles.ProductsFile)
        ];

        foreach(var filePath in jsonFiles)
        {
            using(File.Create(filePath))
            {
            }
        }
    }

    private async Task WriteSeedFileAsync<T>(string fileName, IEnumerable<T> data, CancellationToken ct = default)
    {
        await _fileStore.WriteAsync(fileName, data, ct);

        Console.WriteLine($"[Seeder] {fileName} -> {data.Count()} records");
    } 
}