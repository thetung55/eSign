namespace ProjectCore.Domain.Exceptions;

public class DomainException : Exception
{
    public string? Code { get; }

    public DomainException(string message)
        : this(message, null)
    {
    }

    public DomainException(string message, string? code)
        : base(message)
    {
        Code = code;
    }
}
