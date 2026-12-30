namespace OrderProcessing.Shared.Storage;

public static class DataFiles
{
    public readonly static string DataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
    public const string CustomersFile = "customers.json";
    public const string ProductsFile = "products.json";
    public const string CouponsFile = "coupons.json";
    public const string IncomingOrdersFile = "incoming_orders.json";
    public const string OrdersFile = "orders.json";
    public const string PaymentsFile = "payments.json";
    public const string EmailsFile = "emails.json";
    public const string EmailRetryFile = "email_retry.json";
    public const string InvoicesFolder = "invoices";
    public const string ReportsFolder = "reports";
}