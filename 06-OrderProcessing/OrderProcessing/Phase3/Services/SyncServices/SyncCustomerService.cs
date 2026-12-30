using OrderProcessing.Phase1.Repositories;
using OrderProcessing.Shared.Exceptions;
using OrderProcessing.Shared.Models;

namespace OrderProcessing.Phase3.Services.SyncServices;

public class SyncCustomerService
{
    private readonly SyncCustomerRepository _customerRepository;

    public SyncCustomerService(SyncCustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public Customer GetCustomer(int id)
    {
        Customer? customer = _customerRepository.GetById(id);

        if(customer is null)
            throw new CustomerNotFoundException($"Customer #{id} not found");

        return customer;
    }
}