using OrderProcessing.Shared.Models;

namespace OrderProcessing.Shared.Storage;

public static class ConfirmationTestData
{
    public static List<Customer> Customers =>
    [
        new() { Id = 1, Name = "Omar Hassan", Email = "omar@example.com", IsActive = true, LoyaltyTier = LoyaltyTier.Bronze },
        new() { Id = 2, Name = "Lina Ahmad", Email = "lina@example.com", IsActive = true, LoyaltyTier = LoyaltyTier.Silver },
        new() { Id = 3, Name = "Karim Saleh", Email = "karim@example.com", IsActive = true, LoyaltyTier = LoyaltyTier.Gold },
        new() { Id = 4, Name = "Maya Khaled", Email = "maya@example.com", IsActive = true, LoyaltyTier = LoyaltyTier.Bronze },
        new() { Id = 5, Name = "Yazan Nasser", Email = "yazan@example.com", IsActive = true, LoyaltyTier = LoyaltyTier.Silver },
        new() { Id = 6, Name = "Sara Ali", Email = "sara@example.com", IsActive = true, LoyaltyTier = LoyaltyTier.Gold },
        new() { Id = 7, Name = "Tarek Sami", Email = "tarek@example.com", IsActive = true, LoyaltyTier = LoyaltyTier.Bronze },
        new() { Id = 8, Name = "Rana Fadi", Email = "rana@example.com", IsActive = true, LoyaltyTier = LoyaltyTier.Silver },
        new() { Id = 9, Name = "Nour Adel", Email = "nour@example.com", IsActive = true, LoyaltyTier = LoyaltyTier.Gold },
        new() { Id = 10, Name = "Hadi Ziad", Email = "hadi@example.com", IsActive = true, LoyaltyTier = LoyaltyTier.Bronze }
    ];

    public static List<Order> Orders =>
    [
        new() { Id = 1001, CustomerId = 1, OrderItems = [new() { ProductId = 101, Quantity = 2, UnitPrice = 15.50m }], SubTotal = 31.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 35.00m, CreatedAt = new DateTime(2026, 12, 1) },
        new() { Id = 1002, CustomerId = 2, OrderItems = [new() { ProductId = 102, Quantity = 1, UnitPrice = 49.99m }, new() { ProductId = 103, Quantity = 2, UnitPrice = 8.00m }], SubTotal = 65.99m, Discount = 5.00m, ShippingCost = 0m, TotalAmount = 60.99m, CreatedAt = new DateTime(2026, 12, 2) },
        new() { Id = 1003, CustomerId = 3, OrderItems = [new() { ProductId = 104, Quantity = 1, UnitPrice = 120.00m }], SubTotal = 120.00m, Discount = 10.00m, ShippingCost = 5.00m, TotalAmount = 115.00m, CreatedAt = new DateTime(2026, 12, 3) },
        new() { Id = 1004, CustomerId = 1, OrderItems = [new() { ProductId = 105, Quantity = 3, UnitPrice = 7.50m }], SubTotal = 22.50m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 26.50m, CreatedAt = new DateTime(2026, 12, 4) },
        new() { Id = 1005, CustomerId = 4, OrderItems = [new() { ProductId = 106, Quantity = 1, UnitPrice = 35.00m }], SubTotal = 35.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 39.00m, CreatedAt = new DateTime(2026, 12, 5) },
        new() { Id = 1006, CustomerId = 5, OrderItems = [new() { ProductId = 107, Quantity = 2, UnitPrice = 18.25m }], SubTotal = 36.50m, Discount = 3.50m, ShippingCost = 4.00m, TotalAmount = 37.00m, CreatedAt = new DateTime(2026, 12, 6) },
        new() { Id = 1007, CustomerId = 6, OrderItems = [new() { ProductId = 108, Quantity = 1, UnitPrice = 75.00m }], SubTotal = 75.00m, Discount = 7.50m, ShippingCost = 0m, TotalAmount = 67.50m, CreatedAt = new DateTime(2026, 12, 7) },
        new() { Id = 1008, CustomerId = 2, OrderItems = [new() { ProductId = 109, Quantity = 4, UnitPrice = 6.25m }], SubTotal = 25.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 29.00m, CreatedAt = new DateTime(2026, 12, 8) },
        new() { Id = 1009, CustomerId = 7, OrderItems = [new() { ProductId = 110, Quantity = 1, UnitPrice = 210.00m }], SubTotal = 210.00m, Discount = 20.00m, ShippingCost = 5.00m, TotalAmount = 195.00m, CreatedAt = new DateTime(2026, 12, 9) },
        new() { Id = 1010, CustomerId = 8, OrderItems = [new() { ProductId = 111, Quantity = 2, UnitPrice = 12.00m }], SubTotal = 24.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 28.00m, CreatedAt = new DateTime(2026, 12, 10) },
        new() { Id = 1011, CustomerId = 9, OrderItems = [new() { ProductId = 112, Quantity = 1, UnitPrice = 89.90m }], SubTotal = 89.90m, Discount = 9.90m, ShippingCost = 0m, TotalAmount = 80.00m, CreatedAt = new DateTime(2026, 12, 11) },
        new() { Id = 1012, CustomerId = 10, OrderItems = [new() { ProductId = 113, Quantity = 3, UnitPrice = 11.00m }], SubTotal = 33.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 37.00m, CreatedAt = new DateTime(2026, 12, 12) },
        new() { Id = 1013, CustomerId = 3, OrderItems = [new() { ProductId = 114, Quantity = 2, UnitPrice = 24.50m }], SubTotal = 49.00m, Discount = 4.90m, ShippingCost = 4.00m, TotalAmount = 48.10m, CreatedAt = new DateTime(2026, 12, 13) },
        new() { Id = 1014, CustomerId = 4, OrderItems = [new() { ProductId = 115, Quantity = 1, UnitPrice = 16.75m }], SubTotal = 16.75m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 20.75m, CreatedAt = new DateTime(2026, 12, 14) },
        new() { Id = 1015, CustomerId = 5, OrderItems = [new() { ProductId = 116, Quantity = 1, UnitPrice = 145.00m }], SubTotal = 145.00m, Discount = 15.00m, ShippingCost = 5.00m, TotalAmount = 135.00m, CreatedAt = new DateTime(2026, 12, 15) },
        new() { Id = 1016, CustomerId = 6, OrderItems = [new() { ProductId = 117, Quantity = 2, UnitPrice = 9.99m }], SubTotal = 19.98m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 23.98m, CreatedAt = new DateTime(2026, 12, 16) },
        new() { Id = 1017, CustomerId = 7, OrderItems = [new() { ProductId = 118, Quantity = 1, UnitPrice = 59.00m }], SubTotal = 59.00m, Discount = 5.90m, ShippingCost = 4.00m, TotalAmount = 57.10m, CreatedAt = new DateTime(2026, 12, 17) },
        new() { Id = 1018, CustomerId = 8, OrderItems = [new() { ProductId = 119, Quantity = 5, UnitPrice = 3.50m }], SubTotal = 17.50m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 21.50m, CreatedAt = new DateTime(2026, 12, 18) },
        new() { Id = 1019, CustomerId = 9, OrderItems = [new() { ProductId = 120, Quantity = 1, UnitPrice = 320.00m }], SubTotal = 320.00m, Discount = 32.00m, ShippingCost = 5.00m, TotalAmount = 293.00m, CreatedAt = new DateTime(2026, 12, 19) },
        new() { Id = 1020, CustomerId = 10, OrderItems = [new() { ProductId = 121, Quantity = 2, UnitPrice = 14.00m }], SubTotal = 28.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 32.00m, CreatedAt = new DateTime(2026, 12, 20) },
        new() { Id = 1021, CustomerId = 1, OrderItems = [new() { ProductId = 122, Quantity = 1, UnitPrice = 42.00m }], SubTotal = 42.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 46.00m, CreatedAt = new DateTime(2026, 12, 21) },
        new() { Id = 1022, CustomerId = 2, OrderItems = [new() { ProductId = 123, Quantity = 1, UnitPrice = 99.00m }], SubTotal = 99.00m, Discount = 9.90m, ShippingCost = 0m, TotalAmount = 89.10m, CreatedAt = new DateTime(2026, 12, 22) },
        new() { Id = 1023, CustomerId = 3, OrderItems = [new() { ProductId = 124, Quantity = 2, UnitPrice = 13.00m }], SubTotal = 26.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 30.00m, CreatedAt = new DateTime(2026, 12, 23) },
        new() { Id = 1024, CustomerId = 4, OrderItems = [new() { ProductId = 125, Quantity = 1, UnitPrice = 180.00m }], SubTotal = 180.00m, Discount = 18.00m, ShippingCost = 5.00m, TotalAmount = 167.00m, CreatedAt = new DateTime(2026, 12, 24) },
        new() { Id = 1025, CustomerId = 5, OrderItems = [new() { ProductId = 126, Quantity = 3, UnitPrice = 5.00m }], SubTotal = 15.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 19.00m, CreatedAt = new DateTime(2026, 12, 25) },
        new() { Id = 1026, CustomerId = 6, OrderItems = [new() { ProductId = 127, Quantity = 1, UnitPrice = 64.00m }], SubTotal = 64.00m, Discount = 6.40m, ShippingCost = 4.00m, TotalAmount = 61.60m, CreatedAt = new DateTime(2026, 12, 26) },
        new() { Id = 1027, CustomerId = 7, OrderItems = [new() { ProductId = 128, Quantity = 2, UnitPrice = 27.50m }], SubTotal = 55.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 59.00m, CreatedAt = new DateTime(2026, 12, 27) },
        new() { Id = 1028, CustomerId = 8, OrderItems = [new() { ProductId = 129, Quantity = 1, UnitPrice = 230.00m }], SubTotal = 230.00m, Discount = 23.00m, ShippingCost = 5.00m, TotalAmount = 212.00m, CreatedAt = new DateTime(2026, 12, 28) },
        new() { Id = 1029, CustomerId = 9, OrderItems = [new() { ProductId = 130, Quantity = 2, UnitPrice = 19.50m }], SubTotal = 39.00m, Discount = 0m, ShippingCost = 4.00m, TotalAmount = 43.00m, CreatedAt = new DateTime(2026, 12, 29) },
        new() { Id = 1030, CustomerId = 10, OrderItems = [new() { ProductId = 131, Quantity = 1, UnitPrice = 55.00m }], SubTotal = 55.00m, Discount = 5.50m, ShippingCost = 4.00m, TotalAmount = 53.50m, CreatedAt = new DateTime(2026, 12, 30) }
    ];
}
