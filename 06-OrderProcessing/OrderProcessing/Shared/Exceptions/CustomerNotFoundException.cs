namespace OrderProcessing.Shared.Exceptions;

public class CustomerNotFoundException : Exception
{
    public CustomerNotFoundException(string errorMessage) : base(errorMessage)
    {
    }
}