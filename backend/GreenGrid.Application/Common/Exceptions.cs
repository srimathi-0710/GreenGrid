namespace GreenGrid.Application.Common;

public class ApiException : Exception
{
    public int StatusCode { get; }

    public ApiException(string message, int statusCode = 400) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class NotFoundException : ApiException
{
    public NotFoundException(string message) : base(message, 404) { }
}

public class ForbiddenAccessException : ApiException
{
    public ForbiddenAccessException(string message) : base(message, 403) { }
}

public class ConflictException : ApiException
{
    public ConflictException(string message) : base(message, 409) { }
}

public class BusinessValidationException : ApiException
{
    public BusinessValidationException(string message) : base(message, 422) { }
}
