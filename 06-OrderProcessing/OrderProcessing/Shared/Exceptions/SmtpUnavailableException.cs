namespace OrderProcessing.Shared.Exceptions;

public class SmtpUnavailableException : Exception
{
    public SmtpUnavailableException(string errorMessage) : base(errorMessage)
    {}
}