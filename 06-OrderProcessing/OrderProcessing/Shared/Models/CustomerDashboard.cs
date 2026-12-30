namespace OrderProcessing.Shared.Models;

public class CustomerDashboard
{
    public Customer Customer { get;}
    public  IReadOnlyList<Order> Orders { get; }
    public IReadOnlyList<PaymentTransaction> PaymentTransactions { get; }
    public IReadOnlyList<EmailMessage> Emails { get; }

    public CustomerDashboard(Customer customer, List<Order> orders, List<PaymentTransaction> paymentTransactions,
        List<EmailMessage> emails)
    {
        Customer = customer;
        Orders = orders.AsReadOnly();
        PaymentTransactions = paymentTransactions.AsReadOnly();
        Emails = emails.AsReadOnly();
    }
}