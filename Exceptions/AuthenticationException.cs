namespace CampusSafeRide.Exceptions;

/// <summary>
/// Exception thrown when authentication operations fail
/// </summary>
public class AuthenticationException : Exception
{
    public AuthenticationException() : base()
    {
    }

    public AuthenticationException(string message) : base(message)
    {
    }

    public AuthenticationException(string message, Exception innerException) : base(message, innerException)
    {
    }

    public string? ErrorCode { get; set; }

    public AuthenticationException(string message, string errorCode) : base(message)
    {
        ErrorCode = errorCode;
    }

    public AuthenticationException(string message, string errorCode, Exception innerException) : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}