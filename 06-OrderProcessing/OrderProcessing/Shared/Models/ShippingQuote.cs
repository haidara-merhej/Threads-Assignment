namespace OrderProcessing.Shared.Models;

public record ShippingQuote(string Carrier, decimal Price, double ElapsedMs);