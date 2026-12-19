namespace OrderProcessing.Shared.Exceptions;

public class DatabaseWriteException : Exception
{
    public DatabaseWriteException(string errorMessage) : base(errorMessage)
    {}
}