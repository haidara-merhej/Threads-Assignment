using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase4.Services;

public class CustomerDashboardService
{   
    private readonly CustomerRepository _customerRepository;
    private readonly OrderRepository _orderRepository;
    private readonly EmailRepository _emailRepository;
    private readonly PaymentRepository _paymentRepository;
    private readonly IEnumerable<int> _failPaymentsForCustomerIds;
    public CustomerDashboardService(CustomerRepository customerRepository, OrderRepository orderRepository,
        EmailRepository emailRepository, PaymentRepository paymentRepository, 
        IEnumerable<int> failPaymentsForCustomerIds)
    {
        _customerRepository = customerRepository;
        _orderRepository = orderRepository;
        _emailRepository = emailRepository;
        _paymentRepository = paymentRepository;
        _failPaymentsForCustomerIds = failPaymentsForCustomerIds;
    }

    public async Task<CustomerDashboard> LoadAsync(int customerId, CancellationToken ct = default)
    {
        Task<Customer> customerTask = _customerRepository.GetByIdAsync(customerId, ct);
        Task<List<Order>> ordersTask = _orderRepository.GetByCustomerIdAsync(customerId, ct);
        Task<List<PaymentTransaction>> paymentsTask = _paymentRepository.GetByCustomerIdAsync(customerId, 
            _failPaymentsForCustomerIds.ToHashSet(), ct);
        Task<List<EmailMessage>> emailsTask = _emailRepository.GetByCustomerIdAsync(customerId, ct);

        Task[] tasks = [
            customerTask,
            ordersTask,
            paymentsTask,
            emailsTask
        ];

        var allTasks = Task.WhenAll(tasks);
        
        try
        {
            await allTasks;
        }
        catch(Exception)
        {
            var exceptions = allTasks.Exception!.Flatten().InnerExceptions;
            throw new AggregateException(exceptions);
        }

        return new CustomerDashboard(
            customer: await customerTask,
            orders: await ordersTask,
            paymentTransactions: await paymentsTask,
            emails: await emailsTask
        );
    }
}