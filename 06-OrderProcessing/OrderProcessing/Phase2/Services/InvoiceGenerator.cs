using System.Text;
using OrderProcessing.Shared.Models;
using OrderProcessing.Shared.Storage;

namespace OrderProcessing.Phase2.Services;

public class InvoiceGenerator
{
    public async Task GenerateAsync(Order order, CancellationToken ct = default)
    {
        Task task = Task.Run(() =>
        {
            long result = 0;
            for(int i = 0; i < 20_000_000; i++)
            {
                result += i;
            }            
        });

        string invoiceContent = CreateInvoice(order);

        string filePath = Path.Combine(DataFiles.DataDirectory, DataFiles.InvoicesFolder, $"invoice_{order.Id}.txt");

        await using(StreamWriter writer = new StreamWriter(filePath, append: false, encoding: Encoding.UTF8))
        {
            await writer.WriteAsync(invoiceContent.AsMemory(), ct);
            await writer.FlushAsync(ct);
        }
    }

    public string CreateInvoice(Order order)
    {
        StringBuilder invoice = new StringBuilder();

        invoice.AppendLine("=====================================");
        invoice.AppendLine("                INVOICE              ");
        invoice.AppendLine("=====================================");
        invoice.AppendLine();

        invoice.AppendLine($" Order Id: {order.Id}");
        invoice.AppendLine($" Customer Id: {order.CustomerId}");
        invoice.AppendLine();

        invoice.AppendLine(" ------------------------------------");
        invoice.AppendLine(" Items:");
        invoice.AppendLine(" ------------------------------------");    

        foreach(var item in order.OrderItems)
        {
            invoice.AppendLine($" Product Id: {item.ProductId}");
            invoice.AppendLine($" Quantity: {item.Quantity}");
            invoice.AppendLine($" Unit Price: {item.UnitPrice:F2}");
            invoice.AppendLine($" Line Total: {item.Quantity * item.UnitPrice:F2}");
            invoice.AppendLine();
        }

        invoice.AppendLine(" ------------------------------------");
        invoice.AppendLine($" SubTotal: {order.SubTotal:F2}");
        invoice.AppendLine($" Discount: {order.Discount:F2}");
        invoice.AppendLine($" Shipping Cost: {order.ShippingCost:F2}");
        invoice.AppendLine(" ------------------------------------");
        invoice.AppendLine($" Total Amount: {order.TotalAmount:F2}");
        invoice.AppendLine("=====================================");

        return invoice.ToString();
    }
}