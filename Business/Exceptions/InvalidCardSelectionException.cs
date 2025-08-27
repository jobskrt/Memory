namespace Business.Exceptions;

public class InvalidCardSelectionException : Exception
{
    public InvalidCardSelectionException(string message) : base(message)
    {
    }
}